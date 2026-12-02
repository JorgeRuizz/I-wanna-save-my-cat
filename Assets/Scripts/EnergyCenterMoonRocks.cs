using UnityEngine;

/// <summary>
/// Habilidad ÚNICA y por-default del Centro del piso 2 — la LUNA (ver
/// `MoonSpriteFactory`): "Lluvia de Rocas". Cada cierto tiempo caen rocas
/// lunares cerca de los enemigos más próximos al Centro; cada impacto DAÑA y
/// ATURDE, y además revienta en esquirlas que salen en direcciones aleatorias
/// (los 360 grados) golpeando con menos daño y menos aturdimiento a quien
/// alcancen.
///
/// ====================== ES LA HERMANA DE LAS ESPINAS ======================
///
/// El Centro 1 (la Tierra) tiene sus "Espinas de la Tierra"
/// (`EnergyCenterEarthSpikes`): gratuita, siempre activa, escalando sola con
/// el chakra. Esta es exactamente lo mismo para el piso 2 — ni se compra ni se
/// desbloquea, se prende sola cuando la partida llega a la Luna
/// (`EnergyCenterBallLibrary.CurrentFloor >= MoonFloor`) y escala con
/// `ChakraProgress.Chakra2Level`.
///
/// EL ATURDIMIENTO REUSA EL CONGELAMIENTO (`GoblinAI.ApplyFreeze`), que es el
/// único "este enemigo no se mueve un rato" que el proyecto tiene — con rampa
/// corta, así el golpe se siente seco como una pedrada y no como una
/// escarcha. Inventar un canal de aturdido aparte sería el clásico sistema
/// paralelo que después nadie recuerda sincronizar.
///
/// SE AGREGA POR CÓDIGO (`Ensure`, llamado desde `EnergyCenterEffects`), igual
/// que `BookshelfArchive`: así no depende de tocar la escena ni el Prefab, y
/// queda idempotente si ya estaba.
/// </summary>
public class EnergyCenterMoonRocks : MonoBehaviour
{
    /// <summary>El piso en el que el Centro pasa a ser la Luna.</summary>
    public const int MoonFloor = 2;

    // ---- knobs de balance (conservadores; son el lugar a retocar) ----

    /// <summary>Rocas por tanda, nivel 1 a 10 del chakra 2.</summary>
    private static readonly int[] RockCountByLevel = { 2, 2, 3, 3, 3, 4, 4, 4, 5, 5 };

    /// <summary>Segundos entre tandas, nivel 1 a 10.</summary>
    private static readonly float[] CooldownByLevel = { 6.0f, 5.6f, 5.2f, 4.8f, 4.5f, 4.2f, 3.9f, 3.6f, 3.3f, 3.0f };

    /// <summary>Radio (desde el Centro) donde puede caer una roca, nivel 1 a 10.</summary>
    private static readonly float[] RainRadiusByLevel = { 4.0f, 4.0f, 4.2f, 4.2f, 4.5f, 4.5f, 4.8f, 4.8f, 5.0f, 5.5f };

    /// <summary>Daño del impacto directo y de la esquirla. La esquirla pega a
    /// menos de la mitad, pedido así: "con menos intensidad".</summary>
    private const int ImpactDamage = 10;
    private const int ShardDamage = 3;

    /// <summary>Aturdimiento del impacto y de la esquirla, en segundos de
    /// `ApplyFreeze` (rampa cortísima + sostén).</summary>
    private const float ImpactStun = 1.1f;
    private const float ShardStun = 0.35f;

    private const float ImpactRadius = 0.9f;

    private const int ShardsPerRock = 5;
    private const float ShardSpeed = 7f;
    private const float ShardRange = 3.2f;

    private const float FallHeight = 4f;
    private const float FallSeconds = 0.45f;

    private Health health;
    private float cooldownTimer;

    private static readonly Collider2D[] overlapBuffer = new Collider2D[32];

