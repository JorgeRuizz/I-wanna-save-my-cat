using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Libro físico del mapa. Requiere al jugador y al Centro cerca para
/// poder leerlo; al vencer el reto se vuelve una miniatura que sigue al Centro.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider2D))]
public class KnowledgeBookPickup : MonoBehaviour
{
    private const float PlayerRange = 1.6f;
    private const float CenterRange = 1.7f;
    private const float ReadingArrivalDistance = 0.08f;
    private const float ApproachSpeed = 1.8f;
    private const float DeliverySpeed = 18f;
    private const float AbsorptionDuration = 0.65f;
    private const float GameRevealDelay = 2.5f;
    // El sprite tiene márgenes transparentes; 30 px de rectángulo producen
    // unos 24 px visibles, como el botón de tienda del Centro.
    private const float FollowerScreenHeight = 30f;

    public int Floor { get; private set; }
    public int GameIndex { get; private set; }
    public bool WasAlreadyWon { get; private set; }

    private static readonly List<KnowledgeBookPickup> followers =
        new List<KnowledgeBookPickup>();
    private static Sprite resumeIcon;

    private SpriteRenderer spriteRenderer;
    private Transform followerVisual;
    private Camera followerCamera;
    private int followerScalePixelHeight = -1;
    private float followerScaleOrthoSize = -1f;
    private Sprite followerScaleSprite;
    private Sprite coverSprite;
    private BoxCollider2D proximity;
    private Transform player;
    private Health playerHealth;
    private PlayerController playerController;
    private EnergyCenterEffects center;
    private Text prompt;
    private RectTransform promptRect;
    private AbilityBookWindow window;
    private Bookshelf deliveryShelf;
    private Canvas uiCanvas;
    private Button interactButton;
    private RectTransform interactButtonRect;
    private Image interactButtonIcon;
    private Image interactProgressFill;
    private bool interactButtonShowsResume;
    private float nextInteractProgressRefresh;
    private float nextReadingPositionSearchAt;
    private bool pointerPressedInteractButton;
    private int lastInteractHandledFrame = -1;
    private string interactionFeedback;
    private float interactionFeedbackUntil;
    private bool isApproaching;
    private bool isOpeningGame;
    /// <summary>Si el Centro está adentro de ESTE libro.
    ///
    /// ====================== ERA UN CAMPO Y ESE ERA EL BUG ======================
    ///
    /// Reporte: "inicié un minijuego y en ese instante morí en el gameplay.
    /// Respawneé y el centro de energía respawneó afuera del minijuego, pero
    /// con el botón para reanudar minijuego como si el centro siguiera
    /// dentro, y al dar clic empieza minijuego pero sin volver a meter el
    /// centro al libro".
    ///
    /// La causa es exactamente dos copias de un mismo hecho. Al morir,
    /// `BookMiniGameRuntime.CloseForPlayerDeath` saca al Centro del libro
    /// llamando a `center.EndBookReading()` — pero no tiene forma de avisarle
    /// al libro, que seguía con su propio `centerAbsorbed = true`. Desde ahí:
    ///
    ///   - `IsPausedInsideBook` miraba la copia del libro y mostraba el botón
    ///     de reanudar;
    ///   - y el botón, viendo esa misma copia, se saltaba la absorción y
    ///     abría el minijuego con el Centro afuera, visible y atacable.
    ///
    /// ====================== UNA SOLA FUENTE ======================
    ///
    /// Ahora no hay copia: se le pregunta al Centro, que es el que de verdad
    /// sabe si está adentro y de quién (ver
    /// `EnergyCenterEffects.BookReadingOwner`). Sacarlo del libro desde
    /// cualquier parte del proyecto —la muerte incluida— se ve desde acá en
    /// el mismo cuadro, y entonces el botón de reanudar deja de ofrecer algo
    /// que no puede cumplir.
    ///
    /// Y el avance del minijuego NO se pierde: la sesión pausada sigue
    /// guardada (`AbilityBookProgress.PausedSession`). Lo que pasa ahora al
    /// morir es que el jugador tiene que volver a traer el Centro al libro,
    /// que es el camino normal — y al abrirlo retoma donde iba.</summary>
    ///
    /// Y LA COMPARACION ES `ReferenceEquals` Y NO `==`. En Unity el `==` de
    /// `Object` está sobrecargado: un objeto DESTRUIDO se compara igual a
    /// null, y por lo tanto dos destruidos distintos se comparan iguales
    /// entre sí. O sea que un libro ya destruido podía declarar suyo el
    /// Centro de otro libro destruido, y desde ahí soltarlo o reclamarlo.
    /// `ReferenceEquals` pregunta lo que de verdad importa: si es
    /// exactamente este objeto.
    private bool centerAbsorbed =>
        center != null && center.IsBookReadingAbsorbed
        && ReferenceEquals(center.BookReadingOwner, this);
    private Vector2 playerReadingPosition;
    private bool hasPlayerReadingPosition;
    private bool bookReturnEnabled;
    private bool supportsPlayableChallenge;
    private bool isFollower;
    private bool isDelivering;
    private float bobPhase;
    private Vector2 deliveryTarget;

    public void Initialize(int floor, int gameIndex, bool alreadyWon, Sprite cover)
    {
        Floor = floor;
        GameIndex = gameIndex;
        WasAlreadyWon = alreadyWon;
        AbilityBookGameInfo challengeInfo = BookshelfChallenge.InfoForGame(gameIndex);
        supportsPlayableChallenge = challengeInfo != null && !challengeInfo.IsProvisional
            && challengeInfo.BuildPlayArea != null;
        bobPhase = Random.Range(0f, Mathf.PI * 2f);
        coverSprite = cover != null ? cover : BookPageSpriteFactory.ClosedBook;

        Transform visual = transform.Find("Dibujo");
        if (visual == null)
        {
            GameObject child = new GameObject("Dibujo");
            visual = child.transform;
            visual.SetParent(transform, false);
        }

        spriteRenderer = visual.GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = visual.gameObject.AddComponent<SpriteRenderer>();
        followerVisual = visual;
        spriteRenderer.sprite = coverSprite;
        visual.localScale = Vector3.one * 0.12f;
        visual.localPosition = Vector3.zero;
        spriteRenderer.spriteSortPoint = SpriteSortPoint.Pivot;

        UnityEngine.Rendering.SortingGroup sorting =
            GetComponent<UnityEngine.Rendering.SortingGroup>();
        if (sorting == null) sorting = gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>();
        // Los libros que descansan en el piso van justo sobre el tilemap del
        // suelo. Sombras, botín, personajes y Centro deben dibujarse encima.
        // Cuando el libro se convierte en seguidor, BecomeFollower lo mueve a
        // su banda flotante y deja de usar esta profundidad de suelo.
        sorting.sortingOrder = GroundDepth.UnderFloorOverlayOrder;
        sorting.sortingLayerID = spriteRenderer.sortingLayerID;
        spriteRenderer.sortingOrder = 0;

        proximity = GetComponent<BoxCollider2D>();
        if (proximity == null) proximity = gameObject.AddComponent<BoxCollider2D>();
        proximity.isTrigger = true;
        proximity.size = new Vector2(0.8f, 0.8f);

        if (alreadyWon) BecomeFollower();
    }

