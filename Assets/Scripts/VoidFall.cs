using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Si el jugador se para sobre el vacío de afuera del mapa, se cae — y la
/// caída lo devuelve al piso, adentro de la pelea. Ver `PLAN.md` 8.3.
///
/// POR QUÉ HACE FALTA PROGRAMARLO. Hoy el jugador se puede quedar parado sobre
/// la nada del exterior sin que pase absolutamente nada, y eso no es un detalle
/// cosmético: **es la salida del estado de pared**. La alerta de bug le promete
/// al jugador, con todas las letras, que para volver abajo alcanza con saltar
/// al vacío. Sin esto esa promesa es mentira y el único modo de salir sería la
/// tecla R.
///
/// NO ES UNA MUERTE, y la diferencia es todo. Caerse de la pared es **elegir
/// volver a la pelea**, no perder: es el movimiento con el que el jugador
/// cambia la seguridad de arriba por poder hacer algo abajo. Si costara una
/// vida, nadie lo haría nunca y el estado de pared se volvería una trampa de la
/// que conviene no salir.
///
/// Tampoco devuelve al jugador al borde más cercano sino **hacia adentro**: ver
/// `FindLandingSpot`. Devolverlo al borde lo dejaría a un paso de volver a
/// caerse, haciendo un pozo del que cuesta salir.
/// </summary>
public class VoidFall : MonoBehaviour
{
    /// <summary>Cuánto aguanta sobre el vacío antes de empezar a caer.
    ///
    /// Corto pero no cero: cruzar una esquina diagonal pasa un cuadro por una
    /// celda vacía, y caerse por eso se leería como que el juego te castiga por
    /// caminar.</summary>
    private const float Grace = 0.35f;

    private const float FallDuration = 0.85f;

    /// <summary>A cuántas celdas hacia adentro se busca piso donde devolverlo.</summary>
    private const int LandingSearchRadius = 10;

    private Tilemap wallsTilemap;
    private Tilemap floorTilemap;
    private Tilemap holesTilemap;
    private Tilemap[] obstacleTilemaps;

    private PlayerController controller;
    private Rigidbody2D body;

    private float overVoidTimer;
    private bool falling;

