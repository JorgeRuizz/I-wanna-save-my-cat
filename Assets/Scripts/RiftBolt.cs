using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Un rayo de la Grieta: una esfera morada con electricidad que rebota en las
/// paredes y electrocuta al que toca.
///
/// ============== NO USA FÍSICA, Y ES POR LO QUE SE PIDIÓ ==============
///
/// Lo natural sería un `Rigidbody2D` con un material rebotón, y se descartó:
/// se pidió que el proyectil CONSERVE su velocidad en cada rebote, para que se
/// sienta mágico y no como una pelota. La restitución de Unity nunca es
/// exactamente 1 —y aunque lo fuera, el rozamiento y el `sleep` del motor se
/// comen algo— así que un rebote físico siempre pierde un poco. Acá el rebote
/// es un reflejo calculado a mano y la velocidad se vuelve a normalizar: sale
/// con la misma rapidez con la que llegó, exactamente.
///
/// De paso evita media docena de problemas de capas: un cuerpo físico chocaría
/// con los goblins, con el Centro de Energía y con las cajas, y habría que
/// escribir una excepción por cada uno.
///
/// CONTRA QUÉ REBOTA: contra lo mismo que bloquea la nieve y el fuego. Los
/// tiles de pared del `Tilemap` y las ROCAS, que no son tiles sino sprites con
/// collider anotados en `DynamicObstacles` (ver `A.1` y
/// `SnowstormAttack.PlaceSnowAt`). Reusar las dos preguntas que ya existían
/// significa que el rayo rebota exactamente donde el jugador ve una superficie
/// sólida — ni en un tile decorativo ni atravesando una roca.
///
/// ================== TRES REBOTES, Y CADA UNO CUESTA ==================
///
/// El rayo se va apagando a medida que rebota, y las tres cosas que se apagan
/// van juntas a propósito — el jugador tiene que poder LEER cuánto le va a
/// doler mirando el tamaño:
///
///   rebotes:      0        1        2        3
///   tamaño:     100%      78%      60%      46%
///   inmoviliza:  1.6s     1.1s     0.8s     0.55s
///   daño:         10        8        6        5
///
/// Lo que NO baja es la velocidad. Un rayo gastado es chico y pega flojo, pero
/// corre igual de rápido: es magia descargándose, no un objeto frenándose.
///
/// Al CUARTO choque ya no rebota: se descarga en la pared y desaparece.
/// </summary>
public class RiftBolt : MonoBehaviour
{
    /// <summary>Con qué nombre queda registrado el golpe. Lo lee el resumen de
    /// la partida y, de paso, el gato al reaparecer (ver
    /// `RespawnCatSpecialPhrases`, que clasifica esta muerte como `grieta`
    /// porque no es ni un hueco ni un enemigo).</summary>
    public const string SourceName = "Rayo de la Grieta";

    /// <summary>Casillas por segundo. No cambia nunca, pase lo que pase.</summary>
    private const float Speed = 7.2f;

    /// <summary>Rebotes permitidos. El cuarto choque lo deshace.</summary>
    private const int MaxBounces = 3;

    /// <summary>Si no choca con nada, igual se apaga: un rayo eterno dando
    /// vueltas por una sala vacía deja de ser un ataque y pasa a ser un
    /// mueble.</summary>
    private const float MaxLifetime = 7f;

    private const float HitRadius = 0.45f;

    /// <summary>Cuánto mide, cuánto inmoviliza y cuánto pega según los rebotes
    /// que lleva. Las tres tablas en el mismo lugar para que no se puedan
    /// desincronizar: si alguien agrega un cuarto rebote, se ve de inmediato
    /// que hay que agregar tres números, no uno.</summary>
    private static readonly float[] ScaleByBounce = { 1f, 0.78f, 0.60f, 0.46f };
    private static readonly float[] StunByBounce = { 1.6f, 1.1f, 0.8f, 0.55f };
    private static readonly int[] DamageByBounce = { 10, 8, 6, 5 };

    /// <summary>Cuánto varía la inmovilización, arriba y abajo.
    ///
    /// EL NÚMERO SALE DE UNA DESIGUALDAD, NO DE UNA CORAZONADA. Se pidió que
    /// la duración sea aleatoria Y que un impacto directo inmovilice más que
    /// uno rebotado — y en cuanto hay azar las dos cosas se pelean: con una
    /// variación grande, un rebotado con suerte dura más que un directo con
    /// mala suerte y el orden deja de cumplirse sin que nadie lo note.
    ///
    /// Para que las bandas no se toquen hace falta que el mínimo de cada
    /// escalón supere al máximo del siguiente. El par más apretado es 1.1
    /// contra 0.8:
    ///
    ///     1.1 * (1 - j) > 0.8 * (1 + j)   ->   j &lt; 0.158
    ///
    /// Con 0.14 las cuatro bandas quedan separadas con margen —1.82-1.38,
    /// 1.25-0.95, 0.91-0.69, 0.63-0.47— y sigue habiendo casi un 30% de
    /// diferencia entre el golpe más corto y el más largo de un mismo
    /// escalón. Se comprueba en `Tools/sim_rayos.py`, que fue donde apareció:
    /// el primer valor que puse era 0.22 y pisaba las dos primeras bandas.</summary>
    private const float StunJitter = 0.14f;

