using UnityEngine;

/// <summary>
/// Habilidad de defensa COMPRABLE del Centro lunar — "Eco Lunar" (ver
/// `EnergyCenterShop`): cada tanto, el Centro REPITE un golpe tuyo. El enemigo
/// al que le pegaste recibe, un instante después, un segundo impacto más
/// débil que sale del Centro.
///
/// ====================== POR QUE LA LUNA REPITE ======================
///
/// La Luna no tiene luz propia: devuelve la del Sol. Un Centro que repite lo
/// que vos hacés es esa misma idea en mecánica — no inventa daño, hace eco del
/// tuyo. Es también la hermana de la Sombra (`ShadowClone`), que copia tus
/// ataques saliendo de tu espalda; esta copia tu DAÑO saliendo del Centro, así
/// que pelear cerca de él pasa a ser una decisión de daño y no solo de
/// seguridad.
///
/// ====================== POR QUE NO COPIA LA HABILIDAD, COPIA EL GOLPE ======================
///
/// La Sombra repite la habilidad entera: cada una de las diez lleva un bloque
/// propio de tres líneas que la relanza desde `ShadowClone.Position`. Hacer lo
/// mismo acá habría sido un tercer bloque en los mismos diez archivos, y diez
/// lugares donde olvidárselo el día que entre la habilidad once.
///
/// Repitiendo el DAÑO en vez de la habilidad, el eco entra por el único sitio
/// por el que el daño pasa de verdad (`Health.TryTakeDamage`, el mismo lugar
/// donde ya entran el gato de la suerte y el escudo). Con eso funciona con
/// todo: la daga, las flechas, los meteoros, las hachas, el rayo de Proyectada
/// y lo que venga mañana, sin tocar ninguno.
///
/// Lo que se pierde es que el eco no se ve como la habilidad que lo provocó
/// —es siempre el mismo destello pálido—, y está bien que así sea: un eco es
/// el mismo sonido devuelto peor, no el sonido otra vez.
///
/// ====================== POR QUE UNO SOLO Y CADA TANTO ======================
///
/// Porque si repitiera cada golpe sería +50% de daño a todo, para siempre, por
/// una sola compra — y además una tanda de diez dagas arrojadizas soltaría diez
/// ecos en medio segundo, que en pantalla es ruido y en la cuenta es una
/// barbaridad. Con un descanso global el Centro contesta UN golpe cada tanto:
/// se lee, se entiende de dónde salió, y se puede balancear.
///
/// MISMAS REGLAS que las demás compras del Centro: desbloqueo único
/// (`EnergyCenterUpgrades.Echo`), sin mejora propia, y solo trabaja desde el
/// piso de la Luna — comprado antes, queda esperando su piso, y la tienda lo
/// dice en la fila.
/// </summary>
public class EnergyCenterEcho : MonoBehaviour
{
    // ---- knobs de balance (conservadores; son el lugar a retocar) ----

    /// <summary>Qué fracción del golpe original devuelve.</summary>
    private const float EchoFraction = 0.5f;

    /// <summary>Segundos entre ecos. Es el tope de todo lo que esta habilidad
    /// puede hacer: con golpes tuyos de 5, son ~2 de daño cada segundo y pico.</summary>
    private const float Cooldown = 1.2f;

    /// <summary>Hasta dónde contesta. Más lejos que el Eclipse a propósito: el
    /// Eclipse tiene que alcanzar para arrastrar, el eco solo para llegar — y
    /// es la distancia la que convierte "pelear cerca del Centro" en una
    /// decisión.</summary>
    private const float Range = 7f;

    /// <summary>Lo que tarda en llegar. Es lo que lo hace EL ECO y no un
    /// segundo golpe: un eco vuelve tarde. Sin el retraso, los dos números de
    /// daño salen encimados y se lee como un crítico.</summary>
    private const float TravelSeconds = 0.22f;

    /// <summary>El nombre con el que el eco firma su daño. Sirve para dos
    /// cosas: sale en la pantalla de muerte como cualquier otra fuente, y es
    /// lo que corta la realimentación — un eco no puede ecoar a otro eco.</summary>
    public const string SourceName = "El eco de la Luna";

    private static readonly Color MoonPale = new Color(0.82f, 0.85f, 0.95f);

    private EnergyCenterUpgrades upgrades;
    private Health health;
    private float cooldownTimer;

    private EnergyCenterUpgrades Upgrades =>
        upgrades != null ? upgrades : (upgrades = GetComponent<EnergyCenterUpgrades>());

    /// <summary>Se agrega por código desde `EnergyCenterEffects`, igual que el
    /// resto de las defensas: así no depende de tocar la escena ni el Prefab, y
    /// queda idempotente si ya estaba.</summary>
    public static void Ensure(GameObject center)
    {
        if (center == null) return;
        if (center.GetComponent<EnergyCenterEcho>() != null) return;

        center.AddComponent<EnergyCenterEcho>();
    }

    /// <summary>Todos los Centros con Eco montado. Es una lista y no un único
    /// estático porque hay partidas con dos Centros a la vez, y cada uno tiene
    /// su propia compra y su propio descanso.</summary>
    private static readonly System.Collections.Generic.List<EnergyCenterEcho> alive =
        new System.Collections.Generic.List<EnergyCenterEcho>();

