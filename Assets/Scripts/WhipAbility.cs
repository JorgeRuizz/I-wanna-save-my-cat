using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad especial PASIVA "Látigo": una tanda de latigazos rectos que
/// salen solos, uno por dirección, empezando por donde el mago está mirando.
///
/// ====================== EL RITMO ES EL ATAQUE ======================
///
/// No es un golpe: es una SECUENCIA, y el orden importa tanto como el daño.
/// Sale hacia donde mirás, vuelve, sale al lado contrario, vuelve, y recién
/// entonces hace lo mismo en el otro eje. Cuatro latigazos encadenados, cada
/// uno saliendo apenas vuelve el anterior.
///
/// POR QUÉ EMPIEZA POR DONDE MIRÁS: es lo único de esta habilidad que el
/// jugador controla. No puede apuntarla —sale sola— pero sí puede decidir
/// hacia dónde cae el PRIMER golpe, que es el que llega antes de que los
/// enemigos reaccionen. Eso la convierte de una animación en una decisión.
///
/// Y POR QUÉ CUBRE LAS CUATRO: un ataque que solo pega adelante ya existe
/// (la daga). Lo que esta aporta es cubrir la espalda — el momento en que te
/// rodean y no te da el tiempo de girar cuatro veces.
///
/// ====================== LA ANIMACIÓN ES UNA CUERDA, NO UN PALO ======================
///
/// El látigo se dibuja con `LineRenderer` de muchos puntos, y cada punto se
/// desplaza en perpendicular siguiendo una onda que viaja desde el mango
/// hacia la punta. Eso es lo que lo hace leerse como una cuerda que ondula y
/// no como una barra que se estira:
///
/// - La onda VIAJA (la fase corre con el tiempo), así que la curva se mueve
///   a lo largo de la cuerda en vez de quedarse quieta.
/// - La amplitud crece hacia la PUNTA: el mango casi no se mueve, la punta
///   late. Una cuerda sacudida desde un extremo se comporta así.
/// - Y se aplana al extenderse del todo: un látigo tenso es recto, y es ese
///   instante —el chasquido— el que pega.
///
/// ====================== EL DAÑO ES EL DE LA DAGA ======================
///
/// Pedido textual. No tiene números propios: le pregunta a `PlayerMelee` los
/// suyos (que ya incluyen lo comprado en "Daño Cuerpo a Cuerpo"), así que
/// mejorar la daga mejora el látigo y nunca pueden quedar desincronizados.
///
/// ====================== LOS 5 NIVELES ======================
///
/// Un solo botón en la Tienda (`PlayerProgress.WhipUpgradePurchases`):
/// - Velocidad, alcance y cooldown mejoran de a poco en CADA nivel, así que
///   todos los niveles se sienten.
/// - El nivel 5 suma las DIAGONALES: la tanda pasa de 4 latigazos a 8, y
///   cubre la rosa entera. Es el premio de completar la mejora, y se nota
///   sin tener que mirar un número.
/// </summary>
public class WhipAbility : MonoBehaviour
{
    // ====================== los knobs ======================

    /// <summary>Cooldown de base, en segundos.
    ///
    /// ====================== EL TRIPLE, PORQUE AHORA SUENA ======================
    ///
    /// Pedido: "como tendrá sonido para que no sea tan molesto cambiaremos
    /// propiedades - será el triple de dañino pero con el triple también de
    /// cooldown base entre latigazo, incluyendo en sus niveles de mejora".
    ///
    /// Eran 7 s. El látigo es PASIVO: sale solo, mire el jugador o no, y ahora
    /// cada tanda son cuatro chasquidos (ocho en el nivel 5). Cuatro
    /// chasquidos cada siete segundos para siempre es ruido de fondo, no un
    /// golpe.
    ///
    /// LOS NIVELES VIENEN SOLOS: `EffectiveCooldown` DIVIDE esta base por la
    /// mejora, así que triplicarla acá triplica exactamente cada uno de los
    /// seis niveles —21 s en el 0 y 12,7 s en el 5, antes 7 y 4,24— sin tocar
    /// `cooldownPerLevel`. Por eso el pedido se cumple con un solo número.
    ///
    /// Y EL DAÑO POR SEGUNDO NO SE MUEVE: el triple de daño cada el triple de
    /// tiempo es el mismo daño. Lo que cambia es el ritmo — el látigo pasa de
    /// gotear a dar un golpe que se siente.</summary>
    [SerializeField] private float baseCooldown = 21f;

