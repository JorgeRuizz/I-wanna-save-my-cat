using UnityEngine;

/// <summary>
/// La bola del minijuego: el Centro de Energía rodando por el plano del mapa.
///
/// SIN GRAVEDAD. Es un juego visto DESDE ARRIBA, como el resto del juego: la
/// bola no cae, se mueve sobre el plano. Antes tenía gravedad porque lo único
/// que hacía falta era que se moviera sola para probar la cámara; ahora que
/// hay controles, la gravedad es justamente lo que no va.
///
/// ACELERA E INERCIA, SIEMPRE. No se le asigna la velocidad de golpe como al
/// jugador (`PlayerController` hace `rb.velocity = desired` sobre piso firme,
/// porque un mago tiene que responder al instante). Una bola no responde al
/// instante: arranca empujando y sigue de largo cuando la soltás. Eso es
/// `MoveTowards` con una aceleración finita, y es lo que la hace sentirse
/// pesada en vez de teledirigida.
///
/// FRENAR CUESTA MÁS QUE ACELERAR, y es el ajuste que más cambia el tacto: con
/// los dos números iguales la bola se siente elástica; con el freno más bajo
/// se siente con peso. Por eso hay `accel` y `brake` separados.
///
/// LA NIEVE ES EL MISMO TRUCO QUE EN EL JUEGO GRANDE (ver `PlayerController`,
/// donde la Ventisca hace `MoveTowards` con una aceleración más baja): sobre
/// nieve los dos números se desploman, así que arrancar cuesta y FRENAR CUESTA
/// MUCHÍSIMO. No se toca la velocidad máxima a propósito — la bola no va más
/// lenta, va más torpe, y pasarse una curva es culpa de la inercia y no de un
/// número escondido.
///
/// ROTACIÓN CONGELADA, GIRO A MANO. Dejar que la física la haga rotar suena
/// bien y se porta mal: un disco rodando contra una esquina acumula torque y
/// termina saliendo para cualquier lado. Se congela la rotación del cuerpo —lo
/// que vuelve las colisiones predecibles— y el sprite se gira a mano según
/// cuánto se está moviendo, que se ve igual y no puede romper nada.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class AbilityBookBall : MonoBehaviour
{
    /// <summary>La velocidad que deja un golpe de daga, en casillas por
    /// segundo.
    ///
    /// FUERTE E INMEDIATO: no acelera hasta ahí, SALE a esa velocidad. Es la
    /// diferencia entre empujar un carro y pegarle a un globo. Once casillas
    /// por segundo es cruzar la ventana de la página en un segundo — lo
    /// bastante rápido como para que un golpe mal apuntado se pague.</summary>
    public const float HitSpeed = 11f;

    /// <summary>Cuánta velocidad pierde por segundo sobre piso firme.
    ///
    /// A 14, un golpe a fondo se queda quieto en poco menos de un segundo.
    /// ESE es el globo: llega lejos y se apaga solo, así que el recorrido se
    /// hace a golpes sueltos y no empujando sin parar. Si fuera mucho menor,
    /// un solo golpe cruzaría medio mapa y no habría nada que calcular.</summary>
    private const float GroundDrag = 16f;

    // ====================== LOS MISMOS NUMEROS PARA LA GUIA DE TIRO ======================
    //
    // `MiniGameAimGuide` dibuja a donde va a salir la bola, y para eso tiene
    // que correr ESTA fisica — no una parecida. Se exponen los tres numeros
    // que la gobiernan (la velocidad del golpe, el rozamiento del piso y el de
    // la nieve) en vez de copiarlos alla: una guia que promete una trayectoria
    // con numeros propios se desfasa el dia que alguien retoque uno, y una
    // guia que miente es peor que no tener guia.
    public static float GroundDragValue => GroundDrag;
    public static float SnowDragValue => SnowDrag;

    /// <summary>Sobre nieve pierde cuatro veces menos: un golpe dado sobre
    /// hielo te lleva de largo. No cambia la fuerza del golpe a propósito — la
    /// bola no va más rápido, va más lejos de lo que querías.</summary>
    private const float SnowDrag = 3.5f;

    /// <summary>Cuánto gira el dibujo por cada casilla recorrida, en grados.
    /// Solo estética.</summary>
    private const float SpinPerUnit = 260f;

    /// <summary>Lo que tarda en hundirse. Corto: es un fracaso, y un fracaso
    /// largo se vuelve un castigo. Lo justo para que se vea POR QUÉ perdiste.</summary>
    private const float FallSeconds = 0.55f;

    private AbilityBookMiniMap map;
    private System.Func<Vector2, bool> customDeadlyProbe;
    private System.Func<Vector2, Vector2> customFallCenter;
    private Rigidbody2D body;
    private Transform art;
    private float physicsTimeScale = 1f;
    private Vector2 lastHazardCheckPosition;

    /// <summary>Quién se entera de que se cayó. Lo pone el minijuego, que es
    /// el que lleva los intentos — la bola no sabe contar, solo sabe
    /// caerse.</summary>
    private System.Action onFell;

    /// <summary>Por que se perdio la bola la ultima vez.
    ///
    /// LOS DOS FINALES SE PARECIAN DEMASIADO. Caerse a un hueco y reventar por
    /// un meteorito terminan igual —la bola desaparece y vuelve al principio—
    /// y los dos llamaban al MISMO `onFell` sin decir cual habia sido. Quien
    /// escuchaba no tenia forma de distinguirlos, asi que cualquier comentario
    /// sobre lo que acababa de pasar iba a ser el mismo para las dos cosas.
    ///
    /// Es una propiedad y no un parametro del callback a proposito: el
    /// callback ya esta cableado en un sitio y cambiarle la firma obligaria a
    /// tocar codigo que no tiene nada que ver con esto. Se escribe JUSTO ANTES
    /// de invocarlo, asi que quien atiende siempre lee la causa de la caida
    /// que esta atendiendo.</summary>
    public enum FallCause { Hole, Meteor, TimeOut }

    public FallCause LastFallCause { get; private set; }

    /// <summary>En que hueco cayo, si fue a un hueco. Es el centro del
    /// agujero, que es lo que lo identifica: `AbilityBookMiniMap.HoleCenter`
    /// devuelve siempre el mismo punto para el mismo hueco, asi que comparar
    /// dos caidas es comparar dos puntos.</summary>
    public Vector2 LastHoleCenter { get; private set; }

    /// <summary>Con que causa revienta el proximo `Explode`. Lo pone quien lo
    /// provoca; por defecto es el meteorito, que es quien mas lo usa.</summary>
    private FallCause explodeCause = FallCause.Meteor;

    public void SetExplodeCause(FallCause cause)
    {
        explodeCause = cause;
    }

    /// <summary>LA BANDERA QUE GARANTIZA "UNA SOLA VEZ". Mientras está
    /// cayendo, el detector no vuelve a mirar: sin esto, la bola sigue encima
    /// del hueco durante todos los cuadros de la animación y cada uno
    /// descontaría un intento. Se apaga recién al reaparecer.</summary>
    public bool Falling { get; private set; }

    /// <summary>Quieta y sin control: el respiro de la reanudacion (ver
    /// `BalanceMiniGame`). No es lo mismo que caerse — la bola sigue viva y en
    /// su sitio, simplemente no acepta teclas todavia.</summary>
    private bool frozen;

    public void SetFrozen(bool value)
    {
        frozen = value;

        if (!frozen || body == null) return;

        // Se frena al congelar: si no, la velocidad que traia al cerrar el
        // libro la haria arrancar sola apenas termine el respiro, y el jugador
        // vuelve a una bola que ya se le escapo.
        body.velocity = Vector2.zero;
    }

    /// <summary>La bola se asienta donde está: frena y se queda.
    ///
    /// LA USA EL CIERRE DEL LIBRO CUANDO EL CENTRO QUEDÓ BAJO TECHO (ver
    /// `BalanceMiniGame.Detach`). Un refugio protege a lo que está adentro, y
    /// una bola que entra al refugio a diez casillas por segundo no se queda
    /// adentro: sigue de largo, sale por el otro lado y muere a dos casillas
    /// del único lugar seguro del mapa, con el libro cerrado y nadie mirando.
    ///
    /// NO ES LO MISMO QUE `SetFrozen`, y conviene no confundirlas: congelar
    /// deja la bola sin física esperando a que arranque el desafío; esto solo
    /// le quita la velocidad que traía. Después sigue siendo una bola normal,
    /// que se puede golpear y que se puede empujar afuera.</summary>
    public void Stop()
    {
        if (body == null) return;

        body.velocity = Vector2.zero;
    }

    /// <summary>Si se está moviendo ahora mismo. Lo pregunta el menú de pausa
    /// para no guardar una bola a mitad de un tiro.</summary>
    public bool Moving => body != null && body.velocity.sqrMagnitude > 0.01f;

    /// <summary>El rastro de chispas que dibuja por dónde pasó (ver
    /// `AbilityBookSparkTrail`). La bola no lo dibuja ni lo decide: solo tiene
    /// que poder CORTARLO al reaparecer, porque una línea de chispas desde
    /// donde se cayó hasta el principio del recorrido no es una trayectoria,
    /// es un error de dibujo.</summary>
    private AbilityBookSparkTrail trail;

    public void SetTrail(AbilityBookSparkTrail value)
    {
        trail = value;
    }

    public void Setup(AbilityBookMiniMap map, Transform art, System.Action onFell)
    {
        this.map = map;
        customDeadlyProbe = null;
        customFallCenter = null;
        this.art = art;
        this.onFell = onFell;
    }

    /// <summary>Contrato para tableros del libro con geometría propia. La
    /// bola conserva su física, caída y animación; el tablero solo decide si
    /// hay apoyo y dónde centrar la caída.</summary>
    public void Setup(System.Func<Vector2, bool> deadlyProbe,
        System.Func<Vector2, Vector2> fallCenter, Transform art, System.Action onFell)
    {
        map = null;
        customDeadlyProbe = deadlyProbe;
        customFallCenter = fallCenter;
        this.art = art;
        this.onFell = onFell;
    }

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        physicsTimeScale = Mathf.Max(Time.timeScale, 0.01f);

        // Ver el comentario de la clase: ni gravedad ni rotación física.
        body.gravityScale = 0f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        lastHazardCheckPosition = body.position;

        // Nada de amortiguación del motor: el frenado lo decide `MoveTowards`
        // de abajo. Dos sistemas frenando a la vez son imposibles de ajustar.
        body.drag = 0f;
        body.angularDrag = 0f;
    }

    private void FixedUpdate()
    {
        SyncPhysicsTimeScale();
        // Cayéndose no se maneja. La bola ya no es del jugador.
        if (Falling) return;

        // Congelada tampoco, pero por otro motivo: está esperando a que
        // empiece el desafío, no perdiéndolo.
        if (frozen)
        {
            body.velocity = Vector2.zero;
            return;
        }

        if ((map != null || customDeadlyProbe != null)
            && FindLostPoint(lastHazardCheckPosition, body.position, out Vector2 lostPoint))
        {
            body.position = lostPoint;
            StartCoroutine(FallRoutine());
            return;
        }
        lastHazardCheckPosition = body.position;

        // LA BOLA YA NO SE CONDUCE: SE GOLPEA. Acá no se lee ninguna tecla —
        // lo único que pasa cada cuadro es que la bola pierde velocidad. El
        // empujón entra de afuera, por `Hit`, cuando la daga acierta.
        bool onSnow = map != null && map.HasSnow(body.position);
        float drag = onSnow ? SnowDrag : GroundDrag;

        body.velocity = Vector2.MoveTowards(body.velocity, Vector2.zero,
            drag * Time.fixedDeltaTime / physicsTimeScale);
    }

    private void SyncPhysicsTimeScale()
    {
        float current = Mathf.Max(Time.timeScale, 0.01f);
        if (Mathf.Approximately(current, physicsTimeScale)) return;
        body.velocity *= physicsTimeScale / current;
        physicsTimeScale = current;
    }

    private bool FindLostPoint(Vector2 from, Vector2 to, out Vector2 lostPoint)
    {
        float distance = Vector2.Distance(from, to);
        int steps = Mathf.Max(1, Mathf.CeilToInt(distance / (FootprintRadius * 0.5f)));
        for (int i = 1; i <= steps; i++)
        {
            Vector2 sample = Vector2.Lerp(from, to, i / (float)steps);
            if (!IsLost(sample)) continue;
            lostPoint = sample;
            return true;
        }

        lostPoint = to;
        return false;
    }

    /// <summary>La caída: se frena en seco, se centra en el agujero, gira y se
    /// achica hasta desaparecer.
    ///
    /// MISMO REPARTO DE CURVAS QUE LA CAÍDA DEL JUEGO GRANDE (ver
    /// `EnergyCenterEffects.UpdateHoleFall`): la posición se asienta con
    /// ease-OUT y el giro y el achique aceleran con ease-IN. Con las dos cosas
    /// acelerando, todo el recorrido se comprime al final y parece que flota;
    /// repartidas así, se lee como algo que se cae de verdad.
    ///
    /// SE AVISA AL EMPEZAR Y NO AL TERMINAR. El intento se pierde en el
    /// instante en que entra al agujero, no medio segundo después: si se
    /// avisara al final, cerrar el libro a mitad de la animación saldría
    /// gratis.</summary>
    private System.Collections.IEnumerator FallRoutine()
    {
        Falling = true;

        // Se frena en seco y se la lleva al medio del agujero: entrar por un
        // borde y hundirse en la esquina se ve como que se trabó, no como que
        // se cayó.
        body.velocity = Vector2.zero;
        body.simulated = false;

        Vector2 from = body.position;
        Vector2 to = map != null
            ? map.HoleCenter(from)
            : (customFallCenter != null ? customFallCenter(from) : from);

        LastFallCause = FallCause.Hole;
        LastHoleCenter = to;

        if (onFell != null) onFell();

        float elapsed = 0f;

        while (elapsed < FallSeconds)
        {
            elapsed += BalanceMiniGame.ChallengeDeltaTime;
            float t = Mathf.Clamp01(elapsed / FallSeconds);

            float settle = 1f - (1f - t) * (1f - t);
            transform.position = Vector2.Lerp(from, to, settle);

            float sink = t * t;

            if (art != null)
            {
                art.Rotate(0f, 0f, 420f * (1f + sink * 2f) * BalanceMiniGame.ChallengeDeltaTime);
                art.localScale = Vector3.one * Mathf.Lerp(1f, 0.05f, sink);
            }

            yield return null;
        }
    }

    /// <summary>Un golpe de daga: la bola SALE disparada en esa dirección.
    ///
    /// SE ASIGNA LA VELOCIDAD, NO SE SUMA UNA FUERZA, y la diferencia es todo
    /// el tacto. Sumando, dos golpes seguidos en la misma dirección darían el
    /// doble de velocidad y el jugador aprendería a martillar el clic.
    /// Asignando, cada golpe BORRA el anterior: lo que importa es el último, y
    /// golpear bien vale más que golpear mucho.
    ///
    /// Un golpe contra la dirección en que viene la bola la frena y la manda
    /// para el otro lado de una, que es justo lo que uno espera de pegarle a
    /// un globo en el aire.</summary>
    /// <summary>El radio de la huella de la bola, en unidades del minijuego.
    ///
    /// Su collider mide 0.5 y el objeto esta a escala 0.62
    /// (`BalanceMiniGame.BallDiameter`), asi que en el mundo mide 0.31. Se
    /// escribe aca y no se lee del collider porque es un numero que tiene que
    /// poder consultarse sin que el componente este armado.</summary>
    public const float FootprintRadius = 0.31f;

    private System.Func<Vector2, bool> holeProbe;

    /// <summary>Si la bola se perdio: la lava la mata al tocarla, pero un hueco
    /// recien se la traga cuando le quita el apoyo.
    ///
    /// ====================== LA MISMA REGLA QUE EL CENTRO DE AFUERA ======================
    ///
    /// Antes era `map.IsDeadly(body.position)`: un punto, sin tolerancia, igual
    /// que `EnergyCenterEffects`. El encargo pide el mismo margen en los dos
    /// lados, y es el mismo juez (`HoleSupport`) con el radio de cada cuerpo —
    /// no dos implementaciones parecidas que se puedan ir separando.
    ///
    /// LA LAVA SIGUE SIENDO UN PUNTO, a proposito. Un hueco se trata de perder
    /// el piso; la lava se trata de TOCARLA. Darle margen seria dejar que la
    /// bola meta medio cuerpo en la lava sin consecuencias, que es otra cosa y
    /// nadie la pidio.</summary>
    private bool IsLost(Vector2 at)
    {
        if (map == null)
            return customDeadlyProbe != null && customDeadlyProbe(at);

        if (map.IsLava(at)) return true;

        if (holeProbe == null) holeProbe = map.IsHole;

        return HoleSupport.LostSupport(at, FootprintRadius, holeProbe);
    }

    public void Hit(Vector2 direction)
    {
        if (Time.timeScale <= 0f || Falling || frozen || body == null) return;
        if (direction.sqrMagnitude < 0.0001f) return;

        SyncPhysicsTimeScale();
        body.velocity = direction.normalized * (HitSpeed / physicsTimeScale);

        ArrowFx.Burst(body.position, 6, new Color(0.85f, 0.9f, 1f), 0.09f, 0.3f, 0.5f);
    }

    /// <summary>Corrección suave de movimiento para un minijuego que también
    /// permite conducir la bola. El objetivo se expresa en velocidad de mundo
    /// para que la cámara lenta exterior no cambie la sensación del reto.</summary>
    public void Steer(Vector2 direction, float acceleration, float maxSpeed)
    {
        if (body == null || Falling || frozen || Time.timeScale <= 0f
            || direction.sqrMagnitude < 0.001f) return;

        float scale = Mathf.Max(Time.timeScale, 0.01f);
        float dt = BalanceMiniGame.ChallengeDeltaTime / scale;
        Vector2 target = direction.normalized * (maxSpeed / scale);
        body.velocity = Vector2.MoveTowards(body.velocity, target,
            Mathf.Max(0f, acceleration) * dt);
    }

    // EL REBOTE NO SE PROGRAMA ACÁ: LO HACE EL MATERIAL DE LA BOLA.
    //
    // El primer intento multiplicaba la velocidad por 0.62 al chocar, ADEMÁS
    // del rebote del material. Medido, las dos pérdidas juntas dejaban un 37%
    // de la velocidad — y como la distancia va con el CUADRADO de la
    // velocidad, eso es un 14% del recorrido: 0.6 casillas después de rebotar,
    // 0.1 después del segundo. O sea exactamente la "detención abrupta" que
    // había que evitar.
    //
    // Y lo peor no era el número. Un multiplicador sobre `velocity` toca las
    // DOS componentes por igual, así que frenaba lo mismo un choque de frente
    // que un roce de costado — justo lo contrario de "rebota en función del
    // ángulo de impacto".
    //
    // El material solo, en cambio, amortigua la componente NORMAL y deja
    // intacta la tangencial (rozamiento cero): raspar una pared de costado casi
    // no cuesta, chocarla de frente sí. El ángulo sale gratis y correcto, que
    // es como tenía que ser desde el principio. Ver `BalanceMiniGame`, donde se
    // arma el material.

    /// <summary>Un meteorito la alcanzó. Termina igual que una caída —se
    /// pierde el intento y se vuelve al principio— pero se ve distinto: acá
    /// no se hunde, revienta.
    ///
    /// Comparte la bandera `Falling` a propósito: lo que esa bandera
    /// garantiza es "una sola derrota por vez", y da lo mismo de qué murió.</summary>
    /// <summary>El naranja del meteorito. Es el color con el que nació esta
    /// animación y el que le corresponde a una piedra ardiendo.</summary>
    private static readonly Color MeteorBurst = new Color(1f, 0.6f, 0.2f);

    /// <summary>El rojo del reloj. MISMA ANIMACIÓN, OTRO COLOR, y es
    /// deliberado que no sea otra animación: lo que pasa es lo mismo —el
    /// Centro revienta y desaparece en partículas— y lo único distinto es por
    /// qué. Dos animaciones separadas para el mismo hecho serían dos cosas que
    /// mantener y una que se olvida.</summary>
    private static readonly Color TimeBurst = new Color(0.95f, 0.18f, 0.16f);

    public void Explode()
    {
        Explode(MeteorBurst);
    }

    /// <summary>Revienta en partículas del color que se le pida.</summary>
    public void Explode(Color burst)
    {
        if (Falling) return;

        StartCoroutine(ExplodeRoutine(burst));
    }

    /// <summary>El rojo con el que muere por tiempo agotado. Lo pide
    /// `BalanceMiniGame` para no tener el color escrito en dos lados.</summary>
    public static Color TimeOutColor => TimeBurst;

    private System.Collections.IEnumerator ExplodeRoutine(Color burst)
    {
        Falling = true;

        body.velocity = Vector2.zero;
        body.simulated = false;

        ArrowFx.Burst(body.position, 24, burst, 0.14f, 0.6f, 1.6f);

        LastFallCause = explodeCause;

        if (onFell != null) onFell();

        float elapsed = 0f;

        while (elapsed < 0.4f)
        {
            elapsed += BalanceMiniGame.ChallengeDeltaTime;

            if (art != null)
            {
                art.localScale = Vector3.one * Mathf.Lerp(1f, 0.05f, elapsed / 0.4f);
                art.Rotate(0f, 0f, 700f * BalanceMiniGame.ChallengeDeltaTime);
            }

            yield return null;
        }
    }

    /// <summary>Vuelve al principio del recorrido. Lo llama el minijuego
    /// cuando decide que hay otro intento.</summary>
    public void Respawn(Vector2 at)
    {
        StopAllCoroutines();

        if (trail != null) trail.Cut();

        transform.position = at;

        if (art != null)
        {
            art.localScale = Vector3.one;
            art.localRotation = Quaternion.identity;
        }

        body.simulated = true;
        body.velocity = Vector2.zero;
        body.position = at;
        lastHazardCheckPosition = at;

        Falling = false;
        frozen = false;
    }

    private void Update()
    {
        if (art == null || Falling) return;

        // El giro del dibujo, proporcional a lo que recorrió. Va en `Update` y
        // no en `FixedUpdate` para que se vea suave a la tasa de la pantalla.
        float travelled = body.velocity.magnitude * Time.timeScale * BalanceMiniGame.ChallengeDeltaTime;
        if (travelled < 0.0001f) return;

        // Gira en el sentido en que se mueve: a la derecha, horario.
        float direction = body.velocity.x >= 0f ? -1f : 1f;
        art.Rotate(0f, 0f, travelled * SpinPerUnit * direction);
    }

}
