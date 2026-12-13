using UnityEngine;

/// <summary>
/// El meteorito morado que tiran las Grietas: no hace daño, te MARCA (ver
/// `RiftCurse`).
///
/// NO QUITA NI UN PUNTO DE VIDA, Y ES A PROPÓSITO. Si además pegara, el
/// jugador leería el impacto como un golpe más y la maldición quedaría tapada
/// debajo del número rojo de daño. Este proyectil tiene una sola función —
/// anunciar que algo quedó pendiente— y cobrar vida encima la volvería ruido.
/// Además deja la regla limpia: las maldiciones NUNCA matan, ni siquiera de
/// refilón.
///
/// NO ES UN `EnemyProjectile`, y la diferencia importa. Aquellos existen para
/// hacer daño, los puede devolver el Desvío y los cuenta la Desviada; este no
/// hace daño, así que devolverlo no significaría nada —¿maldecir a la Grieta?—
/// y meterlo en ese sistema solo habría agregado casos raros a un sistema que
/// hoy funciona.
///
/// SE VE VENIR DESDE LEJOS: va más lento que una flecha enemiga, gira, y va
/// dejando chispas eléctricas moradas. Esquivarlo tiene que ser posible y tiene
/// que ser una decisión; lo que no puede pasar es que te marque algo que no
/// viste salir.
///
/// ====================== Y TAMBIÉN MALDICE ENEMIGOS ======================
///
/// A los goblins que roza los duerme (ver `CursedEnemy.CurseOne`) y SIGUE
/// VOLANDO: solo se deshace al alcanzar al jugador. Es el único camino por el
/// que un enemigo termina con su "Zzz" encima.
///
/// Que atraviese es lo que impide usar a los enemigos de escudo — si la primera
/// fila parara la bola, esquivar sería ponerse detrás de un goblin y la
/// maldición no llegaría nunca. Y deja los dos efectos separados, que es lo que
/// antes estaba mezclado: la maldición del jugador ya no toca a los enemigos, y
/// esta duerme enemigos de paso sin dejar de ir a por el mago.
/// </summary>
public class RiftCurseProjectile : MonoBehaviour
{
    private static readonly Color Purple = new Color(0.72f, 0.38f, 1f);
    private static readonly Color PaleSpark = new Color(0.88f, 0.72f, 1f);

    /// <summary>Qué tan rápido va.
    ///
    /// SUBIÓ DE 4.2 A 6.5. Seguía siendo más lenta que una flecha enemiga, que
    /// es lo que el comentario de la clase pide para que se pueda ver venir —
    /// pero a 4.2 el jugador la esquivaba caminando de costado sin apurarse, y
    /// una amenaza que no obliga a reaccionar deja de leerse como amenaza. A
    /// 6.5 hay que decidir rápido y todavía se ve salir.</summary>
    private const float Speed = 6.5f;

    private const float Lifetime = 7f;

    /// <summary>El radio con el que alcanza algo.
    ///
    /// SUBIÓ DE 0.55 A 0.95, y hacía falta sobre todo por los enemigos: un
    /// goblin es un blanco que se mueve y la bola no lo persigue, así que con
    /// medio radio pasaba de largo rozándolo y no pasaba nada. Contra el
    /// jugador el cambio se nota menos porque el jugador va hacia donde quiere
    /// y la bola le apunta.</summary>
    private const float HitRadius = 0.95f;

    /// <summary>Cuánto dura la maldición que le cae a un enemigo alcanzado.
    ///
    /// Es corta comparada con la del jugador (que puede llegar al minuto)
    /// porque son dos cosas distintas: la del jugador es un estado de la sala,
    /// esta es un golpe. Un enemigo dormido quince segundos sería un enemigo
    /// borrado de la pelea.</summary>
    private static readonly Vector2 EnemyCurseSeconds = new Vector2(3.5f, 6f);

    private Vector2 direction;
    private float life;
    private float sparkTimer;

    private Transform core;
    private SpriteRenderer halo;

    public static void Launch(Vector2 origin, Vector2 target)
    {
        Vector2 delta = target - origin;
        if (delta.sqrMagnitude < 0.0001f) return;

        GameObject obj = new GameObject("MeteoritoDeMaldicion");
        obj.transform.position = new Vector3(origin.x, origin.y, 0f);

        RiftCurseProjectile shot = obj.AddComponent<RiftCurseProjectile>();
        shot.direction = delta.normalized;
        shot.Build();
    }

    private void Build()
    {
        // El halo detrás y la roca adelante, en objetos aparte: el halo late y
        // la roca gira, y cada uno necesita su propia transformación.
        GameObject haloObj = new GameObject("Halo");
        haloObj.transform.SetParent(transform, false);
        haloObj.transform.localScale = Vector3.one * 1.9f;

        halo = haloObj.AddComponent<SpriteRenderer>();
        halo.sprite = MeteorVisualFactory.Ring;
        halo.color = new Color(Purple.r, Purple.g, Purple.b, 0.5f);
        halo.sortingOrder = 44;

        GameObject rockObj = new GameObject("Roca");
        rockObj.transform.SetParent(transform, false);
        core = rockObj.transform;

        SpriteRenderer rock = rockObj.AddComponent<SpriteRenderer>();
        rock.sprite = MeteorVisualFactory.Rock;
        rock.color = Purple;
        rock.sortingOrder = 45;
    }