    /// <summary>Alcance de base, en celdas. Las "3 cuadrículas" pedidas.</summary>
    [SerializeField] private float baseRange = 3f;

    /// <summary>Lo que tarda un latigazo en salir, y lo que tarda en volver.
    /// Vuelve MÁS RÁPIDO de lo que sale: el golpe es la ida, la vuelta es
    /// solo recoger.</summary>
    [SerializeField] private float baseLashOut = 0.13f;
    [SerializeField] private float baseLashBack = 0.09f;

    /// <summary>El respiro entre un latigazo y el siguiente. Casi nada: el
    /// pedido dice "rápido seguido de eso".</summary>
    [SerializeField] private float baseGapBetweenLashes = 0.04f;

    /// <summary>Qué tan lejos del eje alcanza el chasquido. Angosto: es una
    /// línea, no un cono.</summary>
    [SerializeField] private float lashHalfWidth = 0.42f;

    /// <summary>Cuánto mejora cada nivel, como fracción. Se aplican de a uno
    /// por nivel comprado, así que el nivel 5 vale +60% de alcance y
    /// velocidad, y el cooldown baja a poco más de la mitad.</summary>
    [SerializeField] private float rangePerLevel = 0.12f;
    [SerializeField] private float speedPerLevel = 0.14f;

    /// <summary>Cuanto se queda electrocutado un enemigo golpeado, sin mejoras.
    ///
    /// Pedido: "cada hit deja electrocutado sin poder moverse al enemigo por
    /// unos cortos segundos mejorable en los 5 niveles de mejora".
    ///
    /// Corto a proposito: el latigo pega CUATRO veces por uso (ver
    /// `Volley`), asi que un segundo por golpe ya encadena cuatro segundos
    /// de enemigo quieto. Con las cinco mejoras llega a %.1f s, que es donde
    /// el combo empieza a sentirse y todavia no es una carcel.</summary>
    [SerializeField] private float baseShockSeconds = 0.55f;

    [SerializeField] private float shockSecondsPerLevel = 0.21f;
    [SerializeField] private float cooldownPerLevel = 0.13f;

    /// <summary>El nivel en que aparecen las diagonales.</summary>
    public const int DiagonalLevel = 5;

    // ====================== EL LATIGO ES ELECTRICO ======================
    //
    // Pedido: "hay que darle un aspecto de electricidad al latigo, como si
    // fuera el lazo electrico pero lanzado como latigazo".
    //
    // Los tres tonos salen del azul del Centro (`EnergyCenterEffects`
    // 0.6, 0.9, 1) y no de una paleta nueva: el lazo, las chispas del Centro
    // y ahora el latigo son la misma electricidad, y eso se lee solo. Del
    // mango a la punta va de oscuro a blanco, igual que un filamento.
    private static readonly Color Leather = new Color(0.18f, 0.34f, 0.62f);
    private static readonly Color LeatherLit = new Color(0.42f, 0.74f, 1f);
    private static readonly Color Crack = new Color(0.86f, 0.98f, 1f);

    private float cooldownTimer;
    private bool lashing;

    private PlayerMelee melee;
    private PlayerController controller;

    private void Awake()
    {
        melee = GetComponent<PlayerMelee>();
        controller = GetComponent<PlayerController>();
    }

    /// <summary>La fila del icono en la tira de habilidades.
    ///
    /// SE BUSCA CADA CUADRO HASTA ENCONTRARLA, igual que la Varita: la tira
    /// la arma `AbilitiesHudIconStyler`, que a su vez agrega `Shop.Start()`,
    /// asi que cuando esta habilidad arranca la fila todavia puede no estar
    /// clonada. Intentarlo una sola vez dejaba al Latigo sin icono para
    /// siempre.</summary>
    private GameObject hudRow;

