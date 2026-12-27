using System.Collections;
using UnityEngine;

/// <summary>
/// Los meteoritos del minijuego: el único peligro que se mueve.
///
/// POR QUÉ HACE FALTA UNO ASÍ. Los huecos y la lava están quietos: se aprenden
/// mirando y se esquivan conduciendo bien. Un recorrido de cinco minutos hecho
/// solo de eso se vuelve una carretera — una vez que viste el mapa, no pasa
/// nada más. El meteorito es lo que obliga a seguir mirando.
///
/// NUNCA ES INEVITABLE, Y ESTÁ GARANTIZADO POR CÓMO APUNTA. El meteorito marca
/// DÓNDE ESTÁ la bola, no dónde va a estar: no predice. Desde que se dibuja la
/// marca hasta que cae pasan segundos, así que moverse SIEMPRE alcanza para
/// salvarse. La única forma de comerse uno es quedarse quieto, y quedarse
/// quieto es una decisión del jugador.
///
/// Es la misma regla que usa el juego grande para la Lluvia de Meteoros y el
/// mismo radio de aviso con los glifos del libro: círculo primero, piedra
/// después.
///
/// NO SOBREVIVE A LA PAUSA, PERO SÍ AL CIERRE DEL LIBRO, y la diferencia es
/// toda la mecánica nueva. Pausar DESTRUYE el desafío entero —mapa, bola y
/// esta lluvia— y lo guarda como una anotación, así que un desafío pausado no
/// tiene ningún meteorito contando el tiempo y reabrirlo no puede traer una
/// lluvia acumulada: no quedó nadie para acumularla.
///
/// Cerrar el libro SIN pausar es otra cosa: el desafío sigue corriendo y esta
/// lluvia sigue cayendo sobre un Centro que nadie está mirando ni puede
/// golpear (ver `BalanceMiniGame.Detach`). Es el riesgo que se pidió, y este
/// componente es quien lo cobra.
///
/// SALVO BAJO TECHO. Un Centro dentro de un refugio no se puede apuntar ni
/// lastimar (ver `AbilityBookMiniMap.IsSheltered`). Es la única excepción y
/// vale igual con el libro abierto que cerrado — a propósito: así el jugador
/// APRENDE JUGANDO que un refugio detiene los meteoritos, y de ahí puede
/// deducir solo que cerrar el libro desde uno es seguro. Nadie se lo dice.
///
/// Y AL REANUDAR HAY GRACIA. `GrantGrace` apaga la caída un rato, para el
/// respiro de la reanudación y para después de cada caída — reaparecer debajo
/// de un meteorito ya marcado sería castigar dos veces el mismo error.
/// </summary>
public class AbilityBookMeteors : MonoBehaviour
{
    /// <summary>Lo que tarda en caer desde que se marca el suelo. Generoso: es
    /// el tiempo que el jugador tiene para salir, y de él depende que el
    /// peligro sea justo.</summary>
    private const float TelegraphSeconds = 1.6f;

    /// <summary>Radio del golpe, en casillas. Poco más de una: hay que estar
    /// casi encima para que te toque.</summary>
    private const float BlastRadius = 1.1f;

    /// <summary>A que escala hay que dibujar el aro para que su borde caiga
    /// justo en `BlastRadius`. Ver el comentario de `DropRoutine`.</summary>
    private static float FinalRingScale => BlastRadius / MeteorVisualFactory.RingUnitRadius;

    /// <summary>Y cuanto mas grande arranca. El aro se abre al doble y pico y
    /// se cierra: es lo que deja leer el tiempo que falta sin contar
    /// segundos. Se conserva la proporcion que ya tenia (3 contra 1.3).
    /// </summary>
    private const float OpeningRingFactor = 2.3f;

    /// <summary>Qué fracción final del aviso ocupa la piedra cayendo.
    ///
    /// ====================== ANTES NO CAÍA NINGUNA PIEDRA ======================
    ///
    /// Y esa era la causa del reporte. La secuencia entera era: aparece un aro
    /// naranja, se cierra durante 1.6 segundos, SE BORRA, y un instante después
    /// hay daño. No existía ningún meteorito: el jugador no podía verlo caer
    /// porque no caía nada.
    ///
    /// Visto desde la silla del jugador —que está mirando la bola, porque es lo
    /// que tiene que controlar— un aro que se cierra en la periferia y
    /// desaparece no se lee como "va a caer algo acá". Se lee como nada. Y
    /// entonces el golpe llega de la nada.
    ///
    /// La piedra entra en el último tercio y no desde el principio a propósito:
    /// el aro es la advertencia (dice DÓNDE y CUÁNTO FALTA) y la piedra es la
    /// confirmación (dice QUÉ y YA VIENE). Cayendo todo el rato taparía el aro
    /// justo cuando el aro es lo único que importa.</summary>
    private const float FallFraction = 0.34f;

