using System.Collections;
using UnityEngine;

/// <summary>
/// La llegada al techo: el jugador baja de las nubes en paracaídas y el
/// gato que lo acompaña desciende con sus alas.
///
/// NO ES EL GATO DEL JUGADOR. El del jugador es el rehén: está encerrado en el
/// fondo de la torre, y llegar hasta él es la misión entera. Este es el gato
/// que consiguió salir de ahí y volvió a buscarlo — ver el comentario de
/// `RooftopTutorial.CatName`, donde está la razón completa.
///
/// LA CÁMARA LOS SIGUE DESDE ARRIBA. Arranca pegada a ellos, bien por encima del
/// techo, y baja con ellos hasta el aterrizaje. Antes empezaba encuadrando el
/// techo, así que lo primero que el jugador veía era el destino y no el viaje:
/// la caída pasaba a ser una animación encima de un escenario ya presentado, en
/// vez de la llegada a un lugar que todavía no conoce.
///
/// Para que eso sea posible hay que ensanchar los límites de la cámara durante
/// la caída y devolverlos al aterrizar — si no, el clamp del techo la frena
/// abajo y los dos caen desde fuera de cuadro.
///
/// POR QUÉ ES TAN BARATO. No hay física: los dos bajan interpolados desde arriba
/// de la pantalla hasta el piso, con sus respectivos efectos. A esta escala
/// de píxeles eso es indistinguible de una caída "de verdad", y una caída con
/// rigidbody traería todo lo que un rigidbody trae — rebotes, colisiones con el
/// borde del techo, el jugador pudiendo moverse a mitad de vuelo.
/// </summary>
public static class RooftopArrival
{
    private const float FallDuration = 3.1f;
    private const float FallHeight = 13f;
    private const float SwayAmplitude = 0.7f;
    private const float SwaySpeed = 1.6f;

    /// <summary>Un orden por encima del jugador: el paracaídas va atado arriba
    /// de quien cuelga de él.</summary>
    private const int CanopySortingOrder = 7;

    /// <summary>Tamaño del paracaídas, en unidades de mundo.
    ///
    /// SE FIJA EN MUNDO Y NO SE HEREDA DEL DUEÑO, que es el bug que lo hacía
    /// gigante: el paracaídas colgaba del jugador como hijo, y el jugador tiene
    /// escala 2 en la escena, así que el dibujo salía al doble sin que nadie lo
    /// hubiera pedido. Ahora es un objeto suelto que se coloca encima cada
    /// cuadro, con su propio tamaño.</summary>
    private const float PlayerCanopyScale = 1.3f;

    /// <summary>Nombre del hijo del jugador que hace de sombra en el piso.</summary>
    private const string PlayerShadowName = "Shadow";

    /// <summary>De qué tamaño se ve la sombra cuando el jugador está en lo más
    /// alto, como fracción de su tamaño normal. Chica y lejos = alto.</summary>
    private const float ShadowMinScale = 0.35f;

    /// <summary>A qué altura, sobre el centro de quien cuelga, se pone el arnés
    /// del paracaídas. El sprite tiene el pivote justo ahí (ver
    /// `ParachuteSpriteFactory`), así que esto es literalmente "dónde se
    /// engancha".</summary>
    private const float PlayerHarnessHeight = 0.7f;
    private const float CatLandingDuration = 0.45f;
    private const float CatProgressAtPlayerLanding = 0.88f;

    // ====================== COLGADO DEL PARACAIDAS NO SE DISPARA ======================
    //
    // Pedido: "en tutorial no poder disparar flechas mientras player viene
    // cayendo al piso, solo dagazos".
    //
    // Y tiene sentido de escena: el jugador baja colgado de un arnes, con las
    // dos manos ocupadas. Tensar un arco ahi no se puede, pero una pataleta
    // con la daga si — por eso se bloquean las flechas y no el cuerpo a
    // cuerpo.
    //
    // Lo pregunta `PlayerAttack`, que ya tiene UN solo lugar donde decide si
    // se puede apuntar. Se suma ahi y no en un segundo candado nuevo.
    private static bool falling;

