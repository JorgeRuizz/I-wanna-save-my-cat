using UnityEngine;

/// <summary>
/// Lo que dice la araña mientras pelea: te invita a volver con las sombras.
///
/// ====================== POR QUE NO SALIAN ======================
///
/// Reporte: "se supone que antes habíamos agregado mensajes donde la araña te
/// incita a volver al lado oscuro, pero no me ha salido ninguno".
///
/// Estaban escritas, pero en una rama que nunca se mergeó (`codex/
/// mobile-touch-controls`). O sea que el archivo existía en el repositorio y
/// no existía en el juego: cualquiera que buscara "frases de la araña" las
/// encontraba, y nadie las iba a ver jamás jugando.
///
/// ====================== QUE DICEN, Y POR QUE ESO ======================
///
/// La araña es la única enemiga del juego que habla, y lo que dice no es
/// amenaza: es TENTACION. Te recuerda que estuviste del otro lado y que
/// podrías volver. Eso hace dos cosas que una amenaza no hace — le da una
/// historia al bicho que te está arponeando, y le pone un precio moral a
/// seguir peleando.
///
/// Son cuatro momentos y cada uno dice algo distinto:
///
///   - PELEANDO (tela y bomba): "vuelve con nosotros", lo más directo.
///   - ARPONEANDO: lo mismo pero halagándote, que es cuando te está
///     arrastrando y tiene la ventaja.
///   - HUYENDO: se va a curar y avisa que vuelve más fuerte, para que
///     perseguirla se sienta urgente (ver `SpiderAI.BeginFlee`).
///   - MURIENDO: no se despide, promete aprender de cómo peleas.
///
/// ====================== CUANDO SE CALLA ======================
///
///   - Si la convertiste en aliada. Lo que dice solo tiene sentido en contra.
///   - Si acaba de hablar (`PhraseCooldown`): peleando, los cuatro eventos se
///     disparan muy seguido y sin freno sería un globo permanente.
///   - Si otro está hablando. Pide TURNO, el mismo que ya se reparten los
///     reflejos (ver `MirrorShadePhrases.TurnIsFree`): es el único lugar del
///     proyecto donde vive ese reparto, y hacer uno aparte sería tener dos
///     sistemas que tienen que ponerse de acuerdo entre ellos.
///
///     Y lo pide con la prioridad MAS BAJA. Con el espejo roto, lo que dice
///     el reflejo es la instrucción para arreglarlo —la única salida de ese
///     estado— y una burla de la araña encima no puede taparla.
/// </summary>
[DisallowMultipleComponent]
public sealed class SpiderPhrases : MonoBehaviour
{
    /// <summary>Lo mínimo entre frase y frase: EL MISMO RELOJ DEL ARPON.
    ///
    /// ====================== POR QUE ESE Y NO OTRO ======================
    ///
    /// La araña ataca de tres formas y cada una tiene su reloj: tela cada
    /// 3.2 segundos, bomba cada 9, arpón cada 14. El arpón es el más lento, o
    /// sea el compás de la pelea: una vuelta completa de todo lo que sabe
    /// hacer. Hablar una vez por vuelta es lo que hace que cada frase caiga
    /// en un momento distinto de la pelea.
    ///
    /// Medido en `Tools/sim_arania_habla.py` sobre un minuto de combate:
    ///
    ///     sin freno   30 frases, el globo no se apaga nunca
    ///     a 6.5s       8 frases, globo el 66% del minuto
    ///     a 14s        4 frases, globo el 34% del minuto
    ///
    /// Cuatro por minuto se escuchan; ocho se vuelven el fondo de pantalla, y
    /// una burla que está siempre deja de ser una burla.</summary>
    private const float PhraseCooldown = SpiderAI.HarpoonCooldown;

    /// <summary>El violeta de las Grietas, igual que el reflejo. El color
    /// dice de qué lado habla antes de que se lea una palabra — y lo que la
    /// araña ofrece es exactamente ese lado.</summary>
    private static readonly Color Ink = new Color(0.78f, 0.58f, 1f);

    /// <summary>Nunca le gana al reflejo del espejo roto. Ver el comentario
    /// de la clase.</summary>
    private const int TurnPriority = 0;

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

    /// <summary>La última, y la única que no pide permiso: se salta la espera
    /// entre frases Y el turno. Una despedida que llega seis segundos tarde ya
    /// no es una despedida, y no hay una próxima vez donde decirla.
    ///
    /// Y es la única que SOBREVIVE a su dueña. Un enemigo muerto se borra un
    /// segundo después (`GoblinAI`), y en un segundo no se lee una frase de
    /// sesenta caracteres: el globo se queda quieto donde cayó hasta
    /// terminarla (ver `OverlaySpeechBubble.Linger`).</summary>
    public void Died()
    {
        if (deathSpoken || IsConvertedAlly()) return;
        deathSpoken = true;

        if (currentBubble != null) currentBubble.Dismiss();
        Show(Select(DeathEs, DeathEn, ref lastDeath));

        if (currentBubble == null) return;

        currentBubble.Linger(phraseRemaining);
        currentBubble = null;
    }

    /// <summary>Una al azar, pero nunca la misma dos veces seguidas: con tres
    /// o cuatro por categoría, una repetida pegada es la forma más rápida de
    /// que se note que son una lista.</summary>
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
        if (IsConvertedAlly() || Time.time < nextPhraseAt
            || string.IsNullOrEmpty(phrase)) return;

        if (!MirrorShadePhrases.TurnIsFree(this, TurnPriority)) return;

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

        // Un poco más bajo que el globo del gato: la araña es ancha y chata,
        // y a la altura de siempre el globo le quedaba despegado.
        currentBubble = OverlaySpeechBubble.Show(transform, phrase, Ink, 1.05f);
        phraseRemaining = Mathf.Clamp(phrase.Length / 14f, 3f, 6f);

        MirrorShadePhrases.TakeTurn(this, phraseRemaining, TurnPriority, SilenceBubble);
    }

    /// <summary>Lo que corre si otro le gana el turno a mitad de frase. Sin
    /// esto, el globo perdedor se quedaría en pantalla sus segundos de
    /// lectura y habría dos a la vez, que es justo lo que el turno evita.</summary>
    private void SilenceBubble()
    {
        if (currentBubble == null) return;

        currentBubble.Dismiss();
        currentBubble = null;
    }

    private void OnDestroy()
    {
        if (currentBubble != null) currentBubble.Dismiss();
    }
}
