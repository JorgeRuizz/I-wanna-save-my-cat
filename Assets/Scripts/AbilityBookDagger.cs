using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La daga del minijuego: sigue al ratón dentro de la página y, con el clic
/// derecho, golpea el Centro de Energía.
///
/// ======================= EL PROBLEMA DIFÍCIL: APUNTAR =======================
///
/// El minijuego NO se dibuja donde está. Vive a 5000 unidades, lo filma una
/// cámara aparte y la película entra al libro como una textura estirada dentro
/// de un `RawImage` (ver `AbilityBookMiniCamera`). O sea que
/// `Camera.main.ScreenToWorldPoint` —lo que usan la daga y el arco del mago
/// (ver `PlayerMelee`)— devuelve acá un punto del mapa de verdad, que no tiene
/// NADA que ver con dónde está el ratón sobre el minijuego.
///
/// La conversión correcta son tres pasos, y cada uno deshace una capa:
///
///   1. **Pantalla → rectángulo del viewport.** Lo resuelve
///      `RectTransformUtility.ScreenPointToLocalPointInRectangle`, que ya sabe
///      de Canvas, escalas y modos de render. Hacerlo a mano sería reimplantar
///      el sistema de UI de Unity con peores resultados.
///   2. **Rectángulo → coordenada de 0 a 1.** Y acá sale gratis saber si el
///      ratón está AFUERA de la zona jugable: si se va de ese rango, no está
///      sobre el minijuego. Es lo que apaga la daga cuando el ratón se va a
///      leer las instrucciones.
///   3. **0 a 1 → mundo del minijuego**, que depende de dónde esté mirando la
///      cámara chica y de cuánto abarca. Lo hace ella misma
///      (`AbilityBookMiniCamera.UvToWorld`), porque es la única que sabe su
///      propio encuadre.
///
/// SE GOLPEA DESDE DONDE ESTÁ EL CURSOR HACIA LA BOLA. El empujón va en la
/// dirección cursor → bola, no al revés: para mandar el Centro a la derecha
/// hay que pararse a su izquierda y golpear. Es lo que se pidió, y además es
/// lo que hace la daga: uno empuja lo que tiene delante.
///
/// Y HAY ALCANCE. Si el cursor está lejos de la bola, la daga se ve apagada y
/// el golpe no sale. Sin alcance, apuntar sería gratis desde cualquier lado y
/// el minijuego se reduciría a hacer clic en la dirección correcta; con
/// alcance, hay que acompañar la bola con el cursor, que es la mitad de la
/// destreza.
/// </summary>
public class AbilityBookDagger : MonoBehaviour
{
    /// <summary>A qué distancia de la bola llega el golpe, en casillas. Poco
    /// más de dos: alcanza para rodearla y elegir el ángulo con comodidad, y
    /// no tanto como para pegarle desde la otra punta de la pantalla.</summary>
    private const float Reach = 2.3f;

    /// <summary>Entre golpe y golpe.
    ///
    /// MÁS CORTO QUE LO QUE TARDA LA BOLA EN FRENAR (0.22 contra 0.69), y eso
    /// es deliberado: se puede golpear una bola que TODAVÍA se está moviendo.
    /// Con la espera más larga que el deslizamiento, el jugador se pasaba medio
    /// segundo de cada golpe mirando — y el desafío pasaba a ser aguantar la
    /// espera en vez de apuntar.
    ///
    /// No es cero porque mantener apretado el clic sería un chorro continuo de
    /// empujones, y ahí la inercia dejaría de importar.</summary>
    private const float Cooldown = 0.22f;

    private static readonly Color Ready = new Color(1f, 1f, 1f, 1f);
    private static readonly Color TooFar = new Color(0.65f, 0.7f, 0.8f, 0.45f);

    private AbilityBookMiniCamera view;
    private RectTransform viewport;
    private Camera canvasCamera;
    private AbilityBookBall ball;
    private System.Action<Vector2> onHit;

    private SpriteRenderer art;

    /// <summary>La linea de puntitos que muestra el tiro (ver
    /// `MiniGameAimGuide`). Puede ser null: solo el minijuego 1 la usa, y los
    /// demas siguen apuntando igual que siempre.</summary>
    private MiniGameAimGuide guide;

    public void SetAimGuide(MiniGameAimGuide value)
    {
        guide = value;
    }
    private float cooldown;

    public static AbilityBookDagger Create(AbilityBookMiniCamera view, RectTransform viewport,
        AbilityBookBall ball, Transform parent, System.Action<Vector2> onHit = null, Sprite blade = null)
    {
        GameObject obj = new GameObject("DagaDelMinijuego");
        obj.transform.SetParent(parent, true);

        AbilityBookDagger dagger = obj.AddComponent<AbilityBookDagger>();
        dagger.view = view;
        dagger.viewport = viewport;
        dagger.ball = ball;
        dagger.onHit = onHit;
        dagger.Build(blade);

        return dagger;
    }

    private void Build(Sprite blade)
    {
        art = gameObject.AddComponent<SpriteRenderer>();

        // Los demás libros conservan el arma original.
        art.sprite = blade != null ? blade : ThrowingDaggersAbility.DaggerSprite;
        art.sortingOrder = 8;

        transform.localScale = Vector3.one * 0.9f;

        // El Canvas de este juego es Screen Space - Camera, así que la
        // conversión de pantalla a rectángulo necesita SU cámara. Con un
        // Canvas en Screen Space - Overlay habría que pasar null, y pasarle
        // una cámara a un Overlay devuelve coordenadas corridas.
        Canvas canvas = viewport != null ? viewport.GetComponentInParent<Canvas>() : null;
        canvasCamera = canvas != null ? canvas.worldCamera : null;

        Hide();
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            Hide();
            if (guide != null) guide.Hide();
            return;
        }