    private void Update()
    {
        ResolveActors();
        MaintainPlayerReadingPosition();

        if (isFollower)
        {
            if (isDelivering) UpdateDelivery();
            else FollowCenter();
            return;
        }

        // Una repetición desde el archivo también cuenta como victoria del
        // ejemplar: nunca deja dos copias independientes del mismo libro.
        if (!isApproaching && AbilityBookProgress.IsDone(Floor, GameIndex))
        {
            BecomeFollower();
            return;
        }

        // Cubre cierres por fin de partida o cambios externos de escena: si ya
        // no hay ventana, reto vivo ni sesión guardada, no debe quedar el
        // Centro oculto indefinidamente.
        if (centerAbsorbed && window == null && !isApproaching && !isOpeningGame
            && !supportsPlayableChallenge
            && !BookMiniGameRuntime.IsLiveFor(Floor, GameIndex)
            && AbilityBookProgress.LoadSession(Floor, GameIndex) == null)
        {
            if (center != null) center.EndBookReading();
            ClosePhysicalBook();
        }

        TickKnowledgePulse();

        bool playerNear = player != null
            && Vector2.Distance(player.position, transform.position) <= PlayerRange;
        bool centerNear = centerAbsorbed || LassoHoldsCenter
            || (center != null && center.IsAlive
            && Vector2.Distance(center.transform.position, transform.position) <= CenterRange);
        bool canInteract = PlayerIsAlive() && !isApproaching
            && playerNear && centerNear && CanOpenNow();

        UpdatePrompt(playerNear, centerNear, canInteract);
        ProcessInteractButtonFallback();
    }

    private void ResolveActors()
    {
        if (player == null || !player.gameObject.activeInHierarchy)
        {
            GameObject playerObject = GameObject.FindWithTag("Player");
            player = playerObject != null ? playerObject.transform : null;
            playerHealth = playerObject != null ? playerObject.GetComponent<Health>() : null;
            playerController = playerObject != null ? playerObject.GetComponent<PlayerController>() : null;
        }
        else if (playerController == null)
        {
            playerController = player.GetComponent<PlayerController>();
        }

        if (center == null)
        {
            EnergyCenterEffects[] centers = FindObjectsOfType<EnergyCenterEffects>();
            float closest = float.MaxValue;
            for (int i = 0; i < centers.Length; i++)
            {
                if (centers[i] == null || !centers[i].IsAlive) continue;
                float distance = Vector2.Distance(centers[i].transform.position, transform.position);
                if (distance >= closest) continue;
                center = centers[i];
                closest = distance;
            }
        }
    }

    private void CapturePlayerReadingPosition()
    {
        if (player == null) return;
        if (Time.unscaledTime < nextReadingPositionSearchAt) return;
        nextReadingPositionSearchAt = Time.unscaledTime + 0.5f;

        if (playerController != null)
        {
            hasPlayerReadingPosition = playerController.TryFindSafeBookReadingPosition(
                player.position, out playerReadingPosition);
            return;
        }

        playerReadingPosition = GridRails.NearestSafeCellCenter(player.position);
        hasPlayerReadingPosition = GridRails.IsCellSafe(playerReadingPosition)
            && LavaTerrain.IsLandable(playerReadingPosition);
    }

    /// <summary>Suelta el retorno a la loseta de lectura.
    ///
    /// ====================== POR QUE YA NO VUELVE SOLO ======================
    ///
    /// Esto pedia `SetBookReadingReturnTarget` todos los cuadros mientras el
    /// libro estuviera abierto: si un golpe movia al jugador, el cuerpo se
    /// caminaba solo de vuelta a la loseta desde la que habia interactuado.
    /// Tenia sentido cuando alejarse cerraba el minijuego por una distancia
    /// propia y chica — devolverlo era mas amable que cerrarle el libro.
    ///
    /// Ya no. Ahora el rango es el de la cuerda (ver `StaticPullAbility`), y
    /// se pidio que el movimiento que recibe el jugador SE CONSERVE: si lo
    /// empujan, queda empujado.
    ///
    /// Y encima el retorno rompia los botones de flecha de la ventanita (ver
    /// `BookEscortPad`): el jugador cambiaba de direccion —el input se leia
    /// bien— pero `FixedUpdate` entraba por la rama del retorno y lo caminaba
    /// de vuelta. Desde afuera se veia como que el boton solo lo volteaba.
    ///
    /// Se sigue llamando a `Clear...` por si quedo pedido de antes: la
    /// maquinaria de retorno sigue en `PlayerController` y nadie mas la usa,
    /// asi que se puede borrar de ahi cuando se quiera.</summary>
    private void MaintainPlayerReadingPosition()
    {
        if (playerController == null) return;

        if (!bookReturnEnabled) return;

        playerController.ClearBookReadingReturnTarget();
        bookReturnEnabled = false;
    }