    private static readonly Color Violet = new Color(0.68f, 0.38f, 1f);
    private static readonly Color VioletPale = new Color(0.88f, 0.76f, 1f);

    private Vector2 direction;
    private int bounces;
    private float lifetime;
    private float maxLifetime = MaxLifetime;
    private float sparkTimer;

    private Tilemap walls;
    private Transform player;
    private Health playerHealth;

    private Transform art;
    private SpriteRenderer orb;
    private SpriteRenderer halo;

    public static RiftBolt Launch(Vector2 from, Vector2 heading, Tilemap wallsTilemap,
        float lifetimeScale = 1f)
    {
        GameObject obj = new GameObject("RayoDeGrieta");
        obj.transform.position = new Vector3(from.x, from.y, 0f);

        RiftBolt bolt = obj.AddComponent<RiftBolt>();
        bolt.direction = heading.sqrMagnitude < 0.0001f ? Vector2.right : heading.normalized;
        bolt.walls = wallsTilemap;
        bolt.maxLifetime = MaxLifetime * Mathf.Max(1f, lifetimeScale);
        bolt.Build();

        return bolt;
    }

    private void Build()
    {
        GameObject artObj = new GameObject("Dibujo");
        artObj.transform.SetParent(transform, false);
        art = artObj.transform;

        // EL HALO VA PRIMERO Y DETRÁS: la esfera se recorta contra su propia
        // luz, que es lo que la hace ver encendida en vez de pintada.
        GameObject haloObj = new GameObject("Aura");
        haloObj.transform.SetParent(art, false);
        haloObj.transform.localScale = Vector3.one * 1.9f;

        halo = haloObj.AddComponent<SpriteRenderer>();
        halo.sprite = GlowSpriteFactory.Halo;
        halo.color = new Color(Violet.r, Violet.g, Violet.b, 0.45f);
        halo.sortingOrder = GroundDepth.GroundOrder + 4;

        orb = art.gameObject.AddComponent<SpriteRenderer>();
        orb.sprite = RiftBoltSprite.Orb;
        orb.sortingOrder = GroundDepth.GroundOrder + 5;

        GameObject playerObj = GameObject.FindWithTag("Player");

        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<Health>();
        }