    /// <summary>Lo MINIMO que cae, en unidades del minijuego.
    ///
    /// ESTO ERA LA ALTURA FIJA Y AHORA ES UN PISO. Era 3.2 a secas, y la camara
    /// abarca 5.5 hacia arriba: la piedra nacia dos unidades dentro del cuadro
    /// y se la veia aparecer de la nada a media pantalla. La altura de verdad
    /// se la pregunta ahora a la camara (`HeightAboveTopFrom`), que es la unica
    /// que sabe donde esta su borde de arriba.
    ///
    /// Queda como minimo para el caso raro en que el objetivo este justo
    /// pegado al borde superior: ahi la cuenta daria casi cero y la piedra
    /// aparecria ya tocando el suelo, sin caida que mirar.</summary>
    private const float MinFallHeight = 3.2f;

    /// <summary>Cuanto mas arriba del borde nace, de sobra.
    ///
    /// Tiene que cubrir dos cosas a la vez. La primera es el tamaño de la
    /// propia piedra: poner su CENTRO justo en el borde dejaria media piedra
    /// asomando. Eso se mide y se suma aparte.
    ///
    /// La segunda es que la camara SE MUEVE mientras la piedra cae — sigue a la
    /// bola con suavizado. El punto de partida se calcula en el instante en que
    /// la piedra se enciende, pero si en ese mismo cuadro la bola va subiendo,
    /// la camara sube detras y podria descubrirla. Medio metro de sobra absorbe
    /// ese arrastre sin que la caida se note mas larga.</summary>
    private const float OffScreenMargin = 0.6f;

    /// <summary>A que velocidad caia antes, en unidades por segundo.
    ///
    /// Sale de los numeros viejos —3.2 unidades en `TelegraphSeconds *
    /// FallFraction` segundos— y es el unico motivo por el que se conserva ese
    /// 3.2: es la referencia para que la piedra siga cayendo a la misma
    /// velocidad de siempre ahora que la distancia cambia en cada caida. Ver
    /// `FallFractionFor`.</summary>
    private static float ReferenceFallSpeed => MinFallHeight / (TelegraphSeconds * FallFraction);

    /// <summary>En que momento del aviso empieza a caer la piedra para ese
    /// objetivo.
    ///
    /// ====================== EMPIEZA ANTES SI TIENE MAS CAMINO ======================
    ///
    /// Antes era fijo: el ultimo tercio, siempre, porque la piedra siempre caia
    /// las mismas 3.2 unidades. Ahora la distancia depende de donde quede el
    /// borde de la camara respecto del objetivo, y puede ir de 3 a mas de 11
    /// unidades.
    ///
    /// Con un tramo fijo, esa misma distancia variable en el mismo tiempo daria
    /// velocidades de caida distintisimas: la piedra que cae de lo alto
    /// bajaria casi cuatro veces mas rapido que la que cae de cerca, y el
    /// jugador no podria aprender a leer cuanto le queda. El encargo pide
    /// expresamente mantener la velocidad.
    ///
    /// Asi que lo que se estira es el TRAMO y no la velocidad: mas distancia,
    /// arranca antes. El impacto cae en el mismo instante que siempre —el final
    /// del aviso— y el aro sigue avisando desde el principio.
    ///
    /// SE LIMITA A 0.75 Y NO A 1 para que el aro conserve su primer cuarto
    /// limpio. Es lo que explica `FallFraction` ahi arriba: el aro dice DONDE y
    /// CUANTO FALTA, y una piedra tapandolo desde el primer cuadro le quita
    /// justamente eso. En las caidas mas largas la piedra va entonces algo mas
    /// rapido que la referencia; mucho menos que sin esta cuenta.</summary>
    private const float MaxFallFraction = 0.75f;

