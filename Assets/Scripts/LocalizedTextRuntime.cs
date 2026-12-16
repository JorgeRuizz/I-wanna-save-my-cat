using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Adapta al idioma elegido los `Text` de Unity UI, incluidos los que se
/// crean durante el juego.
///
/// ====================== EL DEFECTO QUE CIERRA ======================
///
/// Reporte: "intercala los idiomas parpadeando entre español e inglés, por
/// ejemplo la de los slots de partidas borrando slots me cambiaba a español y
/// volvía a inglés".
///
/// Esto barría la escena CADA 0.4 s. Con eso, todo texto que el juego escriba
/// pasa por un rato en español:
///
/// - Una ventana que se vuelve a armar —la lista de ranuras al borrar una—
///   nace con sus `Text` en español y se queda así hasta el barrido
///   siguiente: hasta 0.4 s de español a la vista. Eso es el parpadeo.
/// - Y un contador que se reescribe todos los cuadros lo gana directamente:
///   pone español veinticuatro cuadros seguidos y el barrido alcanza a poner
///   inglés uno. Se lee como "se quedó en español".
///
/// El intento anterior fue `SelfLocalizedText`: que cada dueño se traduzca lo
/// suyo y el barrido no lo toque. Funciona, pero hay que acordarse en cada
/// uno — 296 lugares escriben un `.text` en este proyecto y dos lo usan. No
/// converge.
///
/// ====================== COMO SE ARREGLA ======================
///
/// Se corre TODOS LOS CUADROS y de últimas:
///
/// - `[DefaultExecutionOrder(10000)]` deja este `LateUpdate` después del
///   `Update` y del `LateUpdate` de cualquier otro script, así que cuando
///   llega acá ya escribieron todos.
/// - `LateUpdate` es antes de dibujar. El español no alcanza a verse ni un
///   cuadro, lo escriba quien lo escriba y cuando lo escriba.
///
/// Y SIN PAGARLO CARO, que es por lo que estaba a intervalos:
///
/// - Los textos que ya se conocen se recorren sobre una lista, sin pedir
///   memoria, y solo se vuelve a traducir el que cambió de verdad (ver
///   `Sync`). Lo que se paga por cuadro es una comparación de cadenas por
///   texto.
/// - Los nuevos se descubren por el registro de gráficos de cada Canvas
///   —`GraphicRegistry`, que es una lista viva— en vez de barrer todos los
///   `Text` del juego. Son diez Canvas contra doscientos textos.
/// - El barrido completo queda, cada 0.4 s, para los que están APAGADOS: un
///   panel cerrado no figura en el registro, y conviene traducirlo antes de
///   que se muestre.
/// - En español no hace nada de todo esto: `Translate` devolvería el mismo
///   texto, así que el idioma por omisión no paga ni un cuadro.
/// </summary>
[DefaultExecutionOrder(10000)]
public sealed class LocalizedTextRuntime : MonoBehaviour
{
    private sealed class Binding
    {
        public Text text;
        public string source;
        public string output;

        /// <summary>Si `output` ya es la traducción de `source`.
        ///
        /// ====================== EL DEFECTO QUE CIERRA ======================
        ///
        /// Reporte: "ahora no puedo ver muchos textos al estar en inglés: no
        /// salen textos de slots, tampoco los de stats en menú resumen de
        /// partida o game over y botones del menú, textos de diálogos".
        ///
        /// El apunte nacía con `output` en `null` —nadie lo había calculado
        /// todavía— y `Sync` solo traducía cuando el texto había CAMBIADO
        /// respecto de la fuente. Para un texto que ya tenía su contenido
        /// cuando se lo descubrió, las dos cosas eran iguales: no se traducía,
        /// y la última línea escribía `output` igual. O sea `null`: el texto
        /// se borraba.
        ///
        /// Y no se recuperaba. Al cuadro siguiente el texto decía "" y eso se
        /// tomaba como fuente nueva, así que la fuente original se perdía: el
        /// rótulo quedaba vacío para siempre. Por eso se veía en los textos
        /// que se escriben una vez —las ranuras, los stats, los botones del
        /// menú, los diálogos— y no en los contadores, que su dueño reescribe
        /// y así volvían solos.
        ///
        /// Esta bandera lo vuelve imposible de escribir: mientras esté en
        /// `false`, `Sync` traduce antes de tocar la pantalla.</summary>
        public bool translated;
    }