    /// <summary>Si el jugador viene bajando en paracaidas.
    ///
    /// SE APAGA SOLO AL SALIR DEL TUTORIAL. Esto es una clase estatica: si la
    /// corrutina se cortara a mitad de la caida —una recarga de escena, por
    /// ejemplo— la bandera se quedaria prendida y el jugador no podria volver
    /// a disparar en toda la partida. Colgarla ademas del tutorial hace que
    /// ese caso se arregle solo.</summary>
    public static bool IsFalling => falling && TutorialLevel.IsActive;

    public static IEnumerator Play(Transform player, Vector2 landingPoint)
    {
        if (player == null) yield break;

        falling = true;

        Vector2 catLanding = landingPoint + Vector2.right * 1.6f;

        // EL JUGADOR SUBE AL CIELO ANTES QUE NADA, y esto tiene que pasar antes
        // de tocar la camara. El generador lo dejo parado en el centro del
        // techo; si la camara se fijara a el ahi, se plantaria encuadrando el
        // techo y el "snap" no serviria de nada — justo lo que se queria evitar.
        player.position = new Vector3(landingPoint.x, landingPoint.y + FallHeight, player.position.z);

        GameObject cat = SpawnFallingCat(catLanding + Vector2.up * FallHeight);

        GameObject playerCanopy = SpawnCanopy(PlayerCanopyScale);

        // LA SOMBRA DEL JUGADOR SE QUEDA EN EL PISO.
        //
        // Es hija del jugador, así que durante la caída lo acompañaba a trece
        // metros de altura: una sombra flotando justo debajo de alguien que está
        // en el aire, que es lo contrario de lo que una sombra significa.
        //
        // Lo correcto es que se quede en el punto de aterrizaje y que el jugador
        // BAJE HACIA ELLA. En pantalla eso se ve como la sombra apareciendo
        // abajo y el hueco entre los dos cerrándose hasta que se juntan al
        // tocar el piso — que es exactamente lo que pasa en la realidad y lo que
        // le dice al jugador dónde va a caer antes de caer.
        Transform playerShadow = player.Find(PlayerShadowName);

        Vector3 shadowLocalPosition = Vector3.zero;
        Vector3 shadowLocalScale = Vector3.one;
        Vector2 shadowGroundPoint = landingPoint;

        if (playerShadow != null)
        {
            shadowLocalPosition = playerShadow.localPosition;
            shadowLocalScale = playerShadow.localScale;

            // El punto exacto del piso donde va la sombra sale de su propio
            // desplazamiento local, convertido a mundo: así queda donde
            // quedaría normalmente con el jugador parado ahí, sin tener que
            // repetir el número a mano.
            shadowGroundPoint = landingPoint + new Vector2(
                shadowLocalPosition.x * player.lossyScale.x,
                shadowLocalPosition.y * player.lossyScale.y);
        }

        CameraFollow camera = Object.FindObjectOfType<CameraFollow>();
        Vector2 savedMin = Vector2.zero;
        Vector2 savedMax = Vector2.zero;

        if (camera != null)
        {
            camera.GetBounds(out savedMin, out savedMax);

            // Los límites se estiran hacia ARRIBA lo que dure la caída. Sin
            // esto, el clamp del techo deja la cámara abajo y los dos entran a
            // cuadro recién en el último metro.
            camera.SetBounds(savedMin, new Vector2(savedMax.x, savedMax.y + FallHeight + 4f));
            camera.SnapToTarget();
        }

        // Fases distintas para que no se bamboleen en espejo, que se ve
        // mecánico. El gato además baja un poco más despacio: es más liviano, y
        // llegar segundo le da al jugador el primer plano del aterrizaje.
        float playerPhase = 0f;
        float catPhase = 1.9f;

        float elapsed = 0f;

        while (elapsed < FallDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / FallDuration);

            PlaceFalling(player, landingPoint, t, playerPhase);
            if (cat != null) PlaceFalling(cat.transform, catLanding, t * CatProgressAtPlayerLanding, catPhase);

            PlaceCanopy(playerCanopy, player, PlayerHarnessHeight);

            PlaceGroundShadow(playerShadow, player, shadowGroundPoint, shadowLocalPosition, shadowLocalScale, t);

            yield return null;
        }

