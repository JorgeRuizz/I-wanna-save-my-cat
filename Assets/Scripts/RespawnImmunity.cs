using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Los tres segundos de gracia que recibe quien acaba de reaparecer.
///
/// UNA SOLA IMPLEMENTACIÓN PARA LOS DOS, y por eso vive acá y no adentro de la
/// cinemática del gato. El jugador y el Centro de Energía reaparecen por
/// caminos completamente distintos —uno lo baja un gato volando, al otro lo
/// revive `RoundHealReset` al empezar la ronda— pero la gracia es la misma
/// regla. Escrita dos veces, dentro de poco serían dos reglas distintas: una
/// duraría 3 segundos y la otra 2.5, y nadie se enteraría hasta que alguien se
/// quejara de que el Centro aguanta menos.
///
/// SOLO LA RECIBE EL QUE MURIÓ, y eso se garantiza con la MARCA. No alcanza
/// con dar gracia "al reaparecer", porque los dos pasan por el reintento
/// juntos: cuando el jugador muere, el Centro también atraviesa
/// `HandleRetryConfirmed` sin haberse muerto, y regalarle tres segundos de
/// invulnerabilidad por acompañar sería protegerlo de un golpe que sí tenía que
/// recibir. Así que la gracia la pide el que se murió, al morirse
/// (`MarkDied`), y la cobra cuando termina de volver (`GrantIfDied`). Sin
/// marca, no hay nada que cobrar.
///
/// EMPIEZA AL TERMINAR LA REAPARICIÓN, NO AL MORIR. Es la diferencia entre
/// tres segundos útiles y tres segundos gastados mirando una cinemática:
///
/// - El jugador la cobra en el instante en que el gato lo SUELTA en el piso
///   (ver `RespawnCatCinematic`), que es el mismo instante en que recupera el
///   control. Ni antes —estaba en brazos, no lo podían tocar— ni después.
/// - El Centro la cobra cuando su vida vuelve a subir de cero y su cuerpo
///   reaparece en pantalla (ver `EnergyCenterEffects.HandleHealthChanged`).
///
/// SE REAFIRMA CADA CUADRO en vez de prenderse y apagarse una vez.
/// `Health.IsInvulnerable` es un booleano compartido: el Dash lo prende al
/// impulsarse y lo APAGA al terminar (ver `DashAbility`), así que un dash dado
/// durante la gracia la cancelaba entera. Reafirmándola, el apagón del dash
/// dura un cuadro y se repone solo.
///
/// Y SE APAGA SOLA. Fuera de esos tres segundos no toca `IsInvulnerable` para
/// nada: el daño normal funciona exactamente como siempre.
///
/// ============== TAMPOCO SE LA PUEDE ELEGIR COMO OBJETIVO ==============
///
/// No alcanzaba con no recibir daño. Un jefe parado encima del Centro que
/// acaba de volver lo sigue teniendo fijado, le sigue pegando, y en el
/// instante en que se acaban los tres segundos lo mata otra vez: la gracia
/// solo corría el bucle tres segundos en vez de romperlo.
///
/// Se resuelve APAGANDO SU `Targetable`, que es el registro del que salen
/// todos los objetivos del juego (ver `Targetable.FindNearest`,
/// `FindNearestEnergyCenter`, `FindNearestHostile`). Apagarlo hace dos cosas
/// de una, y las dos hacen falta:
///
/// - **Nadie nuevo lo elige.** `OnDisable` lo saca de la lista `active`, así
///   que las tres búsquedas dejan de verlo sin que haya que tocar ninguna.
/// - **Quien ya lo tenía fijado lo suelta.** `GoblinAI` ya limpia su objetivo
///   cuando deja de estar `isActiveAndEnabled`, así que el jefe que estaba
///   encima se busca otra cosa. Eso es lo que de verdad rompe el bucle.
///
/// Se reusa el interruptor que ya existía en vez de agregarle una excepción a
/// cada búsqueda: una excepción nueva por cada forma de buscar objetivo es una
/// que alguien va a olvidar al agregar la cuarta.
///
/// ==================== Y SE VE COMO UN FANTASMA ====================
///
/// Mientras dura, los dibujos de la entidad se vuelven semitransparentes y
/// parpadean. Tres decisiones que no son obvias:
///
/// - **Va en `LateUpdate`.** El Centro late, el jugador parpadea al recibir un
///   golpe, el electrocutado cambia de color: todos escriben su color en
///   `Update`. Escribiendo después, este efecto manda — y al terminar deja de
///   escribir y el dueño recupera el control sin pelearse con nadie.
/// - **No prende renderers apagados.** Es la misma lección que el manto de la
///   niebla (ver `FogCloak`): hay dibujos apagados a propósito, y prenderlos
///   al terminar los haría aparecer de la nada.
/// - **Sigue al dueño si el dueño anima el alfa.** Se recuerda qué valor se
///   escribió; si en el cuadro siguiente el alfa es otro, es que lo cambió el
///   dueño y ese pasa a ser la nueva base. Sin eso, multiplicar cada cuadro
///   iría apagando el sprite hasta hacerlo desaparecer.
/// </summary>
[DisallowMultipleComponent]
public class RespawnImmunity : MonoBehaviour
{
    /// <summary>Lo que dura la gracia. Un solo número para las dos
    /// entidades.</summary>
    public const float Seconds = 3f;

