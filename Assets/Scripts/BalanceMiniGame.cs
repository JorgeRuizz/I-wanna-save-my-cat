using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El primer minijuego de librero: llevar el Centro de Energía hasta la llave
/// y después hasta el candado, sin caerse a un hueco ni entrar en la lava ni
/// comerse un meteorito.
///
/// ======================= CERRAR EL LIBRO NO ES PAUSAR =======================
///
/// Antes sí lo era, y era lo cómodo: al cerrar se guardaba todo y se destruía
/// el desafío, así que el jugador nunca pagaba nada por irse. Ahora son DOS
/// cosas distintas y la diferencia es el riesgo:
///
/// - **Pausar** congela el desafío de verdad. Es un botón, y hay que apretarlo.
/// - **Cerrar** solo guarda el libro. El desafío SIGUE CORRIENDO sin nadie que
///   lo mire ni que lo pueda golpear: la bola sigue su camino, los meteoritos
///   siguen cayendo y la lava sigue donde estaba.
///
/// Y como nadie puede golpear al Centro con el libro cerrado, dejarlo rodando
/// afuera termina mal casi siempre. Salvo bajo techo: un Centro dentro de un
/// refugio no lo alcanza nada (ver `AbilityBookMiniMap.IsSheltered`), así que
/// cerrar desde ahí sale gratis.
///
/// NADA DE ESTO SE EXPLICA EN NINGUNA PARTE, y es un pedido explícito. No hay
/// tutorial, no hay aviso y la página del libro no lo menciona (ver
/// `AbilityBookTestButton`, donde se quitó la línea que decía justamente lo
/// contrario). Lo único que el jugador recibe es la CONSECUENCIA: si pierde el
/// desafío con el libro cerrado, un cartel le dice que se perdió. De ahí a
/// "entonces conviene pausar" llega solo, que es como se pidió que llegara.
///
/// ======================= LOS TRES ESTADOS, Y SON TRES =======================
///
/// El pedido avisaba de un peligro concreto: que el desafío quede "activo y
/// pausado a la vez". La forma de que eso no pueda pasar es que los dos
/// estados vivan en lugares DISTINTOS y que haya un solo camino entre ellos:
///
/// - **Corriendo**: existe el objeto (`Live` no es null). Los objetos SON el
///   estado: el mapa, la bola, la cámara y los meteoritos.
/// - **Pausado**: no existe ningún objeto y hay una anotación con el checkpoint
///   (`AbilityBookProgress.PausedSession`).
/// - **Nada**: no existe el objeto y no hay anotación.
///
/// LA INVARIANTE: un desafío corriendo NO tiene anotación. Se sostiene con dos
/// reglas, y se pueden comprobar con un `grep`:
///
/// - **`Pause` es el único lugar que ESCRIBE la anotación.** Nadie más.
/// - **`Create` y `Discard` son los únicos que la BORRAN**, y los dos lo hacen
///   en el mismo momento en que el desafío pasa a existir como objetos o deja
///   de existir del todo.
///
/// `OnDestroy` ya no guarda nada, y era exactamente eso lo que hacía que
/// cerrar fuera pausar sin que nadie lo decidiera.
///
/// Las dos reglas se verifican además recorriendo TODAS las secuencias de
/// acciones de hasta siete pasos (ver `Tools/sim_pausa.py`): abrir, cerrar,
/// pausar, reanudar, morir, ganar y recargar la escena, en cualquier orden.
/// Un error de estados no se ve leyendo una línea — se ve en una secuencia.
///
/// Y AL REANUDAR UN PAUSADO, UN RESPIRO (ver `ResumeFreeze`): unos segundos
/// quietos con el estado a la vista, porque volver a un meteorito ya cayendo
/// sería un golpe que no se pudo ver venir. Al REENGANCHAR uno que seguía
/// corriendo no hay respiro ni gracia, y tiene que ser así: el desafío nunca
/// se detuvo, y detenerlo al abrir el libro sería una pausa gratis.
///
/// INTENTOS ILIMITADOS. Con el libro ABIERTO, caerse reinicia el recorrido y
/// nada más. Lo que se pierde es el tiempo, que en un juego donde la ronda
/// sigue corriendo afuera ya es bastante.
/// </summary>
public class BalanceMiniGame : MonoBehaviour
{
    /// <summary>La bola, en fracción de casilla.
    ///
    /// EL CENTRO DE ENERGÍA DE VERDAD MIDE CASI DOS CASILLAS y acá tiene que
    /// pasar por pasillos de TRES. A 0.62 le queda más de una casilla de aire
    /// repartida a los costados: suficiente para corregir adentro del pasillo
    /// en vez de ir raspando la pared, que es la diferencia entre una bola que
    /// se conduce y una que se pelea.</summary>
    private const float BallDiameter = 0.62f;

    /// <summary>Los segundos quietos al reanudar un desafío PAUSADO. Ver el
    /// comentario de la clase: es el seguro contra el golpe que no se pudo ver
    /// venir, y no se aplica al reenganchar uno que seguía corriendo.</summary>
    private const float ResumeFreeze = 2.5f;

    /// <summary>El desafío que está corriendo ahora mismo, o null.
    ///
    /// UNO SOLO A LA VEZ, igual que el libro (ver `AbilityBookWindow`, que
    /// cierra el que estuviera abierto). Es estático porque tiene que
    /// sobrevivir a la ventana que lo mostró: eso es justamente lo que
    /// significa que el desafío siga corriendo con el libro cerrado.</summary>
    public static BalanceMiniGame Live => live;
    public int Floor => floor;
    public int GameIndex => gameIndex;

    /// <summary>Reloj propio del minijuego. El gameplay real puede tener
    /// cámara lenta global, pero el reto del libro debe seguir a velocidad
    /// normal. Respeta las pausas reales (Time.timeScale == 0) y acumula solo
    /// tiempo de juego, para que los efectos y temporizadores del reto puedan
    /// compartir una misma referencia.</summary>
    public static float ChallengeDeltaTime => Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f;
    public static float ChallengeTime { get; private set; }

    private static BalanceMiniGame live;
    private static int exitRequestedFloor = -1;
    private static int exitRequestedGame = -1;
    private static string cachedProgressSessionText;
    private static int cachedProgressFloor = int.MinValue;
    private static int cachedProgressGame = int.MinValue;
    private static float cachedPausedProgress;
    private static bool cachedPausedSessionExists;

    /// <summary>Progreso actual de esta sesión. La partida viva publica su
    /// medida actual; una sesión pausada publica el último valor guardado.
    /// El texto guardado se analiza solo cuando cambia, no en cada cuadro.</summary>
    public static float ProgressFor(int floor, int gameIndex)
    {
        if (live != null && live.floor == floor && live.gameIndex == gameIndex)
            return live.currentProgress;

        string stored = AbilityBookProgress.PausedSession;
        if (string.IsNullOrEmpty(stored)) return 0f;

        RefreshPausedProgressCache(floor, gameIndex, stored);
        return cachedPausedProgress;
    }

    public static bool HasPausedSessionFor(int floor, int gameIndex)
    {
        string stored = AbilityBookProgress.PausedSession;
        if (string.IsNullOrEmpty(stored)) return false;

        RefreshPausedProgressCache(floor, gameIndex, stored);
        return cachedPausedSessionExists;
    }

    private static void RefreshPausedProgressCache(int floor, int gameIndex, string stored)
    {
        if (cachedProgressFloor != floor || cachedProgressGame != gameIndex
            || cachedProgressSessionText != stored)
        {
            AbilityBookProgress.Session session = AbilityBookProgress.LoadSession(floor, gameIndex);
            cachedProgressSessionText = stored;
            cachedProgressFloor = floor;
            cachedProgressGame = gameIndex;
            cachedPausedSessionExists = session != null;
            cachedPausedProgress = session != null && session.Progress >= 0f
                ? Mathf.Clamp01(session.Progress)
                : 0f;
        }
    }

    /// <summary>Congela y guarda el desafío que esté corriendo. Lo usa la
    /// preview del jugador para que salir del minijuego no lo deje avanzando
    /// fuera de pantalla.</summary>
    public static void PauseLive()
    {
        if (live != null) live.Pause();
    }

    private AbilityBookMiniMap map;
    private AbilityBookMiniCamera view;
    private AbilityBookBall ballBrain;

    private Transform ball;
    private Transform goal;
    private Transform keyPickup;

    private AbilityBookMeteors meteors;
    private AbilityBookDagger dagger;

    private int gameIndex;
    private int floor;

    /// <summary>La dificultad de ESTE desafío, y no la de la partida.
    ///
    /// EL MINIJUEGO TIENE LA SUYA, que se pregunta cada vez que se empieza o
    /// se reintenta (ver `ShowDifficultyMenu`). Antes salía de
    /// `GameDifficulty.Current`, o sea que un jugador que eligió Fácil al
    /// empezar la torre no podía probar un desafío en Difícil sin reiniciar la
    /// partida entera. De ella salen el largo del recorrido, cuántos peligros
    /// hay y cuánto tiempo queda.</summary>
    private DifficultyLevel difficulty;

    /// <summary>La semilla del mapa. Se guarda aparte del mapa porque
    /// "volver a intentarlo" la necesita DESPUÉS de haber destruido todo: un
    /// reintento vuelve al MISMO recorrido, que es lo que hace que lo
    /// aprendido en el intento anterior sirva para algo.</summary>
    private int seed;

    /// <summary>La bola con la que se armó. Se guarda porque reanudar después
    /// de una pausa vuelve a construir todo, y para eso hace falta el mismo
    /// sprite con el que empezó.</summary>
    private Sprite ballSprite;

    private bool hasKey;
    private int falls;
    private float elapsed;
    private bool finished;

    /// <summary>El reloj llegó a cero. ES UN CERROJO DE UNA SOLA VEZ.
    ///
    /// Se pidió que la muerte y el Game Over ocurran UNA vez aunque varias
    /// cosas estén mirando el reloj, y la forma de garantizarlo no es revisar
    /// quién lo mira: es que el primero que llegue cierre la puerta. Igual que
    /// `AbilityBookBall.Falling`, que existe por exactamente el mismo motivo
    /// —la bola pasaba varios cuadros encima del mismo hueco y cada uno
    /// descontaba un intento.
    ///
    /// Va ACOMPAÑADO de `finished`, que corta `Update` en la línea siguiente:
    /// dos cerrojos independientes para que ninguna de las dos formas de
    /// volver a entrar alcance sola.</summary>
    private bool timedOut;

    /// <summary>El desafío está terminando: ganado o muerto por reloj.
    ///
    /// LO QUE PROTEGE ES UNA CORRUTINA. Las dos formas de terminar se tomán
    /// su tiempo —la explosión roja, el estallido verde— y recién después
    /// destruyen todo y muestran el cartel. Si el jugador cierra el libro en
    /// ese medio segundo, `Detach` destruiría el objeto y mataría la corrutina
    /// a mitad: ni cartel, ni aviso, ni desafío. Con esta bandera, `Detach`
    /// la deja terminar.</summary>
    private bool ending;

    /// <summary>La recompensa ya se entregó en ESTE intento.
    ///
    /// CERROJO DE UNA SOLA VEZ, igual que `timedOut`. Se pidió explícitamente
    /// que la recompensa no se duplique "si se ejecutan varios eventos de
    /// victoria", y la garantía no es contar los eventos: es que el primero
    /// cierre la puerta. Un intento nuevo es un objeto nuevo, así que la
    /// bandera vuelve a false sola — que es justo lo que permite volver a
    /// jugar un desafío ya vencido y ganar otra mejora.</summary>
    private bool rewarded;

    /// <summary>Qué dejó la última victoria, para poder contarlo.</summary>
    private AbilityBookRewards.Result reward;

    /// <summary>La habilidad que enseña ESTE librero. Sorteada al empezar la
    /// partida y guardada con ella (ver `AbilityBookProgress.AbilityFor`): no
    /// se vuelve a sortear por reabrir el libro ni por reintentar.</summary>
    private SpecialAbilityType ability;

    /// <summary>True mientras el libro está abierto mostrando ESTE desafío.
    ///
    /// ES LA DIFERENCIA ENTRE CAERSE Y PERDER. Con el libro abierto, caerse
    /// cuesta el camino andado; con el libro cerrado, cuesta el desafío (ver
    /// `HandleFall`). Nada más en todo el archivo cambia de comportamiento con
    /// esta bandera, y es a propósito: los peligros, la física y los
    /// temporizadores corren exactamente igual estén mirando o no.</summary>
    private bool attended;

    /// <summary>Mientras es true, nada se mueve y nada lastima. Es el respiro
    /// de la reanudación.</summary>
    /// <summary>Cuantas cosas estan pidiendo que el minijuego este quieto.
    ///
    /// ====================== SE CUENTA, NO ES UN BOOL ======================
    ///
    /// Era un bool y con un solo cliente alcanzaba: el respiro al reanudar
    /// (`ResumeRoutine`). Ahora hay dos, porque los carteles de checkpoint
    /// tambien congelan, y los dos se pueden superponer — el jugador llega a
    /// una vela durante el respiro de arranque. Con un bool, el que termine
    /// primero descongela por el otro, y la bola arranca a rodar con el cartel
    /// todavia abierto.
    ///
    /// Es el mismo razonamiento que `PlayerInputLock` y que la pausa del loot
    /// en `PickupBase`, y el mismo cuidado: quien toma una la suelta una sola
    /// vez (ver `MenuFreeze`).</summary>
    private int freezeHolds;

    private bool frozen => freezeHolds > 0;

    /// <summary>Congela o descongela, una vez por cliente.</summary>
    private void AddFreezeHold()
    {
        freezeHolds++;
        ApplyFreeze();
    }

    private void ReleaseFreezeHold()
    {
        freezeHolds = Mathf.Max(0, freezeHolds - 1);
        ApplyFreeze();
    }

    private void ApplyFreeze()
    {
        // UN DESAFIO TERMINADO NO SE DESCONGELA NUNCA. `WinRoutine` congela la
        // bola a mano para que se quede quieta durante la celebracion, y esa
        // congelacion no pasa por la cuenta. Sin esta guarda, soltar un hold
        // justo despues la pondria a rodar en medio del festejo.
        //
        // Hoy no se puede llegar a esa combinacion —con el minijuego congelado
        // `Update` ni siquiera comprueba la meta, asi que no se puede ganar con
        // un cartel abierto— pero depender de eso es depender de que nadie
        // mueva ninguna de las dos cosas.
        bool freeze = frozen || finished;

        if (ballBrain != null) ballBrain.SetFrozen(freeze);
        if (meteors != null) meteors.SetFrozen(freeze);
    }

    /// <summary>La congelacion del cartel de checkpoint. Guardada con su propia
    /// bandera para que no se pueda tomar ni soltar dos veces por mas vueltas
    /// que de el cierre del cartel.</summary>
    private bool menuFreezeHeld;

    private void MenuFreeze()
    {
        if (menuFreezeHeld) return;

        menuFreezeHeld = true;
        AddFreezeHold();
    }

    private void MenuUnfreeze()
    {
        if (!menuFreezeHeld) return;

        menuFreezeHeld = false;
        ReleaseFreezeHold();
    }

    /// <summary>La página donde se está mostrando, y el objeto que cuelga de
    /// ella. Todo lo que es de la ventana vive ahí abajo y muere con ella; lo
    /// que es del desafío vive en la raíz de la escena.</summary>
    private RectTransform hostPage;
    private GameObject pageHost;
    private PageLink link;

    /// <summary>El botón de pausa. Se guarda para poder esconderlo al ganar:
    /// un desafío terminado no tiene nada que congelar, y dejar el botón
    /// puesto ofrece una acción que no puede hacer nada bueno.</summary>
    private GameObject pauseButton;

    /// <summary>Hay que volver a escribir los carteles de la página en el
    /// próximo cuadro.
    ///
    /// NO ES PEREZA, ES UN PROBLEMA DE ORDEN. La ventana arma la página
    /// IZQUIERDA —donde se engancha esto— antes que la derecha, que es donde
    /// viven los carteles (ver `AbilityBookWindow.Build`). O sea que cuando
    /// `Attach` corre, los `Text` todavía no existen y escribirles no hace
    /// nada.
    ///
    /// Antes no se notaba porque el respiro de arranque los reescribía cada
    /// cuadro y tapaba el agujero. Al reenganchar un desafío que seguía
    /// corriendo no hay respiro, así que el agujero quedaba a la vista: el
    /// jugador reabría el libro y leía "Resultado: —" sobre una partida a
    /// medio camino.</summary>
    private bool labelsDirty;