    private static LocalizedTextRuntime instance;

    private readonly Dictionary<int, Binding> bindings = new Dictionary<int, Binding>();

    /// <summary>Los mismos de arriba, para recorrerlos sin pedir memoria.
    ///
    /// Recorrer el diccionario con `foreach` crea un enumerador por cuadro;
    /// sobre una `List` con índice no crea nada.</summary>
    private readonly List<Binding> order = new List<Binding>();

    /// <summary>Los identificadores que vio el último barrido completo, para
    /// poder soltar los apuntes de textos que ya no existen.</summary>
    private readonly HashSet<int> seen = new HashSet<int>();

    private float nextFullScan;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (instance != null) return;
        GameObject host = new GameObject("LocalizedTextRuntime");
        DontDestroyOnLoad(host);
        instance = host.AddComponent<LocalizedTextRuntime>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()
    {
        GameLanguage.LanguageChanged += RefreshAll;
    }

    private void OnDisable()
    {
        GameLanguage.LanguageChanged -= RefreshAll;
    }

    /// <summary>Después de que escribieron todos y antes de dibujar.</summary>
    private void LateUpdate()
    {
        // En español no hay nada que traducir. Y es el idioma por omisión, así
        // que el costo de todo esto lo paga solo quien eligió inglés.
        if (!GameLanguage.IsEnglish) return;

        for (int i = 0; i < order.Count; i++) Sync(order[i]);

        DiscoverVisible();

        if (Time.unscaledTime >= nextFullScan)
        {
            nextFullScan = Time.unscaledTime + 0.4f;
            ScanTexts();
        }
    }

    /// <summary>Los textos VISIBLES, por el registro de cada Canvas.
    ///
    /// Un `Graphic` se anota en `GraphicRegistry` al prenderse, así que acá
    /// aparecen los que se acaban de crear —en el mismo cuadro— sin tener que
    /// barrer el juego entero. La lista que devuelve es la de adentro del
    /// registro: recorrerla no pide memoria.</summary>
    private void DiscoverVisible()
    {
        Canvas[] canvases = Resources.FindObjectsOfTypeAll<Canvas>();

        for (int c = 0; c < canvases.Length; c++)
        {
            Canvas canvas = canvases[c];
            if (canvas == null || !canvas.gameObject.scene.IsValid()) continue;

            IList<Graphic> graphics = GraphicRegistry.GetGraphicsForCanvas(canvas);
            if (graphics == null) continue;

            for (int g = 0; g < graphics.Count; g++)
            {
                Text text = graphics[g] as Text;
                if (text == null) continue;

                Binding binding = Bind(text);
                if (binding != null) Sync(binding);
            }
        }
    }

    /// <summary>El barrido completo: también los apagados.</summary>
    private void ScanTexts()
    {
        seen.Clear();

        Text[] texts = Resources.FindObjectsOfTypeAll<Text>();
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null) seen.Add(texts[i].GetInstanceID());

