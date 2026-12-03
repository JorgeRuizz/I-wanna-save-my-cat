using UnityEngine;

/// <summary>Frases contextuales de la araña hostil. SpiderAI llama cada
/// categoría en el evento que la inicia; este componente limita frecuencia,
/// evita repeticiones seguidas y da prioridad a la despedida al morir.</summary>
[DisallowMultipleComponent]
public sealed class SpiderPhrases : MonoBehaviour
{
    private const float PhraseCooldown = 6.5f;
    private static readonly Color Ink = new Color(0.78f, 0.58f, 1f);

    private static readonly string[] CombatEs =
    {
        "¿Otra vez desobedeciendo? Antes sabías de qué lado estabas. Vuelve con nosotros.",
        "No desperdicies ese poder contra los tuyos. Las sombras todavía te recuerdan.",
        "Te fuiste creyendo que podías cambiarlo todo. Aún puedes regresar.",
        "Deja de resistirte. Tu fuerza tendría un propósito junto a las sombras."
    };

    private static readonly string[] CombatEn =
    {
        "Disobeying again? You used to know which side you were on. Come back to us.",
        "Do not waste that power on your own kind. The shadows still remember you.",
        "You left thinking you could change everything. You can still return.",
        "Stop resisting. Your strength would have a purpose beside the shadows."
    };

    private static readonly string[] HarpoonEs =
    {
        "Con las sombras estarías mucho mejor. Alguien tan fuerte nos hace falta.",
        "Ven con nosotros. No tendrías que luchar contra quienes saben lo que vales.",
        "No tienes que seguir huyendo de tu verdadera fuerza. Únete a nuestro lado."
    };

    private static readonly string[] HarpoonEn =
    {
        "You would be better with the shadows. We need someone as strong as you.",
        "Come with us. You would not have to fight those who know your worth.",
        "You do not have to keep running from your true strength. Join our side."
    };

    private static readonly string[] FleeEs =
    {
        "Solo necesito recuperarme. Persígueme si quieres; volveré más fuerte.",
        "No cantes victoria. Me estoy curando, y no vas a librarte de mí.",
        "Corre tras de mí. Cuando regrese, te costará mucho más detenerme."
    };

    private static readonly string[] FleeEn =
    {
        "I only need to recover. Chase me if you want; I will return stronger.",
        "Do not celebrate yet. I am healing, and you will not get rid of me.",
        "Come after me. It will take much more to stop me when I return."
    };

    private static readonly string[] DeathEs =
    {
        "Esta pelea termina aquí, no la guerra. Volveré sabiendo cómo luchas.",
        "No es el final. Aprenderé de tus movimientos y regresaré más preparada.",
        "Ganaste este combate. La próxima vez conoceré mejor tus habilidades."
    };

    private static readonly string[] DeathEn =
    {
        "This fight ends here, not the war. I will return knowing how you fight.",
        "This is not the end. I will learn your moves and return better prepared.",
        "You won this battle. Next time I will know your abilities better."
    };

    private GoblinAI ai;
    private OverlaySpeechBubble currentBubble;
    private float nextPhraseAt;
    private float phraseRemaining;
    private int lastCombat = -1;
    private int lastHarpoon = -1;
    private int lastFlee = -1;
    private int lastDeath = -1;
    private bool deathSpoken;

    public static SpiderPhrases Ensure(GameObject spider)
    {
        if (spider == null) return null;
        SpiderPhrases phrases = spider.GetComponent<SpiderPhrases>();
        return phrases != null ? phrases : spider.AddComponent<SpiderPhrases>();
    }

    private void Awake()
    {
        ai = GetComponent<GoblinAI>();
    }

    private void Update()
    {
        if (currentBubble == null || Time.timeScale <= 0.001f) return;
        phraseRemaining -= Time.deltaTime;
        if (phraseRemaining > 0f) return;

        currentBubble.Dismiss();
        currentBubble = null;
    }

    public void CombatAttack()
    {
        Speak(Select(CombatEs, CombatEn, ref lastCombat));
    }

    public void HarpoonAttack()
    {
        Speak(Select(HarpoonEs, HarpoonEn, ref lastHarpoon));
    }

    public void BeginFlee()
    {
        Speak(Select(FleeEs, FleeEn, ref lastFlee));
    }

    public void Died()
    {
        if (deathSpoken || IsConvertedAlly()) return;
        deathSpoken = true;

        if (currentBubble != null) currentBubble.Dismiss();
        Show(Select(DeathEs, DeathEn, ref lastDeath));
    }

    private string Select(string[] spanish, string[] english, ref int lastIndex)
    {
        string[] lines = GameLanguage.IsEnglish ? english : spanish;
        if (lines == null || lines.Length == 0) return null;

        int index = Random.Range(0, lines.Length);
        if (lines.Length > 1 && index == lastIndex)
            index = (index + Random.Range(1, lines.Length)) % lines.Length;
        lastIndex = index;
        return lines[index];
    }

    private void Speak(string phrase)
    {
        if (IsConvertedAlly() || Time.time < nextPhraseAt || string.IsNullOrEmpty(phrase)) return;
        nextPhraseAt = Time.time + PhraseCooldown;
        Show(phrase);
    }

    private bool IsConvertedAlly()
    {
        if (ai == null) ai = GetComponent<GoblinAI>();
        return ai != null && ai.IsConvertedAlly;
    }

    private void Show(string phrase)
    {
        if (string.IsNullOrEmpty(phrase)) return;
        if (currentBubble != null) currentBubble.Dismiss();
        currentBubble = OverlaySpeechBubble.Show(transform, phrase, Ink, 1.05f);
        phraseRemaining = Mathf.Clamp(phrase.Length / 14f, 3f, 6f);
    }

    private void OnDestroy()
    {
        if (currentBubble != null) currentBubble.Dismiss();
    }
}
