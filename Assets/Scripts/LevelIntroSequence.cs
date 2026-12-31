using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Presentación del nivel: al entrar, la cámara recorre las Grietas una por
/// una, después la puerta de salida, y al final vuelve sola hasta el
/// jugador — con un cartel grande arriba explicando de qué va la partida.
///
/// A propósito NO pausa el juego (`Time.timeScale` no se toca): el usuario
/// quiere que mientras dura el recorrido se pueda llegar a ver a los
/// goblins saliendo de las Grietas.
///
/// ====================== PERO EL JUEGO SI LA PAUSA A ELLA ======================
///
/// La flecha va en un solo sentido. Esta presentación no para el juego, pero
/// el jugador puede parar el juego mientras ella corre: abrir el menú pone
/// `Time.timeScale` en cero (ver `Shop.Open`) y el recorrido se congela con
/// todo lo demás — el cartel se esconde (ver `Update`), la cámara se queda
/// donde está y la cuenta de la parada actual deja de correr. Al continuar,
/// sigue por donde iba.
///
/// NO HAY CODIGO DE PAUSA ACA, y es a propósito: esto se congela solo porque
/// TODOS sus relojes son escalados —`WaitForSeconds` para las paradas,
/// `Time.deltaTime` para la vuelta final, y el `SmoothDamp` de `CameraFollow`
/// para el viaje—. Un reloj sin escalar metido aquí dentro rompería la pausa
/// sin que nada más se entere, así que si algún día hace falta uno, hace falta
/// también una razón escrita al lado.
///
/// Solo corre al empezar un nivel de verdad — ver `LevelIntroState` para
/// cómo se distingue eso de la tecla R y del respawn en una ronda, que
/// recargan la misma escena y desde adentro son indistinguibles.
///
/// Se arma 100% por código y `Shop.Start()` lo agrega solo, igual que el
/// resto de la UI de esta sesión.
/// </summary>
public class LevelIntroSequence : MonoBehaviour
{
    [Header("Tiempos")]
    [Tooltip("Cuánto se queda mirando cada Grieta (y después la puerta) antes de pasar a la siguiente.")]
    [SerializeField] private float holdPerTarget = 2f;
    [Tooltip("Segundos EXTRA que se queda en la puerta de salida, encima de Hold Per Target.\n\nLa puerta es la última parada y su texto es el que explica el objetivo del nivel, así que necesita más aire que una Grieta: apenas se va, la cámara vuelve al jugador y salta el cartel de dificultad, que tapa la pantalla. Con el mismo tiempo que las demás, ese texto se leía a las apuradas.")]
    [SerializeField] private float exitExtraHold = 2f;
    [Tooltip("Qué tan suave viaja entre un objetivo y el siguiente. Es el \"tiempo aproximado en llegar\" del SmoothDamp, así que el doble de este número = la mitad de velocidad.")]
    [SerializeField] private float focusSmoothTime = 0.44f;
    [Tooltip("La vuelta final hasta el jugador, más lenta a propósito para que se lea como un movimiento de cámara y no como un corte.")]
    [SerializeField] private float finalSmoothTime = 1.1f;
    [Tooltip("Tope de seguridad: si por lo que sea la cámara no termina de llegar al jugador, igual se le devuelve el control pasado este tiempo. Tiene que ser holgado respecto de Final Smooth Time.")]
    [SerializeField] private float finalMaxDuration = 5f;
    [Tooltip("A qué distancia del jugador se considera que ya llegó y se le devuelve el control a la cámara normal.")]
    [SerializeField] private float finalArriveDistance = 0.75f;

    [Header("Textos — el recorrido de la torre va hacia ABAJO: se empieza por el techo y se desciende piso por piso")]
    [SerializeField] private string riftsHeadline = "DESTRUYE LAS GRIETAS";
    [Tooltip("La horda ya no \"sube\" por las grietas: ahora el jugador viene bajando, así que la horda BROTA de ellas para cerrarle el paso hacia abajo.")]
    [SerializeField] private string riftsSubtitle = "Por ellas brota la horda que defiende este piso de la torre";
    [SerializeField] private string exitHeadline = "EL CAMINO HACIA ABAJO";
    [Tooltip("Dice que hay que ir a buscar las llaves, que es el objetivo real: las suelta el JEFE de cada Grieta (ver SpawnPointObjective.HandleDefenderDied), no la Grieta en sí.")]
    [SerializeField] private string exitSubtitle = "Los jefes de las grietas guardan sus llaves: abre los sellos y desciende un piso más";

