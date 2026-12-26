using System.Collections;
using UnityEngine;
using System;

/// <summary>Devuelve al jugador al piso en brazos del gato y controla su
/// despedida. El control vuelve al aterrizar. En un respawn conectado al
/// Lazo, el jugador y el Centro conservan la inmunidad hasta la salida.</summary>
public class RespawnCatCinematic : MonoBehaviour
{
    /// <summary>True mientras el jugador no tiene el control.</summary>
    public static bool IsPlaying { get; private set; }
    private static RespawnCatCinematic activeCinematic;
    private OverlaySpeechBubble phraseBubble;

    // ------------------------------------------------------------- tiempos

    /// <summary>Lo que tarda el viaje ENTERO: entrar desde arriba del cuadro y
    /// dejar al jugador en el piso. Es un solo movimiento y es todo el tiempo
    /// que el jugador pasa sin control.
    ///
    /// Eran dos tramos de 0.85 y 1.15 —bajar vacio, y despues cargar y
    /// trasladar— y ese reparto era el bug: el gato bajaba solo a la vista de
    /// todos. Ahora entra ya cargado, asi que es un viaje, y uno mas corto que
    /// la suma de los dos anteriores.</summary>
    private const float DescendSeconds = 1.3f;

    /// <summary>Cuanto por encima del borde de la camara nace el gato. Se suma
    /// a la mitad de la altura visible, que se pregunta en el momento: ver
    /// `SkyHeightAbove`.</summary>
    private const float SkyMargin = 2.5f;

    private const float ExitSeconds = 1.1f;

    // ------------------------------------------------------------- aspecto

    private static readonly Color GoldSpark = new Color(1f, 0.86f, 0.35f);

    /// <summary>Cuánto cuelga el jugador por debajo del gato mientras lo
    /// lleva.</summary>
    private const float CarryOffset = 0.95f;

    private const float HaloScale = 2.1f;
    private const float RaysScale = 2.9f;

    // -------------------------------------------------------------- estado

    private Transform player;
    private Rigidbody2D playerBody;
    private Health playerHealth;
    private Collider2D playerCollider;
    private Behaviour[] suspended;

    /// <summary>Donde hay que dejar al jugador, y la camara y el ancla que hay
    /// que soltar. Son campos y no variables locales porque `OnDestroy` tiene
    /// que poder deshacer todo esto si la cinematica se corta por la mitad.</summary>
    private Vector2 landingPoint;
    private bool hasLanding;
    private bool carryingPlayer;
    private CameraFollow focusedCamera;
    private Transform cameraAnchor;
    private bool rabbitRescueMode;
    private Vector2 rabbitRescuePosition;
    private string rabbitRescuePhrase;
    private System.Action rabbitRescueCompleted;
    private System.Action rabbitRescuePickedUp;

    private Transform catRoot;
    private SpriteRenderer halo;
    private SpriteRenderer rays;

    // ====================== EN EL TUTORIAL NO NACE UN SEGUNDO GATO ======================
    //
    // El tutorial ya tiene un gato acompañando al jugador. Si la cinematica
    // creara el suyo, durante todo el viaje habria DOS en pantalla: el que
    // baja cargando y el que se quedo flotando donde murio el jugador.
    //
    // Asi que cuando el guia existe se le pide prestado el cuerpo. Su objeto
    // NO se cuelga de esta cinematica a proposito: el `Destroy(gameObject)`
    // del final se llevaria puesto al gato del tutorial. Lo unico que se le
    // toca es la posicion, y al terminar se le devuelve el control.
    private TutorialCat guide;

    /// <summary>Cuanto tarda el guia en llegar hasta el jugador, como poco y
    /// como mucho. Entre esos dos topes el tiempo sale de la distancia a la
    /// velocidad a la que el gato ya vuela (`TutorialCat.FlySpeed`): un viaje
    /// corto no puede ser un teletransporte y uno largo no puede volverse
    /// eterno.</summary>
    private const float MinApproachSeconds = 0.35f;
    private const float MaxApproachSeconds = 1.4f;

    private SpriteRenderer playerArt;
    private Transform playerShadow;
    private bool playerHidden;