    /// <summary>Al morir el jugador, congela y guarda el reto solo cuando está
    /// abierto desde un libro físico que mantiene al Centro absorbido. Cerrar
    /// esa vista deja el ejemplar abierto en el mapa; al volver, el botón del
    /// libro permite reanudar la sesión guardada.</summary>
    public static bool PauseAbsorbedMinigameForPlayerDeath()
    {
        KnowledgeBookPickup[] books = FindObjectsOfType<KnowledgeBookPickup>();
        for (int i = 0; i < books.Length; i++)
        {
            KnowledgeBookPickup book = books[i];
            if (book == null || !book.centerAbsorbed) continue;

            bool hasSavedSession = AbilityBookProgress.LoadSession(book.Floor, book.GameIndex) != null;
            bool hasLiveChallenge = BookMiniGameRuntime.HasLiveChallenge;
            if (!hasLiveChallenge && !hasSavedSession) continue;

            if (hasLiveChallenge) BookMiniGameRuntime.PauseLive();

            if (book.window != null && book.window == AbilityBookWindow.Current)
                AbilityBookWindow.CloseCurrent();
            return true;
        }

        return false;
    }

    private bool PlayerIsAlive()
    {
        return player != null && player.gameObject.activeInHierarchy
            && (playerHealth == null || playerHealth.CurrentHealth > 0);
    }

    private bool CanOpenNow()
    {
        if (isFollower || isApproaching || isOpeningGame || AbilityBookWindow.IsOpen
            || !ScreenBannerFactory.IsLivePlay || !PlayerInputLock.Allows)
            return false;
        if (BookshelfArchiveWindow.IsOpen) return false;
        if (IsCovered()) return false;
        return !AbilityBookProgress.IsDone(Floor, GameIndex);
    }

    /// <summary>Si hay nieve, hielo o agua encima del libro.
    ///
    /// SIN EXCEPCIONES, pedido así: un libro tapado no se abre. Y es lo
    /// coherente con el resto —no se lee un libro bajo la nieve— además de
    /// evitar el caso feo de un botón flotando sobre un charco.
    ///
    /// El hielo de la tormenta se anota en `SnowField` junto con la nieve
    /// (ver `RainstormAttack`), así que esa consulta cubre dos de los tres;
    /// el agua tiene su propio registro, `WaterField`.</summary>
    private bool IsCovered()
    {
        Vector2 here = transform.position;

        return SnowField.HasSnow(here) || WaterField.HasWater(here);
    }

    private void UpdatePrompt(bool playerNear, bool centerNear, bool showButton)
    {
        // ====================== CON UN PANEL ABIERTO, NO HAY AVISO ======================
        //
        // "Se necesita el Centro de energia" salia ENCIMA del menu de pausa.
        // Es un cartel de mundo: se posiciona proyectando la posicion del
        // libro a la pantalla (`PositionUiAtWorld`), asi que no tiene forma de
        // saber que hay un panel tapando el mapa — y el menu no lo apaga
        // porque el cartel no es suyo.
        //
        // Se trata igual que estar lejos: si hay un panel de pantalla
        // completa, el libro no esta a la vista y su aviso tampoco. Pasa por
        // `FullScreenPanels.AnyOpen`, que es el embudo que ya sabe de todos
        // los paneles —el menu incluido— en vez de preguntar por el menu aca.
        if (FullScreenPanels.AnyOpen) playerNear = false;

        if (!playerNear)
        {
            interactionFeedback = null;
            if (prompt != null) prompt.gameObject.SetActive(false);
            SetInteractButtonVisible(false);
            return;
        }

        if (!string.IsNullOrEmpty(interactionFeedback) && Time.unscaledTime < interactionFeedbackUntil)
        {
            if (prompt == null) BuildPrompt();
            if (prompt != null)
            {
                prompt.gameObject.SetActive(true);
                prompt.text = interactionFeedback;
                PositionUiAtWorld(promptRect, transform.position + Vector3.up * 0.9f,
                    showButton ? PromptLiftOverButton : 0f);
            }
            SetInteractButtonVisible(showButton);
            RaisePromptAboveButton();
            return;
        }
        interactionFeedback = null;

        if (centerNear)
        {
            if (prompt != null) prompt.gameObject.SetActive(false);
            SetInteractButtonVisible(showButton);
            return;
        }

        SetInteractButtonVisible(false);
        if (prompt == null) BuildPrompt();
        if (prompt == null) return;
        prompt.gameObject.SetActive(true);
        prompt.text = "Se necesita el Centro de energía";
        PositionUiAtWorld(promptRect, transform.position + Vector3.up * 0.9f);
    }

    private void BuildPrompt()
    {
        if (!EnsureUiCanvas()) return;

        GameObject obj = new GameObject("AvisoLeerLibroDeConocimiento", typeof(RectTransform));
        obj.transform.SetParent(uiCanvas.transform, false);
        promptRect = obj.GetComponent<RectTransform>();
        promptRect.anchorMin = new Vector2(0.5f, 0.5f);
        promptRect.anchorMax = new Vector2(0.5f, 0.5f);
        promptRect.pivot = new Vector2(0.5f, 0.5f);
        // MAS ANCHO Y MAS ALTO QUE ANTES (era 360 x 34), porque el aviso se
        // cortaba. "El Centro no encuentra un camino seguro al libro" son 47
        // caracteres: a 15 px en negrita no entran en 360, asi que el ajuste
        // de linea lo partia en dos renglones de 15 px cada uno — y en una
        // caja de 34 el segundo renglon no entraba. Con `Truncate` eso no se
        // ve como un texto cortado sino como un texto a medias, que es lo que
        // el reporte describe: "tampoco alcanzo a leerlo".
        promptRect.sizeDelta = new Vector2(420f, 54f);

        prompt = obj.AddComponent<Text>();
        prompt.font = UiFont.Pixel;
        prompt.fontSize = 15;
        prompt.fontStyle = FontStyle.Bold;
        prompt.alignment = TextAnchor.MiddleCenter;
        prompt.color = new Color(1f, 0.88f, 0.58f);
        prompt.horizontalOverflow = HorizontalWrapMode.Wrap;
        // Y si algun aviso futuro es mas largo todavia, que se desborde
        // antes que cortarse: un cartel que se sale un pixel se lee igual, y
        // uno cortado no se lee.
        prompt.verticalOverflow = VerticalWrapMode.Overflow;
        prompt.raycastTarget = false;

        Outline outline = obj.AddComponent<Outline>();
        outline.effectColor = new Color(0.04f, 0.03f, 0.06f, 0.95f);
        outline.effectDistance = new Vector2(1f, -1f);
        obj.transform.SetAsLastSibling();
        obj.SetActive(false);
    }