    [Tooltip("Lo que dice la puerta cuando el jugador YA rompió algunas grietas pero le faltan otras. El {0} se reemplaza por cuántas le faltan.")]
    [SerializeField] private string exitSubtitlePartial = "Ya tienes {0} de las llaves. Vence a los jefes que faltan y los sellos cederán";

    [Tooltip("Y cuando le falta UNA sola. Va aparte porque en español el singular no se arregla con un número: \"queda 1 grietas\" se lee mal y nadie escribe así.")]
    [SerializeField] private string exitSubtitleOneLeft = "Te falta una sola llave. Vence al jefe de la grieta que queda y el último sello cederá";

    [Tooltip("Titular de la puerta cuando ya no queda ninguna grieta viva.")]
    [SerializeField] private string exitHeadlineClear = "LA PUERTA TE ESPERA";

    [Tooltip("Y su texto. Acá ya no hay nada que vencer: lo único que falta es la condición que nadie explica en ningún otro lado, que es traer el Centro de Energía.")]
    [SerializeField] private string exitSubtitleClear = "Los sellos ya cedieron. Lleva el Centro de Energía hasta la puerta y desciende un piso más";

    [Header("Cartel (estilo compartido con los avisos y alertas del juego — ver ScreenBannerFactory)")]
    [SerializeField] private Vector2 bannerPosition = new Vector2(0f, -28f);
    [SerializeField] private int headlineFontSize = ScreenBannerFactory.StoryHeadlineFontSize;
    [SerializeField] private int subtitleFontSize = ScreenBannerFactory.StorySubtitleFontSize;

    private CameraFollow cameraFollow;
    private Transform player;
    private ScreenBannerFactory.Parts banner;

    private void Start()
    {
        // EN EL TECHO NO HAY PRESENTACION DE CAMARA.
        //
        // El recorrido existe para mostrar las Grietas y la puerta de salida, y
        // el nivel 0 no tiene ninguna de las dos: enfocaria objetos apagados.
        // Lo que se cuenta en el techo lo cuenta `RooftopTutorial`, paso por
        // paso, que ademas es quien decide cuando arranca el nivel 1.
        //
        // Aca estaba enganchado el tutorial PROVISORIO de solo texto, que se
        // reemplazo por el del techo. Eran incompatibles de raiz: aquel marcaba
        // el tutorial como visto apenas abria su primer cuadro, asi que apagaba
        // `TutorialLevel.IsActive` y el techo no llegaba a existir nunca.
        // OJO CON EL ORDEN: la proteccion del jugador va DESPUES de esta
        // guarda. La proteccion se levanta al elegir dificultad, y en el techo
        // no se pregunta la dificultad — activada antes de la guarda, el
        // jugador quedaba invulnerable para siempre, nivel 1 incluido. La
        // dificultad se pregunta al arrancar el nivel 1, que es cuando el
        // recorrido de camara si corre.
        if (TutorialLevel.IsActive)
        {
            enabled = false;
            return;
        }

        // ====================== LA APERTURA NO MATA A NADIE ======================
        //
        // El jugador y los Centros quedan protegidos mientras la partida se
        // abre —la pantalla de partidas, el paseo de cámara, el cartel de
        // dificultad— y por tres segundos más una vez que el gameplay está
        // disponible. Ver `OpeningImmunity`, que reemplaza al viejo
        // `DifficultyApplier.ProtectPlayerUntilChosen`: aquel era solo el
        // jugador, no daba gracia jugable, no existía para una ranura
        // cargada y escribía `IsInvulnerable` a ciegas.
        OpeningImmunity.GrantForRunStart();

        StartCoroutine(WaitForRunChoice());
    }