    /// <summary>Un enemigo con dos colliders aparece dos veces en el barrido;
    /// sin esto cobraria doble roca o doble impacto.</summary>
    private static readonly System.Collections.Generic.HashSet<Health> seen =
        new System.Collections.Generic.HashSet<Health>();

    private static Sprite rockSprite;
    private static Sprite shardSprite;

    /// <summary>La engancha al Centro. Idempotente, igual que
    /// `BookshelfArchive` en `Bookshelf.Awake`.</summary>
    public static EnergyCenterMoonRocks Ensure(GameObject center)
    {
        if (center == null) return null;

        EnergyCenterMoonRocks rocks = center.GetComponent<EnergyCenterMoonRocks>();
        if (rocks == null) rocks = center.AddComponent<EnergyCenterMoonRocks>();

        return rocks;
    }

    private void Awake()
    {
        health = GetComponent<Health>();
        cooldownTimer = Cooldown();
    }

    private void Update()
    {
        // La Tierra no llueve rocas: esto es de la Luna en adelante.
        if (EnergyCenterBallLibrary.CurrentFloor < MoonFloor) return;

        // El piso esta limpio: no hay a quien pegarle (ver `PeacefulMode`).
        if (PeacefulMode.Active) return;

        if (health != null && health.CurrentHealth <= 0) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        if (!TryRain()) return;

        cooldownTimer = Cooldown();
    }

    private static int Level()
    {
        return Mathf.Clamp(ChakraProgress.Chakra2Level, 1, 10);
    }

    private static float Cooldown()
    {
        return CooldownByLevel[Level() - 1];
    }

    /// <summary>Una tanda: una roca por enemigo cercano, hasta el cupo del
    /// nivel. Devuelve false si no había nadie — así el cooldown no se gasta
    /// mirando una sala vacía y la primera roca cae apenas alguien entra.</summary>
    private bool TryRain()
    {
        float radius = RainRadiusByLevel[Level() - 1];
        int budget = RockCountByLevel[Level() - 1];

        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, radius,
            overlapBuffer);

        bool any = false;
        seen.Clear();

        for (int i = 0; i < hitCount && budget > 0; i++)
        {
            Health enemy = EnemyTargeting.GetHealth(overlapBuffer[i]);
            if (enemy == null || enemy.CurrentHealth <= 0) continue;
            if (!seen.Add(enemy)) continue;

            // Cae cerca del enemigo, no encima exacto: una pedrada del cielo
            // que siempre acierta no deja nada que esquivar.
            Vector2 at = (Vector2)enemy.transform.position
                + Random.insideUnitCircle * 0.6f;

            MoonRockFall.Spawn(at);

            budget--;
            any = true;
        }