    /// <summary>Arranca la cinemática. Si ya hay una corriendo, o falta el
    /// jugador, no hace nada y se revive como siempre — una cinemática rota
    /// JAMÁS puede dejar a alguien sin poder moverse.</summary>
    public static void Play(Transform player, Rigidbody2D body, Health health, Collider2D collider,
        params Behaviour[] suspendWhileCarried)
    {
        if (activeCinematic != null || player == null) return;

        // ====================== NUNCA MAS DE UN GATO ======================
        //
        // Es UN gato el que acompania al jugador, asi que dos en escena
        // siempre es un error. Esta red existe porque ya fallo: un
        // `yield break` mal puesto dejaba la corrutina sin llegar a su
        // `Destroy`, y los gatos se iban juntando por el mapa muerte tras
        // muerte (ver el comentario de `Run`).
        //
        // Ese bug esta arreglado en su raiz. Esto es el cinturon: cualquier
        // camino futuro que deje un gato colgado se limpia aca, en vez de
        // acumularse hasta que alguien lo note jugando.
        RespawnCatCinematic[] leftovers = FindObjectsOfType<RespawnCatCinematic>();
        for (int i = 0; i < leftovers.Length; i++)
        {
            if (leftovers[i] != null) Destroy(leftovers[i].gameObject);
        }

        GameObject obj = new GameObject("GatoDeReaparicion");
        RespawnCatCinematic show = obj.AddComponent<RespawnCatCinematic>();
        activeCinematic = show;

        show.player = player;
        show.playerBody = body;
        show.playerHealth = health;
        show.playerCollider = collider;
        show.suspended = suspendWhileCarried;

        RespawnImmunity.BeginCatSequence(health, show);
        show.StartCoroutine(show.Run());
    }

    /// <summary>Una muerte de guion cierra la secuencia previa antes de
    /// registrar el siguiente intento.</summary>
    public static void StopForDeath()
    {
        RespawnCatCinematic sequence = activeCinematic;
        if (sequence == null) return;

        sequence.StopAllCoroutines();
        sequence.FinishPlayerSequence(false);
        Destroy(sequence.gameObject);
    }

    /// <summary>Usa el mismo Gato, halo y rayos de la reaparición para
    /// rescatar a la coneja. Solo ralentiza el gameplay durante la llegada;
    /// la secuencia visual avanza con tiempo no escalado y se detiene si otro
    /// sistema pausa el juego.</summary>
    public static void PlayRabbitRescue(Vector2 position, string phrase,
        System.Action completed = null, System.Action pickedUp = null)
    {
        // ====================== NUNCA MAS DE UN GATO, TAMBIEN ACA ==========
        //
        // `Play` tenia esta red desde que los gatos se juntaron por el mapa;
        // este camino, no. Y se noto igual: con la coneja muriendo en bucle
        // adentro de un Vortice, cada muerte mandaba otro Gato y ninguno se
        // iba. La causa de ese bucle esta arreglada en `EasterRabbit`, pero
        // la red va igual —es exactamente para los caminos que todavia no
        // conocemos—.
        //
        // Se limpia en vez de rechazar: un rescate es la respuesta a algo que
        // ya paso, y descartarlo dejaria a la coneja sin su gato.
        RespawnCatCinematic[] leftovers = FindObjectsOfType<RespawnCatCinematic>();
        for (int i = 0; i < leftovers.Length; i++)
        {
            if (leftovers[i] != null && leftovers[i].rabbitRescueMode) Destroy(leftovers[i].gameObject);
        }

        GameObject obj = new GameObject("RescateDeConeja");
        RespawnCatCinematic sequence = obj.AddComponent<RespawnCatCinematic>();
        sequence.rabbitRescueMode = true;
        sequence.rabbitRescuePosition = position;
        sequence.rabbitRescuePhrase = phrase;
        sequence.rabbitRescueCompleted = completed;
        sequence.rabbitRescuePickedUp = pickedUp;
        sequence.StartCoroutine(sequence.RunRabbitRescue());
    }

