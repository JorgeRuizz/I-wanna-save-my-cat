using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que la maldicion de la Grieta le hace a un enemigo mientras dura.
///
/// ====================== SOLO DESHACE LO QUE TOCO ======================
///
/// Es la regla entera de este archivo y la razon de que sea un componente y no
/// un par de llamadas sueltas. Un enemigo puede estar quieto por media docena
/// de motivos que no son este —una habilidad de jefe que le tomo el
/// movimiento, el Vortice, el congelamiento, el amansado— y todos usan los
/// mismos interruptores. Si la maldicion al terminar los pusiera en "normal"
/// porque si, estaria soltando enemigos que alguien mas dejo agarrados a
/// proposito.
///
/// Asi que antes de tocar nada se mira como estaba, y al terminar se devuelve
/// EXACTAMENTE eso: si el movimiento ya venia suprimido por otro, esta
/// maldicion no lo suprime ni lo libera, se limita a no estorbar.
///
/// Y SE DEVUELVE SIEMPRE, no solo cuando se acaba el tiempo. Tambien si al
/// enemigo lo matan, lo desactivan o lo destruyen en el medio (`OnDisable`),
/// y tambien si la maldicion se corta antes (`EndAll`, que llama
/// `RiftCurse.Deactivate`). Un enemigo que muere maldito y revive —o un
/// objeto que vuelve de un pool— no se puede traer el hechizo puesto.
///
/// ====================== QUE EFECTO LE TOCA ======================
///
/// Los cuatro que se pidieron, y se eligen por maldicion y no por enemigo: una
/// Grieta que se vuelve loca hace UNA cosa, y verla hacerle lo mismo a todos
/// se lee como un evento. Cada bicho por su lado se lee como que algo se
/// rompio.
///
/// Lo que si depende del enemigo es si le entra: ver `CanBeCursed`. Un enemigo
/// muerto, convertido, atrapado en un Vortice o ya congelado no recibe nada —
/// no porque sea inmune, sino porque ya esta bajo el control de otra cosa y
/// meterse ahi es justo como se rompen los estados.
/// </summary>
public class CursedEnemy : MonoBehaviour
{
    /// <summary>Lo que la maldicion le puede hacer a un enemigo.</summary>
    public enum Effect
    {
        /// <summary>Se queda duro donde esta.</summary>
        Inmovilidad,

        /// <summary>Lo mismo, pero dormido y con su "Zzz" encima. Es el unico
        /// que se anuncia solo: un enemigo quieto puede estar quieto por mil
        /// razones, uno con Zzz esta dormido y el jugador lo sabe.</summary>
        Sueno,

        /// <summary>Pierde el control: arranca y frena hacia cualquier lado,
        /// como si le fallara el mando.</summary>
        PerdidaDeControl,

        /// <summary>Se mueve erratico todo el tiempo, sin frenar.</summary>
        MovimientoCaotico
    }

    /// <summary>Todos los que estan malditos ahora mismo. Hace falta para
    /// poder soltarlos a todos de una cuando la maldicion se corta antes de
    /// tiempo.</summary>
    private static readonly List<CursedEnemy> active = new List<CursedEnemy>();

    /// <summary>Velocidad del deambular, como fraccion de la propia del
    /// enemigo. Mas lento que su marcha normal a proposito: un maldito que se
    /// mueve MAS rapido que uno sano seria una mejora disfrazada de castigo.
    /// </summary>
    private const float WanderSpeedFactor = 0.55f;

    /// <summary>Cada cuanto cambia de rumbo el que esta perdido.</summary>
    private static readonly Vector2 WanderChangeRange = new Vector2(0.25f, 0.8f);

    /// <summary>Y cuanto de ese rato se queda quieto, si el efecto es perder
    /// el control. Arrancar y frenar se lee como un mando que falla; moverse
    /// sin parar se lee como caos, que es el otro efecto.</summary>
    private const float StumbleStillChance = 0.4f;

    private GoblinAI enemy;
    private Rigidbody2D body;
    private Effect effect;
    private float remaining;