    private void TickHudRow()
    {
        if (hudRow == null)
        {
            GameObject canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            Transform row = canvas.transform.Find(AbilitiesHudIconStyler.LatigoRowName);
            if (row == null) return;

            hudRow = row.gameObject;
        }

        if (hudRow.activeSelf != PlayerProgress.WhipUnlocked)
            hudRow.SetActive(PlayerProgress.WhipUnlocked);
    }

    private void Update()
    {
        // Va ANTES del `return` de abajo: el icono tiene que poder APAGARSE
        // tambien, y si el chequeo viviera despues, una habilidad perdida
        // dejaria su icono prendido para siempre.
        TickHudRow();

        // Tambien antes del `return`: un enemigo electrocutado tiene que
        // soltarse aunque el jugador pierda el latigo en el medio.
        TickElectrocution();

        if (!PlayerProgress.WhipUnlocked) return;

        // La partida todavia no empezo: ver `AbilityAutoFire`.
        if (AbilityAutoFire.Paused) return;
        if (lashing) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        cooldownTimer = EffectiveCooldown();
        StartCoroutine(Volley());
    }

    // ====================== la progresión ======================

    private static int Level()
    {
        return Mathf.Clamp(PlayerProgress.WhipUpgradePurchases, 0, 5);
    }

    public float EffectiveCooldown()
    {
        // Divide en vez de restar: así nunca puede llegar a cero ni ponerse
        // negativo por mucho que crezca la tabla.
        return baseCooldown / (1f + Level() * cooldownPerLevel);
    }

    public float EffectiveRange()
    {
        return baseRange * (1f + Level() * rangePerLevel);
    }

    private float SpeedMultiplier()
    {
        return 1f + Level() * speedPerLevel;
    }

    /// <summary>Las direcciones de la tanda, EN ORDEN, empezando por donde
    /// mira el mago.
    ///
    /// EL ORDEN ES EL PEDIDO, literal: primero el eje horizontal (hacia donde
    /// mira, después el contrario) y luego el vertical (igual). Si el mago
    /// mira hacia arriba o hacia abajo, se empieza por el vertical — "empieza
    /// por donde mira" vale para los dos ejes.
    ///
    /// Y EN EL NIVEL 5 SE SUMAN LAS DIAGONALES, después de las cuatro rectas:
    /// la tanda sigue arrancando igual y lo nuevo se agrega al final, así que
    /// el jugador que ya la conocía no tiene que reaprender el ritmo.</summary>
    public static List<Vector2> Sequence(Vector2 facing, int level)
    {
        List<Vector2> order = new List<Vector2>(8);

        bool horizontalFirst = Mathf.Abs(facing.x) >= Mathf.Abs(facing.y);

        Vector2 horizontal = facing.x >= 0f ? Vector2.right : Vector2.left;
        Vector2 vertical = facing.y >= 0f ? Vector2.up : Vector2.down;

        if (horizontalFirst)
        {
            order.Add(horizontal);
            order.Add(-horizontal);
            order.Add(vertical);
            order.Add(-vertical);
        }
        else
        {
            order.Add(vertical);
            order.Add(-vertical);
            order.Add(horizontal);
            order.Add(-horizontal);
        }

        if (level < DiagonalLevel) return order;

        // Las cuatro diagonales, también empezando por el cuadrante al que
        // mira: la regla de "empieza por donde mirás" se mantiene.
        Vector2 corner = new Vector2(horizontal.x, vertical.y).normalized;

        order.Add(corner);
        order.Add(-corner);
        order.Add(new Vector2(corner.x, -corner.y));
        order.Add(new Vector2(-corner.x, corner.y));

        return order;
    }

    // ====================== la tanda ======================

    private IEnumerator Volley()
    {
        lashing = true;

        Vector2 facing = controller != null ? controller.FacingDirection : Vector2.down;
        if (facing.sqrMagnitude < 0.0001f) facing = Vector2.down;

        List<Vector2> order = Sequence(facing, Level());

        float speed = SpeedMultiplier();
        float outSeconds = baseLashOut / speed;
        float backSeconds = baseLashBack / speed;
        float gap = baseGapBetweenLashes / speed;
        float range = EffectiveRange();

        for (int i = 0; i < order.Count; i++)
        {
            // Se corta ANTES de cada latigazo: muerto o cayendo, los que
            // falten no salen.
            if (OutOfAction()) break;

            yield return Lash(order[i], range, outSeconds, backSeconds);

            if (i < order.Count - 1) yield return new WaitForSeconds(gap);
        }

        lashing = false;
    }