    /// <summary>La presentación del nivel espera a que el jugador elija con
    /// qué partida juega.
    ///
    /// ANTES NO ESPERABA NADA, y era el mismo bug que tenía el tutorial del
    /// techo: esta clase mostraba la pantalla de partidas y seguía de largo en
    /// la misma línea. Si el jugador apretaba "PARTIDA NUEVA" y se ponía a
    /// escribirle el nombre, el nivel arrancaba por detrás — la cámara se iba
    /// de paseo por las Grietas y el cartel del piso salía encima de la
    /// ventana donde todavía estaba escribiendo.
    ///
    /// ES EL CAMINO QUE PISA UN JUGADOR QUE YA VIO EL TUTORIAL: ahí no hay
    /// `RooftopTutorial` que muestre la pantalla, la muestra esta clase, y
    /// arreglar solo el techo habría dejado la mitad del problema en pie.
    ///
    /// Se espera en una corrutina y no con un `while` a secas por lo obvio: el
    /// juego tiene que seguir dibujándose mientras el jugador escribe.</summary>
    private IEnumerator WaitForRunChoice()
    {
        // ====================== LOS CONTROLES, PRIMERO ======================
        //
        // Antes que el idioma y antes que las ranuras: de esta respuesta
        // dependen los controles con los que el jugador va a contestar los
        // otros dos carteles. Igual que el de idioma, esto vive en los DOS
        // puntos de entrada del juego (`LevelIntroSequence` y
        // `RooftopTutorial`) y el que llegue primero lo muestra.
        InputModePrompt.ShowAtRunStart();
        while (InputModePrompt.IsOpen) yield return null;

        GameLanguagePrompt.ShowAtRunStart();
        while (GameLanguagePrompt.IsOpen) yield return null;

        // Ver el comentario de `RooftopTutorial.Run`: el que llegue primero la
        // muestra, el otro no hace nada.
        SaveSlotPanel.ShowIfNeeded();

        while (SaveSlotPanel.BlocksRunStart()) yield return null;

        StartInner();
    }

    private void StartInner()
    {
        if (!LevelIntroState.ConsumeIfPending())
        {
            // Si la lista se había ocultado al cargar la escena pero esta
            // entrada no debe reproducir una presentación (respawn/recarga),
            // no dejarla oculta por un estado previo del HUD.
            LevelObjectivesPanel.ShowAfterLevelIntro();
            ShowRunOptions();
            enabled = false;
            return;
        }

        LevelObjectivesPanel.HideUntilLevelIntroCompletes();

        cameraFollow = FindObjectOfType<CameraFollow>();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        if (cameraFollow == null || player == null)
        {
            LevelObjectivesPanel.ShowAfterLevelIntro();
            ShowRunOptions();
            enabled = false;
            return;
        }

        // SOLO LAS GRIETAS QUE SIGUEN EN PIE.
        //
        // Antes entraban todas, vivas y rotas, y en una partida guardada donde
        // el jugador ya habia limpiado el piso la camara se iba a pasear por
        // TRES PEDAZOS DE SALA VACIA — las Grietas rotas ya ni se dibujan (ver
        // `SpawnPointObjective.ShatterRoutine`). Encima con el cartel
        // "DESTRUYE LAS GRIETAS" puesto, peleando contra el aviso de que el
        // piso ya estaba limpio.
        List<SpawnPointObjective> rifts = new List<SpawnPointObjective>();
        int totalRifts = 0;

        foreach (SpawnPointObjective rift in FindObjectsOfType<SpawnPointObjective>())
        {
            if (rift == null) continue;

            // El TOTAL cuenta también las rotas: es lo que permite distinguir
            // "este piso nunca tuvo grietas" de "ya las rompiste todas", que
            // son dos frases distintas (ver `ExitTextFor`).
            totalRifts++;

            if (rift.IsAlive) rifts.Add(rift);
        }

        // SIN GRIETAS LA INTRO NO SE CANCELA: se acorta. El jugador que vuelve
        // a un piso ya limpio igual necesita que le recuerden a donde tiene que
        // ir, y eso es justamente la puerta. Lo que sobra es el paseo por las
        // Grietas, no la presentacion entera.
        LevelExitDoor door = FindObjectOfType<LevelExitDoor>();

        if (rifts.Count == 0 && door == null)
        {
            LevelObjectivesPanel.ShowAfterLevelIntro();
            ShowRunOptions();
            enabled = false;
            return;
        }

        // De la más cercana al jugador a la más lejana, así el recorrido se
        // siente como que arranca "acá al lado" y se va yendo, en vez de
        // saltar en el orden arbitrario en que los devolvió la búsqueda.
        Vector3 from = player.position;
        rifts.Sort((a, b) =>
            (a.transform.position - from).sqrMagnitude.CompareTo((b.transform.position - from).sqrMagnitude));

        StartCoroutine(Play(rifts, door, totalRifts));
    }