    /// <summary>Cuanto se levanta el aviso cuando el boton de interactuar
    /// esta en pantalla al mismo tiempo.
    ///
    /// El reporte lo pide con numero: "si salen los 2 al mismo tiempo poner
    /// texto unos 20-25 pixeles mas arriba para que no toque el boton de
    /// play". Se toma el medio de ese rango.
    ///
    /// Hacia falta porque los dos se colocaban practicamente en el mismo
    /// lugar: el aviso sobre el libro + 0.9 de mundo y el boton sobre el
    /// libro + 0.75. Quince centesimas de unidad son dos o tres pixeles en
    /// pantalla, y el boton mide 48 de alto contra 54 del aviso: se montaban
    /// casi enteros.</summary>
    private const float PromptLiftOverButton = 22f;

    /// <summary>Pone el aviso por delante del boton.
    ///
    /// ====================== POR QUE NO ALCANZA CON CREARLO ULTIMO ======================
    ///
    /// `BuildPrompt` ya hacia `SetAsLastSibling`, pero una sola vez, al
    /// nacer. Y `SetInteractButtonVisible` lo hace CADA VEZ que muestra el
    /// boton, asi que el boton siempre terminaba ultimo — o sea dibujado por
    /// encima. Eso es el "sale por debajo del boton play" del reporte.
    ///
    /// Se llama DESPUES de mostrar el boton, por el mismo motivo: el ultimo
    /// que habla gana.</summary>
    private void RaisePromptAboveButton()
    {
        if (promptRect != null) promptRect.SetAsLastSibling();
    }

    private void SetInteractButtonVisible(bool visible)
    {
        if (!visible)
        {
            pointerPressedInteractButton = false;
            nextInteractProgressRefresh = 0f;
            if (interactButton != null) interactButton.gameObject.SetActive(false);
            return;
        }

        if (interactButton == null) BuildInteractButton();
        if (interactButton == null || interactButtonRect == null) return;

        RefreshInteractButtonIcon();
        RefreshInteractButtonProgress();
        interactButton.gameObject.SetActive(true);
        interactButton.transform.SetAsLastSibling();
        PositionUiAtWorld(interactButtonRect, transform.position + Vector3.up * 0.75f);
    }

    private void BuildInteractButton()
    {
        if (!EnsureUiCanvas()) return;

        GameObject buttonObject = new GameObject("BotonInteractuarLibro", typeof(RectTransform),
            typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(uiCanvas.transform, false);
        interactButtonRect = buttonObject.GetComponent<RectTransform>();
        interactButtonRect.anchorMin = new Vector2(0.5f, 0.5f);
        interactButtonRect.anchorMax = new Vector2(0.5f, 0.5f);
        interactButtonRect.pivot = new Vector2(0.5f, 0.5f);
        interactButtonRect.sizeDelta = new Vector2(48f, 48f);

        Image background = buttonObject.GetComponent<Image>();
        background.color = new Color(0.14f, 0.10f, 0.08f, 0.96f);
        background.raycastTarget = true;
        Outline border = buttonObject.AddComponent<Outline>();
        border.effectColor = new Color(0.78f, 0.61f, 0.29f, 0.95f);
        border.effectDistance = new Vector2(1f, -1f);
        interactButton = buttonObject.GetComponent<Button>();
        interactButton.targetGraphic = background;
        interactButton.onClick.AddListener(HandleInteractButton);

        ColorBlock colors = interactButton.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 0.89f, 0.62f);
        colors.pressedColor = new Color(0.77f, 0.60f, 0.32f);
        interactButton.colors = colors;

        GameObject iconObject = new GameObject("IconoLibro", typeof(RectTransform), typeof(Image));
        iconObject.transform.SetParent(buttonObject.transform, false);
        RectTransform iconRect = iconObject.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = new Vector2(5f, 11f);
        iconRect.offsetMax = new Vector2(-5f, -5f);

        interactButtonIcon = iconObject.GetComponent<Image>();
        interactButtonIcon.sprite = BookPageSpriteFactory.OpenBook;
        interactButtonIcon.preserveAspect = true;
        interactButtonIcon.raycastTarget = false;
        interactButtonIcon.color = Color.white;

        GameObject progressTrackObject = new GameObject("FondoProgreso", typeof(RectTransform), typeof(Image));
        progressTrackObject.transform.SetParent(buttonObject.transform, false);
        RectTransform progressTrackRect = progressTrackObject.GetComponent<RectTransform>();
        progressTrackRect.anchorMin = new Vector2(0.12f, 0f);
        progressTrackRect.anchorMax = new Vector2(0.88f, 0f);
        progressTrackRect.pivot = new Vector2(0.5f, 0f);
        progressTrackRect.anchoredPosition = new Vector2(0f, 4f);
        progressTrackRect.sizeDelta = new Vector2(0f, 4f);

        Image progressTrack = progressTrackObject.GetComponent<Image>();
        progressTrack.color = new Color(0.035f, 0.04f, 0.065f, 1f);
        progressTrack.raycastTarget = false;

        GameObject progressFillObject = new GameObject("Relleno", typeof(RectTransform), typeof(Image));
        progressFillObject.transform.SetParent(progressTrackObject.transform, false);
        RectTransform progressFillRect = progressFillObject.GetComponent<RectTransform>();
        progressFillRect.anchorMin = Vector2.zero;
        progressFillRect.anchorMax = Vector2.one;
        progressFillRect.offsetMin = Vector2.one;
        progressFillRect.offsetMax = -Vector2.one;

        interactProgressFill = progressFillObject.GetComponent<Image>();
        interactProgressFill.type = Image.Type.Filled;
        interactProgressFill.fillMethod = Image.FillMethod.Horizontal;
        interactProgressFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        interactProgressFill.fillAmount = 0f;
        interactProgressFill.color = new Color(0.94f, 0.68f, 0.24f, 1f);
        interactProgressFill.raycastTarget = false;

        buttonObject.transform.SetAsLastSibling();
        buttonObject.SetActive(false);
    }

    /// <summary>El icono de libro inicia/abre un reto sin sesión. Si el
    /// Centro sigue absorbido y hay un checkpoint guardado, el botón indica
    /// que la acción es reanudar. Un reto vivo no se considera pausado y la
    /// ventana abierta bloquea esta interacción.</summary>
    private void RefreshInteractButtonIcon()
    {
        if (interactButtonIcon == null) return;

        bool resume = IsPausedInsideBook();
        if (resume == interactButtonShowsResume) return;

        interactButtonShowsResume = resume;
        if (resume)
        {
            if (resumeIcon == null)
                resumeIcon = QuickShopIconFactory.Play(24, new Color(1f, 0.88f, 0.52f));
            interactButtonIcon.sprite = resumeIcon;
        }
        else
        {
            interactButtonIcon.sprite = BookPageSpriteFactory.OpenBook;
        }
    }