    private float FallFractionFor(Vector2 where)
    {
        if (view == null) return FallFraction;

        float distance = Mathf.Max(MinFallHeight, view.HeightAboveTopFrom(where.y, OffScreenMargin));

        float wanted = (distance / ReferenceFallSpeed) / TelegraphSeconds;

        return Mathf.Clamp(wanted, FallFraction, MaxFallFraction);
    }

    private AbilityBookMiniMap map;
    private Transform target;
    private AbilityBookMiniCamera view;
    private System.Action onHit;

    private float interval;
    private float timer;
    private float grace;
    private bool dropInProgress;

    public static AbilityBookMeteors Create(AbilityBookMiniMap map, Transform target,
        AbilityBookMiniCamera view, int hazardLevel, System.Action onHit)
    {
        GameObject obj = new GameObject("MeteoritosDelLibro");

        AbilityBookMeteors meteors = obj.AddComponent<AbilityBookMeteors>();
        meteors.map = map;
        meteors.target = target;
        meteors.view = view;
        meteors.onHit = onHit;

        // Cada cuánto cae uno, según la dificultad. En suave son casi una
        // decoración; en bravo hay que moverse seguido.
        switch (hazardLevel)
        {
            case 0: meteors.interval = 9f; break;
            case 2: meteors.interval = 4f; break;
            default: meteors.interval = 6.5f; break;
        }

        meteors.timer = meteors.interval;

        return meteors;
    }

    /// <summary>Nada cae durante los próximos segundos. Ver el comentario de
    /// la clase.</summary>
    public void GrantGrace(float seconds)
    {
        grace = Mathf.Max(grace, seconds);
    }

    /// <summary>Congela los meteoritos mientras hay un cartel abierto sobre el
    /// minijuego.
    ///
    /// NO ALCANZABA CON `GrantGrace`, que es lo que ya existia: la gracia dura
    /// un numero de segundos y un cartel dura lo que el jugador tarde en
    /// leerlo. Una gracia de dos segundos sobre un menu que se queda abierto
    /// medio minuto deja caer meteoritos sobre una bola que no se puede
    /// mover.</summary>
    public void SetFrozen(bool value)
    {
        frozen = value;
    }

    private bool frozen;

    private void Update()
    {
        if (frozen) return;

        if (grace > 0f)
        {
            grace -= BalanceMiniGame.ChallengeDeltaTime;
            return;
        }

        if (target == null || map == null) return;

        // NI SE APUNTA A UN CENTRO BAJO TECHO. Se podría dejar caer igual y
        // que el golpe no le haga nada, y se vería peor: el jugador vería
        // marcarse el suelo encima del refugio y no entendería por qué no
        // pasó nada. No marcando nada, el refugio se lee como lo que es —
        // ahí arriba no hay cielo.
        if (map.IsSheltered(target.position)) return;

        // Defense in depth: a delayed frame or a future interval change must
        // never start a second damaging sequence while the first is pending.
        if (dropInProgress) return;

        timer -= BalanceMiniGame.ChallengeDeltaTime;
        if (timer > 0f) return;

        timer = interval;
        dropInProgress = true;
        StartCoroutine(DropRoutine(target.position));
    }