        if (cooldown > 0f) cooldown -= BalanceMiniGame.ChallengeDeltaTime;

        if (view == null || viewport == null || ball == null)
        {
            Hide();
            return;
        }

        Vector2 world;
        if (!TryGetMouseWorld(out world))
        {
            // El ratón se fue de la página. La daga desaparece: dejarla clavada
            // en el último sitio haría creer que todavía se puede golpear ahí.
            Hide();
            if (guide != null) guide.Hide();
            return;
        }

        Vector2 toBall = (Vector2)ball.transform.position - world;
        float distance = toBall.magnitude;

        Show(world, toBall);

        bool inReach = distance <= Reach && distance > 0.05f;
        art.color = inReach && cooldown <= 0f ? Ready : TooFar;

        // LA GUIA SE VE EXACTAMENTE CUANDO EL GOLPE ES POSIBLE, ni antes ni
        // despues: fuera de alcance o enfriando, la daga ya se pinta de otro
        // color para decir "ahora no", y una trayectoria dibujada en ese
        // momento prometeria un golpe que no va a salir.
        if (guide != null)
        {
            if (inReach && cooldown <= 0f) guide.Show(toBall / distance);
            else guide.Hide();
        }

        if (!inReach || cooldown > 0f) return;
        // ====================== GOLPEAR CON EL DEDO ======================
        //
        // En la computadora sigue siendo el clic derecho. En el celular no hay
        // clic derecho, asi que el golpe es UN TOQUE sobre la pagina: el mismo
        // dedo que ya esta apuntando, que es como se juega en una pantalla.
        //
        // Y por eso la pagina del libro esta marcada como `ClickThroughMarker`
        // (ver `AbilityBookWindow`): sin eso `PlayerPointer` descartaria el
        // dedo por caer sobre interfaz, y no habria con que golpear. No hay
        // riesgo de que ademas dispare el arco del mago: con un minijuego
        // abierto `PlayerAttack` esta frenado por `PlayerInputLock`.
        bool tapped = InputMode.IsTouch && tapHits && PlayerPointer.PressedThisFrame;
        if (!Input.GetMouseButtonDown(1) && !tapped) return;

        cooldown = Cooldown;
        Vector2 hitDirection = toBall / distance;
        ball.Hit(hitDirection);
        if (onHit != null) onHit(hitDirection);

        // El tajo: la daga salta hacia la bola. Es lo único que le dice al
        // jugador que el golpe SALIÓ, porque la bola puede estar contra una
        // pared y no moverse.
        transform.position = Vector2.Lerp(world, ball.transform.position, 0.35f);
    }

    /// <summary>El ratón, en coordenadas del mundo del minijuego. False si no
    /// está sobre la zona jugable — ver los tres pasos del comentario de la
    /// clase.
    ///
    /// PUBLICO porque el arco de la flecha de luz necesita exactamente lo
    /// mismo (ver `BalanceMiniGame.LightArrowRoutine`), y la conversión de
    /// pantalla a mundo del minijuego es de las cosas que NO se pueden tener
    /// escritas dos veces: son tres pasos encadenados y el día que uno cambie,
    /// la copia apunta a otro lado.</summary>
    private bool tapHits = true;

    /// <summary>Si un toque cuenta como golpe de daga.
    ///
    /// Se apaga mientras el minijuego pone al jugador a APUNTAR otra cosa —
    /// hoy el arco de luz de `BalanceMiniGame`, que se tira con el mismo
    /// toque. Con los dos escuchando, un solo toque golpearia la bola Y
    /// soltaria la flecha.</summary>
    public void SetTapHits(bool enabled)
    {
        tapHits = enabled;
    }

    public bool TryGetMouseWorld(out Vector2 world)
    {
        // La cuenta vive en la cámara, que es la única que sabe su encuadre
        // (ver `AbilityBookMiniCamera.TryPointerWorld`). Acá quedó el
        // llamado nomás, para que La torre de los números pueda apuntar con
        // la misma conversión en vez de copiarla.
        world = Vector2.zero;

        return view != null && view.TryPointerWorld(viewport, canvasCamera, out world);
    }

    private void Show(Vector2 at, Vector2 towardBall)
    {
        art.enabled = true;
        transform.position = at;

        if (towardBall.sqrMagnitude < 0.0001f) return;

        // La punta mira a la bola. El sprite está dibujado apuntando hacia
        // ARRIBA (ver `ThrowingDaggersAbility`), así que se le restan 90° para
        // que el ángulo del vector coincida con la punta.
        float angle = Mathf.Atan2(towardBall.y, towardBall.x) * Mathf.Rad2Deg - 90f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    private void OnDestroy()
    {
        // La guia cuelga del mapa y no de la daga, asi que no se va sola con
        // ella: se la lleva el minijuego al cerrarse. Lo unico que hace falta
        // es que deje de dibujar.
        if (guide != null) guide.Hide();
    }

    private void Hide()
    {
        if (art != null) art.enabled = false;
    }
}