    private IEnumerator RunRabbitRescue()
    {
        // El rescate puede esperar a que el gato termine con el jugador.
        // La coneja conserva sus callbacks aun si cambia la escena.
        while (activeCinematic != null) yield return null;

        GameplayTimeScale.RequestMultiplier(this, 0.35f);

        Camera cam = Camera.main;
        float sky = rabbitRescuePosition.y + (cam != null ? cam.orthographicSize : 5f) + SkyMargin;
        BuildCat(new Vector2(rabbitRescuePosition.x, sky));

        Vector3 start = catRoot.position;
        Vector3 touch = new Vector3(rabbitRescuePosition.x, rabbitRescuePosition.y + 0.55f, 0f);
        float elapsed = 0f;
        const float descend = 1.15f;
        while (elapsed < descend)
        {
            if (GameplayTimeScale.EffectiveMultiplier > 0f)
                elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / descend);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            catRoot.position = Vector3.Lerp(start, touch, eased);
            UpdateGlow();
            yield return null;
        }

        catRoot.position = touch;
        ArrowFx.Burst(rabbitRescuePosition, 18, GoldSpark, 0.12f, 0.55f, 0.8f);
        CompleteRabbitRescuePickup();
        if (!string.IsNullOrEmpty(rabbitRescuePhrase))
        {
            // Ver `OverlaySpeechBubble.DismissForCinematic`: una frase
            // ambiental se puede perder, esta no.
            OverlaySpeechBubble.DismissForCinematic();
            phraseBubble = OverlaySpeechBubble.Show(catRoot, rabbitRescuePhrase,
                OverlaySpeechBubble.Gold, 1.4f);
            float phraseTime = 0f;
            while (phraseTime < 1.4f)
            {
                if (GameplayTimeScale.EffectiveMultiplier > 0f)
                    phraseTime += Time.unscaledDeltaTime;
                UpdateGlow();
                yield return null;
            }
            DismissPhrase();
        }

