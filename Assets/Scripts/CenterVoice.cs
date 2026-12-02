using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El Centro de Energía explicando la torre, UNA FRASE POR COSA Y EN EL MOMENTO
/// EN QUE ESA COSA APARECE.
///
/// POR QUÉ NO VA EN EL TUTORIAL. Porque en el techo esas cosas no existen: el
/// nivel 0 apaga las grietas, los cofres, las estanterías y las jaulas (ver
/// `ProceduralLevelGenerator.HideSceneFurnitureForRooftop`). Explicarlas ahí es
/// pedirle al jugador que memorice un sistema que no puede ver, y era de lejos
/// lo que más texto gastaba del tutorial viejo.
///
/// Dicho frente a la cosa, cada tema cuesta una frase en vez de un párrafo,
/// porque la mitad de la explicación ya está en pantalla. Una grieta latiendo
/// explica sola lo que es una grieta; lo único que hace falta decir es qué
/// significa.
///
/// Y RESUELVE EL AGUJERO DE SALTAR EL TUTORIAL. Antes, todo lo que el tutorial
/// contaba se perdía si el jugador apretaba "Saltar". Esto no vive en el
/// tutorial: vive en la torre, así que lo escucha igual el que lo saltó.
///
/// ESPERA A QUE HAYA CALMA, y esa es la parte que no se puede sacar. La barra de
/// diálogo BLOQUEA disparar y la daga mientras está abierta (ver `PlayerAttack`
/// y `PlayerMelee`: "si hay algo que leer, no se apunta"). Una frase que salte
/// en mitad de una oleada deja al jugador desarmado justo cuando lo están
/// rodeando. Por eso acá nada se muestra de inmediato: se encola, y sale en el
/// primer respiro — sin diálogo abierto y sin enemigos encima. Además se cierra
/// sola pasado el tiempo de lectura, así que ni olvidándola queda trabado.
/// </summary>
public static class CenterVoice
{
    private const string SpeakerName = "Centro de Energía";

    /// <summary>Radio alrededor del jugador que tiene que estar despejado para
    /// que se considere un respiro. Generoso: un goblin a cinco pasos todavía
    /// es una pelea.</summary>
    private const float CalmRadius = 7f;

    /// <summary>Cada cuánto se fija si ya hay calma. No hace falta más seguido:
    /// lo que se gana con precisión acá no se nota, y esto corre con enemigos en
    /// pantalla.</summary>
    private const float CalmCheckInterval = 0.4f;

    /// <summary>Cuánto se queda la frase si el jugador no la pasa. Dos segundos
    /// fijos más el tiempo de leerla; se cierra sola porque mientras esté
    /// abierta no se puede disparar.</summary>
    private const float BaseReadSeconds = 2f;
    private const float SecondsPerWord = 0.32f;
    private const float MaxReadSeconds = 8f;

    private static readonly Queue<string> pending = new Queue<string>();
    private static readonly Collider2D[] calmBuffer = new Collider2D[8];

    private static Runner runner;

    /// <summary>Encola una frase si ese tema todavía no se contó.
    ///
    /// MIENTRAS EL TUTORIAL CORRE, ESTO SE CALLA Y NO SE MARCA. El techo es el
    /// escenario del tutorial y la barra de diálogo es suya; una frase del
    /// Centro colándose entre dos líneas del gato sería el peor momento
    /// posible. Y no se marca el tema para que el disparador vuelva a saltar en
    /// el primer piso de verdad, que además es donde esa cosa existe de veras.
    ///
    /// La marca se pone al ENCOLAR y no al mostrar, también a propósito: si se
    /// pusiera al mostrar, un jugador que muere entre el encolado y el respiro
    /// volvería a escuchar el mismo tema en la próxima vuelta, y con el bucle
    /// temporal de este juego eso pasa seguido. Perder una frase una vez es
    /// mejor que repetirla tres.</summary>
    public static void Say(ref bool alreadyToldFlag, string body)
    {
        // LA COLA ES ESTÁTICA Y EL OBJETO QUE LA VACÍA NO. Cambiar de piso
        // —o morir— destruye la escena entera, y con ella el "VozDelCentro"
        // que estaba esperando el respiro; la frase encolada se quedaba sin
        // nadie que la dijera. Se rearma acá porque `TellFloorGoal` se llama
        // desde el `Start` del Centro, o sea una vez por piso, pase lo que pase.
        if (pending.Count > 0) EnsureRunner();

        if (alreadyToldFlag || string.IsNullOrEmpty(body)) return;
        if (!TutorialProgress.Done) return;

        alreadyToldFlag = true;

        pending.Enqueue(body);
        EnsureRunner();
    }