    /// <summary>El reloj dibujado sobre el tablero. Null con el libro
    /// cerrado, que es cuando no hay dónde dibujarlo — el reloj CORRE igual,
    /// lo que no hay es quien lo mire.</summary>
    private Text timeLabel;
    private Image progressBarFill;
    private const float ProgressRefreshInterval = 0.1f;
    private float progressRefreshTimer;
    private float currentProgress;

    // ================================================== el punto de entrada

    /// <summary>Lo que hace el libro al abrirse. Mira en qué estado está el
    /// desafío y muestra lo que corresponda.
    ///
    /// LAS TRES RAMAS SON LOS TRES ESTADOS del comentario de la clase, y están
    /// en este orden por un motivo: primero lo que ya está corriendo (que no
    /// se puede interrumpir sin regalar una pausa), después lo pausado (que
    /// pide permiso antes de volver a arrancar) y al final lo que no
    /// existe.</summary>
    public static void Show(RectTransform page, Sprite ballSprite, int gameIndex)
    {
        Show(page, ballSprite, gameIndex, false);
    }

    /// <summary>El libro físico del mapa vuelve a abrir directamente una
    /// sesión pausada al interactuar. El archivo conserva su menú REANUDAR.</summary>
    public static void Show(RectTransform page, Sprite ballSprite, int gameIndex,
        bool resumeSavedSessionImmediately)
    {
        if (page == null) return;

        // Solo puede existir un desafío vivo. Esta guarda cubre aperturas
        // directas además del cierre normal de la ventana anterior.
        if (AshBridgeMiniGame.Live != null) AshBridgeMiniGame.Live.Pause();

        int floor = EnergyCenterBallLibrary.CurrentFloor;

        // 1) SIGUE CORRIENDO: se reengancha y listo. Sin menú, sin respiro y
        //    sin gracia — esté el Centro en peligro o bajo techo, el desafío
        //    nunca se detuvo y abrir el libro no lo detiene.
        if (live != null && live.floor == floor && live.gameIndex == gameIndex)
        {
            live.Attach(page);
            return;
        }

        // Otro desafío corriendo. No puede pasar hoy —existe un solo minijuego
        // y un solo libro a la vez— pero si algún día pasa, el que estaba se
        // pausa en vez de perderse: la anotación es de a una (ver
        // `AbilityBookProgress`), así que dos corriendo no se podrían guardar.
        if (live != null) live.Pause();

        // 2) PAUSADO: el menú de pausa, que es lo que se pidió mostrar al
        //    reabrir. No se arranca solo — reanudar es una decisión.
        AbilityBookProgress.Session saved = AbilityBookProgress.LoadSession(floor, gameIndex);

        if (saved != null)
        {
            if (resumeSavedSessionImmediately)
                Create(page, ballSprite, gameIndex, saved.Difficulty, saved.Seed, saved);
            else
                ShowPauseMenu(page, ballSprite, gameIndex, saved);
            return;
        }

        // 3) NADA: se pregunta la dificultad antes de armar nada. No se
        //    hereda la de la partida: este desafío elige la suya.
        ShowDifficultyMenu(page, ballSprite, gameIndex);
    }

    public static bool ConsumeExitRequest(int floor, int gameIndex)
    {
        if (exitRequestedFloor != floor || exitRequestedGame != gameIndex) return false;
        exitRequestedFloor = -1;
        exitRequestedGame = -1;
        return true;
    }

    // ================================================================ carteles

    /// <summary>El cartel de elegir dificultad: lo primero que se ve de un
    /// desafío que todavía no existe.
    ///
    /// SE PREGUNTA CADA VEZ QUE SE EMPIEZA O SE REINTENTA, que es lo que se
    /// pidió, y tiene sentido aparte del pedido: la dificultad de la PARTIDA
    /// se elige una sola vez y dura toda la torre (ver `GameDifficulty`),
    /// mientras que un desafío de librero dura unos minutos y se puede repetir.
    /// Atarlo a la otra significaría que un jugador que empezó en Fácil no
    /// puede probarse nunca en Difícil.
    ///
    /// SE MUESTRA EL RELOJ DE CADA UNA, porque es la diferencia que el jugador
    /// no puede adivinar. Que en Difícil el mapa sea más largo y caigan más
    /// meteoritos se descubre jugando; cuántos minutos hay, no.</summary>
    private static void ShowDifficultyMenu(RectTransform page, Sprite ballSprite, int gameIndex)
    {
        // LA HOJA VUELVE A "SIN ELEGIR" MIENTRAS SE ELIGE. Si no, se queda
        // mostrando el rango de la dificultad del intento ANTERIOR mientras el
        // jugador está leyendo los tres botones para cambiarla — o sea
        // justamente el tipo de dato viejo que se pidió evitar. Los rangos de
        // las tres están en los botones, que es donde se comparan.
        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window != null && window.RewardLabel != null)
        {
            window.RewardLabel.text = "Recompensa:  elige la dificultad";
        }