    /// <summary>Si fue ESTE componente el que suprimio el movimiento. Si ya
    /// venia suprimido por otra cosa, esto queda en false y al terminar no se
    /// toca nada. Ver el comentario de la clase.</summary>
    private bool suppressedByUs;

    /// <summary>Si ya se devolvio todo. `End` llega por tres lados —el tiempo,
    /// `EndAll` y `OnDisable`— y ademas `End` se destruye a si mismo, lo que
    /// dispara `OnDisable`, que vuelve a llamar a `End`. Sin esta bandera eso
    /// es una llamada reentrante en cada final.</summary>
    private bool ended;

    private GameObject zzz;

    private float wanderTimer;
    private Vector2 wanderDirection;
    private bool wanderResting;

    /// <summary>Si a este enemigo se le puede echar la maldicion.</summary>
    public static bool CanBeCursed(GoblinAI candidate)
    {
        if (candidate == null || !candidate.isActiveAndEnabled) return false;

        // Ya convertido por una Flecha de Luz: pelea para el jugador, no es un
        // enemigo al que la Grieta quiera maldecir.
        if (candidate.IsConvertedAlly) return false;

        // Bajo el control de otra cosa. Ver el comentario de la clase: no es
        // inmunidad, es no pisarle el estado a quien ya lo tiene.
        if (candidate.IsBeingTamed) return false;
        if (candidate.IsVortexCaught) return false;
        if (candidate.IsFrozen) return false;

        return true;
    }

    /// <summary>Maldice a todos los enemigos que haya en pie.
    ///
    /// SE APLICA UNA VEZ, AL EMPEZAR, y no se persigue a los que aparezcan
    /// despues. La maldicion es un estallido de la Grieta, no una zona activa:
    /// lo que agarro, agarro. Ademas evita un barrido por cuadro durante una
    /// maldicion que ahora puede durar un minuto.</summary>
    public static void CurseEveryone(float seconds)
    {
        Effect chosen = (Effect)Random.Range(0, System.Enum.GetValues(typeof(Effect)).Length);

        foreach (GoblinAI candidate in Object.FindObjectsOfType<GoblinAI>())
        {
            if (!CanBeCursed(candidate)) continue;

            // Si ya estaba maldito —no deberia, pero una maldicion nueva puede
            // pisar a otra— se le quita la anterior antes de poner la nueva.
            // Asi la primera devuelve lo suyo antes de que la segunda mire
            // como estaba.
            CursedEnemy previous = candidate.GetComponent<CursedEnemy>();
            if (previous != null) previous.End();

            CursedEnemy cursed = candidate.gameObject.AddComponent<CursedEnemy>();
            cursed.Begin(candidate, chosen, seconds);
        }
    }

    /// <summary>Maldice a UN enemigo, el que acaba de recibir el impacto.
    ///
    /// ====================== UNO, Y NO LA SALA ENTERA ======================
    ///
    /// Es la diferencia con `CurseEveryone`, y es la que el encargo pide que
    /// quede clara: la maldicion que le cae al JUGADOR no toca a los enemigos,
    /// y la bola que le pega a un enemigo no toca a los demas. Dos efectos
    /// distintos con el mismo nombre eran lo que hacia que una maldicion
    /// cualquiera congelara la sala.
    ///
    /// Devuelve true si lo agarro.</summary>
    public static bool CurseOne(GoblinAI target, float seconds)
    {
        if (!CanBeCursed(target)) return false;

        // Si ya estaba maldito, la anterior devuelve lo suyo antes de que la
        // nueva mire como estaba. Mismo cuidado que en `CurseEveryone`.
        CursedEnemy previous = target.GetComponent<CursedEnemy>();
        if (previous != null) previous.End();

        Effect chosen = (Effect)Random.Range(0, System.Enum.GetValues(typeof(Effect)).Length);

        CursedEnemy cursed = target.gameObject.AddComponent<CursedEnemy>();
        cursed.Begin(target, chosen, seconds);

        return true;
    }

