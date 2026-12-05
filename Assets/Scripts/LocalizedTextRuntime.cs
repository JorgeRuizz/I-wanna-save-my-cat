using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Adapta al idioma elegido los Text de Unity UI, incluidos los que
/// se crean durante el juego. Los textos se revisan a intervalos, no cada frame.</summary>
public sealed class LocalizedTextRuntime : MonoBehaviour
{
    private sealed class Binding
    {
        public Text text;
        public string source;
        public string output;
    }

    private static LocalizedTextRuntime instance;
    private readonly Dictionary<int, Binding> bindings = new Dictionary<int, Binding>();
    private float nextScan;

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

    private void Update()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.4f;
        ScanTexts();
    }

    private void ScanTexts()
    {
        Text[] texts = Resources.FindObjectsOfTypeAll<Text>();
        for (int i = 0; i < texts.Length; i++)
        {
            Text text = texts[i];
            if (text == null || !text.gameObject.scene.IsValid() || IsLanguagePrompt(text.transform)) continue;

            // Su dueño se encarga: ver `SelfLocalizedText`. Tocarlo seria
            // pelearse con quien lo reescribe, y esa pelea se ve como un
            // texto parpadeando entre los dos idiomas.
            if (text.GetComponent<SelfLocalizedText>() != null) continue;

            int id = text.GetInstanceID();
            Binding binding;
            if (!bindings.TryGetValue(id, out binding))
            {
                binding = new Binding { text = text, source = text.text };
                bindings.Add(id, binding);
            }
            else if (binding.text != text || text.text != binding.output)
            {
                // Si el juego actualizó un contador o mensaje, tomar el nuevo
                // español como fuente antes de traducirlo.
                binding.text = text;
                binding.source = text.text;
            }
            Apply(binding);
        }

        List<int> stale = null;
        foreach (KeyValuePair<int, Binding> pair in bindings)
        {
            if (pair.Value.text != null) continue;
            if (stale == null) stale = new List<int>();
            stale.Add(pair.Key);
        }
        if (stale != null)
            for (int i = 0; i < stale.Count; i++) bindings.Remove(stale[i]);
    }

    private void RefreshAll()
    {
        foreach (Binding binding in bindings.Values)
            if (binding.text != null) Apply(binding);
        nextScan = 0f;
    }

    private static void Apply(Binding binding)
    {
        if (binding == null || binding.text == null) return;
        binding.output = GameLanguage.Translate(binding.source);
        if (binding.text.text != binding.output) binding.text.text = binding.output;
    }

    private static bool IsLanguagePrompt(Transform current)
    {
        while (current != null)
        {
            if (current.name == "SelectorIdiomaInicial") return true;
            current = current.parent;
        }
        return false;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