    /// <summary>Si el Lazo está sosteniendo al Centro ahora mismo.
    ///
    /// El jugador puede iniciar el reto si el Centro está junto al libro, o
    /// si llegó al libro con el Centro realmente enlazado al Lazo. Que el
    /// interruptor esté encendido no basta: el Centro puede estar fuera del
    /// radio y el vínculo cortado. La lista de Centros alcanzados por
    /// `StaticPullAbility` aplica el mismo chequeo de rango que usa la física
    /// del Lazo. El rango físico del Centro al libro sigue siendo la
    /// alternativa independiente.</summary>
    private bool LassoHoldsCenter =>
        center != null && center.IsAlive
        && PlayerProgress.StaticPullUnlocked
        && StaticPullAbility.IsConnectedTo(center);

    private float knowledgePulseTimer;

    /// <summary>Suelta los pulsos del Centro al jugador mientras el Centro
    /// este adentro de ESTE libro.
    ///
    /// ====================== POR QUE VIVE EN EL UPDATE DEL LIBRO ======================
    ///
    /// Porque el pedido es que se vean "en la preview del gameplay y tambien
    /// si player pausa el minijuego". Las dos cosas salen de lo mismo: el
    /// libro es un objeto del MUNDO y su `Update` corre igual con la ventana
    /// abierta, con el minijuego pausado y con el `timeScale` en cero. Un
    /// emisor que viviera en la ventana del minijuego se apagaria con ella.
    ///
    /// El reloj es `unscaledDeltaTime` por el mismo motivo: el minijuego pausa
    /// el mundo.</summary>
    private void TickKnowledgePulse()
    {
        // Los pulsos representan la conexión entre Centro y jugador: si el
        // Lazo está apagado, suspendido o el Centro salió de su rango, no hay
        // vínculo eléctrico que pueda llevar el pulso hasta el jugador.
        if (!centerAbsorbed || player == null
            || !StaticPullAbility.IsConnectedTo(center))
        {
            knowledgePulseTimer = 0f;
            return;
        }

        knowledgePulseTimer -= Time.unscaledDeltaTime;
        if (knowledgePulseTimer > 0f) return;

        knowledgePulseTimer = KnowledgePulse.IntervalSeconds;

        // El punto sigue la cuerda viva, desde el Centro absorbido hasta el
        // ancla actual del jugador.
        KnowledgePulse.Emit(center, player);
    }

    private bool IsPausedInsideBook()
    {
        return centerAbsorbed && !isApproaching && !isOpeningGame
            && window == null && !AbilityBookWindow.IsOpen
            && !BookMiniGameRuntime.IsLiveFor(Floor, GameIndex)
            && BookMiniGameRuntime.HasPausedSessionFor(Floor, GameIndex);
    }

    private void RefreshInteractButtonProgress()
    {
        if (interactProgressFill == null || Time.unscaledTime < nextInteractProgressRefresh) return;

        nextInteractProgressRefresh = Time.unscaledTime + 0.1f;
        interactProgressFill.fillAmount = BookMiniGameRuntime.ProgressFor(Floor, GameIndex);
    }

    private bool EnsureUiCanvas()
    {
        if (uiCanvas == null)
        {
            GameObject canvasObject = GameObject.Find("Canvas");
            if (canvasObject != null) uiCanvas = canvasObject.GetComponent<Canvas>();
        }
        if (uiCanvas == null) return false;

        UiAboveWorld.Ensure();
        if (uiCanvas.GetComponent<GraphicRaycaster>() == null)
            uiCanvas.gameObject.AddComponent<GraphicRaycaster>();

        if (EventSystem.current == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }
        else if (EventSystem.current.GetComponent<BaseInputModule>() == null)
        {
            EventSystem.current.gameObject.AddComponent<StandaloneInputModule>();
        }

        return true;
    }

    private void PositionUiAtWorld(RectTransform rect, Vector3 worldPosition)
    {
        PositionUiAtWorld(rect, worldPosition, 0f);
    }