    private void Update()
    {
        life += Time.deltaTime;
        if (life >= Lifetime)
        {
            Fizzle();
            return;
        }

        transform.position += (Vector3)(direction * Speed * Time.deltaTime);

        if (core != null) core.localRotation = Quaternion.Euler(0f, 0f, life * -220f);

        if (halo != null)
        {
            float pulse = 1.9f + Mathf.Sin(life * 9f) * 0.25f;
            halo.transform.localScale = Vector3.one * pulse;
        }

        // Chispas eléctricas moradas, dos tonos alternados para que la estela
        // titile en vez de ser una línea de color.
        sparkTimer -= Time.deltaTime;
        if (sparkTimer <= 0f)
        {
            sparkTimer = 0.045f;
            ArrowFx.Burst(transform.position, 1, Random.value < 0.5f ? Purple : PaleSpark, 0.1f, 0.35f, 0.45f);
        }

        CheckHit();
    }

    private void CheckHit()
    {
        // ====================== TAMBIÉN LE PEGA A LOS ENEMIGOS ======================
        //
        // Antes esto solo miraba al jugador. Ahora la misma bola, si le pasa
        // cerca a un goblin, lo maldice a ÉL — y ese es el único camino por el
        // que un enemigo termina dormido con su "Zzz".
        //
        // Va ANTES de la comprobación del jugador, pero NO la reemplaza: la
        // bola maldice al goblin que roza y SIGUE VOLANDO. Ver
        // `CheckEnemyHit`.
        CheckEnemyHit();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        if (Vector2.Distance(transform.position, playerObj.transform.position) > HitRadius) return;

        // SI NO HABÍA LUGAR PARA UNA MARCA MÁS, SE DESHACE SIN CANTAR NADA.
        // `Arm` devuelve false cuando la cola de marcas ya está llena (ver
        // `RiftCurse.MaxWaitingMarks`). Sin este camino, el impacto sacaría el
        // cartel de "LA GRIETA TE MARCÓ" y después no pasaría nada — una
        // amenaza que miente una vez deja de dar miedo para siempre.
        //
        // Lo que ya NO devuelve false es tener una maldición puesta: esa marca
        // se forma detrás y se cobra cuando le toque.
        if (RiftCurse.Arm())
        {
            ArrowFx.Burst(transform.position, 26, Purple, 0.14f, 0.7f, 1.6f);

            // Y las Z subiendo del piso. Van JUNTO a las chispas y no en vez
            // de ellas: las chispas dicen "te pegaron" —lo mismo que diria un
            // flechazo— y las Z dicen QUE te pegaron. Ver `SleepZFx`.
            SleepZFx.Burst(transform.position, 5);

            CameraFollow camera = FindObjectOfType<CameraFollow>();
            if (camera != null) camera.Shake(0.22f);
        }
        else
        {
            ArrowFx.Burst(transform.position, 8, Purple, 0.1f, 0.4f, 0.8f);
        }

        Destroy(gameObject);
    }

    /// <summary>¿Hay un enemigo al alcance? Si lo hay, se lo lleva puesto.
    ///
    /// SE BUSCA POR FÍSICA Y NO CON `FindObjectsOfType`. Esto corre por cuadro
    /// mientras la bola vuela: barrer todos los goblins de la escena en cada
    /// uno sería un recorrido entero de la jerarquía por una pregunta que el
    /// motor ya tiene resuelta en su cuadrícula de colisiones.</summary>
    /// <summary>Maldice a los enemigos que roza. NO se detiene en ninguno.
    ///
    /// ====================== ATRAVIESA ENEMIGOS, SOLO MUERE EN EL JUGADOR ======================
    ///
    /// Mi primera versión la destruía con el primer goblin que tocaba, y eso
    /// convertía a los enemigos en un escudo: el jugador aprendía a ponerse
    /// uno delante y la maldición no llegaba nunca. Peor con tres Grietas
    /// disparando a la vez y una sala llena — la bola no pasaba de la primera
    /// fila.
    ///
    /// Ahora sigue de largo. Lo que hace al pasar es dormir a quien roce, así
    /// que una bola bien cruzada puede dejar media fila con "Zzz" y llegar
    /// igual al mago. La única cosa que la detiene es el jugador, que es a
    /// quien la Grieta apuntaba desde el principio.
    ///
    /// Y CADA ENEMIGO SOLO UNA VEZ: `alreadyCursed` evita que, mientras
    /// atraviesa un cuerpo ancho durante varios cuadros, le reinicie el sueño
    /// en cada uno — lo tendría dormido lo que durara la travesía más su
    /// propio reloj.</summary>
    private readonly System.Collections.Generic.HashSet<GoblinAI> alreadyCursed =
        new System.Collections.Generic.HashSet<GoblinAI>();

    private void CheckEnemyHit()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, HitRadius);

        for (int i = 0; i < hits.Length; i++)
        {
            GoblinAI goblin = hits[i].GetComponentInParent<GoblinAI>();
            if (goblin == null) continue;

            if (!alreadyCursed.Add(goblin)) continue;

            // `CurseOne` ya se niega solo con los aliados convertidos, los que
            // se están amansando, los congelados y los atrapados por el vórtice
            // (ver `CursedEnemy.CanBeCursed`): no es inmunidad, es no pisarle
            // el estado a quien ya lo tiene.
            if (!CursedEnemy.CurseOne(goblin, Random.Range(EnemyCurseSeconds.x, EnemyCurseSeconds.y)))
            {
                continue;
            }

            // Un chispazo chico y sigue viaje. Grande sería el de "acá terminó
            // la bola", y no terminó.
            ArrowFx.Burst(goblin.transform.position, 12, Purple, 0.11f, 0.5f, 0.7f);
        }
    }

    private void Fizzle()
    {
        ArrowFx.Burst(transform.position, 6, Purple, 0.09f, 0.4f, 0.7f);
        Destroy(gameObject);
    }
}