        player.position = new Vector3(landingPoint.x, landingPoint.y, player.position.z);

        // La sombra vuelve a colgar del jugador como siempre. A partir de acá
        // ya coinciden, así que el cambio no se nota.
        if (playerShadow != null)
        {
            playerShadow.localPosition = shadowLocalPosition;
            playerShadow.localScale = shadowLocalScale;
        }

        // El paracaídas se suelta al tocar el piso, no se desvanece: el tirón
        // hacia arriba es lo que hace leer el aterrizaje como un aterrizaje.
        if (playerCanopy != null) ReleaseCanopy(playerCanopy);

        // Y SE DESBLOQUEA EL ARCO ACA, con el jugador ya en el piso. Lo que
        // sigue es la caida del GATO, que tarda otro tanto: esperar a que
        // termine seria dejar al jugador plantado sin poder disparar mirando
        // bajar a otro.
        falling = false;

        elapsed = 0f;
        while (elapsed < CatLandingDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Lerp(CatProgressAtPlayerLanding, 1f, elapsed / CatLandingDuration);
            if (cat != null) PlaceFalling(cat.transform, catLanding, t, catPhase);
            yield return null;
        }

        if (cat != null) cat.transform.position = new Vector3(catLanding.x, catLanding.y, 0f);

        ArrowFx.Burst(landingPoint, 12, new Color(0.8f, 0.8f, 0.85f), 0.12f, 0.35f, 0.5f);

        // Los límites vuelven a los del techo. La cámara desciende sola hasta
        // su encuadre normal, que además se lee como "llegamos".
        if (camera != null) camera.SetBounds(savedMin, savedMax);

        yield return new WaitForSeconds(0.35f);