    /// <summary>Lo mismo, pero levantado `pixelLift` pixeles de CANVAS.
    ///
    /// En pixeles y no en unidades de mundo a proposito: lo que se quiere
    /// separar son dos cosas de interfaz que miden 48 y 54 pixeles, y
    /// convertir eso a unidades de mundo depende del zoom de la camara.
    /// Pedido en pixeles, resuelto en pixeles.</summary>
    private void PositionUiAtWorld(RectTransform rect, Vector3 worldPosition,
        float pixelLift)
    {
        if (rect == null || uiCanvas == null) return;

        Camera worldCamera = Camera.main;
        if (worldCamera == null) return;

        Vector3 screenPosition = worldCamera.WorldToScreenPoint(worldPosition);
        RectTransform canvasRect = uiCanvas.transform as RectTransform;
        Camera canvasCamera = uiCanvas.renderMode == RenderMode.ScreenSpaceOverlay
            ? null
            : (uiCanvas.worldCamera != null ? uiCanvas.worldCamera : worldCamera);

        if (canvasRect != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect, screenPosition, canvasCamera, out Vector2 localPoint))
        {
            Vector2 anchorReference = new Vector2(
                Mathf.Lerp(canvasRect.rect.xMin, canvasRect.rect.xMax, rect.anchorMin.x),
                Mathf.Lerp(canvasRect.rect.yMin, canvasRect.rect.yMax, rect.anchorMin.y));
            rect.anchoredPosition = localPoint - anchorReference + Vector2.up * pixelLift;
        }
    }

    private void ProcessInteractButtonFallback()
    {
        if (interactButton == null || !interactButton.gameObject.activeInHierarchy)
        {
            pointerPressedInteractButton = false;
            return;
        }

        // ====================== LA E TAMBIEN ABRE ======================
        //
        // Pedido: que la E sea el boton de ACCION general del juego, y abrir
        // un minijuego una de las cosas que hace — con el Centro ya adentro o
        // todavia afuera, los dos casos.
        //
        // NO SE ANUNCIA EN LA GUI, tambien a pedido. El boton en pantalla
        // sigue siendo la pista visible; la tecla es el atajo para el que ya
        // la aprendio en la palanca, la puerta de paga y el espejo. Decirlo
        // en cada cartel seria repetir en cinco lugares algo que se aprende
        // una vez.
        //
        // VA POR `HandleInteractButton`, que es el mismo embudo del clic:
        // asi la tecla y el boton no pueden terminar haciendo cosas
        // distintas, y el guardia de `lastInteractHandledFrame` evita que un
        // clic y una tecla en el mismo cuadro abran dos veces.
        // ====================== ESTE NO OFRECE: YA TIENE SU BOTON ======================
        //
        // El libro de conocimiento construye su propio boton de proximidad
        // (ver `BuildInteractButton` / `SetInteractButtonVisible`): lo sigue
        // desde arriba, lleva el dibujo del libro abierto de
        // `BookPageSpriteFactory` y encima muestra el progreso de la lectura.
        //
        // Ofrecerlo tambien por `InteractPrompt` seria tener DOS botones para
        // el mismo libro, que es justo lo que se pidio no hacer. Mismo caso
        // que el Centro de Energia y su `EnergyCenterShopButton`.
        if (PlayerInputLock.Allows && !BookshelfArchive.BlocksOtherInteractKeyActions
            && !EnergyCenterShop.AnyOpen
            && Input.GetKeyDown(KeyCode.E)
            && lastInteractHandledFrame != Time.frameCount)
        {
            BookshelfArchive.ConsumeInteractKey();
            HandleInteractButton();
            return;
        }

        bool pointerInside = RectTransformUtility.RectangleContainsScreenPoint(
            interactButtonRect,
            Input.mousePosition,
            uiCanvas.renderMode == RenderMode.ScreenSpaceOverlay
                ? null
                : (uiCanvas.worldCamera != null ? uiCanvas.worldCamera : Camera.main));

        if (Input.GetMouseButtonDown(0))
            pointerPressedInteractButton = pointerInside;

        if (!Input.GetMouseButtonUp(0)) return;

        bool clickedButton = pointerPressedInteractButton && pointerInside;
        pointerPressedInteractButton = false;
        if (clickedButton && lastInteractHandledFrame != Time.frameCount)
            HandleInteractButton();
    }

    private void HandleInteractButton()
    {
        if (lastInteractHandledFrame == Time.frameCount) return;
        lastInteractHandledFrame = Time.frameCount;

        if (interactButton != null) interactButton.gameObject.SetActive(false);
        if (!CanOpenNow() || player == null || !PlayerIsAlive()
            || Vector2.Distance(player.position, transform.position) > PlayerRange)
            return;

        if (centerAbsorbed)
        {
            CapturePlayerReadingPosition();
            OpenBookGame();
            return;
        }

        if (center == null || !center.IsAlive
            || (!LassoHoldsCenter
                && Vector2.Distance(center.transform.position, transform.position) > CenterRange))
        {
            ShowInteractionFeedback("Acerca el Centro de energía al libro");
            return;
        }

        if (!center.BeginBookReading())
        {
            ShowInteractionFeedback("Espera a que el Centro termine de moverse");
            return;
        }

        CapturePlayerReadingPosition();
        isApproaching = true;
        if (prompt != null) prompt.gameObject.SetActive(false);
        StartCoroutine(ApproachAndOpen());
    }

    private void ShowInteractionFeedback(string message)
    {
        interactionFeedback = message;
        interactionFeedbackUntil = Time.unscaledTime + 1.5f;
    }

    /// <summary>Cuánto más rápido viaja el Centro cuando lo tira el Lazo.
    ///
    /// Más rápido porque el viaje es más largo: sin Lazo arranca pegado al
    /// libro (`CenterRange`) y con Lazo puede venir de donde esté el jugador.
    /// A la velocidad de la aproximación corta, cruzar media sala se haría
    /// esperar — y lo que se quiere leer es un tirón de imán, no una
    /// caminata.</summary>
    private const float LassoPullSpeedFactor = 2.5f;

    /// <summary>Cuánto se encoge el Centro DURANTE el viaje.
    ///
    /// No hasta cero: el resto lo hace `AbsorbIntoBook` al llegar. Si el
    /// viaje lo dejara en nada, el último tramo sería un punto invisible
    /// entrando a un libro.</summary>
    private const float LassoPullMaxShrink = 0.65f;

    /// <summary>De qué distancia salió el Centro. El encogimiento es una
    /// fracción de ESE largo, no de un número fijo: si no, un Centro que
    /// arranca cerca se encogería de golpe y uno lejano casi no se
    /// encogería.</summary>
    private float pullStartDistance;

    private IEnumerator ApproachAndOpen()
    {
        Vector2 target = transform.position;

        pullStartDistance = center != null
            ? Vector2.Distance(center.BookReadingPosition, target)
            : 1f;

        while (center != null && center.IsAlive
            && Vector2.Distance(center.BookReadingPosition, target) > ReadingArrivalDistance)
        {
            if (player == null || !PlayerIsAlive() || !center.IsBookReadingLocked
                || Vector2.Distance(player.position, transform.position) > PlayerRange
                || !ScreenBannerFactory.IsLivePlay || !PlayerInputLock.Allows
                || AbilityBookWindow.IsOpen || BookshelfArchiveWindow.IsOpen)
            {
                AbortApproach();
                yield break;
            }

            float step = ApproachSpeed * Time.deltaTime;

            // ====================== CON EL LAZO, DERECHO Y ENCOGIENDO ======================
            //
            // Dos viajes distintos, y la diferencia no es un detalle:
            //
            //   - SIN Lazo el Centro llega rodando por el piso, así que el
            //     camino tiene que ser pisable — y si no lo hay, el aviso lo
            //     dice (`MoveForBookReading` devuelve false).
            //   - CON el Lazo lo está tirando el libro, en línea recta y
            //     atravesando lo que haya, "con efecto imán, directo" (ver
            //     `PullStraightToBook`). Ahí no hay camino que encontrar, así
            //     que tampoco hay aviso que dar.
            //
            // Y mientras viaja se va encogiendo, que es lo que da la ilusión
            // de entrar al libro. Se reusa `SetBookAbsorptionProgress`, el
            // mismo número que ya encoge al Centro cuando lo absorbe de
            // verdad: no hay una segunda forma de achicarlo.
            if (LassoHoldsCenter)
            {
                center.PullStraightToBook(target, step * LassoPullSpeedFactor);

                float left = Vector2.Distance(center.BookReadingPosition, target);
                float done = 1f - Mathf.Clamp01(left / Mathf.Max(0.01f, pullStartDistance));
                center.SetBookAbsorptionProgress(done * LassoPullMaxShrink);
            }
            else if (!center.MoveForBookReading(target, step))
            {
                ShowInteractionFeedback("El Centro no encuentra un camino seguro al libro");
                AbortApproach();
                yield break;
            }

            yield return null;
        }

        if (center == null || !center.IsAlive || player == null || !PlayerIsAlive()
            || !ScreenBannerFactory.IsLivePlay || !PlayerInputLock.Allows
            || AbilityBookWindow.IsOpen || BookshelfArchiveWindow.IsOpen)
        {
            AbortApproach();
            yield break;
        }

        if (spriteRenderer != null) spriteRenderer.sprite = BookPageSpriteFactory.OpenBook;
        Transform openVisual = transform.Find("Dibujo");
        float elapsed = 0f;
        while (elapsed < AbsorptionDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / AbsorptionDuration);
            float eased = 1f - Mathf.Pow(1f - progress, 3f);
            if (openVisual != null) openVisual.localScale = Vector3.one * Mathf.Lerp(0.12f, 0.64f, eased);
            if (center != null) center.SetBookAbsorptionProgress(eased);
            yield return null;
        }

        if (center == null || !center.IsAlive)
        {
            AbortApproach();
            yield break;
        }

        center.SetBookAbsorptionProgress(1f);
        // Mantener al Centro dentro del libro durante la animación de apertura.
        // Update no debe confundir esta espera con una ventana que falló al abrir.
        isOpeningGame = true;
        center.AbsorbIntoBook(this);
        isApproaching = false;

        // El Centro ya está oculto, invulnerable y fuera de la lista de
        // objetivos antes de que empiece a correr el minijuego.
        yield return new WaitForSecondsRealtime(GameRevealDelay);
        OpenBookGame();
    }

    private void OpenBookGame()
    {
        if (!centerAbsorbed)
        {
            isOpeningGame = false;
            return;
        }

        if (window != null || AbilityBookWindow.IsOpen)
        {
            isOpeningGame = false;
            return;
        }

        // También se llama desde el botón cuando el Centro ya está absorbido.
        // Bloquea nuevos clics mientras se crea/reanuda la ventana.
        isOpeningGame = true;

        // `true` = reanudar la sesión guardada sin pasar por el menú de
        // dificultad, que es lo que quiere un libro que ya se abrió antes.
        //
        // ANTES ACA SE REESCRIBIA `BuildPlayArea` con una segunda escalera de
        // índices, y esa copia nunca se enteró del cuarto minijuego: su
        // `else` mandaba el índice 3 a `BalanceMiniGame`. Ahora la tabla es
        // una sola (ver `BookshelfChallenge.InfoForGame`).
        AbilityBookGameInfo info = BookshelfChallenge.InfoForGame(GameIndex, true);
        if (info == null)
        {
            FailToOpenGame("No se encontró la información del minijuego de este libro.");
            return;
        }

        try
        {
            window = AbilityBookWindow.Open(info, OnWindowClosed);
        }
        catch (System.Exception exception)
        {
            Debug.LogException(exception, this);
            FailToOpenGame("No se pudo abrir el minijuego. El Centro vuelve a la pelea.");
            return;
        }

        isOpeningGame = false;
        if (window == null)
        {
            FailToOpenGame("No se pudo abrir el libro. Comprueba que la escena tenga un Canvas.");
            return;
        }

        SetInteractButtonVisible(false);
    }

    private void FailToOpenGame(string message)
    {
        ClearPlayerReadingPositionLock();
        isOpeningGame = false;
        interactionFeedback = message;
        interactionFeedbackUntil = Time.unscaledTime + 3f;
        if (center != null) center.EndBookReading();
        ClosePhysicalBook();
    }

    private void OnWindowClosed()
    {
        ClearPlayerReadingPositionLock();
        bool wasPlayableChallenge = window != null && window.HasPlayableChallenge;
        window = null;
        if (BookMiniGameRuntime.ConsumeExitRequest(Floor, GameIndex))
        {
            if (center != null) center.EndBookReading();
            ClosePhysicalBook();
            return;
        }

        if (AbilityBookProgress.IsDone(Floor, GameIndex))
        {
            BecomeFollower();
            return;
        }

        // Cerrar la ventana de un reto jugable PAUSA Y GUARDA el avance, pero
        // no es una salida: el Centro y el libro siguen dentro del desafío.
        // Al acercarse otra vez, el botón contextual reabre la sesión.
        if (wasPlayableChallenge && BookMiniGameRuntime.HasLiveChallenge)
            BookMiniGameRuntime.PauseLive();

        bool hasPausedSession = AbilityBookProgress.LoadSession(Floor, GameIndex) != null;
        bool hasLiveChallenge = BookMiniGameRuntime.HasLiveChallenge;
        if (!wasPlayableChallenge && !hasPausedSession && !hasLiveChallenge)
        {
            if (center != null) center.EndBookReading();
            ClosePhysicalBook();
        }

        // La única salida anticipada está arriba, marcada explícitamente por
        // el botón SALIR del minijuego. Ganar convierte el libro en seguidor.
    }

    private void AbortApproach()
    {
        isApproaching = false;
        isOpeningGame = false;
        if (center != null) center.EndBookReading();
        ClosePhysicalBook();
    }

    private void ClosePhysicalBook()
    {
        ClearPlayerReadingPositionLock();
        if (spriteRenderer != null) spriteRenderer.sprite = coverSprite;
        Transform visual = transform.Find("Dibujo");
        if (visual != null) visual.localScale = Vector3.one * 0.12f;
    }

    private void ClearPlayerReadingPositionLock()
    {
        if (playerController != null && bookReturnEnabled)
            playerController.ClearBookReadingReturnTarget();
        bookReturnEnabled = false;
        hasPlayerReadingPosition = false;
    }

    private void BecomeFollower()
    {
        if (isFollower) return;
        ClearPlayerReadingPositionLock();
        WasAlreadyWon = true;
        isFollower = true;
        isApproaching = false;
        if (center != null) center.EndBookReading();
        if (prompt != null) prompt.gameObject.SetActive(false);
        SetInteractButtonVisible(false);
        if (proximity != null) proximity.enabled = false;
        if (spriteRenderer != null) spriteRenderer.sprite = BookPageSpriteFactory.ClosedBook;
        Transform visual = transform.Find("Dibujo");
        if (visual != null) visual.localScale = Vector3.one * 0.2f;
        followerScalePixelHeight = -1;
        followerScaleOrthoSize = -1f;
        followerScaleSprite = null;
        UpdateFollowerVisualScale();
        UnityEngine.Rendering.SortingGroup sorting = GetComponent<UnityEngine.Rendering.SortingGroup>();
        if (sorting != null) sorting.sortingOrder = GroundDepth.GroundOrder + 12;
        if (gameObject.activeInHierarchy && !followers.Contains(this)) followers.Add(this);
    }

    private void FollowCenter()
    {
        if (center == null || !center.IsAlive) return;
        if (AbilityBookProgress.IsDelivered(Floor, GameIndex))
        {
            Destroy(gameObject);
            return;
        }

        int index = followers.IndexOf(this);
        int count = Mathf.Max(1, followers.Count);
        float angle = 135f + (count <= 1 ? 0f : index * (210f / (count - 1)));
        float radians = angle * Mathf.Deg2Rad;
        Vector2 offset = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians)) * 0.68f;
        offset.y += Mathf.Sin(Time.time * 3.5f + bobPhase) * 0.08f;
        Vector2 target = (Vector2)center.transform.position + offset;
        transform.position = Vector2.Lerp(transform.position, target, 5.5f * Time.deltaTime);
        UpdateFollowerVisualScale();

        TryStartDelivery();
    }

    /// <summary>El seguidor conserva un tamaño de pantalla comparable al
    /// botón de tienda del Centro aunque cambie la resolución o el zoom de la
    /// cámara. La posición sigue siendo de mundo; solo se adapta la escala del
    /// dibujo.</summary>
    private void UpdateFollowerVisualScale()
    {
        if (!isFollower || followerVisual == null || spriteRenderer == null
            || spriteRenderer.sprite == null)
            return;

        if (followerCamera == null) followerCamera = Camera.main;
        if (followerCamera == null) return;

        int pixelHeight = Mathf.Max(1, followerCamera.pixelHeight);
        float orthoSize = followerCamera.orthographic ? followerCamera.orthographicSize : -1f;
        if (pixelHeight == followerScalePixelHeight
            && Mathf.Approximately(orthoSize, followerScaleOrthoSize)
            && followerScaleSprite == spriteRenderer.sprite)
            return;

        float worldUnitsPerPixel;
        if (followerCamera.orthographic)
        {
            worldUnitsPerPixel = (2f * followerCamera.orthographicSize) / pixelHeight;
        }
        else
        {
            float depth = Mathf.Max(0.01f,
                Vector3.Dot(transform.position - followerCamera.transform.position,
                    followerCamera.transform.forward));
            worldUnitsPerPixel = 2f * depth * Mathf.Tan(followerCamera.fieldOfView * 0.5f * Mathf.Deg2Rad)
                / pixelHeight;
        }

        float spriteHeight = spriteRenderer.sprite.bounds.size.y;
        if (spriteHeight > 0f)
        {
            float scale = FollowerScreenHeight * worldUnitsPerPixel / spriteHeight;
            followerVisual.localScale = Vector3.one * scale;
        }

        followerScalePixelHeight = pixelHeight;
        followerScaleOrthoSize = orthoSize;
        followerScaleSprite = spriteRenderer.sprite;
    }

    private void TryStartDelivery()
    {
        if (center == null || !center.IsAlive) return;
        if (!AbilityBookProgress.IsDone(Floor, GameIndex)) return;
        if (AbilityBookProgress.IsDelivered(Floor, GameIndex))
        {
            Destroy(gameObject);
            return;
        }

        if (deliveryShelf == null) deliveryShelf = FindObjectOfType<Bookshelf>();
        if (deliveryShelf == null) return;
        if (!deliveryShelf.IsCenterWithinDeliveryRange(center.transform.position)) return;
        if (!deliveryShelf.TryGetBookSlotWorldPosition(Floor, GameIndex, out deliveryTarget)) return;

        // Registrar antes del efecto visual hace que una recarga a mitad del
        // vuelo no duplique ni pierda el libro: el estado guardado ya lo marca
        // en su slot del bookshelf y el generador no lo vuelve a crear.
        AbilityBookProgress.MarkDelivered(Floor, GameIndex);
        isDelivering = true;
        ArrowFx.Burst(transform.position, 10, MiniGameCodes.ColorOf(GameIndex),
            0.09f, 0.35f, 0.4f);
    }

    private void UpdateDelivery()
    {
        transform.position = Vector2.MoveTowards(transform.position, deliveryTarget,
            DeliverySpeed * Time.deltaTime);
        if (Vector2.Distance(transform.position, deliveryTarget) > 0.08f) return;

        transform.position = deliveryTarget;
        ArrowFx.Burst(deliveryTarget, 18, MiniGameCodes.ColorOf(GameIndex),
            0.11f, 0.45f, 0.35f);
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        if (deliveryShelf != null)
            deliveryShelf.ShowDeliveredBook(Floor, GameIndex, coverSprite);
        Destroy(gameObject);
    }

    private void OnDisable()
    {
        ClearPlayerReadingPositionLock();
        followers.Remove(this);
        if (prompt != null) prompt.gameObject.SetActive(false);
        SetInteractButtonVisible(false);
        if (window != null && AbilityBookWindow.Current == window)
        {
            AbilityBookWindow closing = window;
            window = null;
            closing.Close();
        }
        if (center != null && isApproaching) center.EndBookReading();
    }

    private void OnDestroy()
    {
        ClearPlayerReadingPositionLock();
        if (interactButton != null) Destroy(interactButton.gameObject);
        if (prompt != null) Destroy(prompt.gameObject);
        if (center != null && (isApproaching || centerAbsorbed)) center.EndBookReading();
    }
}
