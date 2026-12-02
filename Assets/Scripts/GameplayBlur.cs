using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Desenfoca el gameplay del fondo mientras hay un libro o una apuesta abiertos.
///
/// ====================== EL DESENFOQUE ES UNA COPIA CHICA ESTIRADA ======================
///
/// No hay shader nuevo ni post-procesado. Una segunda cámara copia lo que ve
/// la principal y lo dibuja en una textura DIMINUTA (160 píxeles de alto
/// contra los 720 de la pantalla); esa textura se muestra estirada a pantalla
/// completa con filtrado bilineal, y estirar bilinealmente algo de un quinto
/// de resolución ES un desenfoque — el mismo truco que usa medio mundo para
/// un "frosted glass" barato.
///
/// Se eligió así y no con un shader de blur por dos motivos. Uno: el proyecto
/// dibuja TODO por código y con piezas de Unity a secas, y un shader nuevo es
/// una pieza más que mantener. Dos: el costo es ridículo — una cámara
/// renderizando a 284x160 no se nota ni en el peor cuadro.
///
/// ====================== POR QUÉ UNA CÁMARA APARTE Y NO LA PRINCIPAL ======================
///
/// Lo más corto habría sido mandarle `targetTexture` a `Camera.main` y mostrar
/// esa textura. Y habría roto medio juego: con una cámara apuntando a una
/// textura cambian su `pixelRect` y su viewport, y de ahí salen
/// `ScreenToWorldPoint` y `WorldToViewportPoint` — o sea el apuntado del arco,
/// la daga, el ratón sobre el mundo y el recorte de los meteoritos. El encargo
/// pide expresamente no interferir con las cámaras ni con los controles.
///
/// Con una cámara aparte, la principal no se entera de nada. Lo único que pasa
/// es que arriba suyo se dibuja una imagen.
///
/// ====================== LA INTERFAZ NO SE DESENFOCA ======================
///
/// El Canvas de esta escena es Screen Space - Camera, así que lo dibuja una
/// cámara — y una copia de esa cámara se habría llevado puesta también la
/// interfaz, incluido el propio libro. Por eso la cámara del desenfoque quita
/// la capa de UI de su `cullingMask`: copia el mundo y nada más.
///
/// Y LA CÁMARA DEL MINIJUEGO QUEDA NÍTIDA SOLA, sin ninguna excepción escrita.
/// Vive a 5000 unidades de distancia (`AbilityBookMiniMap.Origin`) filmando su
/// propio tablero a su propia textura, así que la cámara del desenfoque nunca
/// la ve; y su imagen se dibuja DENTRO del libro, o sea por encima de esta.
/// Es la ventaja de que el minijuego ya viviera aparte.
/// </summary>
public class GameplayBlur : MonoBehaviour
{
    /// <summary>Alto de la textura de la copia, en píxeles.
    ///
    /// 160 CONTRA LOS 720 DE LA PANTALLA. Es el único mando del desenfoque:
    /// cuanto más chico, más borroso. Más abajo de 100 el fondo deja de
    /// leerse como "el juego" y pasa a ser manchas de color —y el encargo
    /// quiere quitarle protagonismo, no esconderlo, porque atrás te siguen
    /// mordiendo—; más arriba de 240 casi no se nota.</summary>
    private const int CaptureHeight = 160;

    /// <summary>La capa de la interfaz, que la copia NO mira.</summary>
    private const int UiLayer = 5;

    private static GameplayBlur current;

    private Camera source;
    private Camera copy;
    private RenderTexture texture;
    private RawImage screen;

    /// <summary>Pone el desenfoque detrás de todo lo que haya en el Canvas.
    /// Llamarla dos veces no hace nada: el libro que ya lo encendió es el que
    /// lo va a apagar.</summary>
    public static void Show(Transform canvas)
    {
        if (current != null || canvas == null) return;

        Camera main = Camera.main;
        if (main == null) return;

        GameObject obj = new GameObject("DesenfoqueDelGameplay");
        obj.transform.SetParent(canvas, false);

        current = obj.AddComponent<GameplayBlur>();
        current.source = main;
        current.Build(obj);
    }

    public static void Hide()
    {
        if (current == null) return;

        GameplayBlur blur = current;
        current = null;

        if (blur != null) Destroy(blur.gameObject);
    }

    private void Build(GameObject obj)
    {
        int height = Mathf.Max(32, CaptureHeight);
        int width = Mathf.Max(32, Mathf.RoundToInt(height * Mathf.Max(0.1f, source.aspect)));

        texture = new RenderTexture(width, height, 16)
        {
            name = "DesenfoqueRT",

            // BILINEAL Y NO POINT, al revés que todo el resto del arte de este
            // juego. Es justamente el filtrado el que hace el desenfoque: con
            // Point se vería el mundo pixelado en grande, que es un efecto
            // distinto y bastante feo.
            filterMode = FilterMode.Bilinear,
        };

        GameObject camObj = new GameObject("CamaraDelDesenfoque");
        camObj.transform.SetParent(transform, false);

        copy = camObj.AddComponent<Camera>();
        copy.CopyFrom(source);
        copy.targetTexture = texture;

        // Sin la interfaz: ver el comentario de la clase.
        copy.cullingMask = source.cullingMask & ~(1 << UiLayer);

        // Y sin heredar nada que la principal tenga colgado. `CopyFrom` copia
        // los ajustes de la cámara, no sus componentes, pero el objeto nuevo
        // tampoco debe tener audio propio: dos escuchas en la escena es un
        // aviso de Unity en cada cuadro.
        AudioListener listener = camObj.GetComponent<AudioListener>();
        if (listener != null) Destroy(listener);

        RectTransform rect = obj.GetComponent<RectTransform>();
        if (rect == null) rect = obj.AddComponent<RectTransform>();

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        screen = obj.AddComponent<RawImage>();
        screen.texture = texture;

        // NO INTERCEPTA CLICS. Tapa la pantalla entera, así que si recibiera
        // el ratón se comería todo lo que haya debajo — y debajo está el
        // juego, que sigue andando.
        screen.raycastTarget = false;

        // Detrás de todo lo demás del Canvas: el libro se dibuja encima, y
        // también el HUD que quede prendido.
        obj.transform.SetAsFirstSibling();
    }

    /// <summary>La copia sigue a la principal.
    ///
    /// EN `LateUpdate` Y NO EN `Update`, porque quien mueve la cámara
    /// principal es `CameraFollow`, que también trabaja ahí. Copiando antes,
    /// el desenfoque iría un cuadro atrasado — y un fondo que se arrastra
    /// detrás del movimiento se nota incluso borroso.</summary>
    private void LateUpdate()
    {
        if (source == null || copy == null)
        {
            Hide();
            return;
        }

        copy.transform.position = source.transform.position;
        copy.transform.rotation = source.transform.rotation;

        copy.orthographicSize = source.orthographicSize;
        copy.backgroundColor = source.backgroundColor;
        copy.clearFlags = source.clearFlags;
    }

    private void OnDestroy()
    {
        if (current == this) current = null;

        // LA TEXTURA SE SUELTA A MANO. Una `RenderTexture` es memoria de
        // video: destruir el objeto que la usaba no la libera, y abrir y
        // cerrar libros toda la partida las iría acumulando. Mismo cuidado que
        // ya toma `AbilityBookMiniCamera` con la suya.
        if (copy != null) copy.targetTexture = null;
        if (screen != null) screen.texture = null;

        if (texture != null)
        {
            texture.Release();
            Destroy(texture);
            texture = null;
        }
    }
}