    /// <summary>Los suelta a todos. La llama `RiftCurse.ResetAll`.</summary>
    public static void EndAll()
    {
        // De atras para adelante: cada `End` se saca de la lista.
        for (int i = active.Count - 1; i >= 0; i--)
        {
            if (active[i] != null) active[i].End();
        }

        active.Clear();
    }

    private void Begin(GoblinAI target, Effect kind, float seconds)
    {
        enemy = target;
        effect = kind;
        remaining = seconds;
        body = target.GetComponent<Rigidbody2D>();

        active.Add(this);

        // SOLO SI NO VENIA SUPRIMIDO. Ver el comentario de la clase.
        if (!enemy.MovementSuppressed)
        {
            enemy.SetMovementSuppressed(true);
            suppressedByUs = true;
        }

        if (effect == Effect.Sueno) zzz = SleepIndicator.Create(transform);

        PickNewWander();
    }

    private void Update()
    {
        if (enemy == null)
        {
            End();
            return;
        }

        remaining -= Time.deltaTime;
        if (remaining <= 0f)
        {
            End();
            return;
        }

        if (effect == Effect.Sueno) EmitSleepAura();

        if (effect == Effect.Inmovilidad || effect == Effect.Sueno)
        {
            // El movimiento ya esta suprimido; no hay nada que empujar.
            return;
        }

        // Y SI EL VOLANTE NO ES NUESTRO, NO SE TOCA. Cuando el movimiento ya
        // venia suprimido por otro sistema —una habilidad de jefe, el amansado
        // a medio camino— ese otro esta escribiendo la posicion del enemigo, y
        // deambular encima seria pelearle el cuerpo cuadro por cuadro: el
        // enemigo saldria temblando entre dos destinos y ninguno de los dos
        // sistemas haria lo suyo.
        //
        // En ese caso la maldicion simplemente no mueve a este. Sigue contando
        // su tiempo y sigue mostrando lo suyo si duerme, pero el movimiento es
        // de quien lo agarro primero.
        if (!suppressedByUs) return;

        UpdateWander();
    }

    /// <summary>El deambular. Se escribe la velocidad a mano porque la IA
    /// tiene su movimiento suprimido: no estamos peleandole el volante, lo
    /// tenemos nosotros y se lo devolvemos entero al final.</summary>
    private void UpdateWander()
    {
        if (body == null) return;

        wanderTimer -= Time.deltaTime;
        if (wanderTimer <= 0f) PickNewWander();

        if (wanderResting)
        {
            body.velocity = Vector2.zero;
            return;
        }

        body.velocity = wanderDirection * (enemy.MoveSpeed * WanderSpeedFactor);
    }

    /// <summary>El humito morado del que esta dormido.
    ///
    /// ====================== EL "ZZZ" SOLO NO ALCANZABA ======================
    ///
    /// El cartel de "Zzz" dice QUE le pasa, pero es texto chico y blanco sobre
    /// un enemigo que puede estar entre otros diez. Las particulas dicen lo
    /// mismo con el color de la maldicion, y se ven de lejos y por el rabillo
    /// del ojo — que es como el jugador mira el monton cuando esta ocupado
    /// esquivando.
    ///
    /// EL MORADO ES EL DE LA MALDICION, el mismo de la bola y del aviso (ver
    /// `RiftCurseProjectile`): el jugador ya aprendio que ese color significa
    /// "cosa de la Grieta", y asi no tiene que aprender nada nuevo para atar el
    /// enemigo dormido con lo que se lo hizo.
    ///
    /// SUBEN DESPACIO Y SON POCAS. Esto puede estar encima de varios enemigos
    /// a la vez; un chorro por cada uno taparia la pelea que el jugador tiene
    /// que poder seguir mirando.</summary>
    private void EmitSleepAura()
    {
        auraTimer -= Time.deltaTime;
        if (auraTimer > 0f) return;

        auraTimer = SleepAuraInterval;

        ArrowFx.Burst(transform.position + Vector3.up * 0.25f, 1,
            Random.value < 0.5f ? SleepPurple : SleepPalePurple,
            0.09f, 0.75f, 0.28f);
    }

    /// <summary>Cada cuanto sale una particula del que duerme.</summary>
    private const float SleepAuraInterval = 0.22f;

