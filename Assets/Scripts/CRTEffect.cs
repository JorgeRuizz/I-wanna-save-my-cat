using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CRTEffect : MonoBehaviour
{
    [SerializeField] private Shader crtShader;

    [Range(0f, 1f)] public float curvature = 0.15f;
    [Range(0f, 1f)] public float scanlineIntensity = 0.3f;
    public float scanlineCount = 240f;
    [Range(0f, 2f)] public float vignetteIntensity = 1f;
    [Range(0.5f, 2f)] public float brightness = 1.1f;

    [Header("Monitor de fosforo verde (tecla G)")]
    [Tooltip("CUANTO VERDE AGARRA EL JUEGO con el filtro prendido. Es el unico numero que hay que tocar para calibrarlo.\n\n1 es monocromo total: la imagen pierde TODO su color y queda solo el verde, que es como se ve un monitor de fosforo de verdad. Resulto ser demasiado para jugar — el juego dejaba de leerse y pasaba a ser una pantalla verde con cosas adentro.\n\nEn medio, el color original sigue abajo y el verde lo tiñe: los pisos azulados se van a verde apagado, los enemigos siguen distinguiendose entre si, y el HUD de colores no pelea contra el fondo.")]
    [Range(0f, 1f)] public float phosphorStrength = 0.22f;

    [Tooltip("El valor que esta aplicado AHORA MISMO. No se toca a mano: lo mueve la tecla, subiendo hasta Phosphor Strength o bajando a cero. Esta visible solo para poder mirar la transicion.")]
    [Range(0f, 1f)] public float phosphor;

    [Tooltip("El verde del fosforo. Mas claro y lavado se parece a un monitor ambar mal calibrado; mas saturado y oscuro, a una pantalla de radar.")]
    public Color phosphorColor = new Color(0.35f, 1f, 0.45f, 1f);

    [Tooltip("Atajo de teclado opcional. Viene en None porque el efecto se prende con el botón de la tele del HUD (arriba a la izquierda, al lado de la Tienda) — un botón que se ve es mejor que una tecla que hay que saber. Poner una acá vuelve a habilitar el atajo sin sacar el botón.")]
    public KeyCode toggleKey = KeyCode.None;

    /// <summary>Cuanto tarda en prender o apagar, en segundos.
    ///
    /// NO ES UN INTERRUPTOR SECO A PROPOSITO. Un tubo tarda en encender, y ese
    /// cuarto de segundo de transicion es casi todo lo que separa "cambiaron un
    /// valor" de "se prendio un monitor". Cortado de golpe el efecto se lee como
    /// un bug de render.</summary>
    private const float WarmUpSeconds = 0.25f;

    /// <summary>Se recuerda entre partidas, igual que la pantalla completa: es
    /// una preferencia de como se ve el juego, no algo que se elija cada vez.
    /// </summary>
    private const string SavedKey = "CrtPhosphorOn";

    private float phosphorTarget;

    private Material material;

    /// <summary>El efecto que está corriendo en la cámara, para que el botón
    /// del HUD pueda prenderlo y apagarlo sin tener que buscarlo cada vez.
    /// </summary>
    public static CRTEffect Instance { get; private set; }

    /// <summary>Si el fósforo está prendido AHORA. Lo lee el botón del HUD para
    /// decidir si muestra el tilde verde.
    ///
    /// Se pregunta por el DESTINO y no por el valor que se está aplicando: a
    /// mitad del encendido el valor todavía es bajo, pero el botón ya tiene que
    /// mostrarse prendido — si no, parpadearía en cada toque.</summary>
    public static bool PhosphorOn
    {
        get { return Instance != null && Instance.phosphorTarget > 0.001f; }
    }

    /// <summary>Lo llama el botón del HUD (ver `TopHud`).</summary>
    public static void Toggle()
    {
        if (Instance != null) Instance.ToggleInternal();
    }

    private void OnEnable()
    {
        if (crtShader == null)
        {
            crtShader = Shader.Find("Hidden/CRTEffect");
        }

        if (crtShader != null)
        {
            material = new Material(crtShader);
            material.hideFlags = HideFlags.HideAndDontSave;
        }

        // Ya prendido desde el arranque si asi quedo la ultima vez, y sin la
        // transicion: el calentamiento del tubo es para cuando el jugador
        // aprieta la tecla, no para cada vez que abre el juego.
        // PRENDIDO POR DEFECTO (el 1 del final). El efecto de tele es parte de
        // cómo se ve este juego, no un extra que haya que ir a buscar: quien
        // abre por primera vez tiene que verlo puesto. El que no lo quiera lo
        // apaga con el botón, y eso queda recordado.
        phosphorTarget = PlayerPrefs.GetInt(SavedKey, 1) == 1 ? phosphorStrength : 0f;
        phosphor = phosphorTarget;

        Instance = this;
    }

    private void Update()
    {
        if (!SaveSlotPanel.IsNamingRun && toggleKey != KeyCode.None && Input.GetKeyDown(toggleKey)) ToggleInternal();

        // El calentamiento dura lo mismo sea cual sea la intensidad: el ritmo
        // se mide contra Phosphor Strength y no contra 1. Con una velocidad
        // fija, bajar la intensidad acortaria la transicion hasta volverla un
        // parpadeo, y calibrar el verde terminaria cambiando sin querer como se
        // prende.
        float rate = Mathf.Max(0.01f, phosphorStrength) / WarmUpSeconds;

        // TIEMPO SIN ESCALAR: el juego se pausa (el menu, la tienda, el Game
        // Over) y un monitor que se queda a medio prender porque el tiempo esta
        // detenido se ve roto. Esto es la pantalla, no el mundo.
        phosphor = Mathf.MoveTowards(phosphor, phosphorTarget, rate * Time.unscaledDeltaTime);
    }

    private void ToggleInternal()
    {
        bool turningOn = phosphorTarget <= 0.001f;

        phosphorTarget = turningOn ? phosphorStrength : 0f;
        PlayerPrefs.SetInt(SavedKey, turningOn ? 1 : 0);
    }

    private void OnDisable()
    {
        if (material != null)
        {
            DestroyImmediate(material);
        }
    }

    private void OnRenderImage(RenderTexture src, RenderTexture dest)
    {
        if (material == null)
        {
            Graphics.Blit(src, dest);
            return;
        }

        // UN SOLO INTERRUPTOR PARA LOS DOS EFECTOS.
        //
        // Antes el botón solo movía el fósforo: la curvatura, las rayas y la
        // viñeta quedaban puestas siempre. O sea que "apagar la tele" dejaba
        // igual la mitad de la tele, y el botón parecía no terminar de hacer su
        // trabajo. Los dos son la misma idea —esto se ve en un tubo viejo— así
        // que les corresponde el mismo interruptor.
        //
        // `on` sale del fósforo que se está aplicando, no de un segundo estado:
        // así los dos efectos comparten la misma animación de encendido y
        // entran y salen juntos, sin que haya forma de que se desincronicen.
        float on = phosphorStrength > 0.001f ? Mathf.Clamp01(phosphor / phosphorStrength) : 0f;

        // APAGADO DEL TODO ES UNA COPIA LIMPIA. No alcanza con poner los
        // valores en cero: el shader igual deforma las UV y recorta los bordes
        // con la curvatura en 0, y además pagaría un paso de pantalla completa
        // para no cambiar nada. Saltearlo es más barato Y más correcto.
        if (on <= 0.001f)
        {
            Graphics.Blit(src, dest);
            return;
        }

        material.SetFloat("_Curvature", curvature * on);
        material.SetFloat("_ScanlineIntensity", scanlineIntensity * on);
        material.SetFloat("_ScanlineCount", scanlineCount);
        material.SetFloat("_VignetteIntensity", vignetteIntensity * on);

        // El brillo va de 1 (sin tocar) al valor configurado: multiplicarlo por
        // `on` lo llevaría a CERO al apagar, o sea a pantalla negra.
        material.SetFloat("_Brightness", Mathf.Lerp(1f, brightness, on));

        material.SetFloat("_Phosphor", phosphor);
        material.SetColor("_PhosphorColor", phosphorColor);

        Graphics.Blit(src, dest, material);
    }
}