    /// <summary>Un latigazo: sale, pega al extenderse, y vuelve.</summary>
    private IEnumerator Lash(Vector2 direction, float range, float outSeconds, float backSeconds)
    {
        // EL CHASQUIDO VA ACÁ Y NO EN `Volley`: uno por latigazo, al salir, y
        // no uno por tanda. Ver `WhipSound`, que además explica por qué cuatro
        // chasquidos seguidos no se enciman.
        WhipSound.Crack();

        GameObject obj = new GameObject("Latigazo");
        obj.transform.SetParent(transform, false);

        LineRenderer rope = BuildRope(obj);

        // A quién ya se le pegó EN ESTE latigazo: el chasquido recorre la
        // línea cuadro a cuadro, y sin esto un enemigo parado en el camino
        // comería el golpe diez veces mientras la cuerda lo atraviesa.
        HashSet<Health> hit = new HashSet<Health>();

        float elapsed = 0f;

        // ---- sale ----
        while (elapsed < outSeconds)
        {
            // Y el que ya salio se recoge en el acto: esperar a que termine
            // de extenderse serian dos decimas de cuerda saliendo de un
            // cuerpo que se esta cayendo.
            if (OutOfAction())
            {
                Destroy(obj);
                yield break;
            }

            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / outSeconds);

            float length = range * EaseOut(t);
            DrawRope(rope, direction, length, t);

            // Pega mientras se extiende: lo que golpea es el tramo que ya
            // salió, así que un enemigo lejos recibe el golpe más tarde que
            // uno cerca — y eso se ve.
            Strike(direction, length, hit);

            yield return null;
        }

        // El chasquido: la cuerda queda recta un instante.
        DrawRope(rope, direction, range, 1f);
        Strike(direction, range, hit);

        ArrowFx.Burst((Vector2)transform.position + direction * range, 8,
            Crack, 0.09f, 0.25f, 0.25f);