        // El gato de la caída se destruye ACÁ, y el tutorial pone en su lugar al
        // `TutorialCat` que lo acompaña el resto del nivel. Son dos objetos
        // distintos a propósito: este solo sabe caer en línea recta y el otro
        // solo sabe flotar al lado del jugador — pero si este no se fuera,
        // quedarían los dos gatos en pantalla.
        if (cat != null) Object.Destroy(cat);
    }

    /// <summary>Clava la sombra en el piso y la agranda a medida que el jugador
    /// se le acerca.
    ///
    /// EL TAMAÑO ES LA SEGUNDA MITAD DEL EFECTO. Con la sombra quieta pero
    /// siempre del mismo tamaño, lo único que diría es "vas a caer acá". Al
    /// crecer de un tercio a su tamaño normal cuenta además CUÁNTO FALTA, que es
    /// lo que convierte la caída en algo que se puede leer en vez de una espera.
    ///
    /// La escala se toca en LOCAL (la sombra sigue siendo hija del jugador) pero
    /// la posición en MUNDO, que es lo que la desengancha del vuelo.</summary>
    private static void PlaceGroundShadow(Transform shadow, Transform player, Vector2 groundPoint,
        Vector3 localOffset, Vector3 fullScale, float t)
    {
        if (shadow == null) return;

        // LA X SIGUE AL JUGADOR, LA Y SE QUEDA EN EL PISO. Esa es la proyeccion
        // correcta y no un detalle: el jugador se bambolea de lado mientras baja
        // (ver `PlaceFalling`), y una sombra clavada tambien en X se quedaria
        // atras del bamboleo, que se veria como si la sombra fuera de otra cosa.
        float x = player.position.x + localOffset.x * player.lossyScale.x;

        shadow.position = new Vector3(x, groundPoint.y, shadow.position.z);
        shadow.localScale = fullScale * Mathf.Lerp(ShadowMinScale, 1f, t);
    }

    private static void PlaceFalling(Transform target, Vector2 landing, float t, float phase)
    {
        float y = Mathf.Lerp(landing.y + FallHeight, landing.y, t);

        // El bamboleo se apaga cerca del piso: una cosa que aterriza no sigue
        // oscilando, y sin esto el último cuadro de la caída daba un saltito
        // lateral justo al tocar.
        float sway = Mathf.Sin(Time.time * SwaySpeed + phase) * SwayAmplitude * (1f - t);

        target.position = new Vector3(landing.x + sway, y, target.position.z);
    }

    /// <summary>El gato que cae al lado del jugador. Es puro adorno: no tiene
    /// vida, ni collider, ni nada que lo haga interactuable — habla por
    /// diálogos, y un gato al que se le puede pegar durante el tutorial sería
    /// una invitación a averiguar qué pasa si le pegas.</summary>
    private static GameObject SpawnFallingCat(Vector2 position)
    {
        GameObject obj = new GameObject("GatoCayendo");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();

        // El gato guía: negro con el borde dorado, el mismo que lo acompaña
        // después (ver `CatSpriteFactory.PlayerCat`). El dibujo se queda como
        // estaba a propósito — lo que cambió con el lore nuevo es QUIÉN es este
        // gato, no cómo se ve: sigue siendo el gato amable que abre el juego.
        // El del jugador es el que está preso abajo.
        renderer.sprite = CatSpriteFactory.PlayerCat;
        renderer.sortingOrder = 5;
        CatElectricWings.Attach(obj.transform, renderer);

        return obj;
    }

    private static GameObject SpawnCanopy(float scale)
    {
        GameObject obj = new GameObject("Paracaidas");
        obj.transform.localScale = Vector3.one * scale;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = ParachuteSpriteFactory.Canopy;
        renderer.sortingOrder = CanopySortingOrder;

        return obj;
    }

    /// <summary>Pone el arnés del paracaídas sobre la cabeza de quien cuelga.
    ///
    /// Se coloca cada cuadro en vez de colgarlo como hijo, y eso resuelve los
    /// dos problemas que tenía: no hereda la escala del dueño (el jugador tiene
    /// escala 2, y el paracaídas salía al doble) ni su rotación.</summary>
    private static void PlaceCanopy(GameObject canopy, Transform owner, float harnessHeight)
    {
        if (canopy == null || owner == null) return;

        canopy.transform.position = new Vector3(
            owner.position.x,
            owner.position.y + harnessHeight,
            owner.position.z);
    }

    /// <summary>Lo suelta: se va volando hacia arriba mientras se desvanece.</summary>
    private static void ReleaseCanopy(GameObject canopy)
    {
        canopy.AddComponent<DriftAway>();
    }

    /// <summary>Lo que hace que un paracaídas suelto se vaya en vez de quedarse
    /// clavado en el aire.</summary>
    private class DriftAway : MonoBehaviour
    {
        private const float Life = 1.4f;

        private SpriteRenderer spriteRenderer;
        private float remaining = Life;
        private Vector2 drift;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            drift = new Vector2(Random.Range(-1.1f, 1.1f), Random.Range(1.6f, 2.4f));
        }

        private void Update()
        {
            remaining -= Time.deltaTime;

            if (remaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(drift * Time.deltaTime);
            transform.Rotate(0f, 0f, 40f * Time.deltaTime);

            if (spriteRenderer != null)
            {
                Color color = spriteRenderer.color;
                color.a = remaining / Life;
                spriteRenderer.color = color;
            }
        }
    }
}