    /// <summary>Qué tan transparente queda, entre el mínimo y el máximo del
    /// parpadeo. Nunca llega a cero: una entidad invisible no se puede
    /// defender ni acompañar, y lo que se pidió es que se vea como un
    /// fantasma, no que no se vea.</summary>
    private const float GhostMinAlpha = 0.25f;
    private const float GhostMaxAlpha = 0.6f;

    /// <summary>Parpadeos por segundo. Rápido, porque tiene que leerse como
    /// "esto está pasando ahora" en tres segundos de reloj.</summary>
    private const float BlinkSpeed = 11f;

    private bool diedPending;
    private float remaining;

    /// <summary>El escudo del VIAJE DE VUELTA: protege mientras el gato baja,
    /// sin gastar ni un segundo de los tres.
    ///
    /// ====================== POR QUE HACIA FALTA ======================
    ///
    /// La gracia arrancaba al tocar el piso, con el argumento de que durante
    /// el descenso el jugador "estaba en brazos del gato, donde no lo podia
    /// tocar nadie". Esa premisa era falsa: la cinematica MUEVE el transform
    /// del jugador por el aire (ver `RespawnCatCinematic.PlacePlayer`), con su
    /// cuerpo y su collider puestos. Todo lo que dania por cercania lo
    /// alcanzaba en el camino — y si la bajada caia sobre una Grieta, lo
    /// electrocutaba antes de aterrizar.
    ///
    /// Por eso son dos cosas y no una: el ESCUDO (que no cuenta tiempo y dura
    /// lo que dure el viaje) y los TRES SEGUNDOS (que empiezan al aterrizar).
    /// Juntarlos en un solo contador habria significado regalarle al descenso
    /// la mitad de la gracia, que es justo lo que el disenio anterior
    /// evitaba.</summary>
    private bool shielded;

    /// <summary>Tope de seguridad del escudo. Si la cinematica se corta por
    /// cualquier motivo sin llegar a `GrantIfDied`, el escudo se suelta solo:
    /// un jugador invulnerable para siempre es peor que el bug que esto
    /// arregla.</summary>
    private const float MaxShieldSeconds = 12f;
    private float shieldElapsed;

    /// <summary>El `Targetable` que apagó ESTE componente, o null. Se guarda
    /// para volver a prender solo el que uno apagó: si ya estaba apagado por
    /// otro motivo, prenderlo al terminar sería hacer visible para los
    /// enemigos algo que no lo era.</summary>
    private Targetable silenced;

    /// <summary>Un dibujo al que se le está tocando el alfa.</summary>
    private struct Ghosted
    {
        public SpriteRenderer Renderer;
        public float Base;
        public float Written;
    }

    private readonly List<Ghosted> ghosted = new List<Ghosted>();

    /// <summary>Lista compartida para buscar renderers sin generar basura, igual
    /// que en `FogCloak`.</summary>
    private static readonly List<SpriteRenderer> buffer = new List<SpriteRenderer>();

    /// <summary>True mientras la gracia está corriendo. Para quien quiera
    /// dibujar un parpadeo o depurar.</summary>
    public bool Active => remaining > 0f || shielded;

    /// <summary>Consulta segura para efectos que podrían mover o eliminar una
    /// entidad sin pasar por el daño normal de `Health`.</summary>
    public static bool IsActiveFor(Health health)
    {
        if (health == null) return false;
        RespawnImmunity immunity = health.GetComponent<RespawnImmunity>();
        return immunity != null && immunity.Active;
    }

    /// <summary>"Me morí". Lo llama el propio manejador de muerte de cada
    /// entidad. No da nada todavía: deja anotado que, cuando esta entidad
    /// termine de volver, le corresponden los tres segundos.</summary>
    public static void MarkDied(Health health)
    {
        RespawnImmunity immunity = Ensure(health);
        if (immunity == null) return;

        immunity.diedPending = true;
    }