        elapsed = 0f;
        const float exit = 0.8f;
        while (elapsed < exit)
        {
            if (GameplayTimeScale.EffectiveMultiplier > 0f)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                catRoot.position += Vector3.up * (4f + 18f * elapsed) * dt;
                if (UnityEngine.Random.value < 0.7f)
                    ArrowFx.Burst(catRoot.position, 1, GoldSpark, 0.09f, 0.5f, 0.25f);
            }
            UpdateGlow();
            yield return null;
        }

        GameplayTimeScale.Release(this);
        CompleteRabbitRescue();
        Destroy(gameObject);
    }

    private void CompleteRabbitRescue()
    {
        System.Action callback = rabbitRescueCompleted;
        rabbitRescueCompleted = null;
        callback?.Invoke();
    }

    private void CompleteRabbitRescuePickup()
    {
        System.Action callback = rabbitRescuePickedUp;
        rabbitRescuePickedUp = null;
        callback?.Invoke();
    }

    private void DismissPhrase()
    {
        if (phraseBubble == null) return;
        phraseBubble.Dismiss();
        phraseBubble = null;
    }

    private IEnumerator Run()
    {
        IsPlaying = true;
        SetSuspended(true);
        RespawnImmunity.ShieldWhileReturning(playerHealth);

        // UN CUADRO DE ESPERA ANTES DE MIRAR DONDE ESTA EL JUGADOR, y no es
        // decorativo. `Shop.OnRetryConfirmed` tiene VARIOS suscriptores, y uno
        // de ellos —`HoleFallHazard`— devuelve al jugador a la ultima posicion
        // firme donde estuvo parado, que es justo lo que corta el bucle de
        // revivir al borde del pozo y volver a caerse.
        //
        // `StartCoroutine` corre el cuerpo hasta el primer yield EN EL ACTO, o
        // sea todavia dentro del evento: sin esta espera, el punto de recogida
        // se leia antes de que el resto de los suscriptores terminara, y si el
        // jugador habia muerto en un hueco el gato bajaba a buscarlo a un lugar
        // donde ya no estaba. Esperando un cuadro, todos terminaron y la
        // posicion es la definitiva — venga de quien venga, hoy o el dia que
        // alguien sume otro suscriptor.
        yield return null;

        if (player == null)
        {
            Destroy(gameObject);
            yield break;
        }

        // --- EL DESTINO ES DONDE QUEDO EL JUGADOR, Y NADA MAS ---
        //
        // Antes aca se buscaba "un lugar mejor" y se lo llevaba hasta ahi. Eso
        // estaba mal por dos motivos: lo dejaba lejos de donde murio —o sea
        // lejos de lo que estaba haciendo— y encima partia la cinematica en dos
        // viajes, que es de donde salia que el gato bajara vacio.
        //
        // Lo que SI se respeta es lo que hayan decidido los otros suscriptores
        // de `OnRetryConfirmed` durante el cuadro que acabamos de esperar: si
        // el jugador murio en un hueco, `HoleFallHazard` ya lo movio al ultimo
        // piso firme, y ESA es su posicion de muerte util. Leerla aca y no
        // antes es lo que hace que las dos cosas no se peleen.
        Vector2 landing = SafeLanding(player.position);

        landingPoint = landing;
        hasLanding = true;

        // --- LA CAMARA SE QUEDA CLAVADA EN EL PUNTO DE LLEGADA ---
        //
        // IMPRESCINDIBLE, y no es un detalle de pulido. La camara sigue al
        // jugador; en un segundo lo vamos a mandar al cielo para que el gato lo
        // baje cargado, y sin esto la camara se iria detras suyo y el descenso
        // entero se veria quieto. Fijandola al punto de llegada, lo que se ve
        // es lo que tiene que verse: el gato entrando desde arriba del cuadro.
        //
        // Se usa el enfoque que `CameraFollow` ya tiene para esto, sin snap:
        // la camara ya esta mirando ese punto, asi que no hay nada que saltar.
        Transform anchor = new GameObject("AnclaDeCamara").transform;
        anchor.position = new Vector3(landing.x, landing.y, 0f);

        cameraAnchor = anchor;

        focusedCamera = FindObjectOfType<CameraFollow>();
        if (focusedCamera != null) focusedCamera.FocusOn(anchor, 0.12f, false);

        // --- EL GATO ENTRA DESDE FUERA DEL CUADRO, YA CARGANDO AL JUGADOR ---
        //
        // La altura sale de la camara y no de un numero fijo: con zoom amplio,
        // una constante de 9 dejaba al gato apareciendo DENTRO de la pantalla,
        // que es el "arranca desde la posicion del jugador" del reporte.
        float skyY = landing.y + SkyHeightAbove(focusedCamera);

        // ====================== EL GUIA DEL TUTORIAL, SI ESTA ======================
        //
        // Se pregunta por el gato y no por la bandera del tutorial: la bandera
        // sigue en true si el tutorial se salteo o si el gato ya se despidio
        // (ver `RooftopTutorial.Guide`). Sin guia, todo lo de abajo es el
        // respawn de siempre, intacto.
        guide = TutorialLevel.IsActive ? RooftopTutorial.Guide : null;

        if (guide != null)
        {
            guide.BeginCinematicControl();
            catRoot = guide.transform;

            HidePlayer(true);

            // 1. VA A BUSCARLO. El tiempo sale de la distancia y de la
            //    velocidad a la que este gato ya vuela, acotado para que ni se
            //    teletransporte ni se eternice.
            Vector2 pickup = new Vector2(landing.x, landing.y + CarryOffset);
            float travel = Vector2.Distance(catRoot.position, pickup);
            float approach = Mathf.Clamp(travel / TutorialCat.FlySpeed,
                MinApproachSeconds, MaxApproachSeconds);

            yield return Move(catRoot.position, pickup, approach, EaseInOutCubic, false);

            ArrowFx.Burst(pickup, 10, GoldSpark, 0.1f, 0.45f, 0.5f);

            // 2. SUBE SOLO hasta el cielo, con el jugador todavia escondido.
            //    Tarda lo mismo que va a tardar en bajar: es el mismo tramo al
            //    reves, y que dure distinto se nota.
            yield return Move(catRoot.position, new Vector2(landing.x, skyY),
                DescendSeconds, EaseInOutCubic, false);

            // 3. Y recien ARRIBA, fuera del cuadro, aparece colgando de el.
            PlacePlayer(new Vector2(landing.x, skyY - CarryOffset));
            HidePlayer(false);
        }
        else
        {
            BuildCat(new Vector2(landing.x, skyY));

            // Y el jugador sube con el EN EL MISMO CUADRO en que nace el gato.
            // Sin esta linea, el jugador se quedaba parado y visible en el
            // piso mientras el gato bajaba a buscarlo: aparecia por su cuenta
            // antes de que la cinematica lo depositara.
            PlacePlayer(new Vector2(landing.x, skyY - CarryOffset));
        }

        // --- UN SOLO VIAJE: baja hasta que el jugador quede EXACTAMENTE en
        // "landing". El gato frena una altura de carga mas arriba, que es justo
        // lo que el jugador cuelga por debajo suyo. ---
        yield return Move(catRoot.position, new Vector2(landing.x, landing.y + CarryOffset),
            DescendSeconds, EaseOutCubic, true);

        // --- LO SUELTA: ACA, Y RECIEN ACA, VUELVE EL CONTROL ---
        PlacePlayer(landing);
        SetSuspended(false);
        IsPlaying = false;

        ReleaseCamera();
        hasLanding = false;

        ArrowFx.Burst(landing, 16, GoldSpark, 0.11f, 0.5f, 0.8f);

        RespawnImmunity.GrantIfDied(playerHealth);

        // EL GUIA RECUPERA EL CUERPO APENAS TOCA EL PISO, antes del sorteo de
        // la frase. Si se esperara a que termine de hablar, el gato se
        // quedaria clavado en el aire mientras el jugador ya camina — y la
        // frase dura lo que dura leerla. Soltandolo aca, acompaña al jugador
        // CON el globo puesto, que es como habla el resto del juego.
        Transform speaker = catRoot;
        bool usedGuide = guide != null;
        ReturnGuide();

        bool synchronized = RespawnImmunity.CatLanded(playerHealth, this, out bool canSpeak);

        // ====================== EN EL TUTORIAL EL GUIA SI PUEDE HABLAR ======================
        //
        // Pedido: "desde la primera muerte del tutorial, el gato debe tener la
        // misma probabilidad de hablar que en el resto del juego (...) la
        // primera muerte tambien participa en el sorteo normal".
        //
        // No hablaba nunca, y el motivo no estaba en las frases: `canSpeak`
        // sale de `RespawnImmunity.Land()`, que lo da solo si en la ventana
        // compartida hay OTRO miembro vivo — o sea un Centro de Energia al que
        // el jugador estuviera atado por el Lazo cuando murio (es el unico que
        // llama a `ShareWithCenter`, ver `LassoDeathShield`).
        //
        // En el techo del tutorial eso no pasa nunca: el Centro recien se
        // invoca en el quinto objetivo y el Lazo llega despues. Asi que la
        // condicion que en el juego normal significa "moriste conectado" en el
        // tutorial significa "todavia no existe nada a que conectarse", y
        // callaba al gato justo cuando mas acompaña.
        //
        // Con el guia la pregunta no aplica: el gato que habla es el que ya
        // esta ahi. Lo unico que se le saca es esa puerta — el sorteo, las
        // frases, la duracion y el estilo son los mismos de abajo, sin tocar.
        if (usedGuide) canSpeak = true;

        string phrase = null;
        if (canSpeak && UnityEngine.Random.value < SpeakChance
            && !RespawnCatSpecialPhrases.TryPick(out phrase))
        {
            phrase = RespawnCatPhrases.Next();
        }

        if (!string.IsNullOrEmpty(phrase))
        {
            OverlaySpeechBubble.DismissForCinematic();
            phraseBubble = OverlaySpeechBubble.Show(speaker, phrase, OverlaySpeechBubble.Gold, 1.5f);
        }

        // La protección compartida cubre como mínimo la gracia normal y
        // también la salida del gato después de cualquier frase más larga.
        float wait = synchronized ? Mathf.Max(0f, RespawnImmunity.Seconds - ExitSeconds) : 0f;
        if (phraseBubble != null) wait = Mathf.Max(wait, RespawnCatPhrases.ReadSecondsFor(phrase));

        float takeoffAt = Time.time + wait;
        while (Time.time < takeoffAt)
        {
            UpdateGlow();
            yield return null;
        }

        DismissPhrase();

        // EL GUIA NO SE VA VOLANDO: se queda acompañando, que es su trabajo.
        // `ExitUpwards` es la salida del gato de respawn, que existe solo para
        // esa cinematica; aplicarsela al del tutorial lo mandaria al cielo y
        // dejaria al jugador solo en medio del tutorial.
        //
        // Se mira `catRoot` y no `guide`, porque `ReturnGuide` ya lo solto al
        // aterrizar: si lo prestamos, catRoot quedo en null.
        if (catRoot != null) yield return ExitUpwards();

        RespawnImmunity.EndCatSequence(playerHealth, this);

        Destroy(gameObject);
    }

    // ==================================================== las partes del show

    private void BuildCat(Vector2 at)
    {
        GameObject catObj = new GameObject("Gato");
        catObj.transform.SetParent(transform, false);
        catObj.transform.position = new Vector3(at.x, at.y, 0f);
        catRoot = catObj.transform;

        // El halo y los rayos van en objetos APARTE y detrás, nunca encima de
        // la textura del gato: mismo criterio que `TrappedCat`, de donde sale
        // este aspecto. El pixel art queda intacto.
        rays = Glow("RayosDeSol", GlowSpriteFactory.Rays, RaysScale, 0.5f, -2);
        halo = Glow("Halo", GlowSpriteFactory.Halo, HaloScale, 0.7f, -1);

        GameObject body = new GameObject("Cuerpo");
        body.transform.SetParent(catRoot, false);
        const float catScale = 1.5f;
        body.transform.localScale = Vector3.one * catScale;

        SpriteRenderer renderer = body.AddComponent<SpriteRenderer>();
        renderer.sprite = CatSpriteFactory.PlayerCat;
        renderer.sortingOrder = 60;
        CatElectricWings.Attach(catRoot, renderer, catScale);
    }

    private SpriteRenderer Glow(string name, Sprite sprite, float scale, float alpha, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(catRoot, false);
        obj.transform.localScale = Vector3.one * scale;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(GoldSpark.r, GoldSpark.g, GoldSpark.b, alpha);
        renderer.sortingOrder = 59 + order;

        return renderer;
    }

    private IEnumerator Move(Vector3 from, Vector2 to, float seconds, System.Func<float, float> ease, bool carrying)
    {
        float elapsed = 0f;
        Vector3 target = new Vector3(to.x, to.y, 0f);

        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime;
            float t = ease(Mathf.Clamp01(elapsed / seconds));

            Vector3 at = Vector3.Lerp(from, target, t);
            catRoot.position = at;

            if (carrying) PlacePlayer(new Vector2(at.x, at.y - CarryOffset));

            UpdateGlow();
            yield return null;
        }

        catRoot.position = target;
        if (carrying) PlacePlayer(new Vector2(to.x, to.y - CarryOffset));
    }

    /// <summary>Donde murio, SI AHI SE PUEDE ESTAR PARADO; y si no, la casilla
    /// buena mas cercana.
    ///
    /// ESTE ERA EL BUG DE SALIRSE DEL MAPA, y la causa no estaba en la
    /// cinematica sino en de donde sacaba el punto.
    ///
    /// La muerte por cerca electrica manda el CADAVER a volar (ver
    /// `PlayerDeathHandler.ShockDeathRoutine`), y ese vuelo —textual en su
    /// propio comentario— "no usa fisica": el collider del jugador ya esta
    /// apagado y el cuerpo se mueve escribiendo `transform.position`. O sea
    /// que un cadaver puede terminar en lugares donde un jugador vivo no
    /// cabe: adentro de una pared, o del otro lado del borde del mapa.
    ///
    /// La cinematica leia esa posicion y la trataba como destino. El gato
    /// bajaba, depositaba al jugador adentro de la pared, le devolvia el
    /// collider — y a partir de ahi caminaba a traves de las paredes y se
    /// salia del mapa. No fallaba "a veces": fallaba exactamente cuando te
    /// mataba una Grieta cerca de un borde.
    ///
    /// Se arregla preguntando, y con el rescate que el juego YA tiene:
    /// `GridRails.NearestSafeCellCenter`, el mismo que usa
    /// `PlayerController.RescueToSafeCell` cuando un empujon deja al jugador
    /// en un lugar imposible. Una segunda forma de decidir que es piso bueno
    /// seria una segunda forma de equivocarse.
    ///
    /// EN EL CASO NORMAL NO CAMBIA NADA: si moriste parado en piso bueno —que
    /// es casi siempre— `IsCellSafe` dice que si y el punto queda intacto. El
    /// rescate solo entra cuando el cadaver termino donde no se puede estar.</summary>
    private static Vector2 SafeLanding(Vector2 wanted)
    {
        // PRIMERO LOS VORTICES. Tiene que ir antes del atajo de abajo: la
        // celda donde un Vórtice te mató es perfectamente caminable, así que
        // `IsCellSafe` decía que sí y te devolvía adentro del mismo remolino,
        // que te volvía a agarrar en cuanto se acababa la inmunidad. Y otra
        // vez. Ver `VortexEffect.PushOutOfRespawnClearance`, que es quien sabe
        // dónde hay vórtices y a cuántas cuadrículas hay que quedarse.
        wanted = VortexEffect.PushOutOfRespawnClearance(wanted);

        if (!GridRails.Ready) return wanted;
        if (GridRails.IsCellSafe(wanted)) return wanted;

        return GridRails.NearestSafeCellCenter(wanted);
    }

    /// <summary>Mueve al jugador SIN FÍSICA y con la velocidad en cero.
    ///
    /// Escribir la posición a mano y dejarle velocidad vieja al Rigidbody hace
    /// que, apenas se suelta el control, el cuerpo salga disparado hacia donde
    /// venía yendo cuando lo mataron. Se ve como un tirón y no hay forma de que
    /// el jugador lo entienda.</summary>
    /// <summary>Esconde o devuelve el dibujo del jugador.
    ///
    /// HACE FALTA SOLO EN EL CAMINO DEL GUIA. En el respawn de siempre el
    /// jugador se teletransporta al cielo en el mismo cuadro en que nace el
    /// gato, asi que nunca se lo ve en el piso. Con el guia hay un tramo
    /// previo —va hasta el, sube— durante el cual el cuerpo sigue abajo, y
    /// `PlayerDeathHandler` ya lo dejo visible al confirmar el reintento.
    ///
    /// Sin esconderlo se verian las dos cosas que se pidio evitar: el jugador
    /// parado en el piso mientras el gato lo sobrevuela, y despues subiendo
    /// solo. Reaparece recien arriba, fuera del cuadro, ya colgando del gato.
    ///
    /// La sombra se va con el: un jugador invisible con sombra es una mancha
    /// en el piso sin dueño.</summary>
    private void HidePlayer(bool hidden)
    {
        if (player == null) return;

        if (playerArt == null) playerArt = player.GetComponent<SpriteRenderer>();
        if (playerShadow == null) playerShadow = player.Find("Shadow");

        playerHidden = hidden;

        if (playerArt != null) playerArt.enabled = !hidden;
        if (playerShadow != null) playerShadow.gameObject.SetActive(!hidden);
    }

    /// <summary>Le devuelve el cuerpo al guia, si lo tenemos prestado.
    ///
    /// Es idempotente y se llama desde los tres finales posibles —el bueno, el
    /// `OnDestroy` y el corte de una cinematica por otra— porque el guia no
    /// puede quedarse sin control: seria un gato quieto en el aire para el
    /// resto del tutorial.</summary>
    private void ReturnGuide()
    {
        if (guide == null) return;

        guide.EndCinematicControl(guide.transform.position);
        guide = null;
        catRoot = null;
    }

    private void PlacePlayer(Vector2 at)
    {
        if (player == null) return;

        // SE MUEVE EL RIGIDBODY, no solo el transform. Escribir
        // `transform.position` sobre un cuerpo dinamico deja al motor de
        // fisica con la posicion vieja hasta su proximo paso, y en ese hueco
        // el cuerpo puede resolver contactos contra paredes que ya no tiene al
        // lado. Es la misma forma de mover que usa `PlayerController` cuando
        // clava al jugador en el centro de una casilla (`rb.position`).
        if (playerBody != null)
        {
            playerBody.position = at;
            playerBody.velocity = Vector2.zero;
        }

        player.position = new Vector3(at.x, at.y, player.position.z);
    }

    private IEnumerator ExitUpwards()
    {

        float elapsed = 0f;
        float speed = 4f;

        while (elapsed < ExitSeconds)
        {
            elapsed += Time.deltaTime;

            // Acelera: arranca despegando y termina disparado. Eso es lo que
            // lo hace leer como "se fue" y no como "subió".
            speed += 26f * Time.deltaTime;
            catRoot.position += Vector3.up * speed * Time.deltaTime;

            if (UnityEngine.Random.value < 0.6f)
            {
                ArrowFx.Burst(catRoot.position, 1, GoldSpark, 0.09f, 0.5f, 0.25f);
            }

            UpdateGlow();
            yield return null;
        }
    }

    /// <summary>Probabilidad de hablar después de un respawn conectado.</summary>
    private const float SpeakChance = 0.1f;

    private void UpdateGlow()
    {
        if (rays != null)
        {
            rays.transform.localRotation = Quaternion.Euler(0f, 0f,
                rays.transform.localEulerAngles.z + 90f * Time.deltaTime);
        }

        if (halo != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 3.2f) * 0.18f;
            halo.transform.localScale = Vector3.one * (HaloScale * pulse);
        }
    }

    /// <summary>Cuanto mas arriba del punto de llegada tiene que nacer el gato
    /// para estar FUERA del cuadro.
    ///
    /// SE PREGUNTA A LA CAMARA EN VEZ DE SUPONERLO. La camara de este juego
    /// cambia de zoom segun si el jugador se esta moviendo (ver
    /// `CameraFollow`), asi que no hay una altura fija que sirva siempre: la
    /// constante de 9 que habia antes funcionaba con el encuadre cerrado y
    /// dejaba al gato naciendo a la vista con el encuadre abierto.</summary>
    private static float SkyHeightAbove(CameraFollow follow)
    {
        Camera cam = Camera.main;
        if (cam == null) return 9f;

        return cam.orthographicSize + SkyMargin;
    }

    // ============================================================ auxiliares

    private void SetSuspended(bool carried)
    {
        carryingPlayer = carried;
        if (suspended != null)
        {
            for (int i = 0; i < suspended.Length; i++)
            {
                if (suspended[i] != null) suspended[i].enabled = !carried;
            }
        }

        if (carried && playerBody != null) playerBody.velocity = Vector2.zero;

        // EL CUERPO TAMBIEN SE APAGA MIENTRAS LO LLEVAN. El gato vuela en linea
        // recta hacia el lugar tranquilo, y esa linea puede cruzar por encima de
        // una pared: volando se ve bien, pero el collider del jugador arrastrado
        // por adentro de la pared hace que la fisica lo expulse de un empujon al
        // soltarlo. Sin collider no hay nada que expulsar, y ademas es lo que
        // corresponde: en brazos del gato no esta tocando el piso.
        if (playerCollider != null) playerCollider.enabled = !carried;
    }

    /// <summary>Red de seguridad. Si algo destruye este objeto a mitad del
    /// traslado —un cambio de escena, la tecla R— el jugador se quedaría sin
    /// control para siempre. Devolverlo acá hace que eso sea imposible.</summary>
    private void OnDestroy()
    {
        // La camara y el ancla se sueltan SIEMPRE, haya terminado bien o no:
        // una camara enfocada en un ancla destruida se queda clavada, y eso
        // no se arregla solo.
        ReleaseCamera();
        DismissPhrase();

        // Y el guia tambien: si este viaje se corta por la mitad —porque el
        // jugador volvio a morir y `Play` destruye la cinematica anterior— el
        // gato del tutorial no puede quedarse sin control ni el jugador
        // invisible. Los dos se devuelven antes que nada.
        ReturnGuide();
        if (playerHidden) HidePlayer(false);
        GameplayTimeScale.Release(this);
        if (rabbitRescueMode)
        {
            CompleteRabbitRescuePickup();
            CompleteRabbitRescue();
            return;
        }

        FinishPlayerSequence(true);
    }

    private void FinishPlayerSequence(bool restorePlayer)
    {
        if (activeCinematic != this) return;

        activeCinematic = null;
        IsPlaying = false;
        ReleaseCamera();
        DismissPhrase();
        RespawnImmunity.EndCatSequence(playerHealth, this);

        if (!restorePlayer || !carryingPlayer) return;

        if (hasLanding) PlacePlayer(landingPoint);
        SetSuspended(false);
        RespawnImmunity.GrantIfDied(playerHealth);
    }

    private void ReleaseCamera()
    {
        if (focusedCamera != null)
        {
            focusedCamera.ReleaseFocus();
            focusedCamera = null;
        }

        if (cameraAnchor != null)
        {
            Destroy(cameraAnchor.gameObject);
            cameraAnchor = null;
        }
    }

    private static float EaseOutCubic(float t)
    {
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }
}