    private GameObject menuPanel;
    private GameObject shopPanel;
    private bool panelLookupDone;

    /// <summary>Esconde el cartel de la presentación mientras haya un panel
    /// abierto (menú o tienda).
    ///
    /// El cartel vive en el Canvas igual que los paneles, así que o quedaba
    /// ENCIMA del menú tapándolo, o detrás asomando por los bordes. Las dos se
    /// ven mal, y no hay orden de dibujado que arregle el caso: lo correcto es
    /// que no esté.
    ///
    /// EL RECORRIDO ADEMAS SE CONGELA, que es lo que se pidió después: abrir el
    /// menú pausa el juego y esta presentación corre con relojes escalados, así
    /// que la cámara se queda quieta hasta que el jugador continúe. Esconder el
    /// cartel sigue haciendo falta igual: congelado o no, estorba.</summary>
    private void Update()
    {
        if (banner == null || banner.Root == null) return;

        if (!panelLookupDone)
        {
            menuPanel = UiFind.InCanvas("MenuPanel");
            shopPanel = UiFind.InCanvas("ShopPanel");
            panelLookupDone = true;
        }

        bool paused = UiFind.AnyPanelOpen(menuPanel, shopPanel);
        if (banner.Root.activeSelf == paused) banner.Root.SetActive(!paused);
    }

    /// <summary>True mientras corre la presentacion del nivel: la camara
    /// paseando por las Grietas y la puerta, antes de que el jugador tenga el
    /// control.
    ///
    /// Lo mira `EnergyCenterGuard` para no terminar la partida durante estos
    /// segundos. Ver el comentario de alla.</summary>
    public static bool IsPlaying { get; private set; }

    /// <summary>Lo que tiene que impedir ABRIR EL MENU. Es casi
    /// `BlocksGameplay`, pero sin el paseo de camara.
    ///
    /// ====================== LA PAUSA TIENE QUE CONTESTAR SIEMPRE ======================
    ///
    /// Reporte: "es molesto si por cualquier cosa en ese momento quiere
    /// pausar, y que no se pueda; dando clic al boton pausar sin respuesta
    /// alguna, igual con el de la tienda de habilidades".
    ///
    /// Y tenia razon en que es lo peor de los dos mundos: el boton se VE, se
    /// puede apretar, y no pasa nada. Un boton apagado al menos se explica
    /// solo; uno que traga el clic en silencio parece el juego colgado.
    ///
    /// ====================== POR QUE NO ES LA MISMA LISTA ======================
    ///
    /// `BlocksGameplay` responde otra pregunta: "¿el jugador tiene el control
    /// del mago?". Durante el paseo no lo tiene —no camina, no dispara— y eso
    /// no cambia. Pero el MENU no es jugar: es parar.
    ///
    /// Lo que queda bloqueando son los carteles que piden una respuesta y
    /// ocupan la pantalla entera: los controles, el idioma, las ranuras de
    /// partida y las dos preguntas de apertura (`OpeningChoiceHud`, que es la
    /// dificultad y "como pisas la torre"). Ahi el menu encima seria un modal
    /// sobre otro modal, y ademas el HUD ni esta a la vista.
    ///
    /// Tampoco se mira `GameDifficulty.HasChosen` ni `GridMovementMode`: esas
    /// dos siguen SIN ELEGIR durante todo el paseo —se preguntan recien al
    /// terminar—, asi que preguntar por ellas habria dejado el boton mudo
    /// exactamente en los segundos del reporte. Lo que importa no es si ya
    /// contesto, es si el cartel esta en pantalla ahora.</summary>
    internal static bool BlocksMenu => InputModePrompt.IsOpen
        || GameLanguagePrompt.IsOpen || SaveSlotPanel.BlocksRunStart()
        || OpeningChoiceHud.Active;