    private IEnumerator DropRoutine(Vector2 where)
    {
        // --- el aviso ---
        GameObject markObj = new GameObject("AvisoDeMeteorito");
        markObj.transform.SetParent(transform, false);
        markObj.transform.position = where;

        SpriteRenderer mark = markObj.AddComponent<SpriteRenderer>();
        mark.sprite = BalanceRelics.DangerRing;
        mark.color = new Color(1f, 1f, 1f, 0.75f);
        mark.sortingOrder = 3;

        // --- la piedra ---
        //
        // Se crea apagada y se prende cuando empieza su tramo. Crearla recién
        // en ese momento habría sido lo mismo, pero teniéndola desde el
        // principio el `Destroy` del final es uno solo y no puede quedar
        // ninguna suelta si la corrutina se corta en el medio.
        GameObject rockObj = new GameObject("MeteoritoDelLibro");
        rockObj.transform.SetParent(transform, false);

        SpriteRenderer rock = rockObj.AddComponent<SpriteRenderer>();
        rock.sprite = BalanceRelics.Meteor;
        rock.transform.localScale = Vector3.one * BalanceRelics.MeteorScale;

        // DE DONDE SALE LA PIEDRA NO SE SABE TODAVIA, y por eso no se le pone
        // posicion aca. El punto de partida depende de donde este el borde de
        // arriba de la camara en el instante en que la piedra se encienda, y
        // ese instante llega recien dentro de un segundo largo — la camara
        // sigue a la bola, asi que para entonces va a estar en otro lado.
        //
        // Calcularlo ahora seria calcularlo con datos vencidos: es exactamente
        // el error que tenia la version anterior, que usaba una altura escrita
        // a mano y daba igual donde estuviera mirando nadie.
        Vector2 fallFrom = Vector2.zero;
        bool fallFromReady = false;

        // Cuanto mide la piedra de su centro para arriba. Hay que sumarlo al
        // margen o el CENTRO queda sobre el borde y media piedra asoma.
        float rockHalfHeight = rock.sprite != null ? rock.sprite.bounds.extents.y * BalanceRelics.MeteorScale : 0f;

        // Cuando empieza a caer. Se decide por caida y no es fijo: ver
        // `FallFractionFor`.
        float fallFraction = FallFractionFor(where);

        // Por encima de la bola (5) y del aro (3): viene de arriba, así que
        // tiene que taparlo todo mientras cae.
        rock.sortingOrder = 7;
        rock.enabled = false;

        // Keep references to the exact warning and falling object belonging
        // to this impact. The callback below is authorized only while this
        // visible warning still exists at `where`.
        activeMark = mark;
        activeRock = rock;

        float elapsed = 0f;

        while (elapsed < TelegraphSeconds)
        {
            // Y EL QUE YA VENIA CAYENDO TAMBIEN SE DETIENE. Sin esto, abrir el
            // cartel justo con un meteorito en el aire lo dejaba terminar su
            // caida sobre una bola congelada que no puede esquivarlo — el
            // golpe mas injusto posible, porque llega mientras el jugador esta
            // leyendo otra cosa.
            if (frozen)
            {
                yield return null;
                continue;
            }

            elapsed += BalanceMiniGame.ChallengeDeltaTime;
            float t = elapsed / TelegraphSeconds;

            // LA PIEDRA CAE HACIA EL CENTRO DEL ARO, que es el mismo punto que
            // el aro marca y el mismo que el golpe comprueba. Las tres cosas
            // leen `where` y no hay forma de que digan sitios distintos.
            float fall = Mathf.InverseLerp(1f - fallFraction, 1f, t);

            if (fall > 0f)
            {
                // EL PUNTO DE PARTIDA SE FIJA ACA, en el primer cuadro en que
                // la piedra se enciende, y una sola vez. Acá y no antes porque
                // es ahora cuando hace falta que este fuera del cuadro; una
                // sola vez porque si se recalculara en cada cuadro, la piedra
                // daria saltitos siguiendo el movimiento de la camara en vez
                // de caer derecho.
                if (!fallFromReady)
                {
                    float height = view != null
                        ? view.HeightAboveTopFrom(where.y, OffScreenMargin + rockHalfHeight)
                        : MinFallHeight;

                    fallFrom = where + Vector2.up * Mathf.Max(MinFallHeight, height);

                    rockObj.transform.position = fallFrom;
                    fallFromReady = true;
                }

                rock.enabled = true;

                // Acelerando: una piedra que cae no baja a velocidad pareja.
                rockObj.transform.position = Vector2.Lerp(fallFrom, where, fall * fall);

                rockObj.transform.Rotate(0f, 0f, -260f * BalanceMiniGame.ChallengeDeltaTime);
            }

            // El aro se cierra: el jugador puede LEER cuánto le queda sin
            // contar segundos.
            //
            // Y TERMINA EXACTAMENTE EN EL RADIO QUE HACE DAÑO. Acá estaba el
            // bug: la escala final era 1.3, o sea un aro de 0.61 unidades de
            // radio, mientras `BlastRadius` alcanzaba 1.1 — casi el doble.
            // Un Centro parado entre 0.61 y 1.1 del impacto recibia el golpe
            // estando VISIBLEMENTE fuera del circulo naranja, y desde el otro
            // lado de la pantalla eso se ve como un meteorito que cayo sin
            // avisar.
            //
            // Ahora la escala sale de la cuenta y no de un numero escrito: el
            // radio que hace daño dividido por lo que el dibujo mide a escala
            // 1 (ver `MeteorVisualFactory.RingUnitRadius`). Si mañana alguien
            // toca `BlastRadius`, el aviso lo sigue solo.
            markObj.transform.localScale = Vector3.one
                * Mathf.Lerp(FinalRingScale * OpeningRingFactor, FinalRingScale, t);
            mark.color = new Color(1f, 1f, 1f, 0.4f + t * 0.5f);

            yield return null;
        }

        // --- el golpe ---
        //
        // Las particulas salen hasta donde llega el daño, no hasta donde
        // quedaba bonito: `BlastRadius` tambien manda acá. Era 1.2 contra un
        // radio de 1.1 — poco, pero por el mismo motivo que el aro: la unica
        // forma de que las tres cosas digan lo mismo es que las tres salgan
        // del mismo numero.
        // LA PIEDRA SE BORRA EN EL IMPACTO Y EL ARO NO, y ese orden es el
        // arreglo. El aro se destruía ANTES del golpe, así que en el instante
        // exacto del daño no quedaba nada en pantalla diciendo dónde había
        // caído: las partículas duran medio segundo y se dispersan, y el
        // jugador que miraba para otro lado veía bajar su vida sin ninguna
        // marca a la que asociarlo.
        //
        // Ahora el aro sobrevive al golpe y se apaga un instante después, así
        // que la zona anunciada sigue dibujada mientras se aplica el daño.
        bool hasVisibleTelegraph = markObj != null
            && mark != null
            && mark.enabled
            && mark.gameObject.activeInHierarchy
            && mark.sprite == BalanceRelics.DangerRing
            && mark.color.a > 0f
            && (Vector2)markObj.transform.position == where;

        bool completedVisibleFall = rockObj != null
            && rock != null
            && rock.enabled
            && rock.gameObject.activeInHierarchy
            && rock.sprite == BalanceRelics.Meteor
            && Vector2.Distance(rockObj.transform.position, where) <= 0.001f;

        Destroy(rockObj);
        activeRock = null;

        // If another system removed or disabled the warning, cancel the
        // damaging event. Never let an impact outlive its visible telegraph.
        if (!hasVisibleTelegraph || !completedVisibleFall)
        {
            if (markObj != null) Destroy(markObj);
            activeMark = null;
            dropInProgress = false;
            yield break;
        }

        ArrowFx.Burst(where, 20, new Color(1f, 0.55f, 0.2f), 0.13f, 0.5f, BlastRadius);

        // Y SE VUELVE A PREGUNTAR POR EL TECHO AL IMPACTAR, no solo al
        // apuntar. Entre la marca y la piedra pasan 1.6 segundos, que es
        // tiempo de sobra para meter el Centro en un refugio de un dagazo
        // bien puesto: correr a cubierto TIENE que funcionar, o la marca
        // naranja sería una sentencia y no una advertencia.
        if (target != null && map != null && grace <= 0f
            && !map.IsSheltered(target.position)
            && Vector2.Distance(target.position, where) <= BlastRadius)
        {
            if (onHit != null) onHit();
        }

        // El aro se queda un momento más y recién ahí se va. Es lo que le deja
        // al jugador mirar y entender qué acaba de pasar.
        if (markObj == null)
        {
            activeMark = null;
            dropInProgress = false;
            yield break;
        }

        float fade = 0f;

        while (fade < RingAfterImpactSeconds)
        {
            fade += BalanceMiniGame.ChallengeDeltaTime;

            mark.color = new Color(1f, 1f, 1f,
                Mathf.Lerp(0.9f, 0f, fade / RingAfterImpactSeconds));

            yield return null;
        }

        Destroy(markObj);
        activeMark = null;
        dropInProgress = false;
    }

    /// <summary>Cuánto se queda el aro después del golpe. Corto: lo justo para
    /// que el daño y la marca se vean juntos, sin dejar manchas naranjas en el
    /// suelo estorbando la partida.</summary>
    private const float RingAfterImpactSeconds = 0.45f;

    private SpriteRenderer activeMark;
    private SpriteRenderer activeRock;

    private void OnDestroy()
    {
        // Normally both visuals are children and Unity removes them with this
        // manager. Explicit cleanup also covers external destruction while a
        // coroutine is pending, preventing orphan warning/meteor objects.
        if (activeMark != null) Destroy(activeMark.gameObject);
        if (activeRock != null) Destroy(activeRock.gameObject);
        activeMark = null;
        activeRock = null;
        dropInProgress = false;
    }
}