        return any;
    }

    // ================================================== los dibujos

    /// <summary>La roca: un canto gris de 12 píxeles con una cara iluminada y
    /// un par de hoyuelos — pariente de los cráteres de la Luna.</summary>
    public static Sprite RockSprite()
    {
        if (rockSprite != null) return rockSprite;

        const int size = 12;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color body = new Color(0.55f, 0.57f, 0.64f);
        Color dark = new Color(0.38f, 0.40f, 0.47f);
        Color light = new Color(0.72f, 0.74f, 0.80f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float nx = (x + 0.5f - size / 2f) / (size / 2f);
                float ny = (y + 0.5f - size / 2f) / (size / 2f);

                // Un poco achatada y con el borde irregular por el seno.
                float wobble = 0.82f + 0.1f * Mathf.Sin(nx * 9f + ny * 7f);
                if (nx * nx + ny * ny * 1.3f > wobble)
                {
                    tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f));
                    continue;
                }

                Color c = body;
                if (nx + ny > 0.5f) c = light;
                if (nx + ny < -0.5f) c = dark;

                tex.SetPixel(x, y, c);
            }
        }

        tex.Apply();
        rockSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), 24f);

        return rockSprite;
    }

    public static Sprite ShardSprite()
    {
        if (shardSprite != null) return shardSprite;

        const int size = 5;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color body = new Color(0.62f, 0.64f, 0.72f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool inside = Mathf.Abs(x - 2) + Mathf.Abs(y - 2) <= 2;
                tex.SetPixel(x, y, inside ? body : new Color(0f, 0f, 0f, 0f));
            }
        }

        tex.Apply();
        shardSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), 24f);

        return shardSprite;
    }

    // ================================================== la roca que cae

    /// <summary>Una roca en el aire: baja en línea recta y al tocar el piso
    /// daña, aturde y revienta en esquirlas. GameObject propio y descartable —
    /// el mismo espíritu que `FallingTrapSpawn`, pero sin dejar nada parado.</summary>
    private class MoonRockFall : MonoBehaviour
    {
        private Vector2 target;
        private float elapsed;

        public static void Spawn(Vector2 at)
        {
            GameObject obj = new GameObject("RocaLunar");
            obj.transform.position = new Vector3(at.x, at.y + FallHeight, 0f);

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = RockSprite();
            sr.sortingOrder = 6;

            MoonRockFall fall = obj.AddComponent<MoonRockFall>();
            fall.target = at;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / FallSeconds);

            // Acelera hacia abajo (t al cuadrado): una piedra cae, no planea.
            float y = Mathf.Lerp(target.y + FallHeight, target.y, t * t);
            transform.position = new Vector3(target.x, y, 0f);

            if (t < 1f) return;

            Impact();
            Destroy(gameObject);
        }

        private void Impact()
        {
            ArrowFx.Burst(target, 10, new Color(0.72f, 0.74f, 0.80f), 0.10f, 0.45f, 0.5f);

            int hitCount = Physics2D.OverlapCircleNonAlloc(target, ImpactRadius,
                overlapBuffer);

            seen.Clear();

            for (int i = 0; i < hitCount; i++)
            {
                Health enemy = EnemyTargeting.GetHealth(overlapBuffer[i]);
                if (enemy == null || enemy.CurrentHealth <= 0) continue;
                if (!seen.Add(enemy)) continue;

                enemy.TakeDamage(ImpactDamage, target, "Lluvia de Rocas", RockSprite());

                GoblinAI goblin = enemy.GetComponent<GoblinAI>();
                if (goblin != null) goblin.ApplyFreeze(0.1f, ImpactStun);
            }

            // Las esquirlas, a los 360 grados: ángulos sorteados de verdad,
            // no un abanico fijo que el jugador aprenda a leer.
            for (int i = 0; i < ShardsPerRock; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                MoonRockShard.Spawn(target,
                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            }
        }
    }

    // ================================================== la esquirla

    /// <summary>Un pedacito de roca que viaja recto, golpea al primero que
    /// toca (menos daño, menos aturdido) y se gasta solo por distancia.</summary>
    private class MoonRockShard : MonoBehaviour
    {
        private Vector2 direction;
        private float traveled;

        public static void Spawn(Vector2 at, Vector2 dir)
        {
            GameObject obj = new GameObject("EsquirlaLunar");
            obj.transform.position = at;

            SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
            sr.sprite = ShardSprite();
            sr.sortingOrder = 6;

            MoonRockShard shard = obj.AddComponent<MoonRockShard>();
            shard.direction = dir.normalized;
        }

        private void Update()
        {
            float step = ShardSpeed * Time.deltaTime;
            transform.position += (Vector3)(direction * step);
            traveled += step;

            if (traveled >= ShardRange)
            {
                Destroy(gameObject);
                return;
            }

            int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, 0.25f,
                overlapBuffer);

            for (int i = 0; i < hitCount; i++)
            {
                Health enemy = EnemyTargeting.GetHealth(overlapBuffer[i]);
                if (enemy == null || enemy.CurrentHealth <= 0) continue;

                enemy.TakeDamage(ShardDamage, transform.position, "Esquirla Lunar", ShardSprite());

                GoblinAI goblin = enemy.GetComponent<GoblinAI>();
                if (goblin != null) goblin.ApplyFreeze(0.05f, ShardStun);

                Destroy(gameObject);
                return;
            }
        }
    }
}