    internal static bool BlocksGameplay => InputModePrompt.IsOpen
        || GameLanguagePrompt.IsOpen || SaveSlotPanel.BlocksRunStart()
        || (!TutorialLevel.IsActive && (LevelIntroState.IsPending || IsPlaying
            || !GameDifficulty.HasChosen || !GridMovementMode.HasChosen));

    /// <summary>Si la corrutina se corta de golpe —el objeto se destruye, una
    /// recarga de escena— su `finally` NO corre: Unity simplemente suelta el
    /// iterador. Sin esto el flag podia quedar en true para siempre y, como lo
    /// mira `EnergyCenterGuard`, la partida se volvia imposible de perder por
    /// el Centro durante todo el resto del juego.</summary>
    private void OnDisable()
    {
        IsPlaying = false;
    }

    /// <summary>Qué dice la puerta, según cuántas grietas quedan vivas.
    ///
    /// POR QUE NO PUEDE SER UN TEXTO FIJO. El cartel de la puerta explicaba
    /// siempre lo mismo: "los jefes guardan sus llaves, abre los sellos". En un
    /// piso ya limpio eso es directamente falso —las llaves ya las tiene— y en
    /// uno a medias es engañoso, porque suena a que le faltan todas. Peor
    /// todavía: es el ÚNICO momento en que el juego explica cómo bajar, así que
    /// si ese texto no corresponde, el jugador se queda sin la explicación.
    ///
    /// LOS TRES CASOS DICEN COSAS DISTINTAS PORQUE EL JUGADOR NECESITA COSAS
    /// DISTINTAS:
    ///
    /// - TODAS VIVAS: todavía no empezó. Hay que contarle la regla entera.
    /// - ALGUNAS VIVAS: ya entendió la regla; lo que necesita es saber CUÁNTAS
    ///   le faltan, que es lo único que no puede ver desde donde está parado.
    /// - NINGUNA VIVA: la regla ya no aplica. Lo único que le falta es la
    ///   condición que no se explica en ningún otro lado —traer el Centro de
    ///   Energía— así que ahí es donde hay que decirla.
    ///
    /// EL SINGULAR VA APARTE y no se arma metiendo un 1 en el plural: "queda 1
    /// grietas" se lee como un error de programa, y este cartel es de las pocas
    /// cosas que el jugador lee entera.</summary>
    private void ExitTextFor(int aliveRifts, int totalRifts, out string headline, out string subtitle)
    {
        if (aliveRifts <= 0)
        {
            headline = exitHeadlineClear;
            subtitle = exitSubtitleClear;
            return;
        }

        headline = exitHeadline;

        // Todas en pie —o un piso que nunca tuvo grietas, que para el caso es
        // lo mismo: nada roto todavía— lleva la explicación completa.
        if (aliveRifts >= totalRifts)
        {
            subtitle = exitSubtitle;
            return;
        }

        subtitle = aliveRifts == 1
            ? exitSubtitleOneLeft
            : string.Format(exitSubtitlePartial, totalRifts - aliveRifts);
    }

    private IEnumerator Play(List<SpawnPointObjective> rifts, LevelExitDoor exitDoor, int totalRifts)
    {
        IsPlaying = true;

        try
        {
            yield return PlayInner(rifts, exitDoor, totalRifts);
        }
        finally
        {
            IsPlaying = false;
        }
    }