    /// <summary>"Estoy volviendo". Protege desde YA, sin gastar la gracia:
    /// es el escudo del viaje (ver `shielded`). Lo llama la cinematica en el
    /// instante en que levanta al jugador.
    ///
    /// Solo protege a quien de verdad murio, igual que `GrantIfDied`: si paso
    /// por el reintento sin morirse, no hay nada que proteger.</summary>
    public static void ShieldWhileReturning(Health health)
    {
        if (health == null) return;

        RespawnImmunity immunity = health.GetComponent<RespawnImmunity>();
        if (immunity == null || !immunity.diedPending) return;

        immunity.shielded = true;
        immunity.shieldElapsed = 0f;

        health.IsInvulnerable = true;
        immunity.BeginUntargetable();
    }

    /// <summary>"Ya volví". Arranca los tres segundos SOLO si esta entidad
    /// habia muerto. Si pasó por el reintento sin morirse —el caso del Centro
    /// cuando el que cayó fue el jugador— no hace absolutamente nada.</summary>
    public static void GrantIfDied(Health health)
    {
        if (health == null) return;

        RespawnImmunity immunity = health.GetComponent<RespawnImmunity>();
        if (immunity == null || !immunity.diedPending) return;

        immunity.diedPending = false;
        immunity.remaining = Seconds;

        // El escudo del viaje cumplio: de aca en mas manda el contador.
        immunity.shielded = false;

        // Se prende en el acto y no al próximo `Update`: entre este cuadro y el
        // siguiente puede entrar un golpe, y sería justo el golpe que esto
        // existe para evitar.
        health.IsInvulnerable = true;

        immunity.BeginUntargetable();
    }

    // ====================== EL ESCUDO DEL COMPAÑERO ======================
    //
    // Pedido (L2-16): si el Lazo los tenía conectados en el instante en que
    // uno murió, el otro "no puede recibir daño de fuentes normales durante
    // la ventana compartida", y al terminar "se restaura exactamente el
    // estado que tenían otras fuentes".
    //
    // QUIEN DECIDE SI CORRESPONDE NO ES ESTA CLASE (ver `LassoDeathShield`).
    // Acá solo está el mecanismo, que es el mismo que ya se usaba para el
    // viaje del gato: sostener `IsInvulnerable` mientras dure una ventana y
    // devolverlo después.
    //
    // ====================== LA VENTANA ES LA DEL OTRO ======================
    //
    // No se cuenta un tiempo propio: el escudo dura exactamente lo que dura
    // la protección del que murió —su viaje de vuelta MAS sus tres segundos—
    // y eso se pregunta mirándolo a él (`diedPending || Active`). Un contador
    // propio sería una segunda duración que habría que mantener igual a la
    // primera, que es el error que el comentario de arriba ya describe para
    // el jugador y el Centro.
    //
    // CON UN TOPE, igual. Si el que murió no vuelve nunca —un Centro que se
    // queda muerto hasta el Game Over no pasa jamás por `GrantIfDied`— su
    // `diedPending` no se apaga, y sin tope el compañero quedaría invulnerable
    // el resto de la partida.
    private const float MaxCompanionSeconds = MaxShieldSeconds + Seconds;

    private RespawnImmunity companionOwner;
    private float companionElapsed;
    private bool companionHadImmunity;

    /// <summary>"Al otro lo protejo yo". La pide la muerte de uno, para el
    /// otro.
    ///
    /// EMPIEZA UNA SOLA VEZ. Si ya hay un escudo compartido puesto, los
    /// avisos que lleguen después no lo reinician: el pedido dice que "la
    /// protección debe iniciar y terminar una sola vez, no encadenarse
    /// indefinidamente si se reciben varios eventos".</summary>
    public static void ShieldCompanion(Health companion, Health whoDied)
    {
        if (companion == null || whoDied == null || companion == whoDied) return;

        // SOLO SI EL OTRO DE VERDAD MURIO, la misma condición que piden
        // `ShieldWhileReturning` y `GrantIfDied`.
        RespawnImmunity owner = whoDied.GetComponent<RespawnImmunity>();
        if (owner == null || !owner.diedPending) return;

        RespawnImmunity immunity = Ensure(companion);
        if (immunity == null || immunity.companionOwner != null) return;

        immunity.companionOwner = owner;
        immunity.companionElapsed = 0f;

        // Conserva una protección externa que ya estuviera activa. La gracia
        // propia de RespawnImmunity no se copia aquí: se consulta directamente
        // al terminar mediante `remaining` y `shielded`.
        // No confundir una inmunidad temporal que este mismo componente ya
        // administra con una protección externa permanente. La temporal se
        // restaura desde `remaining`/`shielded`; guardar su bool como estado
        // previo la dejaría prendida para siempre al cerrar este escudo.
        immunity.companionHadImmunity = companion.IsInvulnerable && !immunity.Active;

        companion.IsInvulnerable = true;
    }