        ApplyScale();
    }

    private void ApplyScale()
    {
        float scale = ScaleByBounce[Mathf.Clamp(bounces, 0, ScaleByBounce.Length - 1)];

        if (art != null) art.localScale = Vector3.one * scale;
    }

    private void Update()
    {
        lifetime += Time.deltaTime;
        if (lifetime >= maxLifetime)
        {
            Discharge();
            return;
        }

        // La esfera gira: una bola morada perfectamente quieta se ve como un
        // sprite moviéndose, no como energía.
        if (art != null) art.Rotate(0f, 0f, 420f * Time.deltaTime);

        Pulse();
        Trail();

        if (Advance()) return;

        CheckPlayer();
    }

    /// <summary>Un paso de movimiento. Devuelve true si el rayo dejó de
    /// existir en este cuadro.
    ///
    /// EL REBOTE SE RESUELVE POR EJE, que es lo que lo hace correcto en una
    /// esquina. Se prueba mover solo en X y solo en Y: si lo que bloquea es el
    /// avance horizontal, se invierte X; si es el vertical, se invierte Y; y si
    /// ninguno de los dos solo pero el diagonal sí, es una esquina y se
    /// invierten los dos. Reflejando a ojo contra una normal inventada, un rayo
    /// que entra a una esquina sale para cualquier lado.</summary>
    private bool Advance()
    {
        Vector2 at = transform.position;
        Vector2 step = direction * Speed * Time.deltaTime;
        Vector2 next = at + step;

        bool blockedX = IsSolid(new Vector2(next.x, at.y));
        bool blockedY = IsSolid(new Vector2(at.x, next.y));
        bool blockedDiagonal = IsSolid(next);

        if (!blockedX && !blockedY && !blockedDiagonal)
        {
            transform.position = next;
            return false;
        }

        if (bounces >= MaxBounces)
        {
            Discharge();
            return true;
        }

        if (blockedX) direction.x = -direction.x;
        if (blockedY) direction.y = -direction.y;

        if (!blockedX && !blockedY)
        {
            // La esquina: ninguno de los dos ejes por separado, pero el
            // diagonal sí. Se vuelve por donde vino.
            direction = -direction;
        }

        // SE RENORMALIZA, Y ES EL PUNTO DEL EJERCICIO: invertir componentes no
        // cambia el módulo, pero normalizar deja escrito que la velocidad es
        // un invariante de este objeto y no algo que resulta de las cuentas.
        direction = direction.normalized;

        bounces++;
        ApplyScale();

        ArrowFx.Burst(at, 8, VioletPale, 0.1f, 0.3f, 0.35f);

        return false;
    }

    /// <summary>Lo mismo que bloquea la nieve y el fuego: tile de pared o
    /// roca.</summary>
    private bool IsSolid(Vector2 world)
    {
        if (walls == null) return false;

        Vector3Int cell = walls.WorldToCell(world);

        if (walls.GetTile(cell) != null) return true;

        return DynamicObstacles.IsBlocked(new Vector2Int(cell.x, cell.y));
    }

    private void CheckPlayer()
    {
        if (player == null) return;

        float radius = HitRadius * ScaleByBounce[Mathf.Clamp(bounces, 0, ScaleByBounce.Length - 1)];

        if (((Vector2)player.position - (Vector2)transform.position).sqrMagnitude > radius * radius)
        {
            return;
        }

        int index = Mathf.Clamp(bounces, 0, StunByBounce.Length - 1);

        if (playerHealth != null)
        {
            playerHealth.TakeDamage(DamageByBounce[index], transform.position, SourceName, orb.sprite);
        }

        // LA INMOVILIZACIÓN VA DESPUÉS DEL DAÑO. Si el golpe lo mata, el
        // bloqueo de controles se suelta solo al respawnear (ver
        // `PlayerInputLock.ReleaseAll` en `PlayerDeathHandler`), pero pedirlo
        // después evita dejarle el componente puesto a un cadáver.
        float stun = StunByBounce[index] * Random.Range(1f - StunJitter, 1f + StunJitter);

        ShockStun.Apply(player.gameObject, stun);

        ArrowFx.Burst(transform.position, 26, Violet, 0.13f, 0.5f, 0.9f);

        Destroy(gameObject);
    }

    private void Pulse()
    {
        if (halo == null) return;

        float wave = Mathf.Sin(Time.time * 17f) * 0.5f + 0.5f;

        halo.color = new Color(Violet.r, Violet.g, Violet.b, 0.32f + wave * 0.26f);
        halo.transform.localScale = Vector3.one * (1.8f + wave * 0.35f);
    }

    /// <summary>Chispas por el camino. Son la "electricidad visible" que se
    /// pidió, y salen del rastro y no de la esfera: una bola con chispas
    /// pegadas se ve como una bola con chispas pegadas; una que va dejando
    /// chispas detrás se ve como algo cargado.</summary>
    private void Trail()
    {
        sparkTimer -= Time.deltaTime;
        if (sparkTimer > 0f) return;

        sparkTimer = 0.035f;

        ArrowFx.Burst(transform.position, 1, Random.value < 0.5f ? Violet : VioletPale,
            0.08f, 0.22f, 0.22f);
    }

    /// <summary>Se descarga contra la pared y desaparece.</summary>
    private void Discharge()
    {
        ArrowFx.Burst(transform.position, 14, Violet, 0.11f, 0.4f, 0.6f);

        Destroy(gameObject);
    }
}

/// <summary>
/// La esfera del rayo, dibujada una vez: núcleo blanco, cuerpo morado y un par
/// de arcos eléctricos.
///
/// Se dibuja por código como el resto del arte generado del juego (ver
/// `EggSpriteFactory`, `BookshelfSpriteFactory`) y se guarda una sola vez: una
/// andanada lanza siete rayos y los siete comparten el mismo sprite.
/// </summary>
public static class RiftBoltSprite
{
    private const int Size = 16;

    private static Sprite orb;

    public static Sprite Orb => orb != null ? orb : (orb = Build());

    private static Sprite Build()
    {
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(Size);

        Color core = new Color(1f, 0.96f, 1f);
        Color body = new Color(0.68f, 0.38f, 1f);
        Color deep = new Color(0.36f, 0.14f, 0.62f);

        float half = (Size - 1) * 0.5f;

        for (int y = 0; y < Size; y++)
        {
            for (int x = 0; x < Size; x++)
            {
                float dx = (x - half) / half;
                float dy = (y - half) / half;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                if (d > 1f) continue;

                // Del blanco del centro al morado profundo del borde: es lo
                // que lo hace ver como una esfera encendida y no como un
                // círculo plano.
                Color c = d < 0.35f ? Color.Lerp(core, body, d / 0.35f)
                                    : Color.Lerp(body, deep, (d - 0.35f) / 0.65f);

                tex.SetPixel(x, y, c);
            }
        }

        // Dos arcos: un zigzag claro cruzando la esfera. Fijos y no animados —
        // la esfera gira, así que los arcos giran con ella.
        int[] zig = { -3, -1, -2, 0, 1, -1, 2, 0 };

        for (int i = 0; i < zig.Length; i++)
        {
            int x = Size / 2 - zig.Length / 2 + i;

            ProceduralSpriteUtils.SetPixelSafe(tex, Size, x, Size / 2 + zig[i], core);
            ProceduralSpriteUtils.SetPixelSafe(tex, Size, Size / 2 + zig[i], x, VioletArc);
        }

        ProceduralSpriteUtils.ApplyOutline(tex, Size, new Color(0.14f, 0.05f, 0.24f, 1f));
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f), 32f);
    }

    private static readonly Color VioletArc = new Color(0.94f, 0.86f, 1f);
}