    // ===================================================================
    // LAS OCHO FRASES, TODAS JUNTAS Y EN UN SOLO LUGAR.
    //
    // Juntas a propósito: el tono es lo más fácil de romper de un juego, y se
    // rompe cuando las frases viven desparramadas en ocho archivos y cada una
    // se escribe un mes distinto. Acá se leen las ocho de corrido y se nota al
    // instante si una suena a manual.
    //
    // LA REGLA DE ESTILO, de PLAN 6.1: español neutro de México, nada literal
    // de manual, vocabulario de la torre (grietas, sellos, la horda, piso).
    // Pero la información de juego NO se sacrifica por el tono: cada frase
    // tiene que dejar al jugador sabiendo QUÉ HACER, no solo con una imagen
    // linda. Si una metáfora se come el dato, la metáfora está mal.
    // ===================================================================

    /// <summary>Qué se hace en un piso. Lo primero que el Centro dice al llegar
    /// a uno nuevo.</summary>
    public static void TellFloorGoal()
    {
        Say(ref CenterLoreProgress.FloorToldOnce,
            "Este piso no se cruza: se apaga.\nCierra sus grietas y la salida deja de estar sellada.");
    }

    /// <summary>La primera grieta que ve de cerca.</summary>
    public static void TellRifts()
    {
        Say(ref CenterLoreProgress.RiftsToldOnce,
            "Eso que late es una grieta. Mientras lata, la horda no se termina.\nNo cuentes enemigos: cuenta grietas.");
    }

    /// <summary>La primera horda: ahora los enemigos buscan tanto al jugador
    /// como al Centro.</summary>
    public static void TellHorde()
    {
        Say(ref CenterLoreProgress.HordeToldOnce,
            "Fíjate bien: ahora vienen por los dos.\nVan por ti y por mí.");
    }

    /// <summary>El primer jefe de grieta.</summary>
    public static void TellBoss()
    {
        Say(ref CenterLoreProgress.BossToldOnce,
            "Una grieta no muere sin más: deja parado a su guardián, con todo lo que le quedaba adentro.\nLo que guardaba, ahora lo guarda él.");
    }

    /// <summary>La primera llave que cae.</summary>
    public static void TellKeys()
    {
        Say(ref CenterLoreProgress.KeysToldOnce,
            "Tres guardianes, tres llaves.\nLa puerta de abajo pide las tres y no se conforma con dos.");
    }

    /// <summary>Cuando empieza a descifrar un sello.</summary>
    public static void TellSeals()
    {
        Say(ref CenterLoreProgress.SealsToldOnce,
            "Un sello no se rompe: se escucha hasta que cede.\nQuédate cerca y no me muevas. Yo pongo la paciencia; tú, el tiempo.");
    }

    /// <summary>La primera vez que al Centro le pegan.</summary>
    public static void TellEscort()
    {
        Say(ref CenterLoreProgress.EscortToldOnce,
            "Yo no sé defenderme. Eso te toca a ti.\nY si me apagan, se apaga también lo que te trajo hasta aquí.");
    }

    /// <summary>La primera habilidad nueva del jugador.</summary>
    public static void TellProgress()
    {
        Say(ref CenterLoreProgress.ProgressToldOnce,
            "Eso que acabas de aprender no se queda en este piso.\nBaja contigo. Por eso el fondo, que hoy parece imposible, un día no lo va a ser.");
    }

    public static void Clear()
    {
        pending.Clear();
    }