            Binding binding = Bind(texts[i]);
            if (binding != null) Sync(binding);
        }

        // Los que ya no existen. Un apunte en `null` (un texto que se
        // ignora) no se puede preguntar por su `text`, así que se compara el
        // identificador contra lo que acaba de aparecer en el barrido.
        List<int> stale = null;
        foreach (KeyValuePair<int, Binding> pair in bindings)
        {
            if (pair.Value == null)
            {
                if (seen.Contains(pair.Key)) continue;
            }
            else if (pair.Value.text != null) continue;

            if (stale == null) stale = new List<int>();
            stale.Add(pair.Key);
        }
        if (stale == null) return;

        for (int i = 0; i < stale.Count; i++)
        {
            Binding binding;
            if (bindings.TryGetValue(stale[i], out binding)) order.Remove(binding);
            bindings.Remove(stale[i]);
        }
    }

    /// <summary>Devuelve el apunte de este texto, creándolo si es nuevo, o
    /// `null` si este texto no nos toca.</summary>
    private Binding Bind(Text text)
    {
        if (text == null) return null;

        // ====================== LO CONOCIDO SE CONTESTA PRIMERO ======================
        //
        // Esto corre por cada texto visible y por cada cuadro, así que el
        // orden de las preguntas ES el costo. Las caras —caminar la
        // ascendencia y pedir un componente— se pagan UNA vez, cuando el
        // texto aparece; después alcanza con la búsqueda en el diccionario.
        //
        // Un apunte en `null` quiere decir "este ya se miró y no nos toca":
        // sin eso habría que volver a preguntarle el componente a los textos
        // ignorados en cada cuadro, que son justo los que más se reescriben.
        int id = text.GetInstanceID();
        Binding binding;
        if (bindings.TryGetValue(id, out binding))
        {
            if (binding == null) return null;
            if (binding.text == null) binding.text = text;

            return binding;
        }

        bool ignorar = !text.gameObject.scene.IsValid()
            || IsLanguagePrompt(text.transform)
            // Su dueño se encarga: ver `SelfLocalizedText`. Tocarlo sería
            // pelearse con quien lo reescribe, y esa pelea se ve como un
            // texto parpadeando entre los dos idiomas.
            || text.GetComponent<SelfLocalizedText>() != null;

        if (ignorar)
        {
            bindings.Add(id, null);
            return null;
        }

        // CON SU TRADUCCION YA HECHA. Un apunte recién nacido cuyo texto ya
        // tiene contenido es el caso que se borraba: ver `Binding.translated`.
        binding = new Binding
        {
            text = text,
            source = text.text,
            output = GameLanguage.Translate(text.text),
            translated = true,
        };

        bindings.Add(id, binding);
        order.Add(binding);

        return binding;
    }

    /// <summary>Pone al día un texto, traduciendo solo si hace falta.
    ///
    /// Los tres casos, y el orden importa:
    ///
    /// 1. Ya dice lo que tradujimos: no se toca nada. Es el caso de casi
    ///    todos los textos en casi todos los cuadros, y cuesta una
    ///    comparación.
    /// 2. Dice algo que no habíamos visto: el juego lo actualizó, se toma como
    ///    español nuevo y se traduce.
    /// 3. Dice el MISMO español de antes: el dueño lo reescribió igual (un
    ///    contador que se rearma cada cuadro). Se reusa la traducción que ya
    ///    estaba calculada en vez de volver a pasar por el diccionario.</summary>
    private static void Sync(Binding binding)
    {
        if (binding == null || binding.text == null) return;

        string current = binding.text.text;
        if (binding.translated && current == binding.output) return;

        // LA BANDERA VA PRIMERO en el `or`: sin traducción calculada hay que
        // calcularla, diga lo que diga la comparación con la fuente. Es
        // exactamente el caso que borraba el texto (ver `Binding.translated`).
        if (!binding.translated || current != binding.source)
        {
            binding.source = current;
            binding.output = GameLanguage.Translate(current);
            binding.translated = true;
        }

        if (binding.text.text != binding.output) binding.text.text = binding.output;
    }

    /// <summary>Al cambiar de idioma. Vuelve a aplicar TODO, y en español eso
    /// quiere decir devolver el texto original: `Translate` no traduce y lo
    /// que vuelve a la pantalla es la fuente guardada.</summary>
    private void RefreshAll()
    {
        for (int i = 0; i < order.Count; i++)
        {
            Binding binding = order[i];
            if (binding == null || binding.text == null) continue;

            binding.output = GameLanguage.Translate(binding.source);
            binding.translated = true;

            if (binding.text.text != binding.output) binding.text.text = binding.output;
        }

        nextFullScan = 0f;
    }

    private static bool IsLanguagePrompt(Transform current)
    {
        while (current != null)
        {
            if (current.name == "SelectorIdiomaInicial" || current.name == "PanelDeObjetivos") return true;
            current = current.parent;
        }
        return false;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