    /// <summary>True si a este lo está cubriendo la muerte del otro. Para
    /// depurar y para los diagnósticos.</summary>
    public bool CompanionShielded => companionOwner != null;

    private void TickCompanionShield()
    {
        companionElapsed += Time.deltaTime;

        Health mine = GetComponent<Health>();

        // `diedPending` cubre desde la muerte hasta que el otro termina de
        // volver; `Active` cubre el viaje y los tres segundos. Juntos son la
        // ventana entera, sin huecos entre una y otra.
        bool ventanaAbierta = companionOwner != null
            && (companionOwner.diedPending || companionOwner.Active);

        if (mine != null && ventanaAbierta && companionElapsed < MaxCompanionSeconds)
        {
            mine.IsInvulnerable = true;
            return;
        }

        EndCompanionShield(mine);
    }

    private void EndCompanionShield(Health mine)
    {
        if (companionOwner == null) return;

        companionOwner = null;

        if (mine == null) return;

        // SE DEVUELVE LO QUE HABIA, no `false`. Y si en el medio este arrancó
        // su propia gracia —se murió también, o lo levantó el gato— esa manda
        // y el escudo compartido no la pisa al irse.
        mine.IsInvulnerable = companionHadImmunity || shielded || remaining > 0f;
    }

    /// <summary>Deja de aparecer en las búsquedas de objetivo, y hace que
    /// quien ya lo tuviera fijado lo suelte. Ver el comentario de la
    /// clase.</summary>
    private void BeginUntargetable()
    {
        // ====================== Y ADEMAS ATRAVIESA ENEMIGOS ======================
        //
        // Pedido (L3-06). Va enganchado acá y no en un reloj propio porque
        // esta pareja de métodos ES la ventana de la gracia: los dos caminos
        // que la abren (`ShieldWhileReturning` y `GrantIfDied`) pasan por
        // acá, y los tres que la cierran por `EndUntargetable`.
        //
        // `RespawnGhostPass` no hace nada si el cuerpo no es el mago.
        RespawnGhostPass.Begin(gameObject);

        if (silenced != null) return;

        Targetable targetable = GetComponent<Targetable>();
        if (targetable == null || !targetable.enabled) return;

        targetable.enabled = false;
        silenced = targetable;
    }

    /// <summary>Vuelve a ser elegible. Solo prende el que uno apagó.</summary>
    private void EndUntargetable()
    {
        RespawnGhostPass.End(gameObject);

        if (silenced == null) return;

        silenced.enabled = true;
        silenced = null;
    }

    private static RespawnImmunity Ensure(Health health)
    {
        if (health == null) return null;

        RespawnImmunity immunity = health.GetComponent<RespawnImmunity>();
        if (immunity != null) return immunity;

        return health.gameObject.AddComponent<RespawnImmunity>();
    }

    private void Update()
    {
        // VA PRIMERO Y NO CORTA: el escudo del compañero es independiente de
        // la gracia propia —se puede tener los dos— y lo único que hace es
        // sostener `IsInvulnerable`, que es idempotente.
        if (companionOwner != null) TickCompanionShield();

        // EL ESCUDO DEL VIAJE NO CUENTA TIEMPO: se sostiene mientras el gato
        // baja y lo suelta `GrantIfDied` al aterrizar. El tope es el seguro
        // por si la cinematica se corta a la mitad.
        if (shielded)
        {
            shieldElapsed += Time.deltaTime;

            Health carried = GetComponent<Health>();
            if (carried != null && shieldElapsed < MaxShieldSeconds)
            {
                carried.IsInvulnerable = true;
                return;
            }

            shielded = false;
            if (carried != null) carried.IsInvulnerable = false;
            EndUntargetable();
        }

        if (remaining <= 0f) return;

        remaining -= Time.deltaTime;

        Health health = GetComponent<Health>();
        if (health == null)
        {
            remaining = 0f;
            return;
        }

        if (remaining > 0f)
        {
            health.IsInvulnerable = true;
            return;
        }

        // Se acabó: se apaga y no se vuelve a tocar hasta la próxima muerte.
        remaining = 0f;
        health.IsInvulnerable = false;

        EndUntargetable();
        EndGhost();
    }

