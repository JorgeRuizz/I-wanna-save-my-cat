using System.Text;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// «Lengua desatada»: la Grieta le suelta la lengua al jugador, y cada
/// palabrota que se le escapa le cuesta salud.
///
/// ====================== NO HAY NINGUNA GROSERIA ======================
///
/// Y no es que esten tapadas: NO EXISTEN. Las palabras censuradas no salen de
/// una lista de insultos a la que despues se le pasa un filtro — se arman en
/// el momento con simbolos sueltos (`CensorGlyphs`) y un largo al azar.
///
/// Esa es la unica forma de cumplir de verdad lo que se pidio. Censurar una
/// lista real deja la lista en el codigo, y ademas la censura filtra: el largo
/// y la forma delatan la palabra, y "#$%&*" de cinco letras con una lista de
/// cinco letras detras es un acertijo con una sola respuesta. Sin original no
/// hay nada que adivinar ni nada que leer en el repositorio.
///
/// ====================== POR QUE SE INTERCALAN PALABRAS ======================
///
/// Una fila de simbolos pegados se lee como un error de fuente. Con "y", "de",
/// "que" en el medio, lo mismo pasa a leerse como una FRASE a la que le
/// taparon las partes feas, que es exactamente el chiste. Las palabras que se
/// intercalan son las mas vacias del idioma a proposito: no aportan sentido,
/// solo ritmo, asi que no pueden insinuar nada.
///
/// ====================== EL DANIO SE ACUMULA EN FRACCIONES ======================
///
/// Cada palabra censurada cuesta el 3% de la vida TOTAL. El detalle es que el
/// jugador tiene 10 de vida: el 3% son 0.3, que redondeado a entero es cero, y
/// una palabra suelta no haria nada nunca. Redondeando hacia arriba, en
/// cambio, una palabra costaria 1 — un 10%, mas del triple de lo pedido.
///
/// Asi que la deuda se guarda con decimales y se cobra cuando junta un punto
/// entero. A lo largo de la maldicion el total es exactamente el 3% por
/// palabra; lo unico que se pierde es la fraccion del final.
/// </summary>
public static class LooseTongueCurse
{
    /// <summary>Lo que cuesta cada palabra censurada, sobre la vida TOTAL y no
    /// sobre la que le queda. Es lo que se pidio, y ademas es lo correcto: un
    /// castigo proporcional a lo que te queda nunca te mata y se vuelve
    /// inofensivo justo cuando deberia dar miedo.</summary>
    internal const float FractionPerWord = 0.03f;

    /// <summary>Cuantas palabras censuradas puede tener una frase.</summary>
    private static readonly Vector2Int WordsPerPhrase = new Vector2Int(1, 5);

    /// <summary>Cada cuanto se le escapa una frase.</summary>
    private static readonly Vector2 PhraseInterval = new Vector2(3.5f, 6f);

    /// <summary>Tope de palabras censuradas en TODA la maldicion.
    ///
    /// Existe por lo que paso con las duraciones: una marca ahora puede durar
    /// hasta tres veces lo de antes (ver `RiftCurse.RollDuration`), y sin tope
    /// una «Lengua desatada» larga se volvia una sentencia de muerte en vez de
    /// una maldicion. Doce palabras son el 36% de la vida total: se siente,
    /// duele, y deja jugar.</summary>
    private const int MaxWordsPerActivation = 12;

    /// <summary>Con que se dibuja lo tapado. Simbolos de historieta, que es
    /// como se censura una palabrota desde siempre.
    ///
    /// SIN "!" NI "?", y eso lo encontro `Tools/sim_lengua.py`. Estaban, y
    /// como la frase termina en "!", una palabra que saliera "!!!!" daba
    /// "!!!!!" — que no se lee como una palabrota tapada sino como alguien
    /// gritando. El signo de la frase tiene que ser lo unico que signifique
    /// signo.</summary>
    private const string CensorGlyphs = "#@$%&*";

    /// <summary>Las palabras que se intercalan: las mas vacias que hay. No
    /// significan nada solas, que es justo lo que se les pide.</summary>
    private static readonly string[] FillerWords = { "y", "o", "tú", "de", "que", "se" };

    private static readonly Color SpeechColor = new Color(0.82f, 0.45f, 0.95f);

    private static float phraseTimer;
    private static int wordsSaid;

    /// <summary>La deuda con decimales. Ver el comentario de la clase.</summary>
    private static float pendingDamage;