    private IEnumerator PlayInner(List<SpawnPointObjective> rifts, LevelExitDoor exitDoor, int totalRifts)
    {
        BuildBanner();

        // El cartel de las Grietas SOLO si hay alguna que mirar. Ver el filtro
        // de `IsAlive` mas arriba: sin esto, un piso ya limpio arrancaba
        // diciendo "destruye las grietas" sin ninguna grieta.
        if (rifts.Count > 0) SetText(riftsHeadline, riftsSubtitle);

        // ====================== LA AVALANCHA DE BIENVENIDA ======================
        //
        // El primer ataque de toda partida —entrada a un nivel nuevo o
        // reanudar un slot, que las dos pasan por aca (ver
        // `LevelIntroState.Request`, que lo piden `LevelExitDoor`,
        // `Shop.StartOver` y `SaveSlotPanel`)— es la Avalancha.
        //
        // Va JUSTO ANTES del recorrido, no despues: la nube se pega al borde
        // de arriba de la camara, asi que largandola ahora persigue al
        // recorrido mientras este va de Grieta en Grieta. Es el efecto que se
        // pidio, y es la razon de que sea esta y no cualquier otra.
        //
        // La larga la primera Grieta que pueda; las demas ni se enteran. Si
        // no hay ninguna viva —un piso ya limpio— no pasa nada, que es lo
        // correcto: sin Grieta no hay de donde salga.
        for (int i = 0; i < rifts.Count; i++)
        {
            if (rifts[i] == null) continue;

            RiftAttackController cerebro = rifts[i].GetComponent<RiftAttackController>();
            if (cerebro != null && cerebro.LaunchIntroAvalanche()) break;
        }

        for (int i = 0; i < rifts.Count; i++)
        {
            if (rifts[i] == null) continue;

            // La primera de un saque (snap): si viajara hasta ella, el
            // recorrido arrancaría deslizándose desde donde haya quedado la
            // cámara, que no es parte de la presentación.
            cameraFollow.FocusOn(rifts[i].transform, focusSmoothTime, i == 0);
            yield return new WaitForSeconds(holdPerTarget);
        }

        if (exitDoor != null)
        {
            string headline;
            string subtitle;
            ExitTextFor(rifts.Count, totalRifts, out headline, out subtitle);

            SetText(headline, subtitle);
            cameraFollow.FocusOn(exitDoor.transform, focusSmoothTime, false);
            yield return new WaitForSeconds(holdPerTarget + exitExtraHold);
        }

        cameraFollow.FocusOn(player, finalSmoothTime, false);

        float elapsed = 0f;
        while (elapsed < finalMaxDuration)
        {
            elapsed += Time.deltaTime;

            Vector2 camXY = cameraFollow.transform.position;
            Vector2 playerXY = player.position;
            if ((camXY - playerXY).sqrMagnitude <= finalArriveDistance * finalArriveDistance) break;

            yield return null;
        }

        cameraFollow.ReleaseFocus();
        if (banner != null) Destroy(banner.Root);
        LevelObjectivesPanel.ShowAfterLevelIntro();

        // Último paso de la presentación: ya se borró el mensaje y la cámara
        // volvió al jugador, así que recién ahora se pregunta la dificultad.
        // Ese cartel SÍ pausa el juego (a diferencia de esta presentación,
        // ver el comentario de la clase) para que los enemigos no sigan
        // caminando mientras el jugador lee.
        // Si no hubo nada que preguntar (ya se eligió antes, o el cartel no se
        // pudo armar), hay que soltar igual la protección del jugador — si no,
        // quedaría invulnerable para siempre.
        // La dificultad se pregunta al final de la presentacion, como siempre.
        // La pantalla de partidas ya paso mucho antes (ver `StartInner`), y una
        // partida cargada llega aca con su dificultad puesta, asi que
        // `ShowIfNeeded` no vuelve a preguntar.
        // Sin `return` temprano a proposito: esto corre dentro de una
        // corrutina, donde un `return` suelto no compila (CS1622). Y de paso
        // queda mas claro asi: las dos lineas de adentro son "lo que hay que
        // hacer cuando NO hubo cartel de dificultad".
        ShowRunOptions();
    }

    private static void ShowRunOptions()
    {
        if (!DifficultyPrompt.ShowIfNeeded())
        {
            DifficultyApplier.ApplyToWorld();

            // La dificultad ya estaba elegida (la tecla R, o una partida
            // cargada), asi que nadie va a encadenar la segunda pregunta: la
            // dispara esto. `ShowIfNeeded` no hace nada si tambien estaba
            // elegida.
            GridMovementPrompt.ShowIfNeeded();
        }
    }

    private void BuildBanner()
    {
        banner = ScreenBannerFactory.Build("LevelIntroBanner", bannerPosition, headlineFontSize, subtitleFontSize);
        if (banner != null) banner.Root.SetActive(true);
    }

    private void SetText(string headline, string subtitle)
    {
        if (banner == null) return;

        banner.Headline.text = headline;
        banner.Subtitle.text = subtitle;
    }
}