    /// <summary>Si el objeto se apaga o se destruye en mitad de la gracia, se
    /// devuelve todo igual. Un `Targetable` apagado para siempre dejaría a una
    /// entidad invisible para los enemigos el resto de la partida, que es
    /// bastante peor que el bucle que esto vino a arreglar.</summary>
    private void OnDisable()
    {
        // El del compañero primero, por la misma razón: un cambio de escena
        // con el escudo puesto lo dejaría invulnerable para siempre.
        EndCompanionShield(GetComponent<Health>());

        // El escudo tambien se suelta: si el objeto se apaga con el escudo
        // puesto, el flag quedaria encendido para siempre.
        if (shielded)
        {
            shielded = false;

            Health health = GetComponent<Health>();
            if (health != null) health.IsInvulnerable = false;
        }

        EndUntargetable();
        EndGhost();
    }

    // =============================================================== fantasma

    /// <summary>El parpadeo. Va en `LateUpdate` para escribir DESPUÉS que sus
    /// dueños — ver el comentario de la clase.</summary>
    private void LateUpdate()
    {
        if (remaining <= 0f) return;

        float wave = Mathf.Sin(Time.time * BlinkSpeed) * 0.5f + 0.5f;
        float factor = Mathf.Lerp(GhostMinAlpha, GhostMaxAlpha, wave);

        GetComponentsInChildren(true, buffer);

        for (int i = 0; i < buffer.Count; i++)
        {
            SpriteRenderer renderer = buffer[i];

            // Los apagados se quedan apagados: no son invisibles por culpa de
            // esto y prenderlos al terminar los haría aparecer de la nada.
            if (renderer == null || !renderer.enabled) continue;

            Apply(renderer, factor);
        }
    }

    private void Apply(SpriteRenderer renderer, float factor)
    {
        int index = IndexOf(renderer);
        Color color = renderer.color;

        if (index < 0)
        {
            ghosted.Add(new Ghosted { Renderer = renderer, Base = color.a, Written = color.a });
            index = ghosted.Count - 1;
        }

        Ghosted entry = ghosted[index];

        // SI EL ALFA NO ES EL QUE ESCRIBIMOS, LO CAMBIÓ EL DUEÑO. Ese pasa a
        // ser la base nueva: así un Centro que late sigue latiendo, solo que
        // más transparente, en vez de quedarse pegado al valor que tenía
        // cuando empezó la gracia.
        if (!Mathf.Approximately(color.a, entry.Written)) entry.Base = color.a;

        float wanted = entry.Base * factor;

        renderer.color = new Color(color.r, color.g, color.b, wanted);

        entry.Written = wanted;
        ghosted[index] = entry;
    }

    private int IndexOf(SpriteRenderer renderer)
    {
        for (int i = 0; i < ghosted.Count; i++)
        {
            if (ghosted[i].Renderer == renderer) return i;
        }

        return -1;
    }

    /// <summary>Devuelve los alfas y se olvida de todo.
    ///
    /// SOLO SE RESTAURA LO QUE SIGUE COMO LO DEJAMOS. Si el alfa actual no es
    /// el que escribimos, el dueño lo cambió después y es él quien manda: pisar
    /// su valor con una base vieja sería romperle su propia animación.</summary>
    /// <summary>Deshace el parpadeo de quien se lo pida, ahora mismo.
    ///
    /// La usa el renacer del jugador (`PlayerDeathHandler.HandleRetryConfirmed`).
    /// El parpadeo SALTEA los renderers apagados, asi que uno que se apague
    /// mientras parpadea y se prenda despues vuelve con el ultimo alfa
    /// escrito — y ese alfa puede ser casi cero. Revivir es el momento de
    /// cortar eso, y solo esta clase sabe cual era el alfa de cada pieza
    /// antes de empezar.</summary>
    public static void ClearGhost(GameObject who)
    {
        if (who == null) return;

        RespawnImmunity immunity = who.GetComponent<RespawnImmunity>();
        if (immunity != null) immunity.EndGhost();
    }

    private void EndGhost()
    {
        for (int i = 0; i < ghosted.Count; i++)
        {
            Ghosted entry = ghosted[i];
            if (entry.Renderer == null) continue;

            Color color = entry.Renderer.color;
            if (!Mathf.Approximately(color.a, entry.Written)) continue;

            entry.Renderer.color = new Color(color.r, color.g, color.b, entry.Base);
        }

        ghosted.Clear();
    }
}