    /// <summary>La tecla con la que el jugador se tira al vacio a proposito.
    ///
    /// POR QUE HIZO FALTA, y es un error de diseno mio que solo se ve jugando.
    /// La idea era que la salida del estado de pared fuera CAMINAR hasta el
    /// vacio y caerse. El problema: el relleno de pared del mapa se dibuja con
    /// un tile plano de color `voidBlue` —un azul casi negro— y el vacio de
    /// verdad, el de afuera del mapa, se ve EXACTAMENTE IGUAL. O sea que el
    /// jugador miraba dos cosas identicas de las que una lo sostiene y la otra
    /// no, sin ninguna forma de distinguirlas.
    ///
    /// Caminar buscando el borde a ciegas no es una mecanica, es adivinar. Y el
    /// texto de la alerta ya prometia la salida con las palabras justas:
    /// *saltar al vacio CON FE*. Esto es eso, literal — se salta sin ver
    /// adonde, y el juego te deja abajo sano y salvo.</summary>
    private const KeyCode JumpKey = KeyCode.Space;

    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<VoidFall>() != null) return;

        player.AddComponent<VoidFall>();
    }

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        body = GetComponent<Rigidbody2D>();

        GameObject walls = GameObject.Find("Tilemap");
        GameObject objects = GameObject.Find("Objects");
        GameObject holes = GameObject.Find("Tilemap - Holes");
        GameObject floor = GameObject.Find("Objects2");

        wallsTilemap = walls != null ? walls.GetComponent<Tilemap>() : null;
        floorTilemap = floor != null ? floor.GetComponent<Tilemap>() : null;
        holesTilemap = holes != null ? holes.GetComponent<Tilemap>() : null;

        obstacleTilemaps = new[]
        {
            wallsTilemap,
            objects != null ? objects.GetComponent<Tilemap>() : null,
            holes != null ? holes.GetComponent<Tilemap>() : null,
        };
    }

    private void Update()
    {
        if (falling || wallsTilemap == null) return;

        // En el tutorial no: ver el mismo comentario en `WallWalkState`.
        if (TutorialLevel.IsActive) return;

        // El salto a voluntad: solo desde la pared, que es el unico lugar
        // donde hace falta una salida. En el piso normal la barra espaciadora
        // no hace nada, como siempre.
        if (!SaveSlotPanel.IsNamingRun && WallWalkState.IsActive && Input.GetKeyDown(JumpKey))
        {
            StartCoroutine(Fall());
            return;
        }

        if (!IsOverVoid(transform.position))
        {
            overVoidTimer = 0f;
            return;
        }

        overVoidTimer += Time.deltaTime;

        if (overVoidTimer >= Grace) StartCoroutine(Fall());
    }

    /// <summary>El vacío es donde no hay NADA: ni pared ni piso.
    ///
    /// Las dos preguntas hacen falta. Solo "no hay piso" incluiría a las
    /// paredes, y el jugador adentro de la pared se caería al instante — justo
    /// el estado que esto tiene que dejar existir. Solo "no hay pared"
    /// incluiría el piso entero.</summary>
    private bool IsOverVoid(Vector2 world)
    {
        Vector3Int cell = wallsTilemap.WorldToCell(world);

        // Pared no es vacio — y esto es lo que deja existir al estado de
        // pared en vez de tirar al jugador apenas entra en el.
        if (wallsTilemap.HasTile(cell)) return false;

        // Piso tampoco, obviamente.
        if (floorTilemap != null && floorTilemap.HasTile(cell)) return false;

        // Y UN HUECO TAMPOCO, aunque se le parezca mucho: un hueco no tiene
        // tile de piso (se lo borra `PaintHole` justamente para que se vea el
        // agujero), asi que sin esta pregunta cada pozo del mapa contaria como
        // vacio exterior. Caerse por un hueco es otra cosa y ya la cuenta
        // `HoleFallHazard`: ahi se cae ADENTRO de la torre, no afuera de ella.
        if (holesTilemap != null && holesTilemap.HasTile(cell)) return false;

        return true;
    }

    private IEnumerator Fall()
    {
        falling = true;

        Vector3 startScale = transform.localScale;
        Vector2 start = transform.position;
        Vector2 landing = FindLandingSpot(start);

        if (controller != null) controller.enabled = false;
        if (body != null) body.velocity = Vector2.zero;

        ArrowFx.Burst(start, 12, new Color(0.45f, 0.5f, 0.65f), 0.14f, 0.5f, 0.5f);

        // Se encoge en vez de bajar en Y: es un juego visto desde arriba, y
        // algo que se aleja de la cámara se achica. Mismo criterio que la
        // caída a los pozos de lava y la del final del tutorial.
        float elapsed = 0f;

        while (elapsed < FallDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / FallDuration);

            transform.localScale = startScale * (1f - t);
            transform.Rotate(0f, 0f, 150f * Time.deltaTime);

            yield return null;
        }

        transform.position = landing;
        transform.rotation = Quaternion.identity;

        // Vuelve creciendo, que es la mitad de lo que hace que se lea como
        // "reaparecí" y no como "me teletransporté".
        elapsed = 0f;

        while (elapsed < 0.3f)
        {
            elapsed += Time.deltaTime;
            transform.localScale = startScale * Mathf.Clamp01(elapsed / 0.3f);

            yield return null;
        }

        transform.localScale = startScale;

        if (controller != null) controller.enabled = true;

        ArrowFx.Burst(landing, 16, new Color(0.6f, 0.68f, 0.85f), 0.15f, 0.45f, 0.6f);

        overVoidTimer = 0f;
        falling = false;
    }

    /// <summary>Dónde reaparece. Pegado al jugador pero HACIA ADENTRO del mapa.
    ///
    /// `FindNearestWalkable` devolvería el borde más cercano, y desde el borde
    /// el jugador queda a un paso de volver a caerse. Se busca a partir de un
    /// punto corrido hacia el centro del mapa para que caiga con piso
    /// alrededor.</summary>
    private Vector2 FindLandingSpot(Vector2 from)
    {
        Vector2 inward = from;

        if (floorTilemap != null)
        {
            Bounds bounds = floorTilemap.localBounds;
            Vector2 center = floorTilemap.transform.TransformPoint(bounds.center);

            inward = Vector2.MoveTowards(from, center, 2.5f);
        }

        return GridPathfinder.FindNearestWalkable(inward, obstacleTilemaps, LandingSearchRadius);
    }
}