        // ---- vuelve ----
        elapsed = 0f;
        while (elapsed < backSeconds)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / backSeconds);

            DrawRope(rope, direction, range * (1f - t), 1f - t * 0.6f);

            yield return null;
        }

        Destroy(obj);
    }

    /// <summary>Acelera al salir y frena al final: el latigazo sale disparado
    /// y se detiene en seco, que es lo que produce el chasquido.</summary>
    private static float EaseOut(float t)
    {
        return 1f - (1f - t) * (1f - t);
    }

    // ====================== el daño ======================

    /// <summary>Golpea a todo lo que esté sobre la línea, hasta `length`.
    ///
    /// EL DAÑO SALE DE LA DAGA, no de acá: se le piden a `PlayerMelee` sus
    /// propios números, que ya traen lo comprado en la tienda. Un látigo con
    /// su propia tabla se habría despegado de la daga en la primera mejora.</summary>
    private void Strike(Vector2 direction, float length, HashSet<Health> already)
    {
        if (length <= 0.05f) return;

        Vector2 origin = transform.position;
        Vector2 center = origin + direction * (length * 0.5f);

        // Una caja fina a lo largo de la línea: lo que define al látigo es que
        // es ANGOSTO. Un círculo lo convertiría en una explosión.
        Vector2 size = new Vector2(
            Mathf.Abs(direction.x) * length + lashHalfWidth * 2f,
            Mathf.Abs(direction.y) * length + lashHalfWidth * 2f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f);

        // ====================== PEGA UNO MAS QUE LA DAGA ======================
        //
        // El Latigo dejo de venir con la partida y pasa a conseguirse por
        // loot como cualquier otra (ver `LootDropperBase`), asi que tiene que
        // valer la tirada: si pegara exactamente lo mismo que la daga, sacarlo
        // de un cofre seria una decepcion.
        //
        // UNO, Y SOBRE LA BASE. Sube el piso y el techo por igual, asi que el
        // golpe mas flojo del Latigo ya es mejor que el mas flojo de la daga,
        // y sigue escalando con las mejoras de la daga como antes. Es poco a
        // proposito: lo que el Latigo aporta de verdad es cubrir la espalda
        // sin apuntar, y un numero grande lo convertiria en el arma principal.
        const int WhipDamageBonus = 1;

        int min = (melee != null ? melee.MinDamage : 1) + WhipDamageBonus;
        int max = (melee != null ? melee.MaxDamage : 4) + WhipDamageBonus;

        // ====================== Y EL TRIPLE DE DAÑINO ======================
        //
        // La otra mitad del pedido (ver `baseCooldown`). Se multiplican los
        // DOS EXTREMOS y no el resultado del sorteo: así el golpe más flojo y
        // el más fuerte triplican por igual, y el número que sale sigue
        // pudiendo caer en cualquier valor del medio. Multiplicar después del
        // sorteo daría solo múltiplos de tres, y una fila de 6, 9, 12, 15 se
        // lee como un bug en los carteles de daño.
        //
        // SOBRE EL TOTAL, bonus incluido: lo que se triplica es lo que el
        // Látigo pegaba, y el +1 de arriba era parte de eso. Y como la base
        // la sigue poniendo `PlayerMelee`, mejorar la daga sigue mejorando el
        // látigo — ahora por tres.
        const int DamageMultiplier = 3;

        min *= DamageMultiplier;
        max *= DamageMultiplier;

        foreach (Collider2D collider in hits)
        {
            Health health = EnemyTargeting.GetHealth(collider);
            if (health == null || health.CurrentHealth <= 0) continue;

            // El latigazo va a la altura de la cintura: lo que se arrastra
            // por el piso lo esquiva sin hacer nada. Ver `WhipReach`.
            if (!WhipReach.CanBeWhipped(health)) continue;

            if (!already.Add(health)) continue;

            int amount = Mathf.Max(1, Random.Range(min, max + 1));
            int damage = CritSystem.Roll(amount, out bool isCrit);

            health.TakeDamage(damage, transform.position, "Látigo",
                isCrit: isCrit);

            Electrocute(health);
        }
    }

    /// <summary>Si el jugador dejo de estar en condiciones de dar latigazos.
    ///
    /// Pedido: "el latigazo debe cancelarse cuando player va cayendo a un
    /// hueco o ya murio, que no quede la animacion corriendo porque dura
    /// algunos segundos al ser latigazo en las 4 direcciones".
    ///
    /// Y hacia falta de verdad: apagar el componente —que es lo que hace
    /// `PlayerDeathHandler` al morir— NO detiene una corrutina que ya esta
    /// corriendo. El latigo seguia saliendo del cadaver.</summary>
    private bool OutOfAction()
    {
        if (ownHealth == null) ownHealth = GetComponent<Health>();
        if (ownHealth != null && ownHealth.CurrentHealth <= 0) return true;

        // `HoleFallHazard` se le agrega al jugador por codigo (ver
        // `PlayerDeathHandler.Awake`), asi que se busca cada vez que haga
        // falta en vez de en un `Awake` que correria antes de que exista.
        if (holeFall == null) holeFall = GetComponent<HoleFallHazard>();

        return holeFall != null && holeFall.IsFalling;
    }

    private Health ownHealth;
    private HoleFallHazard holeFall;

    // ====================== la electrocucion ======================

    /// <summary>A quien tiene electrocutado y hasta cuando.
    ///
    /// SE LLEVA UNA LISTA Y NO UNA CORRUTINA POR ENEMIGO: una corrutina
    /// muere con el componente —y `PlayerDeathHandler` apaga las habilidades
    /// al morir—, asi que el enemigo se quedaria frenado para siempre. Con
    /// la lista, `OnDisable` los suelta a todos de una.</summary>
    private readonly Dictionary<GoblinAI, float> shocked = new Dictionary<GoblinAI, float>();

    private readonly List<GoblinAI> shockExpired = new List<GoblinAI>();

    /// <summary>Cuanto dura el calambre con las mejoras puestas.</summary>
    public float ShockSeconds()
    {
        return baseShockSeconds + Level() * shockSecondsPerLevel;
    }

    /// <summary>Deja al enemigo clavado en el sitio.
    ///
    /// USA `SetSlowFactor`, que es el embudo con DUENIO que ya usan la
    /// trampa electrificante y el campo de ralentizacion del Centro. Dos
    /// latigazos seguidos sobre el mismo enemigo no se pelean: el segundo
    /// solo corre la hora de soltarlo.
    ///
    /// No es un freno absoluto sino el 5% de su velocidad, que es el piso
    /// que ese embudo permite. En pantalla es lo mismo —un goblin al 5% esta
    /// quieto— y a cambio no hace falta un segundo mecanismo que pueda
    /// olvidarse de soltar a alguien.</summary>
    private void Electrocute(Health target)
    {
        if (target == null) return;

        GoblinAI enemy = target.GetComponent<GoblinAI>();
        if (enemy == null) enemy = target.GetComponentInParent<GoblinAI>();
        if (enemy == null) return;

        enemy.SetSlowFactor(this, 0.05f);
        shocked[enemy] = Time.time + ShockSeconds();

        ArrowFx.Burst(enemy.transform.position, 6, LeatherLit, 0.07f, 0.22f, 0.3f);
    }

    private void TickElectrocution()
    {
        if (shocked.Count == 0) return;

        shockExpired.Clear();

        foreach (KeyValuePair<GoblinAI, float> entry in shocked)
            if (entry.Key == null || Time.time >= entry.Value) shockExpired.Add(entry.Key);

        for (int i = 0; i < shockExpired.Count; i++)
        {
            GoblinAI enemy = shockExpired[i];
            if (enemy != null) enemy.ClearSlowFactor(this);
            shocked.Remove(enemy);
        }
    }

    /// <summary>Se sueltan TODOS. Si esta habilidad se apaga —al morir el
    /// jugador, al cambiar de nivel— un enemigo con el calambre puesto se
    /// quedaria frenado el resto de la partida.</summary>
    private void ReleaseAllShocked()
    {
        foreach (KeyValuePair<GoblinAI, float> entry in shocked)
            if (entry.Key != null) entry.Key.ClearSlowFactor(this);

        shocked.Clear();
        shockExpired.Clear();
    }

    private void OnDisable()
    {
        ReleaseAllShocked();
    }

    // ====================== el dibujo ======================

    private const int RopePoints = 14;

    private LineRenderer BuildRope(GameObject obj)
    {
        LineRenderer rope = obj.AddComponent<LineRenderer>();
        rope.useWorldSpace = false;
        rope.positionCount = RopePoints;
        rope.numCapVertices = 2;
        rope.material = new Material(Shader.Find("Sprites/Default"));

        // Grueso en el mango y fino en la punta: es lo que hace que se lea
        // como un látigo y no como un cable.
        rope.widthCurve = AnimationCurve.Linear(0f, 0.11f, 1f, 0.035f);

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Leather, 0f),
                new GradientColorKey(LeatherLit, 0.7f),
                new GradientColorKey(Crack, 1f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        rope.colorGradient = gradient;

        rope.sortingOrder = 13;

        return rope;
    }

    /// <summary>Dibuja la cuerda ondulando. Ver el comentario de la clase: la
    /// onda VIAJA hacia la punta, la amplitud CRECE hacia la punta, y todo se
    /// aplana cuando el látigo está del todo extendido.</summary>
    private void DrawRope(LineRenderer rope, Vector2 direction, float length, float tension)
    {
        if (rope == null) return;

        Vector2 side = new Vector2(-direction.y, direction.x);

        // Cuanto más tenso, más recto. En el chasquido (tension 1) la curva
        // desaparece del todo.
        float slack = 1f - Mathf.Clamp01(tension);
        float phase = Time.time * 22f;

        for (int i = 0; i < RopePoints; i++)
        {
            float along = i / (float)(RopePoints - 1);

            // La amplitud crece hacia la punta: el mango casi no se mueve.
            float amplitude = 0.42f * slack * along * along;
            float wave = Mathf.Sin(along * 7.5f - phase) * amplitude;

            Vector2 point = direction * (length * along) + side * wave;
            rope.SetPosition(i, new Vector3(point.x, point.y, 0f));
        }
    }
}