    private static readonly Color SleepPurple = new Color(0.72f, 0.38f, 1f);
    private static readonly Color SleepPalePurple = new Color(0.88f, 0.72f, 1f);

    private float auraTimer;

    private void PickNewWander()
    {
        wanderTimer = Random.Range(WanderChangeRange.x, WanderChangeRange.y);

        float angle = Random.Range(0f, Mathf.PI * 2f);
        wanderDirection = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        // El caotico no para nunca; el descontrolado arranca y frena.
        wanderResting = effect == Effect.PerdidaDeControl
            && Random.value < StumbleStillChance;
    }

    /// <summary>Devuelve todo y se borra.
    ///
    /// Es idempotente: llamarla dos veces no hace nada la segunda. Hace falta
    /// porque le puede llegar por tres lados —el tiempo, `EndAll` y
    /// `OnDisable`— y los tres pueden pasar en el mismo cuadro.</summary>
    private void End()
    {
        if (ended) return;
        ended = true;

        active.Remove(this);

        if (suppressedByUs && enemy != null)
        {
            enemy.SetMovementSuppressed(false);
            suppressedByUs = false;
        }

        // La inercia del deambular no se hereda: si se le devolviera el
        // control con una velocidad vieja cargada, el enemigo arrancaria
        // deslizandose hacia donde iba cuando estaba perdido.
        if (body != null) body.velocity = Vector2.zero;

        if (zzz != null)
        {
            Destroy(zzz);
            zzz = null;
        }

        Destroy(this);
    }

    /// <summary>Si el enemigo se apaga, se destruye o muere con la maldicion
    /// encima, se devuelve igual. Un componente destruido no corre mas su
    /// `Update`, asi que sin esto el `SetMovementSuppressed(true)` se quedaria
    /// puesto para siempre — y eso es un enemigo clavado en el piso.</summary>
    private void OnDisable()
    {
        End();
    }
}

/// <summary>
/// Los "Zzz" que flotan sobre un enemigo dormido.
///
/// DIBUJADOS CON LA FUENTE DEL JUEGO y no con un sprite nuevo: son tres letras
/// y `UiFont.Pixel` ya esta cargada. Un `TextMesh` en el mundo se mueve con el
/// enemigo sin que haya que seguirlo desde ningun lado.
///
/// SUBEN Y SE DESVANECEN EN CICLO, que es como se dibuja "dormido" en
/// cualquier juego: quietos se leen como una etiqueta pegada, subiendo se leen
/// como respiracion.
/// </summary>
public class SleepIndicator : MonoBehaviour
{
    private const float RiseSpeed = 0.45f;
    private const float CycleSeconds = 1.3f;
    private const float StartHeight = 0.45f;

    private TextMesh label;
    private float phase;

    public static GameObject Create(Transform owner)
    {
        GameObject obj = new GameObject("Zzz");
        obj.transform.SetParent(owner, false);
        obj.transform.localPosition = new Vector3(0f, StartHeight, 0f);

        TextMesh text = obj.AddComponent<TextMesh>();
        text.text = "Zzz";
        text.font = UiFont.Pixel;
        text.fontSize = 48;
        text.characterSize = 0.06f;
        text.anchor = TextAnchor.LowerCenter;
        text.color = new Color(0.82f, 0.86f, 1f);

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            // La fuente trae su propio material; solo hay que ponerlo en la
            // capa de arriba para que no lo tape el cuerpo del enemigo.
            renderer.material = text.font.material;
            renderer.sortingOrder = 20;
        }

        SleepIndicator indicator = obj.AddComponent<SleepIndicator>();
        indicator.label = text;

        return obj;
    }

    private void Update()
    {
        phase += Time.deltaTime / CycleSeconds;
        if (phase >= 1f) phase -= 1f;

        transform.localPosition = new Vector3(0f, StartHeight + phase * RiseSpeed, 0f);

        if (label == null) return;

        Color c = label.color;

        // Aparece, se mantiene y se va: el seno da las tres fases de una.
        c.a = Mathf.Sin(phase * Mathf.PI);
        label.color = c;
    }
}