    private void Awake()
    {
        health = GetComponent<Health>();
        alive.Add(this);
    }

    private void OnDestroy()
    {
        alive.Remove(this);
    }

    private void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;
    }

    /// <summary>Le pegaron a alguien. Lo llama `Health.TryTakeDamage` cuando el
    /// golpe ya entró de verdad — no cuando se intentó.
    ///
    /// SE PREGUNTA DESDE EL DAÑO Y NO AL REVES (el Centro buscando enemigos
    /// golpeados por cuadro) porque el dato ya existe justo ahí: quién, cuánto
    /// y de parte de quién. Buscarlo después sería adivinar comparando vidas
    /// entre cuadros.</summary>
    public static void NotifyDamaged(Health victim, int amount, string sourceName)
    {
        if (alive.Count == 0 || victim == null || amount <= 0) return;

        // Un eco no ecoa a otro eco. Es la única realimentación posible acá, y
        // sin este corte dos Centros con Eco se contestarían el uno al otro
        // hasta matar al enemigo solos.
        if (sourceName == SourceName) return;

        // Y solo se contestan los golpes a ENEMIGOS. Sin esto, el eco
        // repetiría el daño que recibe el jugador, el que recibe el Centro y
        // el de las cajas de loot: una defensa que te pega a vos.
        if (EnemyTargeting.GetHealth(victim) == null) return;

        for (int i = 0; i < alive.Count; i++)
        {
            EnergyCenterEcho echo = alive[i];
            if (echo != null && echo.TryEcho(victim, amount)) return;
        }
    }

    /// <summary>Devuelve true si ESTE Centro se hizo cargo del eco. Que corte
    /// al primero que pueda es lo que evita que dos Centros devuelvan el mismo
    /// golpe dos veces.</summary>
    private bool TryEcho(Health victim, int amount)
    {
        if (cooldownTimer > 0f) return false;
        if (Upgrades == null || !Upgrades.Echo) return false;

        // El piso de la Luna, igual que el Eclipse: la habilidad se puede
        // comprar antes, pero no trabaja hasta llegar.
        if (EnergyCenterBallLibrary.CurrentFloor < EnergyCenterMoonRocks.MoonFloor) return false;

        // Un Centro muerto no contesta nada.
        if (health != null && health.CurrentHealth <= 0) return false;

        if (Vector2.Distance(transform.position, victim.transform.position) > Range) return false;

        int echoDamage = Mathf.Max(1, Mathf.RoundToInt(amount * EchoFraction));

        cooldownTimer = Cooldown;
        EchoBolt.Launch(transform.position, victim, echoDamage);

        return true;
    }

    /// <summary>
    /// El destello que viaja del Centro al enemigo y pega al llegar.
    ///
    /// ES UN OBJETO SUELTO Y NO UNA CORRUTINA DEL CENTRO, por el mismo motivo
    /// que las partículas de `ArrowFx`: el Centro se puede morir o
    /// destruirse mientras el eco va en camino —una ronda de asalto va justo
    /// por él— y el golpe ya estaba prometido. Un eco que se cancela porque
    /// mataron al que lo mandó se leería como un golpe perdido.
    ///
    /// PERSIGUE AL ENEMIGO en vez de ir a un punto fijo: los goblins caminan, y
    /// un eco que aterriza donde el enemigo estaba hace un cuarto de segundo
    /// pega en el piso. Si el enemigo muere en el camino, el eco se apaga sin
    /// pegarle a nadie más — no se reasigna, porque el eco es de ESE golpe.
    /// </summary>
    private class EchoBolt : MonoBehaviour
    {
        private Health target;
        private Vector2 from;
        private Vector2 to;
        private int damage;
        private float t;
        private SpriteRenderer sprite;

        public static void Launch(Vector2 origin, Health victim, int damage)
        {
            GameObject obj = new GameObject("EcoDeLaLuna");
            obj.transform.position = origin;
            obj.transform.localScale = Vector3.one * 0.22f;

            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = ArrowFx.SquareSprite;
            renderer.color = MoonPale;
            renderer.sortingOrder = 12;

            EchoBolt bolt = obj.AddComponent<EchoBolt>();
            bolt.sprite = renderer;
            bolt.target = victim;
            bolt.from = origin;
            bolt.to = victim.transform.position;
            bolt.damage = damage;
        }

        private void Update()
        {
            if (target == null || target.CurrentHealth <= 0)
            {
                Destroy(gameObject);
                return;
            }

            to = target.transform.position;
            t += Time.deltaTime / TravelSeconds;

            if (t >= 1f)
            {
                ArrowFx.Blast(to, 8, MoonPale, 0.08f, 0.3f, 2.4f, false);
                target.TakeDamage(damage, from, SourceName);
                Destroy(gameObject);
                return;
            }

            // Acelerando, como una piedra que cae: la Luna no dispara, suelta.
            transform.position = Vector2.Lerp(from, to, t * t);

            // Y va dejando rastro, que es lo que hace que se LEA de dónde
            // salió — sin él, a esta velocidad es un parpadeo que aparece
            // encima del enemigo.
            ArrowFx.Trail(transform.position, MoonPale, 0.1f, 0.18f, Vector2.zero, 11);

            Color tint = MoonPale;
            tint.a = Mathf.Lerp(0.55f, 1f, t);
            sprite.color = tint;
        }
    }
}
