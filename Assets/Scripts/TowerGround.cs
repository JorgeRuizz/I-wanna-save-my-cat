using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La LAVA sobre la que se para la torre de progreso del HUD (ver
/// `TowerProgressHud`): una tira del ancho del minimapa, sin nada debajo, con
/// brasas moviéndose adentro y partículas de calor subiendo.
///
/// HUBO ANTES UNA LOSA DE PIEDRA Y SE TIRÓ ENTERA. La idea era una plataforma
/// de roca con pozos de lava excavados a los costados, para que la torre
/// quedara sobre piso sólido con los alrededores ardiendo. En pantalla no
/// funcionó: a este tamaño la piedra gris azulada se confundía con los
/// ladrillos de la propia torre, el conjunto se leía como un bloque más de
/// torre y los pozos quedaban como dos manchitas naranjas sin peso.
///
/// Lo que sí funciona es lo contrario: sacar el piso del todo. Sin piedra, la
/// lava es lo ÚNICO que hay debajo de la torre y no compite con nada — se lee
/// de un vistazo que la torre está parada sobre lava, que es una imagen mucho
/// más fuerte que "parada sobre piso con lava al lado".
///
/// El dibujo lo pide prestado a `LavaSpriteFactory` en vez de tener el suyo
/// propio, así la lava del HUD y la de los pozos del mapa son la misma cosa y
/// no dos que se parecen.
///
/// DOS CAPAS Y LAS PARTÍCULAS, el mismo reparto que la lava del mapa:
///
/// 1. La tira de roca derretida, fija.
/// 2. Las brasas, que cambian de cuadro: unos pocos píxeles encendidos
///    moviéndose por la tira.
/// 3. Las partículas que suben y se apagan. Son las que de verdad venden el
///    calor, porque son lo único que SALE del dibujo.
///
/// NO SE POSICIONA SOLA. El HUD de la torre la coloca y la estira al ancho
/// real del minimapa (ver `Fit`), porque es él quien sabe dónde está el
/// minimapa. Acá adentro solo se dibuja y se anima.
/// </summary>
public class TowerGround : MonoBehaviour
{
    /// <summary>Ancho de la tira en píxeles del dibujo. Es solo la proporción:
    /// el HUD la estira al ancho REAL del minimapa. Con 72 y la escala de la
    /// torre (1.9) da ~137, que es justo lo que mide el minimapa hoy, así que
    /// los píxeles salen cuadrados.</summary>
    public const int PixelWidth = 72;

    /// <summary>Alto de la tira. Tiene que dar para que se vean las manchitas
    /// y las brasas y que igual se lea como una CAPA y no como un bloque: con
    /// mucho más, la lava pasa a pesar más que la torre que tiene encima.</summary>
    public const int PixelHeight = 9;

    /// <summary>Cuántas partículas puede haber a la vez. Son un adorno de
    /// fondo: con más, la base se convierte en una fogata y le roba la
    /// atención a las ventanas de la torre, que son la información de verdad.</summary>
    private const int EmberPoolSize = 14;

    private const float LavaFrameTime = 0.22f;

    private static readonly Vector2 EmberSpawnInterval = new Vector2(0.14f, 0.42f);
    private static readonly Vector2 EmberLifetime = new Vector2(0.6f, 1.3f);
    private static readonly Vector2 EmberRise = new Vector2(10f, 24f);
    private const float EmberDrift = 4f;
    private static readonly Vector2 EmberSize = new Vector2(1.6f, 3.2f);

    private static readonly Color EmberStart = new Color(1f, 0.72f, 0.25f);
    private static readonly Color EmberEnd = new Color(0.75f, 0.2f, 0.05f);

    private class Ember
    {
        public RectTransform Rect;
        public Image Image;
        public Vector2 Origin;
        public float Drift;
        public float Rise;
        public float Size;
        public float Lifetime;
        public float Age;
        public bool Alive;
    }

    private RectTransform rect;
    private Image lavaLayer;
    private Sprite[] glowFrames;
    private Ember[] embers;

    private float lavaTimer;
    private int lavaFrame;
    private float spawnTimer;

    private float pixelScale;
    private float screenWidth;
    private float screenHeight;

    public RectTransform Rect { get { return rect; } }

    /// <summary>Alto de la tira en píxeles de PANTALLA. Lo necesita el HUD
    /// para saber cuánto tiene que subir la torre: la torre se apoya en el
    /// borde de arriba de la lava, así que todo el conjunto crece hacia arriba
    /// esta cantidad.</summary>
    public float ScreenHeight { get { return screenHeight; } }

    /// <summary>Arma la tira. El pivot va ARRIBA AL CENTRO, y eso es lo que
    /// hace que el HUD pueda colocarla sin hacer cuentas: su posición ES la
    /// superficie donde se apoya la torre.</summary>
    public static TowerGround Create(Transform canvas, float pixelScale)
    {
        GameObject obj = new GameObject("BaseDeLaTorre", typeof(RectTransform));
        obj.transform.SetParent(canvas, false);

        TowerGround ground = obj.AddComponent<TowerGround>();
        ground.Build(pixelScale);

        return ground;
    }

    /// <summary>Si `Build` termino. Hasta entonces `Update` no toca nada.
    ///
    /// ====================== EL NRE QUE REPETIA EN CONSOLA ======================
    ///
    /// `TowerGround.UpdateEmbers` reventaba todos los cuadros con `embers` en
    /// null. La secuencia se reconstruye sola:
    ///
    /// - El primer cuadro, `spawnTimer` arranca en cero, entra al `if`, SE
    ///   ASIGNA y recien despues llama a `SpawnEmber`, que revienta en su
    ///   propio `embers.Length`.
    /// - Del segundo en adelante `spawnTimer` ya es positivo, asi que
    ///   `SpawnEmber` se saltea y el error cae siempre en el `for` de
    ///   `UpdateEmbers`. Ese es el que se veia repitiendose.
    ///
    /// O sea que `Build` no llego a `BuildEmbers`. Que lo corta no se pudo
    /// determinar leyendo —entre medio solo hay asignaciones— asi que esto
    /// ataca la forma del problema y no la causa: una instancia a medio armar
    /// no anima, en vez de tirar una excepcion por cuadro para siempre.
    ///
    /// Y las brasas se arman PRIMERO (ver `Build`), asi que un fallo posterior
    /// ya no puede dejar el arreglo en null.</summary>
    private bool ready;

    private void Build(float scale)
    {
        pixelScale = scale;

        // ====================== LAS BRASAS, ANTES QUE NADA ======================
        //
        // Estaba al final y por eso cualquier fallo anterior dejaba `embers`
        // en null con el componente igual corriendo. Acá arriba no depende de
        // nada de lo que sigue.
        BuildEmbers();

        rect = GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 1f);

        Fit(PixelWidth * pixelScale);

        Image lava = gameObject.AddComponent<Image>();
        lava.sprite = LavaSpriteFactory.Strip(PixelWidth, PixelHeight);
        lava.raycastTarget = false;

        // Los cuadros de brasas se arman UNA vez y se guardan acá. La fábrica
        // no los cachea a propósito (el tamaño es un parámetro suyo), así que
        // el que los pide es el que tiene que quedárselos — pedirlos en cada
        // cambio de cuadro generaría una textura nueva cuatro veces por
        // segundo, para siempre.
        glowFrames = new Sprite[LavaSpriteFactory.GlowFrames];
        for (int i = 0; i < glowFrames.Length; i++)
        {
            glowFrames[i] = LavaSpriteFactory.StripGlow(PixelWidth, PixelHeight, i);
        }

        // La capa de brasas va estirada encima, exactamente del mismo tamaño:
        // los dos sprites tienen el mismo lienzo, así que alcanza con que
        // compartan el rectángulo para que cada brasa caiga donde debe.
        GameObject glowObj = new GameObject("Brasas", typeof(RectTransform));
        glowObj.transform.SetParent(transform, false);

        RectTransform glowRect = glowObj.GetComponent<RectTransform>();
        glowRect.anchorMin = Vector2.zero;
        glowRect.anchorMax = Vector2.one;
        glowRect.offsetMin = Vector2.zero;
        glowRect.offsetMax = Vector2.zero;

        lavaLayer = glowObj.AddComponent<Image>();
        lavaLayer.sprite = glowFrames[0];
        lavaLayer.raycastTarget = false;

        ready = true;
    }

    /// <summary>Estira la tira a un ancho de pantalla concreto. Lo llama el
    /// HUD con el ancho REAL del minimapa en vez de dejar que se mida sola: el
    /// pedido era que midieran lo mismo, y el minimapa puede cambiar de tamaño
    /// sin que esta clase se entere.
    ///
    /// El alto NO se estira con el ancho — sale siempre de la escala de píxel
    /// de la torre. Si se estiraran juntos, una tira más ancha sería además
    /// más gruesa y dejaría de verse como la misma capa de lava.</summary>
    public void Fit(float width)
    {
        screenWidth = width;
        screenHeight = PixelHeight * pixelScale;

        rect.sizeDelta = new Vector2(screenWidth, screenHeight);
    }

    private void BuildEmbers()
    {
        embers = new Ember[EmberPoolSize];

        for (int i = 0; i < EmberPoolSize; i++)
        {
            GameObject obj = new GameObject("Brasa" + (i + 1), typeof(RectTransform));
            obj.transform.SetParent(transform, false);

            RectTransform emberRect = obj.GetComponent<RectTransform>();
            emberRect.anchorMin = new Vector2(0.5f, 1f);
            emberRect.anchorMax = new Vector2(0.5f, 1f);
            emberRect.pivot = new Vector2(0.5f, 0.5f);

            Image image = obj.AddComponent<Image>();
            image.sprite = EmberSprite;
            image.raycastTarget = false;
            image.color = new Color(1f, 1f, 1f, 0f);

            embers[i] = new Ember { Rect = emberRect, Image = image };
        }

        spawnTimer = Random.Range(EmberSpawnInterval.x, EmberSpawnInterval.y);
    }

    private void Update()
    {
        // Sin armar no se anima: ver `ready`.
        if (!ready) return;

        // Tiempo SIN escalar en todo: el HUD se sigue viendo con el juego
        // pausado (ver `TowerProgressHud`), y con tiempo escalado la lava se
        // congelaría mientras el resto de la pantalla sigue animándose.
        float delta = Time.unscaledDeltaTime;

        lavaTimer -= delta;
        if (lavaTimer <= 0f)
        {
            lavaTimer = LavaFrameTime;
            lavaFrame = (lavaFrame + 1) % glowFrames.Length;
            lavaLayer.sprite = glowFrames[lavaFrame];
        }

        spawnTimer -= delta;
        if (spawnTimer <= 0f)
        {
            spawnTimer = Random.Range(EmberSpawnInterval.x, EmberSpawnInterval.y);
            SpawnEmber();
        }

        UpdateEmbers(delta);
    }

    /// <summary>Lanza una partícula desde un punto al azar de TODO el ancho de
    /// la tira. Antes salían de cuatro bocas concretas, que era lo correcto
    /// cuando había pozos; ahora la superficie entera es lava, así que
    /// concentrarlas en unos pocos puntos marcaría agujeros que ya no
    /// existen.</summary>
    private void SpawnEmber()
    {
        Ember ember = null;
        for (int i = 0; i < embers.Length; i++)
        {
            if (embers[i].Alive) continue;

            ember = embers[i];
            break;
        }

        if (ember == null) return;

        // Un poco metidas hacia adentro de los bordes: una brasa naciendo
        // justo en la punta se ve salir de la nada, porque ahí la tira ya se
        // terminó.
        float x = Random.Range(0.04f, 0.96f) * screenWidth - screenWidth * 0.5f;

        ember.Origin = new Vector2(x, Random.Range(-screenHeight * 0.35f, 0f));
        ember.Drift = Random.Range(-EmberDrift, EmberDrift);
        ember.Rise = Random.Range(EmberRise.x, EmberRise.y);
        ember.Size = Random.Range(EmberSize.x, EmberSize.y) * pixelScale;
        ember.Lifetime = Random.Range(EmberLifetime.x, EmberLifetime.y);
        ember.Age = 0f;
        ember.Alive = true;

        ember.Rect.anchoredPosition = ember.Origin;
        ember.Rect.sizeDelta = new Vector2(ember.Size, ember.Size);
    }

    private void UpdateEmbers(float delta)
    {
        for (int i = 0; i < embers.Length; i++)
        {
            Ember ember = embers[i];
            if (!ember.Alive) continue;

            ember.Age += delta;

            float t = ember.Age / ember.Lifetime;
            if (t >= 1f)
            {
                ember.Alive = false;
                ember.Image.color = new Color(1f, 1f, 1f, 0f);
                continue;
            }

            // Sube frenando (raíz cuadrada del avance) en vez de a velocidad
            // constante: así arranca rápido al despegarse de la lava y se va
            // quedando sin fuerza, que es como se apaga una chispa de verdad.
            float rise = Mathf.Sqrt(t) * ember.Rise;

            ember.Rect.anchoredPosition = ember.Origin + new Vector2(ember.Drift * t, rise);

            // Se achica y se apaga pasando de amarillo a rojo. El alfa cae con
            // el cuadrado para que se mantenga visible casi todo el viaje y
            // recién desaparezca sobre el final.
            float fade = 1f - t * t;

            ember.Rect.sizeDelta = Vector2.one * Mathf.Lerp(ember.Size, ember.Size * 0.4f, t);
            ember.Image.color = new Color(
                Mathf.Lerp(EmberStart.r, EmberEnd.r, t),
                Mathf.Lerp(EmberStart.g, EmberEnd.g, t),
                Mathf.Lerp(EmberStart.b, EmberEnd.b, t),
                fade);
        }
    }

    private static Sprite emberSprite;

    /// <summary>Un cuadradito blanco de 2x2 que se tiñe. Cuadrado y con filtro
    /// Point, no un punto difuso: todo lo demás de este HUD es pixel art, y una
    /// bolita con degradado al lado se vería prestada de otro juego.</summary>
    private static Sprite EmberSprite
    {
        get
        {
            if (emberSprite != null) return emberSprite;

            const int size = 2;
            Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size, size);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++) tex.SetPixel(x, y, Color.white);
            }

            tex.Apply();
            emberSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 1f);

            return emberSprite;
        }
    }
}