    public static void Begin()
    {
        // TODO SE REINICIA ACA, no al terminar. Es la misma leccion que dejo
        // la cacería de fantasmas: si el contador se limpiara solo al final, un
        // corte brusco —morir, recargar— dejaria la cuenta vieja puesta y la
        // maldicion siguiente arrancaria con el cupo ya gastado.
        phraseTimer = Random.Range(PhraseInterval.x, PhraseInterval.y);
        wordsSaid = 0;
        pendingDamage = 0f;
    }

    public static void Tick(float dt)
    {
        if (wordsSaid >= MaxWordsPerActivation) return;

        phraseTimer -= dt;
        if (phraseTimer > 0f) return;

        phraseTimer = Random.Range(PhraseInterval.x, PhraseInterval.y);

        Speak();
    }

    /// <summary>No hay nada que limpiar: esta maldicion no deja nada prendido
    /// en el mundo — ni objetos, ni tiles, ni modificadores. Lo unico que
    /// existe es el contador, y ese lo reinicia `Begin`.
    ///
    /// Se deja igual, vacia y nombrada, porque la pregunta "y esta que deja
    /// sucio" merece una respuesta escrita en vez de un silencio.</summary>
    public static void End()
    {
        pendingDamage = 0f;
    }

    private static void Speak()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        int words = Random.Range(WordsPerPhrase.x, WordsPerPhrase.y + 1);

        // Sin pasarse del cupo de la maldicion.
        words = Mathf.Min(words, MaxWordsPerActivation - wordsSaid);
        if (words <= 0) return;

        wordsSaid += words;