        AbilityBookPageMenu.Show(page, "ELIGE LA DIFICULTAD",
            new[] { "Reloj que tendrás y niveles que deja vencerlo." },
            new[]
            {
                DifficultyOption(page, ballSprite, gameIndex, DifficultyLevel.Facil,
                    new Color(0.22f, 0.42f, 0.28f, 0.92f)),
                DifficultyOption(page, ballSprite, gameIndex, DifficultyLevel.Normal,
                    new Color(0.22f, 0.32f, 0.46f, 0.92f)),
                DifficultyOption(page, ballSprite, gameIndex, DifficultyLevel.Dificil,
                    new Color(0.48f, 0.22f, 0.18f, 0.92f)),
            });
    }

    private static AbilityBookPageMenu.Option DifficultyOption(RectTransform page,
        Sprite ballSprite, int gameIndex, DifficultyLevel level, Color color)
    {
        return new AbilityBookPageMenu.Option
        {
            // EL RANGO SALE DE `AbilityBookRewards` Y NO DE UN TEXTO ESCRITO
            // A MANO. Es el mismo método que consulta la hoja derecha y el
            // mismo que usa la entrega de la recompensa, así que los tres no
            // pueden decir cosas distintas — que es exactamente lo que se
            // pidió evitar.
            Label = DifficultyName(level).ToUpper()
                + "   ·   " + Clock(TimeLimit(level))
                + "   ·   " + CompactRange(level),
            Color = color,
            Emblem = level == DifficultyLevel.Facil ? BannerSymbols.Leaf
                : level == DifficultyLevel.Normal ? BannerSymbols.Star : BannerSymbols.Flame,

            // SEMILLA NUEVA. Elegir dificultad es empezar de cero: el largo
            // del recorrido sale de la dificultad, así que el mapa de Fácil no
            // es el mismo mapa de Difícil ni podría serlo.
            Action = () => Create(page, ballSprite, gameIndex, level,
                Random.Range(int.MinValue, int.MaxValue), null),
        };
    }

    /// <summary>El cartel de pausa: el estado real del desafío congelado.
    ///
    /// MUESTRA EL TIEMPO QUE QUEDA, no el que pasó. Un desafío retomado puede
    /// ser de hace diez segundos o de hace tres rondas, y lo que el jugador
    /// necesita decidir es si le alcanza — para eso sirve "2:14", no
    /// "llevas 2:46 jugando".</summary>
    private static void ShowPauseMenu(RectTransform page, Sprite ballSprite, int gameIndex,
        AbilityBookProgress.Session saved)
    {
        float remaining = Mathf.Max(0f, TimeLimit(saved.Difficulty) - saved.Elapsed);

        AbilityBookPageMenu.Show(page, "DESAFÍO EN PAUSA",
            new[]
            {
                "Tiempo restante:  " + Clock(remaining),
                saved.HasKey ? "Llave:  en tu poder" : "Llave:  sin encontrar",
                "Dificultad:  " + DifficultyName(saved.Difficulty)
                    + "   ·   caídas:  " + saved.Falls,
            },
            new[]
            {
                new AbilityBookPageMenu.Option
                {
                    Label = "REANUDAR",
                    Emblem = PauseMenuGlyphs.Play,
                    Color = AbilityBookPageMenu.GoColor,
                    Action = () => Create(page, ballSprite, gameIndex,
                        saved.Difficulty, saved.Seed, saved),
                },
            });
    }

    /// <summary>El cartel de victoria, sobre el tablero. La recompensa queda
    /// visible brevemente y `AbilityBookWindow` cierra el libro al terminar la
    /// pausa; los desafíos vencidos se pueden rejugar desde el archivo.</summary>
    private static void ShowVictoryMenu(RectTransform page, string[] lines)
    {
        AbilityBookPageMenu.Show(page, "¡CANDADO ABIERTO!", lines,
            new AbilityBookPageMenu.Option[0]);

        // La recompensa queda legible como cierre de la secuencia. Después el
        // libro se cierra y el ejemplar del mundo pasa a seguir al Centro.
        AbilityBookWindow.CloseCurrentAfter(2.5f);
    }

    /// <summary>El rango de mejora, corto, para que entre en un botón.</summary>
    private static string CompactRange(DifficultyLevel level)
    {
        int min, max;
        AbilityBookRewards.LevelRange(level, out min, out max);

        return min == max ? "+" + min : "+" + min + " a " + max;
    }

    /// <summary>El Game Over del desafío.
    ///
    /// PANTALLA SIMPLE, DOS BOTONES Y NADA MÁS, tal como se pidió. No lleva
    /// resumen del intento: lo que el jugador necesita acá es volver a
    /// intentarlo, y todo lo demás —qué enseña el librero, en qué nivel está,
    /// qué deja cada dificultad— sigue a la vista en la hoja derecha, que no
    /// se convierte en un menú de estados.
    ///
    /// VOLVER A INTENTARLO REPITE EL MISMO MAPA, y es la decisión de diseño
    /// más discutible de acá, así que conviene dejarla escrita. Con un mapa
    /// nuevo en cada intento, lo único que el jugador se lleva de haber
    /// perdido es que perdió: no sabe dónde estaba la llave porque la próxima
    /// vez va a estar en otro lado, y el reloj se vuelve una lotería. Con el
    /// mismo mapa, el segundo intento ES el primero mejor jugado — ya sabe
    /// adónde ir y puede gastar el tiempo en llegar bien.
    ///
    /// Cambiar la dificultad, en cambio, sortea un mapa nuevo: no queda otra,
    /// porque el largo del recorrido sale justamente de la dificultad.</summary>
    private static void ShowGameOverMenu(RectTransform page, Sprite ballSprite, int floor,
        int gameIndex, DifficultyLevel level, int seed, bool timedOut)
    {
        // AQUI SE CUENTA EL INTENTO PERDIDO, Y SOLO AQUI.
        //
        // Es el unico lugar por el que pasan las dos formas de perder —el
        // Centro reventado y el reloj agotado— y pasa UNA vez por intento.
        // Contar en cada camino de derrota habria dado el conteo doble que el
        // encargo pide evitar: la muerte por reloj recorre dos de esos
        // caminos antes de llegar hasta aca.
        //
        // Ojo: esto NO cuenta caidas. Una caida es un tropiezo del que la
        // bola vuelve (`AbilityBookProgress.Session.Falls` ya las llevaba);
        // un intento perdido es esto.
        if (MiniGameAttempts.RegisterFailure(floor, gameIndex))
        {
            ShowHelpMenu(page, ballSprite, gameIndex, level, seed, floor, timedOut);
            return;
        }

        AbilityBookPageMenu.Show(page, timedOut ? "TIEMPO AGOTADO" : "GAME OVER",
            timedOut ? new[] { "Se agotó el tiempo del desafío.", "Al reintentar empezarás desde cero." } : null,
            new[]
            {
                new AbilityBookPageMenu.Option
                {
                    Label = "VOLVER A INTENTAR",
                    Emblem = PauseMenuGlyphs.Restart,
                    Color = AbilityBookPageMenu.GoColor,
                    Action = () => RetryAfterGameOver(page, ballSprite, floor,
                        gameIndex, level, seed, timedOut),
                },
                new AbilityBookPageMenu.Option
                {
                    Label = "CAMBIAR DIFICULTAD",
                    Emblem = BannerSymbols.Star,
                    Color = AbilityBookPageMenu.SideColor,
                    Action = () => ShowDifficultyMenu(page, ballSprite, gameIndex),
                },
            });
    }

    /// <summary>Arma un desafío desde cero, o retoma uno pausado.
    ///
    /// ES EL ÚNICO LUGAR QUE BORRA LA ANOTACIÓN DE PAUSA, y de ahí sale media
    /// invariante: desde el momento en que el desafío existe como objetos, no
    /// existe como anotación. Ver el comentario de la clase.</summary>
    /// <summary>La ayuda que sale cada diez intentos perdidos: te ofrece
    /// bajarle un punto a la dificultad.
    ///
    /// NO PAUSA NADA, y no hace falta ningun cuidado especial para eso: este
    /// menu sale en el mismo momento y en el mismo lugar que el de Game Over
    /// que reemplaza, o sea con el intento ya terminado. El mundo de afuera
    /// nunca dejo de andar — este libro no pausa (ver el comentario de la
    /// clase).
    ///
    /// EN DIFICULTAD FACIL NO HAY NADA QUE BAJAR, asi que ahi la oferta se
    /// convierte en el Game Over de siempre con la frase de aliento encima:
    /// ofrecer algo que no existe seria peor que no ofrecer nada.</summary>
    private static void ShowHelpMenu(RectTransform page, Sprite ballSprite, int gameIndex,
        DifficultyLevel level, int seed, int floor, bool timedOut = false)
    {
        DifficultyLevel easier = EasierThan(level);

        List<AbilityBookPageMenu.Option> options = new List<AbilityBookPageMenu.Option>();

        if (easier != level)
        {
            options.Add(new AbilityBookPageMenu.Option
            {
                Label = "BAJAR A " + DifficultyName(easier).ToUpper(),
                Color = AbilityBookPageMenu.GoColor,

                // Semilla nueva: el recorrido de una dificultad no es el de
                // otra (cambia el largo y los peligros), asi que reusar la
                // vieja daria un mapa que no corresponde al nivel elegido.
                Action = () => Create(page, ballSprite, gameIndex, easier, Random.Range(1, 999999), null),
            });
        }

        options.Add(new AbilityBookPageMenu.Option
        {
            Label = "VOLVER A INTENTAR",
            Emblem = PauseMenuGlyphs.Restart,
            Color = AbilityBookPageMenu.SideColor,
            Action = () => RetryAfterGameOver(page, ballSprite, floor,
                gameIndex, level, seed, timedOut),
        });

        options.Add(new AbilityBookPageMenu.Option
        {
            Label = "CAMBIAR DIFICULTAD",
            Emblem = BannerSymbols.Star,
            Color = AbilityBookPageMenu.SideColor,
            Action = () => ShowDifficultyMenu(page, ballSprite, gameIndex),
        });

        AbilityBookPageMenu.Show(page,
            MiniGameAttempts.FailuresOf(floor, gameIndex) + " INTENTOS",
            timedOut
                ? new[] { MiniGameAttempts.Phrase(), "Se agotó el tiempo. Al reintentar empezarás desde cero." }
                : new[] { MiniGameAttempts.Phrase() },
            options.ToArray());
    }

    /// <summary>Inicia otro intento desde el menú de derrota. El reloj agota
    /// también los atajos de ESTE desafío; una caída u otra derrota conserva
    /// los checkpoints según las reglas actuales.</summary>
    private static void RetryAfterGameOver(RectTransform page, Sprite ballSprite,
        int floor, int gameIndex, DifficultyLevel level, int seed, bool timedOut)
    {
        if (timedOut)
            MiniGameCheckpoints.Clear(floor, gameIndex);

        Create(page, ballSprite, gameIndex, level, seed, null);
    }

    /// <summary>La dificultad de un escalon mas abajo. Facil devuelve Facil:
    /// no hay nada debajo.</summary>
    private static DifficultyLevel EasierThan(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Dificil: return DifficultyLevel.Normal;
            case DifficultyLevel.Normal: return DifficultyLevel.Facil;
            default: return DifficultyLevel.Facil;
        }
    }

    private static BalanceMiniGame Create(RectTransform page, Sprite ballSprite, int gameIndex,
        DifficultyLevel difficulty, int seed, AbilityBookProgress.Session saved)
    {
        // EL OBJETO VA EN LA RAÍZ DE LA ESCENA Y NO COLGADO DE LA PÁGINA, y
        // este cambio es el que hace posible todo lo demás. Colgado de la
        // página, cerrar el libro lo destruía — o sea que cerrar era perder, y
        // por eso cerrar tenía que guardar. En la raíz, cerrar el libro no lo
        // toca y el desafío puede seguir corriendo.
        GameObject obj = new GameObject("DesafioDelLibro");

        BalanceMiniGame game = obj.AddComponent<BalanceMiniGame>();
        game.gameIndex = gameIndex;
        game.ballSprite = ballSprite;
        game.difficulty = difficulty;
        game.seed = seed;
        game.Build(page, saved);

        return game;
    }

    // ================================================================ armado

    private void Build(RectTransform page, AbilityBookProgress.Session saved)
    {
        floor = EnergyCenterBallLibrary.CurrentFloor;
        ability = AbilityBookProgress.AbilityFor(floor, gameIndex);

        // EL MAPA Y LA CÁMARA SE QUEDAN EN LA RAÍZ DE LA ESCENA, no cuelgan
        // del libro. El libro vive adentro de un Canvas en Screen Space -
        // Camera, que tiene su propia escala: un tilemap colgado ahí queda a
        // merced de esa escala. La vida se maneja a mano en `OnDestroy`.
        map = AbilityBookMiniMap.Create(seed, LengthFactor(seed, difficulty), HazardLevel(difficulty));

        BuildBall(ballSprite);
        BuildKey();
        BuildGoal();

        // LA CAMARA SE ARMA ANTES QUE LOS METEORITOS, y el orden importa: los
        // meteoritos le preguntan donde esta su borde de arriba para nacer
        // fuera del cuadro (ver `AbilityBookMeteors`). Al reves, nacerian con
        // la camara en null y volverian a la altura fija de antes, que es el
        // bug que se vino a corregir — y encima en silencio.
        view = AbilityBookMiniCamera.Create(ball, map.Bounds);

        meteors = AbilityBookMeteors.Create(map, ball, view, HazardLevel(difficulty), HandleMeteorHit);

        if (saved != null) RestoreFrom(saved);

        // Desde acá el desafío existe como objetos, así que no puede seguir
        // existiendo como anotación. Ver el comentario de la clase.
        AbilityBookProgress.ClearSession();
        live = this;

        Attach(page);

        StartCoroutine(ResumeRoutine(saved != null));
    }

    /// <summary>Cuánto más largo que el recorrido corto es ESTE.
    ///
    /// DE DOS A TRES VECES, sorteado, y la dificultad mueve el rango: en suave
    /// cae en la parte baja y en bravo en la alta. Se siembra con la misma
    /// semilla del mapa para que un desafío retomado mida lo mismo que cuando
    /// se dejó — si el largo se volviera a sortear, el mapa sería el mismo y la
    /// sala tendría otro tamaño.</summary>
    private static float LengthFactor(int seed, DifficultyLevel level)
    {
        Random.State before = Random.state;
        Random.InitState(seed);

        float low, high;

        switch (level)
        {
            case DifficultyLevel.Facil: low = 2.0f; high = 2.4f; break;
            case DifficultyLevel.Dificil: low = 2.6f; high = 3.0f; break;
            default: low = 2.3f; high = 2.8f; break;
        }

        float factor = Random.Range(low, high);

        Random.state = before;
        return factor;
    }

    /// <summary>0 suave, 1 normal, 2 bravo. Lo usan la lava y los
    /// meteoritos.</summary>
    private static int HazardLevel(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return 0;
            case DifficultyLevel.Dificil: return 2;
            default: return 1;
        }
    }

    /// <summary>Cuánto tiempo hay para abrir el candado, en segundos.
    ///
    /// GENEROSOS A PROPÓSITO, Y ESTE ES EL LUGAR PARA AJUSTARLOS. Están
    /// pensados para que el recorrido COMPLETO entre con aire —cruzar el mapa,
    /// encontrar la llave, volver al candado— mientras el movimiento a golpes
    /// de daga se termina de afinar. Hay lugar para caerse un par de veces y
    /// volver.
    ///
    /// La escala entre las tres es suave —un minuto entre cada una— porque la
    /// dificultad ya cambia otras DOS cosas que pesan más: el recorrido es más
    /// largo y caen más meteoritos. Si además el reloj se partiera a la mitad,
    /// Difícil no sería más difícil, sería otro juego.
    ///
    /// SIGUEN SOBRANDO CON EL PASILLO NUEVO. Desde que el mapa dejó de ser un
    /// laberinto, el recorrido mide entre 352 y 454 casillas y se hace en unos
    /// 2.0 a 2.5 minutos limpios (ver `Tools/sim_pasillo.py`, que lo mide).
    /// O sea que hasta Difícil deja casi el doble del tiempo que hace falta:
    /// el reloj sigue siendo un techo para los errores, no una carrera.</summary>
    private static float TimeLimit(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return 360f;     // 6:00
            case DifficultyLevel.Dificil: return 240f;   // 4:00
            default: return 300f;                        // 5:00
        }
    }

    /// <summary>Cuánto queda, en segundos. Nunca negativo.</summary>
    private float Remaining
    {
        get { return Mathf.Max(0f, TimeLimit(difficulty) - elapsed); }
    }

    /// <summary>Segundos a "M:SS". En segundos pelados —"Tiempo: 184"— el
    /// número no se lee como tiempo.</summary>
    private static string Clock(float seconds)
    {
        int total = Mathf.Max(0, Mathf.CeilToInt(seconds));

        return (total / 60) + ":" + (total % 60).ToString("00");
    }

    private static IEnumerator WaitChallengeSeconds(float seconds)
    {
        float elapsed = 0f;
        while (elapsed < seconds)
        {
            elapsed += ChallengeDeltaTime;
            yield return null;
        }
    }

    private static string DifficultyName(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return "Fácil";
            case DifficultyLevel.Dificil: return "Difícil";
            default: return "Normal";
        }
    }

    private void RestoreFrom(AbilityBookProgress.Session saved)
    {
        hasKey = saved.HasKey;
        falls = saved.Falls;
        elapsed = saved.Elapsed;

        if (ballBrain != null) ballBrain.Respawn(new Vector2(saved.BallX, saved.BallY));
        if (hasKey && keyPickup != null) keyPickup.gameObject.SetActive(false);

        currentProgress = saved.Progress >= 0f
            ? Mathf.Clamp01(saved.Progress)
            : (map != null && ball != null ? Mathf.Clamp01(map.ProgressAt(ball.position)) : 0f);
        RefreshProgress();

        RefreshGoalColor();
    }

    // =============================================================== la bola

    private void BuildBall(Sprite sprite)
    {
        GameObject obj = new GameObject("BolaDelMinijuego");
        obj.transform.SetParent(map.transform, true);
        obj.transform.position = map.BallStart;

        // EL DIBUJO VA EN UN HIJO: la bola gira, y si el que girara fuera el
        // objeto con el collider, el collider giraría con él.
        GameObject artObj = new GameObject("Dibujo");
        artObj.transform.SetParent(obj.transform, false);

        SpriteRenderer renderer = artObj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = 5;

        obj.transform.localScale = Vector3.one * BallDiameter;

        CircleCollider2D collider = obj.AddComponent<CircleCollider2D>();
        collider.radius = 0.5f;

        // AHORA SÍ REBOTA, y es lo contrario de lo que estaba antes. Con el
        // movimiento por teclas, rebotar se sentía como si el mapa te
        // empujara; con el movimiento a golpes, el rebote ES la mecánica: la
        // pared te devuelve con un ángulo y te deja una bola viva en una
        // dirección nueva, que hay que leer y corregir.
        //
        // ESTE MATERIAL ES TODO EL REBOTE. No hay ningún multiplicador extra
        // al chocar (ver `AbilityBookBall`, que explica por qué se quitó): el
        // rebote amortigua la componente NORMAL del choque y el rozamiento
        // cero deja intacta la tangencial. De ahí sale, gratis, que raspar una
        // pared de costado casi no frene y chocarla de frente sí.
        //
        // 0.75 y no menos porque la distancia va con el CUADRADO de la
        // velocidad: conservar tres cuartos de la velocidad es conservar poco
        // más de la mitad del recorrido, que es un rebote que se siente y
        // deja la bola viva. A 0.6 ya se moría en el segundo choque.
        collider.sharedMaterial = new PhysicsMaterial2D("BolaDelLibro")
        {
            bounciness = BallBounciness,
            friction = 0f,
        };

        Rigidbody2D body = obj.AddComponent<Rigidbody2D>();
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;

        ballBrain = obj.AddComponent<AbilityBookBall>();
        ballBrain.Setup(map, artObj.transform, HandleFall);

        // EL RASTRO ELÉCTRICO: dibuja por dónde pasó el Centro en cada
        // impulso (ver `AbilityBookSparkTrail`). Cuelga del mapa y no de la
        // bola a propósito — las chispas se QUEDAN donde caen, así que moverse
        // con su dueño las arrastraría y dejaría de ser un camino para ser una
        // cola pegada al objeto.
        ballBrain.SetTrail(AbilityBookSparkTrail.Attach(obj.transform, map.transform));

        ball = obj.transform;
    }

    // ========================================================= llave y candado

    private void BuildKey()
    {
        GameObject obj = new GameObject("LlaveDelMinijuego");
        obj.transform.SetParent(map.transform, true);
        obj.transform.position = map.Key;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();

        renderer.sprite = BalanceRelics.Key;
        renderer.sortingOrder = 4;

        obj.transform.localScale = Vector3.one * 0.7f;
        obj.AddComponent<Bobbing>();

        keyPickup = obj.transform;
    }

    private SpriteRenderer lockArt;

    private void BuildGoal()
    {
        GameObject obj = new GameObject("CandadoDelMinijuego");
        obj.transform.SetParent(map.transform, true);
        obj.transform.position = map.Goal;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = GlowSpriteFactory.Halo;
        renderer.sortingOrder = 3;

        GameObject face = new GameObject("Cerradura");
        face.transform.SetParent(obj.transform, false);
        face.transform.localScale = Vector3.one * 0.8f;
        lockArt = face.AddComponent<SpriteRenderer>();
        lockArt.sortingOrder = 4;

        obj.AddComponent<Bobbing>();

        goal = obj.transform;
        RefreshGoalColor();
    }

    /// <summary>El arco se abre al recoger la llave. Se actualiza también
    /// al reanudar una partida que ya la tenía.</summary>
    private void RefreshGoalColor()
    {
        if (goal == null) return;

        SpriteRenderer renderer = goal.GetComponent<SpriteRenderer>();
        if (renderer == null) return;

        if (lockArt != null) lockArt.sprite = hasKey ? BalanceRelics.Open : BalanceRelics.Closed;
        renderer.color = hasKey
            ? new Color(0.45f, 1f, 0.6f, 0.8f)
            : new Color(0.9f, 0.35f, 0.35f, 0.45f);
    }

    /// <summary>Flota en el lugar. Un objeto quieto sobre un piso plano se
    /// confunde con el piso; uno que respira se lee como algo que te está
    /// esperando.</summary>
    private class Bobbing : MonoBehaviour
    {
        private Vector3 origin;
        private Vector3 baseScale;
        private float phase;

        private void Start()
        {
            origin = transform.position;

            // SE GUARDA LA ESCALA DE ORIGEN y se multiplica sobre ESA. El
            // latido escribe la escala en cada cuadro, así que leerla de la
            // propia transform iría pisando su valor hasta perderlo: la llave
            // nace a 0.7 y terminaría latiendo alrededor de 1.
            baseScale = transform.localScale;
            phase = Random.value * 6.28f;
        }

        private void Update()
        {
            float wave = Mathf.Sin(ChallengeTime * 2.4f + phase);

            transform.position = origin + Vector3.up * (wave * 0.12f);
            transform.localScale = baseScale * (1f + wave * 0.1f);
        }
    }

    // ================================================================ el ciclo

    // ====================== CADA TANTO, UNA DE ANIMO ======================
    //
    // Es la única frase que no responde a un hecho, así que es la única con
    // reloj. El rango es ancho a propósito: con un intervalo fijo el jugador
    // aprende el ritmo y la frase se vuelve parte del fondo.
    //
    // Y SE REINICIA CON CUALQUIER OTRA FRASE (ver `Say`): si el mago acaba de
    // disculparse por una caída, animar dos segundos después suena a que no
    // estaba mirando. El ánimo es para los tramos en los que no pasa nada.
    private const float MinCheerSeconds = 16f;
    private const float MaxCheerSeconds = 26f;

    private float cheerIn = -1f;

    private void TickCheer()
    {
        if (finished || this != live) return;

        // Durante el respiro de arranque y con un cartel abierto no se habla:
        // es el mismo "¿se puede jugar ahora?" que usan las velas.
        if (!CanUseCandles()) return;

        if (cheerIn < 0f) cheerIn = Random.Range(MinCheerSeconds, MaxCheerSeconds);

        cheerIn -= ChallengeDeltaTime;
        if (cheerIn > 0f) return;

        cheerIn = Random.Range(MinCheerSeconds, MaxCheerSeconds);
        SayAbout(MiniGamePhrases.Situation.Animo);
    }

    private void Update()
    {
        if (this == live) ChallengeTime += ChallengeDeltaTime;

        TickCheer();

        // Va ANTES de los cortes de abajo: un desafío ganado o en su respiro
        // de arranque también tiene que poder escribir sus carteles.
        if (labelsDirty)
        {
            labelsDirty = false;
            RefreshLabels();
        }

        // EL RELOJ SE DIBUJA SIEMPRE que haya dónde, incluso con el desafío
        // ganado o en su respiro de arranque: un reloj que desaparece se lee
        // como un reloj roto.
        RefreshTimer();

        progressRefreshTimer -= Time.unscaledDeltaTime;
        if (progressRefreshTimer <= 0f)
        {
            progressRefreshTimer = ProgressRefreshInterval;
            RefreshProgress();
        }

        if (finished || frozen) return;

        elapsed += ChallengeDeltaTime;

        // EL RELOJ CORRE ACÁ Y EN NINGÚN OTRO LADO, y eso es lo que hace que
        // no se pueda reiniciar ni duplicar al cerrar el libro: `elapsed` vive
        // en este objeto, que sobrevive a la ventana (ver `Attach`). Abrir y
        // cerrar el libro cien veces no lo toca; lo único que lo detiene es
        // pausar, que destruye el objeto y se lleva el número anotado.
        if (elapsed >= TimeLimit(difficulty))
        {
            TimeOut();
            return;
        }

        if (ballBrain == null || ballBrain.Falling) return;

        CheckKey();
        CheckGoal();
    }

    /// <summary>Escribe el reloj sobre el tablero.
    ///
    /// EL COLOR ES PARTE DEL FORMATO. Un número que solo cambia de valor pide
    /// que lo estén mirando, y el jugador está mirando la bola; el salto a
    /// ámbar y después a rojo se ve POR EL RABILLO DEL OJO, que es la única
    /// forma de avisar sin obligar a desviar la vista en un juego de
    /// puntería.</summary>
    private void RefreshTimer()
    {
        if (timeLabel == null) return;

        float remaining = Remaining;

        timeLabel.text = Clock(remaining);

        if (remaining <= 30f) timeLabel.color = new Color(1f, 0.38f, 0.34f);
        else if (remaining <= 60f) timeLabel.color = new Color(1f, 0.78f, 0.35f);
        else timeLabel.color = new Color(0.88f, 0.9f, 0.95f);
    }

    private void RefreshProgress()
    {
        currentProgress = map != null && ball != null
            ? Mathf.Clamp01(map.ProgressAt(ball.position))
            : 0f;

        if (progressBarFill != null) progressBarFill.fillAmount = currentProgress;
    }

    private void CheckKey()
    {
        if (hasKey || keyPickup == null || ball == null) return;
        if (Vector2.Distance(ball.position, keyPickup.position) > 0.75f) return;

        hasKey = true;
        keyPickup.gameObject.SetActive(false);

        RefreshGoalColor();
        RefreshLabels();

        ArrowFx.Burst(ball.position, 16, new Color(1f, 0.86f, 0.35f), 0.12f, 0.5f, 0.9f);
    }

    private void CheckGoal()
    {
        if (!hasKey || goal == null || ball == null) return;
        if (Vector2.Distance(ball.position, goal.position) > 0.8f) return;

        Win();
    }

    /// <summary>El candado se abrió: el Centro llegó con la llave.
    ///
    /// ENTRA UNA SOLA VEZ. `finished` corta `Update` en el mismo cuadro, así
    /// que `CheckGoal` no puede volver a llamar acá mientras la bola sigue
    /// encima de la meta — y aunque llamara, el `return` de arriba la frena.
    /// De paso, eso es lo que garantiza que ganar APAGUE el reloj: el
    /// temporizador vive en `Update`, detrás del mismo corte.</summary>
    private void Win()
    {
        if (finished) return;

        finished = true;
        ending = true;

        // SE VA EL BOTÓN DE PAUSA, y el motivo lo encontró el simulador de la
        // máquina de estados (`Tools/sim_pausa.py`): la secuencia abrir ->
        // ganar -> PAUSA dejaba la página en blanco. Pausar un desafío ganado
        // no guarda nada —no hay nada que retomar— así que lo tiraba, y de
        // paso se llevaba puesta la vista del tablero recién ganado.
        if (pauseButton != null) pauseButton.SetActive(false);

        currentProgress = 1f;
        RefreshProgress();

        AbilityBookProgress.MarkDone(floor, gameIndex);

        // Y CON ESO LA CLAVE QUEDA SABIDA. No hace falta guardarla aparte:
        // `MiniGameCodes.IsKnown` pregunta por este mismo `MarkDone`, asi que
        // "gane el desafio" y "conozco la clave" son el mismo hecho y no se
        // pueden desincronizar. Ver `MiniGameCodes`.
        //
        // Se pide el numero aca para que quede sorteado y guardado en el
        // momento de ganarlo, y no la primera vez que alguien abra la pagina
        // que lo muestra.
        MiniGameCodes.For(floor, gameIndex);

        // Ganar borra la cuenta de intentos y los atajos: la ayuda es para el
        // que esta atascado, y el camino hundido era de ESTE desafio.
        MiniGameAttempts.Clear(floor, gameIndex);
        MiniGameCheckpoints.Clear(floor, gameIndex);

        GrantReward();

        // Guardar aquí fija juntas la victoria, la clave y la recompensa antes
        // de la animación/cierre del libro. Completed && !Delivered podrá
        // reconstruir la miniatura si la escena se interrumpe.
        SaveSlots.AutoSave();

        ArrowFx.Burst(ball.position, 30, new Color(0.45f, 1f, 0.6f), 0.14f, 0.7f, 1.4f);

        RefreshLabels();

        StartCoroutine(WinRoutine());
    }

    /// <summary>La recompensa, una sola vez por intento.</summary>
    private void GrantReward()
    {
        if (rewarded) return;

        rewarded = true;

        // SE ENTREGA EXACTAMENTE LO QUE EL LIBRO PROMETIO. La lista sale de
        // `MiniGameRewards`, que la sorteo una sola vez y la tiene guardada:
        // es la MISMA llamada que hace la ficha del libro para mostrarla, asi
        // que lo prometido y lo entregado no se pueden separar.
        //
        // Y LA DIFICULTAD QUE SE PASA ES LA DE AHORA solo si el sorteo no
        // existia todavia; si ya existia, `For` la ignora y devuelve lo
        // guardado. Por eso cambiar de dificultad no regenera nada.
        MiniGameRewards.Entry[] plan = MiniGameRewards.For(floor, gameIndex, difficulty);

        if (plan == null || plan.Length == 0)
        {
            // Sin plan no se deja al jugador sin nada: se cae al premio de
            // siempre, que es el comportamiento anterior intacto.
            reward = AbilityBookRewards.Grant(ability, difficulty);
            return;
        }

        for (int i = 0; i < plan.Length; i++)
        {
            for (int unit = 0; unit < plan[i].Units; unit++)
            {
                // Una llamada por unidad: `Grant` ya respeta el tope de
                // niveles de cada habilidad y avisa cuando esta al maximo
                // (ver `AbilityBookRewards`), asi que repetirla es la forma
                // de dar varias unidades sin reimplementar esos limites.
                AbilityBookRewards.Result granted = AbilityBookRewards.Grant(
                    plan[i].Ability, difficulty);

                // El cartel de la victoria muestra el primero: es el que
                // encabeza la lista del libro.
                if (i == 0 && unit == 0) reward = granted;
            }
        }
    }

    /// <summary>El festejo y después el cartel.
    ///
    /// MISMA FORMA QUE `TimeOutRoutine`, y conviene que se parezcan: las dos
    /// terminan el intento, las dos apagan primero lo que todavía podría
    /// tocar la bola, las dos destruyen el desafío y las dos avisan con un
    /// cartel sobre el tablero — nunca en la hoja derecha, que se queda como
    /// guía.
    ///
    /// Y SI GANÓ CON EL LIBRO CERRADO —la bola puede entrar a la meta sola,
    /// rodando— el premio se entrega igual y se avisa con el cartel de
    /// pantalla. Lo ganado no depende de que alguien estuviera mirando.</summary>
    private IEnumerator WinRoutine()
    {
        if (dagger != null) Destroy(dagger.gameObject);
        dagger = null;

        if (meteors != null) Destroy(meteors.gameObject);
        meteors = null;

        if (ballBrain != null) ballBrain.SetFrozen(true);

        yield return WaitChallengeSeconds(1.1f);

        RectTransform page = hostPage;
        bool watched = attended;

        string headline = RewardHeadline();
        string[] lines = RewardLines();

        ReleaseView();
        Discard();

        if (!watched || page == null)
        {
            AbilityUnlockBanner.Alert("¡CANDADO ABIERTO!", headline);
            yield break;
        }

        ShowVictoryMenu(page, lines);
    }

    private string RewardHeadline()
    {
        string name = AbilityPickup.GetLabel(ability);

        if (reward == null) return name;
        if (reward.Learned) return "Aprendiste " + name + ".";
        if (reward.LevelsGained > 0) return name + " sube a nivel " + reward.Level + ".";

        return name + " ya estaba al máximo.";
    }

    private string[] RewardLines()
    {
        string name = AbilityPickup.GetLabel(ability);

        if (reward == null) return new[] { name };

        string first = reward.Learned
            ? "Aprendiste " + name + "."
            : name + ", que ya conocías.";

        string second;

        if (reward.Level < 0) second = "Esta habilidad no tiene niveles.";
        else if (reward.LevelsGained > 0)
        {
            second = "+" + reward.LevelsGained
                + (reward.LevelsGained == 1 ? " nivel" : " niveles")
                + "  ·  ahora nivel " + reward.Level
                + " de " + AbilityUpgradeRegistry.MaxLevel;
        }
        else second = "Ya estaba al máximo: nivel " + AbilityUpgradeRegistry.MaxLevel + ".";

        return new[] { first, second };
    }

    // ============================================================== derrotas

    /// <summary>Se cayó, se quemó o lo alcanzó un meteorito. Lo que cuesta
    /// depende de UNA cosa: si el libro estaba abierto.
    ///
    /// ABIERTO cuesta el camino andado y nada más — intentos ilimitados, la
    /// llave no se devuelve, vuelta al principio del recorrido.
    ///
    /// CERRADO cuesta el desafío entero. Y tiene que ser así, porque con el
    /// libro cerrado NO HAY FORMA DE JUGAR: nadie puede golpear al Centro, así
    /// que "otro intento" sería un intento que se juega solo y que termina
    /// igual a los pocos segundos. Reiniciar el recorrido ahí no sería una
    /// segunda oportunidad, sería una muerte en bucle hasta que el jugador
    /// vuelva a abrir el libro.</summary>
    private void HandleFall()
    {
        if (!attended)
        {
            LoseUnattended();
            return;
        }

        falls++;
        RefreshLabels();

        SayAboutFall();

        StartCoroutine(RespawnAfterFall());
    }

    private void HandleMeteorHit()
    {
        if (ballBrain == null || ballBrain.Falling || finished) return;

        ballBrain.SetExplodeCause(AbilityBookBall.FallCause.Meteor);
        ballBrain.Explode();
    }

    /// <summary>El comentario del mago sobre lo que acaba de pasarle al
    /// Centro. Ver `MiniGamePhrases`.
    ///
    /// CADA CAUSA DICE LO SUYO, y la de "otra vez el mismo hueco" es la que
    /// justifica todo el mecanismo: es un comentario que solo tiene sentido si
    /// el sistema recuerda DONDE fue la caida anterior, y es justo el tipo de
    /// cosa que alguien mirando por encima del hombro comentaria.</summary>
    private void SayAboutFall()
    {
        if (ballBrain == null) return;

        MiniGamePhrases.Situation situation;

        switch (ballBrain.LastFallCause)
        {
            case AbilityBookBall.FallCause.Meteor:
                situation = MiniGamePhrases.Situation.MeteorHit;
                break;

            case AbilityBookBall.FallCause.TimeOut:
                situation = MiniGamePhrases.Situation.TimeOut;
                break;

            default:
                Vector2 hole = ballBrain.LastHoleCenter;

                // EL MISMO HUECO, NO UNO CERCA. Se comparan los CENTROS, que
                // `AbilityBookMiniMap.HoleCenter` devuelve iguales para el
                // mismo agujero por grande que sea — comparar las posiciones
                // de caida daria dos puntos distintos del mismo pozo.
                bool sameHole = hasLastHole
                    && (hole - lastHole).sqrMagnitude < 0.01f;

                situation = sameHole
                    ? MiniGamePhrases.Situation.SameHoleAgain
                    : MiniGamePhrases.Situation.HoleFall;

                lastHole = hole;
                hasLastHole = true;
                break;
        }

        Say(MiniGamePhrases.Pick(gameIndex, situation));
    }

    /// <summary>Una frase de la situacion pedida. Publico porque la vela
    /// (`MiniGameCandle`) es quien sabe cuando el jugador llego a ella y cuando
    /// la pago, y las frases viven en el minijuego — que es quien tiene el
    /// bocadillo donde se dibujan.</summary>
    public void SayAbout(MiniGamePhrases.Situation situation)
    {
        if (finished) return;

        Say(MiniGamePhrases.Pick(gameIndex, situation));
    }

    /// <summary>En que hueco cayo la vez anterior. Ver `SayAboutFall`.</summary>
    private Vector2 lastHole;
    private bool hasLastHole;

    /// <summary>El cartel del comentario, abajo del area de juego. Se reusa
    /// el mismo objeto en vez de crear uno por frase: dos comentarios
    /// encimados se leerian como un error, y una caida puede seguir a otra
    /// muy rapido.</summary>
    private Text phraseLabel;

    private void Say(string phrase)
    {
        if (string.IsNullOrEmpty(phrase) || hostPage == null) return;

        // Cualquier frase corre el ánimo hacia adelante. Ver `TickCheer`.
        cheerIn = Random.Range(MinCheerSeconds, MaxCheerSeconds);

        if (phraseLabel == null) phraseLabel = BuildPhraseLabel();
        if (phraseLabel == null) return;

        phraseLabel.text = phrase;

        StopCoroutine("FadePhrase");
        StartCoroutine("FadePhrase");
    }

    private Text BuildPhraseLabel()
    {
        GameObject obj = new GameObject("ComentarioDelMago", typeof(RectTransform));
        obj.transform.SetParent(hostPage, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        // El texto crece hacia arriba sin pisar el indicador de avance.
        // El hueco de la izquierda es para la cara (ver `BuildPhraseFace`).
        rect.offsetMin = new Vector2(10f + FaceSize + FaceGap, 25f);
        rect.offsetMax = new Vector2(-10f, 68f);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 13;
        text.fontStyle = FontStyle.Bold;
        Outline edge = obj.AddComponent<Outline>();
        edge.effectColor = new Color32(15, 11, 29, 245);
        edge.effectDistance = new Vector2(1f, -1f);

        // ====================== Y LA CARA DEL QUE HABLA ======================
        //
        // Pedido: "debe mostrar mensajes motivacionales con el sprite de la
        // cara del player a la izquierda - como indicando que el player es
        // quien esta diciendo esos textos".
        //
        // Las frases YA eran del mago —se llaman `ComentarioDelMago` y dicen
        // cosas como "Ups. Perdon." o "Eso fue mio, no tuyo."— pero salian
        // centradas y sin dueno, asi que podian leerse como el narrador. Con
        // la cara al lado, la misma frase pasa a tener quien la diga.
        //
        // EL SPRITE SALE DEL JUGADOR DE VERDAD y no de un dibujo aparte: asi
        // la cara es la que el jugador tiene puesta ahora mismo, con su skin,
        // y no hay un segundo retrato que mantener al dia.
        BuildPhraseFace(obj.transform);

        // Alineado a la izquierda, al lado de la cara: centrado volveria a
        // dejar la frase flotando lejos de quien la dice.
        text.alignment = TextAnchor.LowerLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;

        return text;
    }

    /// <summary>Cuanto mide la cara del mago al lado de su frase, y cuanto
    /// aire queda entre las dos.</summary>
    private const float FaceSize = 34f;
    private const float FaceGap = 6f;

    private Image phraseFace;

    /// <summary>La cara, pegada al borde izquierdo de la franja de la frase.
    ///
    /// CUELGA DEL TEXTO pero se ancla por su cuenta a la izquierda del padre,
    /// asi que se desvanece junto con la frase sin necesitar su propio
    /// temporizador — el `CanvasGroup` del fade de abajo se los lleva a los
    /// dos. Dos relojes para una sola cosa que aparece y se va serian dos
    /// cosas que se pueden desfasar.</summary>
    private void BuildPhraseFace(Transform parent)
    {
        GameObject obj = new GameObject("CaraDelMago", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.sizeDelta = new Vector2(FaceSize, FaceSize);
        rect.anchoredPosition = new Vector2(-FaceGap, 0f);

        phraseFace = obj.AddComponent<Image>();
        phraseFace.preserveAspect = true;
        phraseFace.raycastTarget = false;
        phraseFace.sprite = PlayerFaceSprite();
        phraseFace.enabled = phraseFace.sprite != null;
    }

    /// <summary>El sprite que el mago tiene puesto ahora mismo.
    ///
    /// Se le pregunta al jugador de la escena en vez de dibujar un retrato: el
    /// mago cambia de skin, y un retrato propio se quedaria mostrando la cara
    /// vieja. Si no hay jugador —no deberia pasar con un minijuego abierto—
    /// la cara simplemente no se dibuja y la frase sale sola, como antes.</summary>
    private static Sprite PlayerFaceSprite()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return null;

        SpriteRenderer art = player.GetComponent<SpriteRenderer>();

        return art != null ? art.sprite : null;
    }

    private System.Collections.IEnumerator FadePhrase()
    {
        const float Hold = 1.8f;
        const float Fade = 0.7f;

        Color baseColor = new Color(0.95f, 0.92f, 0.78f);

        phraseLabel.color = baseColor;

        float t = 0f;
        while (t < Hold)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }

        t = 0f;
        while (t < Fade)
        {
            t += Time.unscaledDeltaTime;

            phraseLabel.color = new Color(baseColor.r, baseColor.g, baseColor.b,
                Mathf.Lerp(1f, 0f, t / Fade));

            yield return null;
        }

        phraseLabel.text = "";
    }

    /// <summary>El desafío se perdió con el libro cerrado.
    ///
    /// SE AVISA, Y EL AVISO NO ENSEÑA. Es el único mensaje de toda la
    /// mecánica, y dice qué pasó —el desafío se perdió, el Centro siguió
    /// rodando solo— sin decir en ningún momento qué habría que hacer la
    /// próxima vez. Esa parte la tiene que sacar el jugador, que es lo que se
    /// pidió.
    ///
    /// Y SE AVISA PORQUE SIN AVISO NO HAY NADA QUE DESCUBRIR. Un desafío que
    /// desaparece en silencio se lee como un error del juego: el jugador
    /// reabre el libro, encuentra otro mapa y no tiene de dónde agarrarse para
    /// entender por qué. Descubrir algo necesita una pista, y acá la pista es
    /// la consecuencia.
    ///
    /// Mismo cartel que usan las maldiciones de las Grietas
    /// (`AbilityUnlockBanner.Alert`), que es el aviso de este juego para las
    /// cosas que pasan a mitad de ronda sin pausarla.</summary>
    private void LoseUnattended()
    {
        // Antes que nada: que nada más lo toque mientras se está muriendo.
        finished = true;

        AbilityUnlockBanner.Alert("EL DESAFÍO SE PERDIÓ", "El Centro siguió rodando sin ti.");

        Discard();
    }

    /// <summary>Se acabó el tiempo: el Centro muere.
    ///
    /// DOS CERROJOS Y NINGUNA CUENTA. Se pidió que esto pase una sola vez
    /// aunque varias cosas miren el reloj; `timedOut` corta la puerta y
    /// `finished` corta `Update` en el mismo instante, así que ni una segunda
    /// llamada ni un cuadro extra pueden volver a entrar.</summary>
    private void TimeOut()
    {
        if (timedOut) return;

        // NO HAY GAME OVER SOBRE UN DESAFÍO YA TERMINADO. Cubre lo que se
        // pidió por dos lados: ni después de ganar —`Win` deja `finished`
        // puesto antes de empezar su festejo, así que un reloj que llegue a
        // cero durante ese segundo no puede pisarlo— ni dos veces seguidas.
        if (finished) return;

        timedOut = true;
        finished = true;
        ending = true;

        StartCoroutine(TimeOutRoutine());
    }

    /// <summary>La muerte por reloj, de principio a fin.
    ///
    /// NO PASA POR `HandleFall`, Y ES DELIBERADO. Lo natural habría sido dejar
    /// que la explosión avisara por el mismo camino que un meteorito, y se
    /// rompe en un caso real: si el reloj llega a cero MIENTRAS la bola se
    /// está cayendo a un hueco, `Explode` no hace nada (la bola ya se está
    /// muriendo de otra cosa, ver `AbilityBookBall.Falling`), nadie avisa y el
    /// Game Over no llega nunca. Manejando la secuencia desde acá, el reloj no
    /// depende de que la bola esté en condiciones de explotar.
    ///
    /// LA ANIMACIÓN ES LA DEL METEORITO, en rojo. Es exactamente el mismo
    /// `ExplodeRoutine` —revienta, gira y se achica— con otro color de
    /// partículas: lo que pasa es lo mismo y lo único distinto es por qué.
    ///
    /// Y SE APAGA TODO ANTES DE QUE TERMINE. La daga y los meteoritos se van
    /// en el primer cuadro, así que durante el medio segundo de la explosión
    /// no se puede golpear un cadáver ni le puede caer una piedra encima.</summary>
    private IEnumerator TimeOutRoutine()
    {
        if (dagger != null) Destroy(dagger.gameObject);
        dagger = null;

        if (meteors != null) Destroy(meteors.gameObject);
        meteors = null;

        if (ballBrain != null)
        {
            ballBrain.SetExplodeCause(AbilityBookBall.FallCause.TimeOut);
            ballBrain.Explode(AbilityBookBall.TimeOutColor);
        }

        yield return WaitChallengeSeconds(0.6f);

        // Todo lo que el Game Over necesita, copiado ANTES de destruir nada.
        RectTransform page = hostPage;
        Sprite sprite = ballSprite;
        int challengeFloor = floor;
        int index = gameIndex;
        DifficultyLevel level = difficulty;
        int mapSeed = seed;
        bool watched = attended;
        bool endedByTimeout = timedOut;

        ReleaseView();
        Discard();

        // CON EL LIBRO CERRADO NO HAY MENÚ QUE MOSTRAR, así que se avisa igual
        // que cuando el Centro se pierde solo: un cartel y el desafío se acabó.
        // Es la misma regla que ya rige todo lo que pasa con el libro cerrado
        // (ver `LoseUnattended`) — el que no está mirando no elige.
        if (!watched || page == null)
        {
            AbilityUnlockBanner.Alert("SE ACABÓ EL TIEMPO", "El Centro se apagó dentro del libro.");
            yield break;
        }

        ShowGameOverMenu(page, sprite, challengeFloor, index, level, mapSeed, endedByTimeout);
    }

    /// <summary>Donde reaparece la bola: en la vela activada mas adelantada, o
    /// en la largada si todavia no hay ninguna.</summary>
    private Vector2 RespawnPoint()
    {
        float fraction = MiniGameCheckpoints.RespawnFraction(difficulty, floor, gameIndex);
        if (fraction < 0f) return map.BallStart;

        // Y SE LE DEVUELVE EL PISO ANTES DE DEJARLA AHI. La celda de la vela no
        // se hunde al activar el checkpoint, pero un meteorito puede haberla
        // agujereado despues (ver `AbilityBookMeteors`), y reaparecer dentro de
        // un hueco seria caerse otra vez en el acto: un bucle del que el
        // jugador no podria salir.
        map.RestoreFloorAt(fraction);

        return map.PathPointAt(fraction);
    }

    private IEnumerator RespawnAfterFall()
    {
        // Se espera a que termine de hundirse antes de devolverla: reaparecer
        // mientras todavía se ve cayendo se lee como un parpadeo, no como un
        // intento nuevo.
        yield return WaitChallengeSeconds(0.75f);

        if (ballBrain == null || map == null) yield break;

        // AQUI ES DONDE EL CHECKPOINT SE VUELVE UN CHECKPOINT.
        //
        // Antes esta linea era siempre `map.BallStart`: caerse te devolvia a la
        // largada por mas checkpoints que hubieras pagado. O sea que lo que se
        // compraba era un salto de una sola vez, no un punto de retorno — y el
        // jugador que pagaba 450 de energia por una "red" descubria que no
        // habia ninguna red la primera vez que se caia.
        ballBrain.Respawn(RespawnPoint());

        // LA LLAVE NO SE DEVUELVE. Perderla obligaría a repetir medio
        // recorrido por un error del final, y eso convierte una caída en un
        // castigo desproporcionado. Lo que se pierde es el camino andado, no
        // lo conseguido.
        if (meteors != null) meteors.GrantGrace(1.5f);
    }

    // ============================================================= reanudar

    private IEnumerator ResumeRoutine(bool resumed)
    {
        AddFreezeHold();

        if (meteors != null) meteors.GrantGrace(ResumeFreeze + 0.5f);

        float remaining = ResumeFreeze;

        while (remaining > 0f)
        {
            remaining -= ChallengeDeltaTime;

            ShowResult(resumed
                ? "Retomando en " + Mathf.CeilToInt(remaining) + "..."
                : "Comienza en " + Mathf.CeilToInt(remaining) + "...");

            yield return null;
        }

        ReleaseFreezeHold();

        RefreshLabels();
    }

    // ================================================ enganchar y desenganchar

    /// <summary>El desafío se asoma a la página: película, daga y botón de
    /// pausa.
    ///
    /// TODO LO QUE SE CREA ACÁ ES DE LA VENTANA Y MUERE CON ELLA. Lo que se
    /// crea en `Build` es del desafío y sobrevive. Esa línea es la que hace
    /// que cerrar el libro no sea pausar.</summary>
    /// <summary>Vuelve a empezar este desafio desde cero: mismo recorrido,
    /// misma dificultad, sin haber perdido.
    ///
    /// EXISTE POR LA R. Reporte: "minijuegos abiertos al presionar R deben
    /// reiniciar minijuego, no gameplay real". Antes esa tecla recargaba la
    /// escena entera, asi que reintentar un desafio costaba la partida.
    ///
    /// No inventa nada: es la MISMA llamada que ya hace "VOLVER A INTENTAR"
    /// del menu de derrota, y `Create` se encarga de borrar lo que
    /// haya.</summary>
    public void Restart()
    {
        if (hostPage == null) return;

        Create(hostPage, ballSprite, gameIndex, difficulty, seed, null);
    }

    private void Attach(RectTransform page)
    {
        if (page == null) return;

        // UNA VENTANA REEMPLAZADA POR OTRA LLEGA ACÁ CON EL ENGANCHE VIEJO
        // TODAVÍA PUESTO, y era un error real: `AbilityBookWindow.Open` cierra
        // el libro anterior con `Destroy`, que en Unity no se cumple hasta el
        // final del cuadro. Así que para cuando la ventana nueva pide
        // engancharse, la página vieja sigue viva y el desafío sigue creyendo
        // que está enganchado a ella.
        //
        // Se suelta la vista vieja y nada más. ESTO NO ES CERRAR EL LIBRO: no
        // corresponde asentar la bola en su refugio ni tirar un desafío
        // ganado, que es lo que sí hace `Detach`.
        ReleaseView();

        hostPage = page;

        GameObject host = new GameObject("VistaDelDesafio", typeof(RectTransform));
        host.transform.SetParent(page, false);
        Stretch(host.GetComponent<RectTransform>());

        pageHost = host;

        RectTransform viewport = BuildViewport(host.transform);

        // LA CÁMARA NECESITA SU RECTÁNGULO y la daga también: una para no
        // filmar deformado, la otra para saber dónde cae el ratón. Las dos
        // cosas salen del mismo dato, así que se reparte una sola vez.
        view.SetViewport(viewport);
        view.SetRendering(true);

        dagger = AbilityBookDagger.Create(view, viewport, ballBrain, map.transform, blade: BalanceRelics.Dagger);

        // ====================== LA AYUDA DE BILLAR ======================
        //
        // Pedido: "que tenga ayuda visual que indique posible trayectoria si
        // player golpea al centro de ciertos angulos (...) como si fuera un
        // billar que te dice donde va a rebotar la pelota con puntitos".
        //
        // Se arma ACA y no adentro de la daga porque la daga la comparten los
        // cuatro minijuegos y esto es de este: la guia necesita el mapa —para
        // saber donde hay nieve— y el rebote del material de ESTA bola. Los
        // otros tres siguen apuntando igual que siempre.
        dagger.SetAimGuide(MiniGameAimGuide.Create(map.transform, ballBrain, map, BallBounciness));

        BuildTimer(host.transform);
        BuildProgressBar(host.transform);
        BuildPauseButton(host.transform);
        BuildExitButton(host.transform);

        // Las velas se plantan sobre suelo firme; activarlas no modifica el piso.
        BuildCandles();

        // EL AVISO DE QUE LA VENTANA SE FUE. Son tres caminos los que destruyen
        // la página —la X, Escape y una recarga de escena— y los tres tienen
        // que desenganchar. Preguntarle a `AbilityBookWindow.Current` en cada
        // cuadro cubriría dos de los tres y encima tarde; un componente que
        // cuelga de la página se entera por `OnDestroy` pase lo que pase.
        link = host.AddComponent<PageLink>();
        link.game = this;

        attended = true;

        // Ahora no sirve de nada (los carteles no existen todavía) pero se
        // llama igual para el caso de reenganchar con la ventana ya armada; el
        // otro caso lo cubre la bandera. Ver `labelsDirty`.
        labelsDirty = true;
        RefreshLabels();
    }

    /// <summary>Suelta la vista de la página: película, daga, botón y enlace.
    ///
    /// SIN NINGUNA DECISIÓN ADENTRO, y la separación importa. Soltar la vista
    /// pasa en dos situaciones que piden cosas opuestas —cerrar el libro (que
    /// sí tiene consecuencias) y cambiar de ventana (que no tiene ninguna)— y
    /// cuando esto era un solo método, cambiar de ventana sobre un desafío
    /// ganado lo DESTRUÍA en medio del enganche nuevo.</summary>
    private void ReleaseView()
    {
        // PRIMERO LA BANDERA. Esto llega por dos vías —a mano y por el
        // `OnDestroy` del enlace— y la primera dispara la segunda al destruir
        // la página. Bajándola antes de tocar nada, la segunda vuelta se va
        // por el `return` de `Detach` y no hay recursión.
        attended = false;

        if (dagger != null) Destroy(dagger.gameObject);
        dagger = null;

        if (view != null)
        {
            view.SetViewport(null);
            view.SetRendering(false);
        }

        GameObject host = pageHost;
        pageHost = null;
        hostPage = null;
        link = null;
        timeLabel = null;
        progressBarFill = null;
        phraseLabel = null;
        hasLastHole = false;
        pauseButton = null;

        if (host != null) Destroy(host);
    }

    /// <summary>La ventana se fue. El desafío sigue.</summary>
    private void Detach()
    {
        if (!attended) return;

        ReleaseView();

        // UN DESAFÍO GANADO NO SIGUE CORRIENDO. No tiene nada que correr: la
        // bola ya llegó, y dejarlo vivo haría que reabrir el libro mostrara
        // para siempre un candado abierto.
        //
        // SALVO QUE SE ESTÉ MURIENDO POR RELOJ. Ahí manda `TimeOutRoutine`:
        // está en medio del medio segundo de explosión y todavía tiene que
        // avisar. Destruir el objeto acá mataría la corrutina a mitad, y el
        // jugador que cerró el libro justo en ese instante se quedaría sin
        // cartel y sin desafío, sin saber qué pasó. La rutina ya sabe que
        // nadie está mirando y por eso avisa con un cartel en vez del menú.
        if (finished)
        {
            if (!ending) Discard();
            return;
        }

        // Y SI QUEDÓ BAJO TECHO, SE ASIENTA AHÍ. El refugio protege a lo que
        // está adentro, y una bola que entró a diez casillas por segundo no se
        // queda adentro: sale por el otro lado y muere a dos casillas del
        // único lugar seguro del mapa, con el libro cerrado y nadie mirando.
        //
        // Es la única concesión del cierre, y se la gana el jugador que llevó
        // el Centro hasta el verde antes de guardar el libro.
        if (ballBrain != null && map != null && ball != null && map.IsSheltered(ball.position))
        {
            ballBrain.Stop();
        }
    }

    /// <summary>Un componente que no hace nada más que avisar que su objeto
    /// murió. Vive colgado de la página del libro.</summary>
    private class PageLink : MonoBehaviour
    {
        public BalanceMiniGame game;

        private void OnDestroy()
        {
            // Puede ser null si lo que se está destruyendo es la escena
            // entera y el desafío se fue primero. El `==` de Unity dice la
            // verdad también sobre un objeto ya destruido.
            if (game == null) return;

            game.DetachFrom(this);
        }
    }

    /// <summary>Desenganchar, pero solo si lo pide el enlace que está puesto.
    ///
    /// ES EL FILTRO DE LOS ENLACES VIEJOS. Al cambiar de ventana quedan dos
    /// vivos por un cuadro —el de la página que se está destruyendo y el de la
    /// nueva— y el viejo avisa DESPUÉS de que el nuevo ya se enganchó. Sin
    /// este filtro, ese aviso tardío soltaba la vista recién armada y el
    /// jugador se quedaba mirando una página vacía con el desafío corriendo
    /// detrás.</summary>
    private void DetachFrom(PageLink source)
    {
        if (link != source) return;

        Detach();
    }

    // ================================================================= pausa

    /// <summary>Congela el desafío: lo guarda como anotación y destruye todo.
    ///
    /// ES EL ÚNICO LUGAR QUE ESCRIBE LA ANOTACIÓN DE PAUSA, y de ahí sale la
    /// otra mitad de la invariante (ver el comentario de la clase). `OnDestroy`
    /// ya no guarda nada, que era exactamente lo que hacía que cerrar el libro
    /// fuera pausar sin querer.
    ///
    /// LO QUE SE GUARDA Y LO QUE NO. Se guarda lo que no se puede recalcular:
    /// la semilla del mapa, dónde quedó la bola, si ya tiene la llave, cuánto
    /// lleva jugado y cuántas veces se cayó. No se guarda el mapa (sale de la
    /// semilla) ni los meteoritos — y ahí está el premio de pausar: un
    /// meteorito que no existe no puede acumularse, así que un desafío pausado
    /// no junta peligros por mucho que tarde el jugador en volver.
    ///
    /// UN DESAFÍO GANADO NO SE GUARDA. Si se guardara, reabrir el libro
    /// retomaría una partida ya terminada y el jugador podría ganarla de
    /// nuevo.</summary>
    public void Pause()
    {
        if (finished)
        {
            Discard();
            return;
        }

        // Sin mapa ni bola no hay nada que anotar: la semilla y la posición son
        // justo los dos datos que no se pueden recalcular. Es defensivo —
        // `Build` siempre los deja puestos— pero `Pause` es público.
        if (map == null || ball == null)
        {
            Discard();
            return;
        }

        // SE GUARDA EL INICIO SI ESTÁ CAYENDO. La bola ya está contada como
        // caída y en camino de vuelta al principio; guardar la posición del
        // agujero haría reaparecer un desafío que empieza muerto.
        Vector2 where = ballBrain != null && ballBrain.Falling
            ? map.BallStart
            : (Vector2)ball.position;

        currentProgress = Mathf.Clamp01(map.ProgressAt(where));
        RefreshProgress();

        AbilityBookProgress.SaveSession(new AbilityBookProgress.Session
        {
            Floor = floor,
            Game = gameIndex,
            Seed = map.Seed,
            BallX = where.x,
            BallY = where.y,
            HasKey = hasKey,
            Elapsed = elapsed,
            Falls = falls,
            Difficulty = difficulty,
            Progress = currentProgress,
        });

        Detach();

        if (live == this) live = null;
        Destroy(gameObject);
    }

    /// <summary>El botón de pausa, y lo que pasa al apretarlo.
    ///
    /// EL BOTÓN NO EXPLICA NADA. Dice "PAUSA" y pausa, como el botón de pausa
    /// de cualquier cosa. Que además proteja el desafío de lo que pasa con el
    /// libro cerrado no está escrito en ninguna parte — es lo que el jugador
    /// tiene que descubrir.
    ///
    /// VA ADENTRO DEL ÁREA DE JUEGO y no al lado de la X de la ventana, por dos
    /// razones: la ventana está hecha a propósito para no saber qué minijuego
    /// está mostrando (ver `AbilityBookGameInfo`), y un botón de pausa es del
    /// juego, no del marco. Chico y en una esquina, para tapar lo menos
    /// posible.</summary>
    /// <summary>El reloj, arriba a la izquierda del tablero.
    ///
    /// VA SOBRE EL JUEGO Y NO EN LA PÁGINA DE LA DERECHA, donde están los
    /// otros carteles. Los de la derecha se leen cuando uno se acuerda; el
    /// reloj hay que poder verlo sin dejar de mirar la bola, y la bola está
    /// acá. Enfrentado al botón de PAUSA, en la esquina opuesta, para tapar lo
    /// menos posible del tablero.</summary>
    private void BuildTimer(Transform parent)
    {
        timeLabel = HudPlate(parent, "Reloj", 6f, 76f, ShopStatIconFactory.Hourglass,
            Color.white, null);
        RefreshTimer();
    }

    // Las tres placas comparten arte y tipografía. Solo los dos botones
    // interceptan pulsaciones; la esquina del reloj sigue siendo jugable.
    private static Text HudPlate(Transform parent, string name, float offset, float width,
        Sprite glyph, Color tint, UnityEngine.Events.UnityAction press)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        Image background = obj.GetComponent<Image>();
        RectTransform rect = background.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(offset > 0f ? 0f : 1f, 1f);
        rect.anchoredPosition = new Vector2(offset, -6f);
        rect.sizeDelta = new Vector2(width, 28f);
        MedievalMenuArt.Style(background, press == null ? MedievalMenuArt.Slot : MedievalMenuArt.Button, tint);
        background.pixelsPerUnitMultiplier = 1.8f;
        background.raycastTarget = press != null;
        if (press != null)
        {
            Button button = obj.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(press);
        }

        Image icon = new GameObject("Emblema", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        icon.transform.SetParent(rect, false);
        icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = new Vector2(0f, 0.5f);
        icon.rectTransform.anchoredPosition = new Vector2(16f, 0f);
        icon.rectTransform.sizeDelta = Vector2.one * 16f;
        icon.sprite = glyph;
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        Text label = new GameObject("Texto", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        label.transform.SetParent(rect, false);
        Stretch(label.rectTransform);
        label.rectTransform.offsetMin = new Vector2(24f, 2f);
        label.rectTransform.offsetMax = new Vector2(-7f, -2f);
        label.font = UiFont.Pixel;
        label.fontStyle = FontStyle.Bold;
        label.alignment = TextAnchor.MiddleCenter;
        label.color = MedievalMenuArt.Text;
        label.raycastTarget = false;
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = 9;
        label.resizeTextMaxSize = label.fontSize = press == null ? 13 : 11;
        return label;
    }

    private void BuildProgressBar(Transform parent)
    {
        GameObject trackObject = new GameObject("ProgresoDelRecorrido", typeof(RectTransform), typeof(Image));
        trackObject.transform.SetParent(parent, false);

        RectTransform trackRect = trackObject.GetComponent<RectTransform>();
        // Los botones de pausa y salida ocupan la franja superior. El progreso
        // ahora vive centrado en el borde inferior para no quedar debajo de
        // ninguno de ellos.
        trackRect.anchorMin = new Vector2(0.2f, 0f);
        trackRect.anchorMax = new Vector2(0.8f, 0f);
        trackRect.pivot = new Vector2(0.5f, 0f);
        trackRect.anchoredPosition = new Vector2(0f, 7f);
        trackRect.sizeDelta = new Vector2(0f, 13f);

        Image track = trackObject.GetComponent<Image>();
        MedievalMenuArt.Style(track, MedievalMenuArt.Slot, Color.white);
        track.pixelsPerUnitMultiplier = 3f;
        track.raycastTarget = false;

        GameObject fillObject = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        fillObject.transform.SetParent(trackObject.transform, false);
        RectTransform fillRect = fillObject.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(6f, 3f);
        fillRect.offsetMax = new Vector2(-6f, -3f);

        progressBarFill = fillObject.GetComponent<Image>();
        progressBarFill.type = Image.Type.Filled;
        progressBarFill.fillMethod = Image.FillMethod.Horizontal;
        progressBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        progressBarFill.fillAmount = currentProgress;
        progressBarFill.sprite = BalanceBookArt.Progress;
        progressBarFill.raycastTarget = false;
        for (int end = 0; end < 2; end++)
        {
            Image jewel = new GameObject("Rubí", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            jewel.transform.SetParent(trackRect, false);
            jewel.rectTransform.anchorMin = jewel.rectTransform.anchorMax = new Vector2(end, 0.5f);
            jewel.rectTransform.anchoredPosition = Vector2.zero;
            jewel.rectTransform.sizeDelta = Vector2.one * 15f;
            jewel.sprite = BalanceBookArt.Clasp;
            jewel.raycastTarget = false;
        }
    }

    // ==================================================== los checkpoints
    //
    // Las REGLAS —cuantos hay, donde, cuanto cuestan, cual ya se pago y con
    // que— viven en `MiniGameCheckpoints`. Aca esta lo que necesita el mapa y
    // la bola: el boton, los menus y las dos secuencias de activacion.

    private bool runningCheckpoint;

    /// <summary>El rebote del material de la bola. Deja de ser un numero
    /// suelto porque ahora lo necesitan DOS: el material que hace el rebote de
    /// verdad y la guia de tiro que lo dibuja antes (ver `MiniGameAimGuide`).
    /// Escrito dos veces, el dia que se retoque uno la guia empezaria a
    /// mentir.</summary>
    public const float BallBounciness = 0.75f;

    /// <summary>Las velas de checkpoint puestas en el recorrido.
    ///
    /// ANTES ACA HABIA UN BOTON ("ATAJO", arriba a la derecha de la pagina) y
    /// ya no hay ninguno. El checkpoint era apretable desde cualquier punto del
    /// mapa, lo que lo convertia en teletransporte comprable: la decision se
    /// podia tomar sin haber caminado un paso, y el recorrido quedaba de
    /// adorno. Ahora cada checkpoint es una vela puesta en su punto del camino
    /// (ver `MiniGameCandle`) y hay que llegar hasta ella.
    ///
    /// Las reglas de ubicacion, precio y forma de pago se mantienen. Encender
    /// una vela ya no derrumba ni modifica ninguna losa.</summary>
    private readonly List<MiniGameCandle> candles = new List<MiniGameCandle>();

    /// <summary>De que velas ya se mostro el aviso de "aqui vuelves". Una vez
    /// por vela y por sesion: ver `ShowCheckpointMenu`.</summary>
    private readonly HashSet<int> litNoticeShown = new HashSet<int>();

    /// <summary>Planta una vela en cada checkpoint del plan.
    ///
    /// VAN EN EL PUNTO EXACTO DEL RECORRIDO que ya decia `MiniGameCheckpoints`
    /// (`PathPointAt(spot.Fraction)`), o sea que no hay una segunda tabla de
    /// posiciones que se pueda desincronizar con la primera: la vela esta donde
    /// las reglas dicen que esta el checkpoint, por construccion.</summary>
    private void BuildCandles()
    {
        if (finished || map == null || ball == null) return;

        MiniGameCheckpoints.Spot[] plan = MiniGameCheckpoints.Plan(difficulty);

        for (int i = 0; i < plan.Length; i++)
        {
            Vector2 at = map.PathPointAt(plan[i].Fraction);

            // Asegura que la vela y su punto de retorno queden sobre una losa,
            // incluso si el mapa generado colocó ahí un hueco inicial.
            map.RestoreFloorAt(plan[i].Fraction);

            candles.Add(MiniGameCandle.Create(map.transform, at, this, ball, i));
        }
    }

    // ---------------------------------- lo que las velas le preguntan al juego

    /// <summary>Si las velas pueden hacer algo ahora mismo. Durante la
    /// secuencia de activacion, o con el desafio ya terminado, no.</summary>
    public bool CanUseCandles()
    {
        // CONGELADO TAMPOCO. Con un cartel abierto el minijuego esta quieto; si
        // las velas siguieran respondiendo, el cartel de una vela podria
        // reemplazarse por el de otra sin que el jugador haya movido la bola.
        return !finished && !runningCheckpoint && !frozen;
    }

    /// <summary>Si el jugador ya camino hasta esa vela. NO es lo mismo que
    /// estar encendida: ver `MiniGameCheckpoints.WasReached`.</summary>
    public bool WasCandleReached(int index)
    {
        return MiniGameCheckpoints.WasReached(floor, gameIndex, index);
    }

    /// <summary>Si ese checkpoint ademas ya se pago, o sea si es el punto de
    /// retorno de verdad.</summary>
    public bool IsCandleActive(int index)
    {
        return MiniGameCheckpoints.MethodOf(floor, gameIndex, index) != MiniGameCheckpoints.Method.None;
    }

    /// <summary>Anota que el jugador llego hasta la vela. True solo la primera
    /// vez. NO la enciende: encenderla es pagarla.</summary>
    public bool MarkCandleReached(int index)
    {
        return MiniGameCheckpoints.MarkReached(floor, gameIndex, index);
    }

    /// <summary>Si el camino que se hundio se llevo esa vela por delante.
    ///
    /// Activar un checkpoint hunde varias losas hacia atras, y con dos velas
    /// cercanas eso puede tragarse la anterior. No es un error —el camino de
    /// atras se quema a proposito— pero una vela encendida flotando sobre un
    /// agujero se lee como un objeto olvidado ahi por el juego, y encima
    /// prometeria un punto de retorno al que ya no se puede llegar.</summary>
    public bool IsCandleSwallowed(int index)
    {
        if (map == null) return false;

        MiniGameCheckpoints.Spot[] plan = MiniGameCheckpoints.Plan(difficulty);
        if (index < 0 || index >= plan.Length) return false;

        return map.IsHole(map.PathPointAt(plan[index].Fraction));
    }

    /// <summary>El menu del atajo: pagar con energia o con una flecha de luz.
    ///
    /// NO PAUSA NADA. El menu se dibuja en la pagina del libro, que es
    /// interfaz; la bola sigue rodando y el mundo de afuera sigue andando,
    /// igual que todo lo demas de este libro.
    ///
    /// EL METODO SE ELIGE UNA VEZ. Si este checkpoint ya tiene uno, se
    /// muestra solo ese — el encargo pide expresamente que no se pueda
    /// alternar, y la razon es que si fallar con la flecha permitiera volver a
    /// la energia, fallar no costaria nada.</summary>
    public void ShowCheckpointMenu(int index)
    {
        if (finished || runningCheckpoint || hostPage == null) return;

        MiniGameCheckpoints.Spot[] plan = MiniGameCheckpoints.Plan(difficulty);
        if (index < 0 || index >= plan.Length) return;

        // NO SE ABRE SI NO SE LLEGO. Lo pide el encargo y ademas es el unico
        // lugar donde la regla queda garantizada: la vela es quien llama, pero
        // este metodo es publico, y una regla que solo vive en quien llama es
        // una regla que se puede saltear.
        if (!MiniGameCheckpoints.WasReached(floor, gameIndex, index)) return;

        // Y SI YA ESTA PAGADO, no hay nada que preguntar: es el punto de
        // retorno y punto. Volver a abrir el menu de pago sobre algo ya pagado
        // se leeria como que hay que pagarlo otra vez.
        if (IsCandleActive(index))
        {
            // ====================== EL AVISO SE DA UNA VEZ ======================
            //
            // Reporte: "cuando reanudo en una vela y reboto y vuelvo a chocar
            // con la vela, me activa de nuevo el trigger que dice 'aqui
            // vuelves si te caes'".
            //
            // Y pasaba siempre: la histeresis de `MiniGameCandle` evita que se
            // dispare DOS VECES SEGUIDAS mientras la bola se queda al lado,
            // pero un rebote la saca del radio de salida y la trae de vuelta —
            // o sea, una entrada legitima. Reapareciendo EN la vela, eso pasa
            // al primer golpe.
            //
            // La diferencia con la vela sin pagar es que aca NO HAY NADA QUE
            // DECIDIR: el cartel tiene un solo boton y dice algo que el
            // jugador ya sabe, porque acaba de reaparecer ahi. Un menu que
            // congela el juego para no preguntar nada no puede salir dos
            // veces.
            //
            // La primera sí: es cuando el dato es nuevo. Despues la vela
            // encendida es muda — y el menu de la vela SIN pagar sigue
            // preguntando cada vez que se pasa, que es lo correcto porque ahi
            // la respuesta puede cambiar.
            if (!litNoticeShown.Add(index)) return;

            MenuFreeze();

            AbilityBookPageMenu.Show(hostPage, "VELA ENCENDIDA",
                new[] { "Aqui vuelves si te caes." }, new[] { Back() }, MenuUnfreeze);
            return;
        }

        MiniGameCheckpoints.Spot spot = plan[index];
        MiniGameCheckpoints.Method already = MiniGameCheckpoints.MethodOf(floor, gameIndex, index);

        List<AbilityBookPageMenu.Option> options = new List<AbilityBookPageMenu.Option>();

        bool energyAllowed = already == MiniGameCheckpoints.Method.None
            || already == MiniGameCheckpoints.Method.Energia;

        bool arrowAllowed = already == MiniGameCheckpoints.Method.None
            || already == MiniGameCheckpoints.Method.FlechaDeLuz;

        if (energyAllowed)
        {
            bool affordable = Currency.Amount >= spot.Cost;

            // BLOQUEADA, NO INVISIBLE Y NO MUDA. Antes esto era
            // `Action = affordable ? ... : null`, y una opcion sin accion
            // cierra el cartel sin hacer nada (ver `AbilityBookPageMenu.Run`):
            // el jugador apretaba, se le cerraba todo, y no sabia si habia
            // comprado algo o si el juego se habia roto.
            options.Add(new AbilityBookPageMenu.Option
            {
                Label = "ENERGIA  " + spot.Cost,
                Color = AbilityBookPageMenu.GoColor,
                Locked = !affordable,
                LockedNote = "Te faltan " + Mathf.Max(0, spot.Cost - Currency.Amount) + " de energia.",
                Action = () => PayWithEnergy(index, spot),
            });
        }

        if (arrowAllowed)
        {
            int arrows = LightArrowsAvailable();

            options.Add(new AbilityBookPageMenu.Option
            {
                Label = "FLECHA DE LUZ  x" + arrows,
                Color = AbilityBookPageMenu.GoColor,
                Locked = arrows <= 0,
                LockedNote = "No te quedan flechas de luz.",
                Action = () => PayWithArrow(index, spot),
            });
        }

        options.Add(Back());

        // EL MINIJUEGO SE CONGELA MIENTRAS SE LEE EL CARTEL, y SOLO el
        // minijuego: no se toca `Time.timeScale`, asi que la torre de afuera
        // sigue andando como si nada (ver `AddFreezeHold`). Antes no se
        // congelaba nada —el comentario de este metodo lo decia con todas las
        // letras— y la consecuencia era que la bola seguia rodando mientras el
        // jugador decidia: se caia leyendo, y al cerrar el cartel aparecia en
        // otro lado. Eso es lo que se veia como "me mando al checkpoint
        // anterior".
        MenuFreeze();

        AbilityBookPageMenu.Show(hostPage, "ENCENDER LA VELA",
            new[] { "Sera tu punto de retorno. El camino de atras se hunde." },
            options.ToArray(), MenuUnfreeze);
    }

    private AbilityBookPageMenu.Option Back()
    {
        return new AbilityBookPageMenu.Option
        {
            Label = "VOLVER AL JUEGO",
            Emblem = PauseMenuGlyphs.Play,
            Color = AbilityBookPageMenu.SideColor,

            // SIN ACCION, Y ESO ES TODO LO QUE TIENE QUE HACER. `Run` descarta
            // el cartel antes de ejecutar, y descartarlo descongela (ver el
            // aviso de cierre que se le pasa a `Show`). O sea que volver al
            // juego es exactamente "se va el cartel y la bola sigue desde
            // donde estaba": no se reinicia nada, no se mueve nada, no se
            // toca el progreso.
            Action = null,
        };
    }

    /// <summary>Cuantas flechas de luz tiene el jugador DE VERDAD. Se le
    /// pregunta al componente vivo y no al contador estatico: el estatico es
    /// la copia que se guarda, la viva la tiene `PlayerAttack`.</summary>
    private int LightArrowsAvailable()
    {
        PlayerAttack attack = FindObjectOfType<PlayerAttack>();
        return attack != null ? attack.AmmoOf(ArrowType.Luz) : 0;
    }

    private void PayWithEnergy(int index, MiniGameCheckpoints.Spot spot)
    {
        if (Currency.Amount < spot.Cost) return;

        MiniGameCheckpoints.Choose(floor, gameIndex, index, MiniGameCheckpoints.Method.Energia);

        // Y el Centro lo celebra. Las dos vias de pago dicen lo mismo porque
        // lo que cambio es lo mismo: ahora hay donde volver.
        SayAbout(MiniGamePhrases.Situation.CandleLit);

        Currency.Add(-spot.Cost);

        AbilityBookPageMenu.CloseCurrent();
        StartCoroutine(CheckpointRoutine(index, spot));
    }

    /// <summary>El pago con flecha: se gasta SIEMPRE, se acierte o no.
    ///
    /// Esa es la apuesta que el encargo pide. Y por eso el metodo se fija
    /// ANTES de saber si acerto: si se fijara solo al acertar, fallar dejaria
    /// el checkpoint libre para pagarlo con energia y la flecha gastada seria
    /// un descuento, no un riesgo.</summary>
    private void PayWithArrow(int index, MiniGameCheckpoints.Spot spot)
    {
        PlayerAttack attack = FindObjectOfType<PlayerAttack>();
        if (attack == null || attack.AmmoOf(ArrowType.Luz) <= 0) return;

        // LA FLECHA NO SE GASTA TODAVIA, y eso cambio: antes se descontaba
        // aca, al elegir. Ahora se descuenta cuando SALE disparada (ver
        // `LightArrowRoutine`), que es cuando el jugador hace el clic. Entre
        // una cosa y la otra hay una secuencia entera —el meteorito, el
        // impulso, el apuntado— y perder una flecha de luz porque se cerro el
        // libro en el medio seria cobrar por algo que no paso.
        AbilityBookPageMenu.CloseCurrent();

        StartCoroutine(LightArrowRoutine(index, spot));
    }

    /// <summary>Cuantas casillas hacia atras empuja el meteorito antes del
    /// disparo.
    ///
    /// ====================== POR QUE EL METEORITO TE ALEJA ======================
    ///
    /// Porque no se puede disparar a algo sobre lo que estas parado. Llegar a
    /// la vela es el requisito para activarla, asi que en el momento de pagar
    /// el Centro esta encima del candelabro: sin este empujon no habria tiro
    /// que hacer, solo un boton con una animacion.
    ///
    /// CUATRO CASILLAS. Suficiente para que el arco se vea entero y el vuelo
    /// de la flecha se lea como un vuelo; poco como para que el candelabro
    /// siga en pantalla todo el rato (la camara abarca 11 casillas de alto).
    /// Si hay huecos mas cerca que eso, se corta antes — el empujon nunca te
    /// tira a un pozo, que seria castigarte por haber pagado.</summary>
    private const int KnockbackCells = 4;

    /// <summary>Lo que tarda el impulso del meteorito.</summary>
    private const float KnockbackSeconds = 0.45f;

    /// <summary>La espera entre que la vela se enciende y el iman te lleva,
    /// tal como se pidio.</summary>
    private const float MagnetDelaySeconds = 3f;

    /// <summary>Lo que tarda el iman en llevarte hasta la vela.</summary>
    private const float MagnetSeconds = 0.8f;


    // ====================== YA NO HAY "SIN SALIDA" ======================
    //
    // Aca vivia `CheckStranded`, que avisaba cuando el jugador se quedaba sin
    // flechas de luz Y con el camino de atras convertido en huecos: entonces
    // no podia ni pagar el checkpoint ni volver, y habia que ofrecerle
    // empezar de nuevo.
    //
    // Al quitar el hundido del piso esa situacion dejo de existir. El camino
    // sigue entero siempre, asi que sin flechas uno simplemente camina — no
    // hay forma de quedarse encerrado. Un aviso de "sin salida" sobre una
    // salida que esta ahi seria el peor cartel posible.


    /// <summary>La activacion por FLECHA DE LUZ, de punta a punta.
    ///
    /// ====================== CINCO ETAPAS DE UNA SOLA COSA ======================
    ///
    /// Meteorito, impulso, apuntado, disparo e iman. No son cinco efectos
    /// sueltos: son el relato de como se enciende una vela a distancia, y el
    /// jugador tiene que poder contarlo despues.
    ///
    /// ====================== LO QUE ESTO REEMPLAZA ======================
    ///
    /// Antes habia un sorteo de punteria (la flecha fallaba segun la distancia)
    /// y un tiron: tres segundos de chispas sobre el checkpoint y despues la
    /// bola arrastrada hasta ahi. Dos problemas, y el segundo era grave:
    ///
    ///   - El sorteo ya no decidia nada. Al pasar el checkpoint a una vela hay
    ///     que estar al lado para pagarlo, asi que la distancia era cero y el
    ///     tiro acertaba siempre. Era una apuesta que ya no se jugaba. Ahora el
    ///     disparo acierta por diseño y se dice: no hay sorteo escondido.
    ///   - Durante esos tres segundos el minijuego NO estaba congelado, porque
    ///     `AbilityBookPageMenu.Run` descarta el cartel —y con el la
    ///     congelacion— antes de ejecutar la accion del boton. La bola retomaba
    ///     su velocidad, se iba rodando, se caia en los huecos de atras, y el
    ///     viaje final la arrastraba de vuelta desde donde hubiera quedado. Eso
    ///     es exactamente el "se reinicia al principio y despues de 2-3
    ///     segundos me arrastra".
    ///
    /// Por eso lo PRIMERO que hace esta corrutina es volver a congelar, y no lo
    /// suelta hasta el final. Nada de lo que pasa acá adentro es fisica libre:
    /// cada movimiento es un recorrido dibujado a mano con principio y final
    /// conocidos.</summary>
    private IEnumerator LightArrowRoutine(int index, MiniGameCheckpoints.Spot spot)
    {
        runningCheckpoint = true;

        Vector2 candle = map.PathPointAt(spot.Fraction);

        // ---------- 1 y 2. El meteorito que te aparta ----------
        //
        // SOLO ESTA PARTE VA CONGELADA. El empujon es un recorrido dibujado a
        // mano y no puede pelearse con la fisica ni con el jugador; lo que
        // viene despues —apuntar y disparar— es justo lo contrario: ahi el
        // jugador tiene que poder moverse.
        AddFreezeHold();

        Vector2 landing = KnockbackSpot(spot.Fraction);

        yield return StartCoroutine(HarmlessMeteorRoutine(ball.position));

        if (ballBrain != null) ballBrain.Stop();

        yield return StartCoroutine(GlideRoutine(landing, KnockbackSeconds));

        // ---------- 3 y 4. El cartel, el arco, y el jugador suelto ----------
        //
        // SE DESCONGELA ACA. A partir de este punto el minijuego corre normal:
        // la bola se puede golpear con la daga, rueda, y si se cae reaparece
        // en el ultimo checkpoint activado (ver `RespawnPoint`).
        ReleaseFreezeHold();

        // Y LOS METEORITOS SE TOMAN CINCO SEGUNDOS. Leer el cartel, buscar el
        // candelabro con el raton y tirar lleva un rato; un meteorito cayendo
        // encima mientras tanto convertiria una instruccion en una trampa.
        // Despues vuelven a funcionar normalmente — no se apagan, se aplazan.
        if (meteors != null) meteors.GrantGrace(ShootingModeGrace);

        LineRenderer bow = MiniGameLightArrow.CreateBow(map.transform);

        ShowShootingModeLabel();

        // MIENTRAS SE APUNTA, LA DAGA NO ESCUCHA EL TOQUE. En el celular el
        // golpe de daga y el disparo del arco son el MISMO gesto (un toque en
        // la pagina), asi que con los dos escuchando un solo toque golpearia
        // la bola y soltaria la flecha. El clic derecho de la computadora
        // sigue golpeando normalmente: ahi son dos botones distintos.
        if (dagger != null) dagger.SetTapHits(false);

        bool fired = false;

        while (!fired)
        {
            // EL ARCO SIGUE AL RATON, no apunta solo al candelabro. Un arco
            // clavado en una direccion se lee como un dibujo pegado encima;
            // siguiendo al raton se lee como algo que el jugador maneja — y es
            // lo que convierte "hace clic" en "apunta y tira".
            Vector2 aim = candle;

            if (dagger != null && dagger.TryGetMouseWorld(out Vector2 mouse)) aim = mouse;

            MiniGameLightArrow.AimBow(bow, ball.position, aim);

            // `GetMouseButtonDown(0)` y no el clic derecho: el derecho ya
            // significa "golpear la bola" en este minijuego, y el jugador
            // tiene que poder seguir usandolo para moverse mientras apunta.
            bool tapped = InputMode.IsTouch && PlayerPointer.PressedThisFrame;
            if (Input.GetMouseButtonDown(0) || tapped) fired = true;

            yield return null;
        }

        if (dagger != null) dagger.SetTapHits(true);

        HideShootingModeLabel();

        // ---------- 5. El disparo ----------
        //
        // LA FLECHA SE GASTA ACA, al salir, y no al elegir la opcion.
        PlayerAttack attack = FindObjectOfType<PlayerAttack>();
        if (attack != null) attack.TryConsumeAmmo(ArrowType.Luz);

        if (bow != null) Destroy(bow.gameObject);

        yield return StartCoroutine(ArrowFlightRoutine(ball.position, candle));

        // La explosion de luz, y la vela encendida EN EL ACTO. Primero se
        // anota y despues se celebra: asi, si algo cortara la corrutina en el
        // medio, el checkpoint ya quedo activado y pagado.
        MiniGameCheckpoints.Choose(floor, gameIndex, index, MiniGameCheckpoints.Method.FlechaDeLuz);

        SayAbout(MiniGamePhrases.Situation.CandleLit);

        ArrowFx.Burst(candle, 30, MiniGameLightArrow.LightColor, 0.14f, 0.7f, 1.3f);
        ArrowFx.Burst(candle, 14, Color.white, 0.1f, 0.45f, 0.7f);

        for (int i = 0; i < 4; i++)
        {
            RiftArcFx.Strike(candle, 0.12f, 0.6f, MiniGameLightArrow.LightColor, 0.05f, 0.1f, 0.3f);
            yield return null;
        }

        // ---------- 6. Tres segundos, y el iman ----------
        yield return WaitChallengeSeconds(MagnetDelaySeconds);

        yield return StartCoroutine(MagnetRoutine(candle));

        runningCheckpoint = false;
    }

    /// <summary>Cuantos segundos de respiro se les da a los meteoritos al
    /// entrar en modo de disparo.</summary>
    private const float ShootingModeGrace = 5f;

    private TextMesh shootingLabel;

    /// <summary>El cartel de "estas en modo de disparo".
    ///
    /// ====================== VA EN EL MUNDO Y NO EN UN BANNER ======================
    ///
    /// El aviso de pantalla (`AbilityUnlockBanner`) se desvanece solo a los
    /// pocos segundos, y este tiene que seguir ahi hasta que el jugador
    /// dispare — que puede tardar lo que quiera, porque ahora se puede mover
    /// mientras apunta. Un cartel que se va antes de que termines de hacer lo
    /// que te pide es peor que ninguno.
    ///
    /// Pegado a la bola, ademas, esta donde el jugador ya esta mirando.</summary>
    private void ShowShootingModeLabel()
    {
        if (shootingLabel != null) return;

        GameObject obj = new GameObject("ModoDeDisparo");
        obj.transform.SetParent(map.transform, true);
        obj.transform.localScale = Vector3.one * 0.075f;

        shootingLabel = obj.AddComponent<TextMesh>();
        shootingLabel.text = "MODO DE DISPARO\nApunta con el ratón y haz clic";
        shootingLabel.color = MiniGameLightArrow.LightColor;
        shootingLabel.fontSize = 28;
        shootingLabel.anchor = TextAnchor.LowerCenter;
        shootingLabel.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null) renderer.sortingOrder = 12;
    }

    private void HideShootingModeLabel()
    {
        if (shootingLabel == null) return;

        Destroy(shootingLabel.gameObject);
        shootingLabel = null;
    }

    /// <summary>Hasta donde empuja el meteorito: hacia atras por el recorrido,
    /// parandose antes de cualquier hueco.
    ///
    /// SE CORTA ANTES DEL PRIMER HUECO y no se limita a contar casillas. El
    /// camino de atras puede estar hundido por un checkpoint anterior, y
    /// mandar al jugador a un pozo como premio por haber pagado seria el peor
    /// final posible para esta secuencia.</summary>
    private Vector2 KnockbackSpot(float candleFraction)
    {
        float step = 1f / Mathf.Max(1, map.PathLength - 1);
        float best = candleFraction;

        for (int i = 1; i <= KnockbackCells; i++)
        {
            float at = candleFraction - i * step;
            if (at < 0f) break;

            if (map.IsHole(map.PathPointAt(at))) break;

            best = at;
        }

        return map.PathPointAt(best);
    }

    /// <summary>El meteorito que cae encima y no hace daño.
    ///
    /// ES EL METEORITO DE SIEMPRE, con el mismo aro de aviso y el mismo dibujo
    /// (ver `AbilityBookMeteors`), y cae desde fuera del cuadro como todos. La
    /// unica diferencia es que este no lastima: es el empujon, no una amenaza.
    /// Reusar el aspecto es lo que hace que el jugador entienda de inmediato
    /// que lo que lo movio fue un meteorito.</summary>
    private IEnumerator HarmlessMeteorRoutine(Vector2 where)
    {
        GameObject markObj = new GameObject("AvisoDelEmpujon");
        markObj.transform.SetParent(map.transform, true);
        markObj.transform.position = where;

        SpriteRenderer mark = markObj.AddComponent<SpriteRenderer>();
        mark.sprite = BalanceRelics.PushRing;
        mark.color = new Color(1f, 1f, 1f, 0.8f);
        mark.sortingOrder = 3;

        GameObject rockObj = new GameObject("MeteoritoDelEmpujon");
        rockObj.transform.SetParent(map.transform, true);

        SpriteRenderer rock = rockObj.AddComponent<SpriteRenderer>();
        rock.sprite = BalanceRelics.Meteor;
        rock.transform.localScale = Vector3.one * BalanceRelics.MeteorScale;
        rock.sortingOrder = 7;

        // Nace fuera del cuadro por arriba, igual que los otros: se lo pregunta
        // a la camara, que es la unica que sabe donde esta su borde.
        float height = view != null
            ? view.HeightAboveTopFrom(where.y, 1.3f)
            : 4f;

        Vector2 from = where + Vector2.up * height;

        const float fall = 0.5f;
        float elapsed = 0f;

        while (elapsed < fall)
        {
            elapsed += ChallengeDeltaTime;

            float t = Mathf.Clamp01(elapsed / fall);
            rockObj.transform.position = Vector2.Lerp(from, where, t * t);
            rockObj.transform.Rotate(0f, 0f, -300f * ChallengeDeltaTime);

            mark.transform.localScale = Vector3.one * Mathf.Lerp(2.6f, 1.2f, t);

            yield return null;
        }

        ArrowFx.Burst(where, 22, new Color(1f, 0.6f, 0.25f), 0.13f, 0.55f, 1f);

        Destroy(rockObj);
        Destroy(markObj);
    }

    /// <summary>Mueve la bola a un punto en un tiempo dado, sin fisica.
    ///
    /// A MANO Y NO CON UN IMPULSO, aunque "explosion" pida un empujon de
    /// verdad. Un impulso depende del rozamiento del suelo —que en este mapa
    /// cambia con la nieve (ver `AbilityBookBall.SnowDrag`)— y de con que
    /// choque en el camino: no hay forma de prometer donde termina. Y donde
    /// termina importa, porque tiene que ser piso firme y a tiro del
    /// candelabro. El encargo pide una explosion CONTROLADA, y controlada
    /// quiere decir exactamente esto.</summary>
    private IEnumerator GlideRoutine(Vector2 target, float seconds)
    {
        Vector2 from = ball.position;
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            elapsed += ChallengeDeltaTime;

            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seconds));
            ball.position = Vector2.Lerp(from, target, t);

            yield return null;
        }

        if (ballBrain != null) ballBrain.Respawn(target);
    }

    private IEnumerator ArrowFlightRoutine(Vector2 from, Vector2 to)
    {
        GameObject arrow = MiniGameLightArrow.CreateArrow(map.transform, from, to);

        float distance = Vector2.Distance(from, to);
        float seconds = Mathf.Clamp(distance / 14f, 0.12f, 0.5f);
        float elapsed = 0f;

        while (elapsed < seconds)
        {
            elapsed += ChallengeDeltaTime;

            float t = Mathf.Clamp01(elapsed / seconds);
            arrow.transform.position = Vector2.Lerp(from, to, t);

            ArrowFx.Burst(arrow.transform.position, 1, MiniGameLightArrow.LightColor,
                0.07f, 0.2f, 0.1f);

            yield return null;
        }

        Destroy(arrow);
    }

    /// <summary>El iman: la bola es atraida hasta la vela.
    ///
    /// ACELERANDO Y NO A VELOCIDAD PAREJA. Un iman tira cada vez mas fuerte a
    /// medida que te acercas, y eso es lo que separa "me atrajo" de "me
    /// teletransportaron despacio".</summary>
    private IEnumerator MagnetRoutine(Vector2 target)
    {
        Vector2 from = ball.position;
        float elapsed = 0f;

        while (elapsed < MagnetSeconds)
        {
            elapsed += ChallengeDeltaTime;

            float t = Mathf.Clamp01(elapsed / MagnetSeconds);
            ball.position = Vector2.Lerp(from, target, t * t);

            if (Random.value < 0.4f)
            {
                ArrowFx.Burst(ball.position, 2, MiniGameLightArrow.LightColor,
                    0.08f, 0.3f, 0.25f);
            }

            yield return null;
        }

        if (ballBrain != null) ballBrain.Respawn(target);
    }

    /// <summary>La secuencia de activacion. Las dos variantes comparten el
    /// final —el Centro llega a la vela y se establece como retorno— y se
    /// diferencian en como llega la bola al checkpoint.</summary>
    private IEnumerator CheckpointRoutine(int index, MiniGameCheckpoints.Spot spot)
    {
        runningCheckpoint = true;

        // LA SECUENCIA SE CORRE CON EL MINIJUEGO CONGELADO, DE PUNTA A PUNTA.
        //
        // Mantiene el Centro quieto durante la breve animación de activación;
        // al terminar, las losas del recorrido permanecen intactas.
        AddFreezeHold();

        Vector2 target = map.PathPointAt(spot.Fraction);

        // El Centro se electrifica. Se reusa el arco de las Grietas, que es el
        // dibujo de electricidad que el juego ya tiene.
        for (int i = 0; i < 6; i++)
        {
            RiftArcFx.Strike(ball.position, 0.15f, 0.7f,
                new Color(0.65f, 0.9f, 1f), 0.05f, 0.1f, 0.3f);

            yield return WaitChallengeSeconds(0.06f);
        }

        // El viaje es controlado para que el Centro termine exactamente sobre
        // la vela, donde queda su punto de retorno.
        if (ballBrain != null) ballBrain.Stop();

        yield return StartCoroutine(GlideRoutine(target, 0.5f));

        runningCheckpoint = false;

        ReleaseFreezeHold();
    }

    private void BuildPauseButton(Transform parent)
    {
        // Un desafío ya ganado no se pausa. Reenganchar uno terminado —pasa si
        // el jugador cierra y vuelve a abrir el libro en el mismo cuadro— no
        // tiene que traer el botón de vuelta.
        if (finished) return;

        Text label = HudPlate(parent, "Pausa", -6f, 84f, AbilityHudArt.SystemIcon("Pause"),
            MedievalMenuArt.Primary, PauseFromButton);
        label.text = "PAUSAR";
        pauseButton = label.transform.parent.gameObject;
    }

    private void BuildExitButton(Transform parent)
    {
        if (finished) return;
        Text label = HudPlate(parent, "SalirDelMinijuego", -94f, 76f, PauseMenuGlyphs.Exit,
            MedievalMenuArt.Danger, ExitToFight);
        label.text = "SALIR";
    }

    /// <summary>La pausa guarda el avance y devuelve el control al combate;
    /// el jugador vuelve a abrir el libro con el botón contextual para seguir.</summary>
    private void PauseFromButton()
    {
        // Red de seguridad: el botón ya se esconde al ganar (ver `Win`), pero
        // un clic que entre en el mismo cuadro en que se gana llegaría acá.
        if (finished) return;

        Pause();
        AbilityBookWindow.CloseCurrent();
    }

    /// <summary>Abandona el intento sin recompensar ni convertir el libro en
    /// seguidor. El callback del libro usa la marca para devolver el Centro a
    /// la pelea cuando la ventana se cierre.</summary>
    private void ExitToFight()
    {
        if (finished) return;

        exitRequestedFloor = floor;
        exitRequestedGame = gameIndex;
        Discard();
        AbilityBookWindow.CloseCurrent();
    }

    /// <summary>Tira el desafío sin guardarlo: ganado, perdido o descartado.
    ///
    /// Deja el estado en "nada", que es lo correcto en los tres casos — no hay
    /// objetos y no hay anotación.</summary>
    private void Discard()
    {
        AbilityBookProgress.ClearSession();

        if (live == this) live = null;
        Destroy(gameObject);
    }

    // =============================================================== la página

    /// <summary>Escribe el estado en los huecos que la ventana ya tenía
    /// reservados (ver `AbilityBookWindow`). No se crea interfaz nueva: se
    /// llena la que estaba esperando.
    ///
    /// SOLO CON EL LIBRO ABIERTO MOSTRANDO ESTE DESAFÍO. Con el libro cerrado
    /// no hay dónde escribir, y peor: `AbilityBookWindow.Current` podría ser
    /// el libro de OTRO minijuego, y entonces un desafío que corre de fondo le
    /// estaría pisando los carteles al que se está jugando.</summary>
    private void RefreshLabels()
    {
        if (!attended) return;

        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window == null) return;

        if (window.AttemptsLabel != null)
        {
            // La dificultad va acá y no en el tablero: se elige una vez y
            // después no cambia, así que no hace falta tenerla delante de los
            // ojos como el reloj — alcanza con poder consultarla.
            window.AttemptsLabel.text = DifficultyName(difficulty)
                + "   ·   intentos ilimitados   ·   caídas:  " + falls;
        }

        if (window.ResultLabel == null) return;

        if (finished) window.ResultLabel.text = "Resultado:  ¡candado abierto!";
        else if (hasKey) window.ResultLabel.text = "Resultado:  tienes la llave — al candado";
        else window.ResultLabel.text = "Resultado:  busca la llave";

        // EL ESTADO DE LA HABILIDAD Y SU RECOMPENSA, leídos del progreso de
        // verdad en cada refresco (ver `AbilityBookRewards`). No hay una copia
        // que se pueda quedar vieja: al ganar, la misma línea que entregó la
        // mejora es la que después se lee acá.
        if (window.AbilityStateLabel != null)
        {
            window.AbilityStateLabel.text = AbilityBookRewards.StateText(ability);
        }

        if (window.RewardLabel == null) return;

        window.RewardLabel.text = "Al vencer en " + DifficultyName(difficulty) + ":  "
            + AbilityBookRewards.RewardText(ability, difficulty);
    }

    private void ShowResult(string text)
    {
        if (!attended) return;

        AbilityBookWindow window = AbilityBookWindow.Current;
        if (window != null && window.ResultLabel != null) window.ResultLabel.text = text;
    }

    /// <summary>El viewport: la película de la cámara, metida en la página.
    ///
    /// `RawImage` y no `Image` porque una `RenderTexture` no es un `Sprite`.</summary>
    private RectTransform BuildViewport(Transform parent)
    {
        GameObject obj = new GameObject("Viewport", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        Stretch(rect);

        RawImage image = obj.AddComponent<RawImage>();
        image.texture = view.Texture;
        image.raycastTarget = false;

        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    // ================================================================ cerrar

    /// <summary>Lo único que queda de la vida a mano: soltar lo que vive en la
    /// raíz de la escena.
    ///
    /// NO GUARDA NADA, Y ESO ES EL CAMBIO. Guardar acá era lo que hacía que
    /// cerrar el libro pausara: este `OnDestroy` corría al destruirse la
    /// página y dejaba el desafío anotado y a salvo sin que el jugador hiciera
    /// nada. Ahora guardar es trabajo de `Pause` y nada más.
    ///
    /// SE LLEGA ACÁ POR TRES CAMINOS y los tres están bien sin guardar: una
    /// pausa (que ya guardó), un descarte —ganado o perdido— (que no hay que
    /// guardar) y una recarga de escena. El tercero se lleva el desafío
    /// puesto, y está bien: una recarga es un piso nuevo, una partida
    /// reiniciada (ver `Shop`, que ahí borra todo el progreso de libros) o un
    /// guardado que se carga. En los tres, el desafío de la partida anterior
    /// no tiene a dónde volver.</summary>
    private void OnDestroy()
    {
        if (live == this) live = null;

        if (dagger != null) Destroy(dagger.gameObject);
        if (meteors != null) Destroy(meteors.gameObject);
        if (map != null) Destroy(map.gameObject);
        if (view != null) Destroy(view.gameObject);
    }
}

/// <summary>El peso del mundo comparte tinta, bronce y cristales con el HUD.
/// Todos los dibujos se generan una sola vez y se reutilizan al reintentar.</summary>
internal static class BalanceRelics
{
    // La roca original medía 20 píxeles con 16 píxeles por unidad de mundo.
    internal const float MeteorScale = 20f / 16f;
    private static Sprite key, closed, open, dagger, meteor, danger, push;
    private static readonly Sprite[] Candles = new Sprite[3];

    // La llave y la guarda llevan la misma incrustación de luz que la vela.
    internal static Sprite Key => key != null ? key :
        (key = AbilityHudArt.Render("PesoDelMundo_Key", new[]
        {
            "...........oooooo...", "..........oiaaa99o..",
            ".........oia998889o.", ".........oa9ooooo9o.",
            ".........oa8o.n.o9o.", ".........o98onwno9o.",
            "..........o8o.n.o9o.", ".........oay9ooo98o.",
            "........oia999998o..", ".......oia98o666o...",
            "......oia98o.ooo....", ".....oia98o.........",
            "....oia988o.........", "...oia98998o........",
            "..oia98oo86o........", ".oia989o.oo.........",
            ".o998o98o...........", "..o6oo86o...........",
            "...o..oo............", "....................",
        }));

    internal static Sprite Closed => closed != null ? closed :
        (closed = AbilityHudArt.Render("PesoDelMundo_Closed", new[]
        {
            ".......oooooo.......", ".....oo433332oo.....",
            "....ow43oooo322o....", "....o43o....o32o....",
            "....o32o....o21o....", "....o32o....o21o....",
            "....o22o....o21o....", "..oooooooooooooooo..",
            ".oiaaa999999999998o.", ".o966rrrrrrrrrr668o.",
            ".o86itrrroorrtti68o.", ".o8RrrrroooorrRRR6o.",
            ".o9RrrrroooorrrRR6o.", ".o9RrrRrRooRrRRRR6o.",
            ".o8RRRrRooooRRRRR6o.", ".o86iRRRRRRRRRRi66o.",
            ".o9999999888888886o.", "..o66666555555555o..",
            "...oooooooooooooo...", "....................",
        }));

    internal static Sprite Open => open != null ? open :
        (open = AbilityHudArt.Render("PesoDelMundo_Open", new[]
        {
            ".........oooooo.....", ".......oo433332oo...",
            "......ow43oooo322o..", "......oooo....o32o..",
            "..............o21o..", "..............o21o..",
            "..............o21o..", "..oooooooooooooooo..",
            ".oiaaa999999999998o.", ".o966gggggggggg668o.",
            ".o86ihgggooggghi68o.", ".o8GggggoooogggGG6o.",
            ".o9GggggoooogggGG6o.", ".o9GggGgGoogGGGGG6o.",
            ".o8GGGgGooooGGGGG6o.", ".o86iGGGGGGGGGGi66o.",
            ".o9999999888888886o.", "..o66666555555555o..",
            "...oooooooooooooo...", "....................",
        }));

    internal static Sprite Dagger => dagger != null ? dagger :
        (dagger = AbilityHudArt.Render("PesoDelMundo_Dagger", new[]
        {
            "..........o..........", ".........o4o.........",
            ".........owo.........", "........owj3o........",
            "........owj2o........", "........owc2o........",
            "........o4b3o........", "........o4C2o........",
            "........ojB2o........", "........o3B1o........",
            "....oo..o3C1o..oo....", "....oao.o7a7o.oko....",
            "....o9aoancnaoa9o....", ".....o998nwn899o.....",
            "......ooo989ooo......", "........o76Ro........",
            "........o5R7o........", "........o7R5o........",
            ".........o9o.........", ".........oao.........",
            "..........o..........",
        }));

    internal static Sprite Meteor => meteor != null ? meteor :
        (meteor = AbilityHudArt.Render("PesoDelMundo_Meteor", new[]
        {
            "....................", ".......oooooo.......",
            ".....ootfkfrLoo.....", "....ofkafo324LLo....",
            "...ofyfrL34o322Lo...", "..orkfLL3212okr1Io..",
            "..ofrL2121112r1Okro.", ".oo12Lo111111L2rrro.",
            ".o2L1okao111okaoJro.", ".o11oawo11I1oawoJ1o.",
            ".oL1oao1J11J1oao1Io.", ".ooI1IIo1J1Jo1I1Joo.",
            "..o1LoroJJJJoroJfroo", "..or1oakffffkaoRkfo.",
            "...oR1okaaaaaoRkfro.", "...ofrRo9999oRkfrro.",
            "....orkftRRRfkfro...", ".....oorffffroo.....",
            ".......oooooo.......", "....................",
        }));

    private static readonly string[] Candelabra =
    {
        "..........t..........", ".........tf..........",
        ".........faf.........", "....t...fawiR...f....",
        "...tf....tkt...fkf...", "...faf...ooo...faf...",
        "..fawiR.oideo.fawiR..", "...tkt..oiddo..tkt...",
        "...ooo..oideo..ooo...", "..oideo.oa99o.oideo..",
        "..oideo.o876o.oiddo..", ".ooa99oo.o9o.ooa99oo.",
        ".o98776oooaooo67789o.", "..o99998oa9ao89999o..",
        "...oooo9onwno9oooo...", ".......o8oco8o.......",
        "........o9a6o........", "........o985o........",
        ".......o8aa76o.......", ".....oo9999876oo.....",
        ".....ooooooooooo.....",
    };

    internal static Sprite Candle(bool lit, bool flicker)
    {
        int frame = !lit ? 0 : flicker ? 2 : 1;
        if (Candles[frame] != null) return Candles[frame];
        string[] art = (string[])Candelabra.Clone();
        if (!lit)
        {
            // Apagar las tres llamas sin mover la base ni sus mechas.
            for (int y = 0; y < 8; y++)
                art[y] = y < 5 ? "....................." : "........" + art[y].Substring(8, 5) + "........";
            for (int y = 0; y < art.Length; y++)
                art[y] = art[y].Replace('a', '3').Replace('9', '2').Replace('8', '1')
                    .Replace('n', 'L').Replace('w', '3').Replace('c', 'I');
        }
        else if (flicker)
        {
            art[0] = ".....................";
            art[1] = "..........ft.........";
            art[2] = "...t.....fak.....t...";
            art[3] = "...f....tfwir...tf...";
            art[4] = "...fk....fkt...ft....";
        }
        return Candles[frame] = AbilityHudArt.Render("PesoDelMundo_Vela" + frame, art);
    }

    internal static Sprite DangerRing => danger != null ? danger : (danger = BuildRing(true));
    internal static Sprite PushRing => push != null ? push : (push = BuildRing(false));

    // La parte más externa mide exactamente el radio empleado por el golpe.
    // Las marcas y los cuatro dientes apuntan hacia dentro del anillo.
    private static Sprite BuildRing(bool harmful)
    {
        const int size = 64;
        float radius = MeteorVisualFactory.RingUnitRadius * size;
        Color32 ink = new Color32(37, 14, 30, 255);
        Color32 copper = harmful ? new Color32(149, 43, 36, 255) : new Color32(132, 77, 31, 255);
        Color32 fire = harmful ? new Color32(255, 94, 40, 255) : new Color32(255, 195, 49, 255);
        Color32 core = harmful ? new Color32(255, 200, 101, 255) : new Color32(255, 255, 196, 255);
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - size / 2f);
                float dy = Mathf.Abs(y + 0.5f - size / 2f);
                float depth = radius - Mathf.Sqrt(dx * dx + dy * dy);
                if (depth < 0f) continue;

                float axis = Mathf.Min(dx, dy);
                float diagonal = Mathf.Abs(dx - dy);
                bool tooth = axis < 5f && depth + axis * 1.65f < 11f;
                bool gem = diagonal + Mathf.Abs(depth - 3f) < 4f;
                bool rune = depth > 5f && depth <= 6.5f && axis > 7f && diagonal > 5f;
                if (depth >= 4f && !tooth && !gem && !rune) continue;
                Color32 color = depth < 1f ? copper : depth < 2f ? core : depth < 3f ? fire : ink;
                if (rune) color = fire;
                if (tooth)
                    color = depth + axis * 1.65f >= 9.5f ? ink :
                        axis < 1f && depth < 7f ? core : axis < 3f ? fire : copper;
                if (gem)
                    color = diagonal + Mathf.Abs(depth - 3f) > 3f ? ink : diagonal < 1f ? core : fire;
                pixels[y * size + x] = color;
            }
        }

        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = harmful ? "AvisoDeImpacto" : "AvisoDeEmpujon",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size,
            0, SpriteMeshType.FullRect);
    }
}