    private static void EnsureRunner()
    {
        if (runner != null) return;

        GameObject go = new GameObject("VozDelCentro");
        runner = go.AddComponent<Runner>();
    }

    /// <summary>Hay calma si no hay nada que leer y no hay enemigos cerca del
    /// jugador. Sin jugador en escena (muerto, cambiando de nivel) tampoco es
    /// momento.</summary>
    private static bool IsCalm(out Transform player)
    {
        player = null;

        if (CatDialogue.IsActive || DialogueBox.IsOpen || Time.timeScale <= 0f) return false;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return false;

        player = playerObj.transform;

        int count = Physics2D.OverlapCircleNonAlloc(player.position, CalmRadius, calmBuffer);
        for (int i = 0; i < count; i++)
        {
            Collider2D hit = calmBuffer[i];
            if (hit == null) continue;

            GoblinAI goblin = hit.GetComponent<GoblinAI>();
            if (goblin != null && !goblin.IsConvertedAlly) return false;
        }

        return true;
    }

    /// <summary>El retrato sale del núcleo dibujado por código del Centro vivo,
    /// no del `SpriteRenderer` de su raíz — ese conserva el sprite viejo del
    /// prefab y queda apagado. Mismo criterio que `RooftopTutorial`.</summary>
    private static Sprite Portrait()
    {
        EnergyCenterEffects center = Object.FindObjectOfType<EnergyCenterEffects>();
        return center != null ? center.CoreSprite : null;
    }

    private class Runner : MonoBehaviour
    {
        private float checkTimer;

        private void Update()
        {
            if (pending.Count == 0) return;

            checkTimer -= Time.unscaledDeltaTime;
            if (checkTimer > 0f) return;

            checkTimer = CalmCheckInterval;

            Transform player;
            if (!IsCalm(out player)) return;

            StartCoroutine(SayNow(pending.Dequeue()));
        }

        /// <summary>Cuanto se queda el cartel DESPUES de terminar de
        /// escribirse, si el jugador no lo cierra.
        ///
        /// ====================== SE CUENTA DESDE QUE TERMINA DE ESCRIBIR ======================
        ///
        /// Antes el reloj arrancaba al abrirlo y se estimaba por cantidad de
        /// palabras. Eso hacia que una frase larga se cerrara casi al
        /// terminar de aparecer —o antes— porque la cuenta y la maquina de
        /// escribir iban cada una por su lado.
        ///
        /// Contando desde que la ultima letra ya esta en pantalla, el tiempo
        /// de lectura es el mismo para todas las frases y es el que de verdad
        /// hace falta: cinco segundos con el texto completo delante.</summary>
        private const float SecondsAfterTyping = 5f;

        private IEnumerator SayNow(string body)
        {
            bool advanced = false;

            // ====================== AMBIENTAL: NO CANCELA LOS ATAQUES ======================
            //
            // En el tutorial el Gato explica y frenar la pelea esta bien. El
            // Centro comenta cosas EN MEDIO DEL COMBATE, y ahi apagarle los
            // ataques al jugador no es una pausa narrativa: es morirse
            // mientras lee. Ver `CatDialogue.BlocksGameplay`.
            CatDialogue.Show(SpeakerName, Portrait(), body,
                () => advanced = true, !TutorialLevel.IsActive);

            // Primero se espera a que termine de escribirse.
            while (CatDialogue.IsTypingNow && !advanced) yield return null;

            float seconds = SecondsAfterTyping;

            // `unscaledDeltaTime` por lo mismo que los carteles (ver PLAN 6.1):
            // si algo pausa el juego justo ahora, la frase tiene que cumplir su
            // tiempo igual y no quedarse congelada para siempre.
            while (seconds > 0f && !advanced)
            {
                seconds -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (!advanced) CatDialogue.Close();

            // Un respiro antes de la siguiente: dos frases pegadas se leen como
            // un muro de texto, que es justo lo que esto viene a evitar.
            yield return new WaitForSecondsRealtime(0.6f);
        }

        private static int WordCount(string body)
        {
            if (string.IsNullOrEmpty(body)) return 0;

            return body.Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries).Length;
        }
    }
}