        Show(playerObj.transform, BuildPhrase(words));
        ApplyDamage(playerObj, words);
    }

    /// <summary>Arma la frase: palabras tapadas con relleno en el medio.
    ///
    /// El relleno va ENTRE las censuradas y no al principio ni al final, asi
    /// que una frase de una sola palabra es una sola palabra tapada. Empezar
    /// con "y" se leeria como una frase cortada por la mitad.</summary>
    private static string BuildPhrase(int words)
    {
        StringBuilder phrase = new StringBuilder();

        for (int i = 0; i < words; i++)
        {
            if (i > 0)
            {
                phrase.Append(' ');

                // No entre TODAS: dos tapadas seguidas se leen como alguien
                // que se atropella, y eso le da ritmo a la frase.
                if (Random.value < 0.7f)
                {
                    phrase.Append(FillerWords[Random.Range(0, FillerWords.Length)]);
                    phrase.Append(' ');
                }
            }

            phrase.Append(CensoredWord());
        }

        phrase.Append('!');

        return phrase.ToString();
    }

    /// <summary>Una palabra tapada. Simbolos al azar, largo al azar: no hay
    /// palabra abajo, asi que no hay palabra que adivinar.</summary>
    private static string CensoredWord()
    {
        int length = Random.Range(3, 7);

        StringBuilder word = new StringBuilder(length);

        for (int i = 0; i < length; i++)
        {
            word.Append(CensorGlyphs[Random.Range(0, CensorGlyphs.Length)]);
        }

        return word.ToString();
    }

    /// <summary>Lo dice en voz alta, encima del jugador.
    ///
    /// Se reusa `DamageNumber`, que es el texto flotante que ya usa todo el
    /// juego —los numeros de danio, el "¡Llave!" de `LockKeyPickup`— con el
    /// mismo buscador de prefab compartido que usan los demas sistemas que lo
    /// invocan por codigo. Una burbuja de dialogo nueva para esto seria un
    /// segundo sistema de texto flotante.</summary>
    private static void Show(Transform player, string phrase)
    {
        DamageNumber prefab = HitFeedback.FindSharedDamageNumberPrefab();
        if (prefab == null) return;

        DamageNumber popup = Object.Instantiate(prefab,
            player.position + Vector3.up * 0.8f, Quaternion.identity);

        popup.Setup(phrase, SpeechColor, 1.6f, 0.45f);
    }

    /// <summary>Cobra el 3% por palabra, juntando las fracciones.</summary>
    private static void ApplyDamage(GameObject playerObj, int words)
    {
        Health health = playerObj.GetComponent<Health>();
        if (health == null) return;

        pendingDamage += health.MaxHealth * FractionPerWord * words;

        int whole = Mathf.FloorToInt(pendingDamage);
        if (whole <= 0) return;

        pendingDamage -= whole;

        health.TakeDamage(whole, playerObj.transform.position, SourceName);

        SplashOnAllies(playerObj.transform.position, whole);
    }

    /// <summary>Hasta dónde salpica la palabrota.
    ///
    /// Es el rango de "estar cerca" de este juego, el mismo que usan el aura
    /// de espinas y la varita de curación: lo que se lee como "están juntos".</summary>
    private const float SplashRadius = 5.5f;

    /// <summary>Cuántos golpes seguidos recibe cada aliado, y cada cuánto.
    /// Tres y rápidos, como se pidió: no es un golpe más fuerte, es la misma
    /// palabrota rebotando.</summary>
    private const int SplashHits = 3;
    private const float SplashInterval = 0.22f;

    /// <summary>El daño colateral a los aliados y al Centro.
    ///
    /// ====================== ANTES SE VEÍA Y NO PASABA NADA ======================
    ///
    /// El efecto salía entero —la frase censurada, el número rojo— y el daño
    /// se lo llevaba solo el jugador. Un aliado parado al lado veía la
    /// maldición y no le ocurría nada, así que la maldición no tenía ningún
    /// costo por estar acompañado.
    ///
    /// CADA ALIADO RECIBE LO MISMO QUE EL JUGADOR, TRES VECES. No es un
    /// múltiplo disfrazado: son tres impactos separados y visibles, con su
    /// número y su reacción cada uno, que es lo que hace que se lea como "la
    /// palabrota les rebotó encima" y no como un golpe grande.
    ///
    /// NO PASA POR `EnemyTargeting`: ese embudo contesta "¿es un enemigo
    /// válido?", y acá se busca exactamente lo contrario — los AMIGOS. Se
    /// listan los aliados convertidos y el Centro a mano, que son los dos
    /// tipos de acompañante que el juego tiene.
    ///
    /// UNA MALDICIÓN, UNA SECUENCIA: `splashRunning` evita que dos palabras
    /// censuradas seguidas apilen dos tandas de tres sobre el mismo aliado.</summary>
    private static bool splashRunning;

    private static void SplashOnAllies(Vector2 center, int damage)
    {
        if (splashRunning || damage <= 0) return;

        CurseSplashRunner runner = CurseSplashRunner.Get();
        if (runner == null) return;

        List<Health> victims = new List<Health>();

        foreach (Collider2D hit in Physics2D.OverlapCircleAll(center, SplashRadius))
        {
            Health health = hit.GetComponentInParent<Health>();
            if (health == null || health.CurrentHealth <= 0) continue;

            if (!IsAlly(health)) continue;
            if (victims.Contains(health)) continue;

            victims.Add(health);
        }

        if (victims.Count == 0) return;

        splashRunning = true;
        runner.StartCoroutine(SplashRoutine(victims, damage));
    }

    /// <summary>Quién cuenta como acompañante del jugador.</summary>
    private static bool IsAlly(Health health)
    {
        if (health.CompareTag("EnergyCenter")) return true;

        GoblinAI goblin = health.GetComponent<GoblinAI>();
        if (goblin != null && goblin.IsConvertedAlly) return true;

        return false;
    }

    private static IEnumerator SplashRoutine(List<Health> victims, int damage)
    {
        for (int round = 0; round < SplashHits; round++)
        {
            for (int i = 0; i < victims.Count; i++)
            {
                Health victim = victims[i];
                if (victim == null || victim.CurrentHealth <= 0) continue;

                victim.TakeDamage(damage, victim.transform.position, SourceName);

                ArrowFx.Burst(victim.transform.position, 6,
                    new Color(0.72f, 0.38f, 1f), 0.1f, 0.35f, 0.4f);
            }

            yield return new WaitForSeconds(SplashInterval);
        }

        splashRunning = false;
    }

    /// <summary>Un objeto cualquiera donde colgar la corrutina.
    ///
    /// `LooseTongueCurse` es estática —como todas las maldiciones— y una clase
    /// estática no puede correr corrutinas. En vez de volverla un componente
    /// (que cambiaría cómo la llaman `RiftCurse` y las otras cuatro), se usa un
    /// objeto mínimo que vive lo que dure la escena. Mismo criterio que
    /// `ArrowFx` con sus partículas.</summary>
    private class CurseSplashRunner : MonoBehaviour
    {
        private static CurseSplashRunner instance;

        public static CurseSplashRunner Get()
        {
            if (instance != null) return instance;

            GameObject obj = new GameObject("SalpicaduraDeMaldicion");
            instance = obj.AddComponent<CurseSplashRunner>();

            return instance;
        }
    }

    private const string SourceName = "Lengua desatada";
}
