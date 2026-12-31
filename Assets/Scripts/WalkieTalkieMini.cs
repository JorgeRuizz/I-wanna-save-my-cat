using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La miniatura de la radio: un reproductor chico, centrado arriba, que al
/// tocarlo abre el aparato entero.
///
/// ====================== EL PEDIDO ======================
///
/// "Agregar una miniatura personalizada de la interfaz del walkie-talkie que
/// tenga un estilo que se asemeje al de la captura, que vaya centrada arriba
/// (...) la miniatura podra expandirse, lo que abrira la interfaz mas grande,
/// y donde va la imagen mete asi de random un sprite acomodado de forma que
/// quepa en una esquina. La interfaz sera blanca pero manteniendo siempre el
/// estilo pixel magico morado. La cantidad maxima de palabras de cada cancion
/// seran 3, hasta poner los '...' de que el nombre es mas largo, y al dar
/// clic tambien que se abra la interfaz mas grande. (...) con progress bar en
/// tiempo real de la cancion."
///
/// ====================== ARRIBA AL CENTRO NO ESTA VACIO ======================
///
/// Parece vacio, y lo esta casi siempre, pero esa franja es la de los
/// CARTELES: todo lo que arma `ScreenBannerFactory` sale anclado al centro
/// de arriba —empezo la ronda de asalto, te marco una Grieta, desbloqueaste
/// una habilidad— y son avisos que caducan y que cambian lo que hay que
/// hacer ahora.
///
/// Asi que la miniatura vive ahi pero se hace a un lado: mientras haya un
/// cartel en pantalla desaparece, y vuelve cuando el cartel se va (ver
/// `BannerStack.AnyLive`). Pedir carril como hacen los carteles entre ellos
/// no sirve: un carril es para algo que va a caducar, y esto esta siempre.
///
/// ====================== NO ES UN SEGUNDO REPRODUCTOR ======================
///
/// No toca audio. Lee y mueve lo que ya tiene `PlayerHeadphoneMusic`, igual
/// que el aparato grande (ver `WalkieTalkiePanel`): el mismo altavoz, la
/// misma lista, el mismo estado.
/// </summary>
internal sealed class WalkieTalkieMini : MonoBehaviour
{
    // ====================== LAS MEDIDAS ======================
    //
    // Pensadas contra el espacio de diseño tactil de 1280x720: la miniatura
    // ocupa un 15% del ancho y se queda muy por debajo de la tira de
    // habilidades de la izquierda y del reloj de la derecha.

    private const float Width = 190f;
    private const float Height = 56f;

    /// <summary>El aire entre el selector de flechas y la miniatura.</summary>
    private const float GapUnderArrows = 8f;

    /// <summary>Y el que se le deja a la torre del minimapa cuando la
    /// miniatura baja tanto que la alcanza.</summary>
    private const float GapOverTower = 6f;

    /// <summary>Dónde se pone si todavía no hay selector de flechas con el
    /// que alinearse. Es el mismo sitio que ocupa el selector, así que la
    /// miniatura nunca aparece flotando en un lugar que no le toca.</summary>
    /// <summary>Donde se planta si la rejilla de flechas no esta. La X lleva
    /// la inclinacion de la composicion igual que el resto de la columna
    /// izquierda (ver `HudLean`); se suma al usarla y no aca porque esto es un
    /// `static readonly` que se arma antes de que exista la pantalla.</summary>
    private static readonly Vector2 Fallback = new Vector2(10f, -200f);

    private static float FallbackX
    {
        get { return Fallback.x + HudLean.Pixels; }
    }

    /// <summary>El aire entre el borde dibujado y el contenido. El marco de
    /// la placa ocupa 5 puntos (ver `PlateTexelScale`): con menos de eso, la
    /// barra de avance quedaria pintada encima del marco.</summary>
    private const float Pad = 7f;

    /// <summary>A cuantos puntos de pantalla se dibuja cada texel de la placa.
    ///
    /// ====================== SALE DE LOS BOTONES DE HABILIDAD ======================
    ///
    /// La placa mide 24 texels de lado y los interruptores del HUD la dibujan
    /// a 30 puntos (ver `SwitchableAbilityButtons.ButtonSize`), o sea 1.25
    /// puntos por texel. Homologar el estilo es dibujarla a ESE tamaño: la
    /// misma placa a otra escala se lee como otra placa.</summary>
    private const float PlateTexelScale = 30f / 24f;

    /// <summary>Lo que hay que pasarle al `Image` para que los nueve cortes
    /// se dibujen a esa escala.
    ///
    /// HACE FALTA SOLO EN LA PLACA ANCHA. Un `Image` en nueve cortes dibuja su
    /// borde a `texels / pixelsPerUnit * referencePixelsPerUnit` puntos, y acá
    /// eso da 4 / 24 * 100 = 16.7 — tres veces el marco que se quiere, y mas
    /// que el aire que tiene el contenido: la barra, la caratula y los botones
    /// quedarian pintados sobre el marco.
    ///
    /// El multiplicador divide esa cuenta. Con 100 / (24 * 1.25) el texel
    /// vuelve a medir 1.25 puntos y el marco 5, que es justo lo que `Pad`
    /// reserva.
    ///
    /// Las piezas CUADRADAS no lo necesitan ni lo quieren: se dibujan sin
    /// cortar, igual que los botones de habilidad, y entonces la placa se
    /// escala entera y el marco sale proporcional solo.</summary>
    private const float PlateSliceMultiplier = 100f / (24f * PlateTexelScale);

    private const float BarHeight = 4f;
    private const float ButtonSize = 20f;
    private const float SmallButton = 17f;
    private const float ThumbSize = 42f;

    /// <summary>A que altura apoya el nombre. Dos puntos por debajo de donde
    /// terminan los botones: pegados, el nombre se leia como parte de la
    /// botonera.</summary>
    private const float TitleBottom = 6f;
    private const float TitleHeight = 12f;

    /// <summary>Cuantas palabras del titulo entran antes de los puntos.</summary>
    private const int MaxWords = 3;

    // ====================== LOS COLORES SON LOS DE LA TIRA DE HABILIDADES ======================
    //
    // Y NINGUNO ES PROPIO. Antes la miniatura tenía su violeta, su lavanda y
    // su tinta, y ese era el problema que se reportó: con el fondo blanco se
    // leía como una ventana de otro juego pegada arriba de este. El HUD
    // reciente —los botones de habilidad, el reloj, los interruptores— ya
    // comparte una placa rústica con borde de latón y un interior violeta muy
    // oscuro (ver `AbilityHudArt`), así que la miniatura usa ESA y no una
    // paleta paralela.
    //
    // Lo único que queda escrito acá es qué papel cumple cada tono, no el tono
    // en sí: el día que la placa cambie de color, esto cambia con ella.

    /// <summary>Lo que se escribe encima de la placa.</summary>
    private static readonly Color Ink = AbilityHudArt.PlateIcon;

    /// <summary>El avance de la canción y el dibujo de la carátula: el latón
    /// del borde, que es el único acento cálido de la placa.</summary>
    private static readonly Color Brass = AbilityHudArt.PlateFill;

    /// <summary>El canal vacío de la barra: el interior de la placa.</summary>
    private static readonly Color Slot = AbilityHudArt.PlateTrack;

    private static WalkieTalkieMini instance;

    /// <summary>El recuadro de la miniatura, para quien tenga que ponerse al
    /// lado.
    ///
    /// Se expone el RECTANGULO y no su posicion: quien lo lea se entera de
    /// una sola vez de donde esta, cuanto mide y si esta prendida — y esas
    /// tres cosas cambian solas (ver `FollowArrowHud` y `Refresh`). Devolver
    /// solo la posicion obligaria a repetir el resto. Lo usa
    /// `EarthPulseMini`.</summary>
    internal static RectTransform MiniRect =>
        instance != null ? instance.root : null;

    /// <summary>Donde y de que tamaño iria la miniatura aunque no exista.
    ///
    /// Es para quien tenga que ponerse al lado y no pueda esperarla: sin
    /// esto, si la radio no llegara a armarse, el vecino se quedaria en el
    /// origen del Canvas —o sea, invisible— sin que nadie se entere.</summary>
    internal static Vector2 MiniFallbackSpot => Fallback;

    internal static Vector2 MiniSize => new Vector2(Width, Height);

    private PlayerHeadphoneMusic music;
    private RectTransform root;
    private RectTransform progress;
    private Image thumb;
    private Text title;
    private Text playGlyph;
    private int paintedTrack = int.MinValue;
    private string paintedTitle;

    /// <summary>La arma si no existe. La llama el mismo sitio que arma el
    /// boton de radio del HUD (ver `SwitchableAbilityButtons`), asi la
    /// miniatura aparece exactamente cuando aparece el resto del HUD de la
    /// radio y no hay un segundo dueño que recordar.</summary>
    internal static void Ensure()
    {
        if (instance != null) return;

        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null) return;

        // ====================== CUELGA DEL MISMO PADRE QUE LAS FLECHAS ======================
        //
        // Y TIENE QUE SER EL MISMO, no uno equivalente. La miniatura se
        // acomoda debajo del selector de flechas leyendo su borde de abajo
        // (ver `FollowArrowHud`), y ese borde está en coordenadas de "Player
        // HUD" — que NO es un marco de pantalla completa: está anclado arriba
        // a la izquierda, mide 100x100 y tiene el pivote al centro, así que su
        // origen está corrido respecto del Canvas.
        //
        // Colgando del Canvas, la cuenta salía desplazada por ese corrimiento
        // y la miniatura aparecía lejos del selector. Compartiendo padre, las
        // dos medidas son la misma medida.
        Transform parent = canvasObject.transform;
        GameObject playerHud = UiFind.InCanvas("Player HUD");
        if (playerHud != null) parent = playerHud.transform;

        GameObject host = new GameObject("MiniaturaWalkieTalkie", typeof(RectTransform));
        var hostRect = (RectTransform)host.transform;
        hostRect.SetParent(parent, false);
        hostRect.anchorMin = Vector2.zero;
        hostRect.anchorMax = Vector2.one;
        hostRect.offsetMin = hostRect.offsetMax = Vector2.zero;

        instance = host.AddComponent<WalkieTalkieMini>();
        instance.Build();
    }

    private void Build()
    {
        music = PlayerHeadphoneMusic.GetOrCreate();

        GameObject face = new GameObject("Reproductor", typeof(RectTransform));
        root = (RectTransform)face.transform;
        root.SetParent(transform, false);
        // ====================== DEBAJO DEL SELECTOR DE FLECHAS ======================
        //
        // Pedido: "ahora debe estar abajo del hud de selector de flechas que
        // está a la izquierda abajo de los hp bar, y reajustándose si dicho
        // container de flechas crece 1 fila".
        //
        // Arriba al centro era el carril de los carteles, y por eso la
        // miniatura tenía que apartarse cada vez que salía uno. Acá abajo a la
        // izquierda no compite con nadie — y por eso sigue sin pedir carril.
        root.anchorMin = root.anchorMax = new Vector2(0f, 1f);
        root.pivot = new Vector2(0f, 1f);
        root.anchoredPosition = Fallback;
        root.sizeDelta = new Vector2(Width, Height);

        // EL FONDO ES EL BOTON DE EXPANDIR. Pedido: "la miniatura podra
        // expandirse, lo que abrira la interfaz mas grande". Tocar cualquier
        // parte que no sea un control de transporte abre el aparato entero,
        // que es como se comporta cualquier reproductor chico.
        // LA PLACA ESTIRADA Y NO LA CUADRADA: la miniatura es un óvalo ancho
        // (190 x 56), y la placa entera escalada deformaría su borde dibujado
        // hasta dejar de ser pixel art. `PlateStretched` es la misma placa en
        // nueve cortes, hecha para esto (ver `AbilityHudArt`).
        Image plate = face.AddComponent<Image>();
        plate.sprite = AbilityHudArt.PlateStretched;
        plate.type = Image.Type.Sliced;
        plate.pixelsPerUnitMultiplier = PlateSliceMultiplier;
        plate.color = AbilityHudArt.PlateOn;

        Button expand = face.AddComponent<Button>();
        expand.targetGraphic = plate;
        expand.onClick.AddListener(() => WalkieTalkiePanel.Toggle(root));

        BuildThumb();
        BuildProgress();
        BuildTransport();
        BuildTitle();

        RefreshVisibility();
    }

    /// <summary>El cuadrito de la esquina, con un dibujo cualquiera adentro.
    ///
    /// ====================== POR QUE EL DIBUJO ES POR CANCION ======================
    ///
    /// Pedido: "donde va la imagen mete asi de random un sprite acomodado de
    /// forma que quepa en una esquina".
    ///
    /// Al azar si, pero SORTEADO UNA VEZ POR CANCION y no por cuadro: una
    /// caratula que cambia sola cuatro veces por segundo no se lee como una
    /// caratula, se lee como un error. Sale del indice de la pista, asi que
    /// cada cancion tiene siempre la suya y cambiar de cancion cambia el
    /// dibujo.</summary>
    private void BuildThumb()
    {
        GameObject obj = new GameObject("Caratula", typeof(RectTransform));
        obj.transform.SetParent(root, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-Pad, -Pad);
        rect.sizeDelta = new Vector2(ThumbSize, ThumbSize);

        // SIN CORTAR: la caratula es cuadrada y la placa tambien, asi que se
        // escala entera igual que un boton de habilidad y el marco sale
        // proporcional solo. Cortada en nueve, su marco se dibujaria a 16.7
        // puntos sobre un cuadro de 42 y no quedaria hueco para el dibujo.
        Image backing = obj.AddComponent<Image>();
        backing.sprite = AbilityHudArt.Plate;
        backing.color = AbilityHudArt.PlateOn;
        backing.raycastTarget = false;

        GameObject art = new GameObject("Dibujo", typeof(RectTransform));
        art.transform.SetParent(rect, false);

        RectTransform artRect = (RectTransform)art.transform;
        artRect.anchorMin = Vector2.zero;
        artRect.anchorMax = Vector2.one;
        artRect.offsetMin = new Vector2(5f, 5f);
        artRect.offsetMax = new Vector2(-5f, -5f);

        thumb = art.AddComponent<Image>();
        thumb.color = Brass;
        thumb.preserveAspect = true;   // que quepa en el cuadro sin deformarse
        thumb.raycastTarget = false;
    }

    /// <summary>Uno de los dibujos del juego, el que le toque a esa pista.
    ///
    /// Salen todos de `QuickShopIconFactory`, que es la familia que ya usa el
    /// HUD: asi la caratula se ve del mismo juego aunque sea un dibujo
    /// cualquiera.</summary>
    private static Sprite ThumbFor(int track)
    {
        int size = Mathf.RoundToInt(ThumbSize);
        Color ink = Color.white;

        switch (Mathf.Abs(track) % 8)
        {
            case 0: return QuickShopIconFactory.Bolt(size, ink);
            case 1: return QuickShopIconFactory.Flame(size, ink);
            case 2: return QuickShopIconFactory.Snowflake(size, ink);
            case 3: return QuickShopIconFactory.Star(size, ink);
            case 4: return QuickShopIconFactory.Droplet(size, ink);
            case 5: return QuickShopIconFactory.Shield(size, ink);
            case 6: return QuickShopIconFactory.Magnet(size, ink);
            default: return QuickShopIconFactory.Blade(size, ink);
        }
    }

    /// <summary>La barra de avance, pegada arriba y en tiempo real.</summary>
    private void BuildProgress()
    {
        GameObject track = new GameObject("Riel", typeof(RectTransform));
        track.transform.SetParent(root, false);

        RectTransform rect = (RectTransform)track.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(Pad, 0f);
        rect.offsetMax = new Vector2(-(Pad * 2f + ThumbSize), 0f);
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -Pad);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, BarHeight);

        Image backing = track.AddComponent<Image>();
        backing.color = Slot;
        backing.raycastTarget = false;

        GameObject fill = new GameObject("Avance", typeof(RectTransform));
        fill.transform.SetParent(rect, false);

        progress = (RectTransform)fill.transform;
        progress.anchorMin = Vector2.zero;
        progress.anchorMax = Vector2.one;
        progress.offsetMin = Vector2.zero;
        progress.offsetMax = Vector2.zero;

        Image bar = fill.AddComponent<Image>();
        bar.color = Brass;
        bar.raycastTarget = false;
    }

    private void BuildTransport()
    {
        float y = -(Pad + BarHeight + 5f);

        playGlyph = Glyph(Button(new Vector2(Pad, y), ButtonSize,
            () => { music.ToggleRadioPause(); Paint(); }), "II");

        Glyph(Button(new Vector2(Pad + ButtonSize + 5f, y), SmallButton,
            () => { music.StepTrack(-1); Paint(); }), "|<");

        Glyph(Button(new Vector2(Pad + ButtonSize + SmallButton + 10f, y), SmallButton,
            () => { music.StepTrack(1); Paint(); }), ">|");
    }

    private RectTransform Button(Vector2 position, float size,
        UnityEngine.Events.UnityAction action)
    {
        GameObject obj = new GameObject("Control", typeof(RectTransform));
        obj.transform.SetParent(root, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(size, size);

        // La MISMA placa que las habilidades, en chiquito y sin cortar: son
        // los botones que el jugador ya aprendio a reconocer como "esto se
        // aprieta", y cuadrados se escalan enteros como alla.
        Image face = obj.AddComponent<Image>();
        face.sprite = AbilityHudArt.Plate;
        face.color = AbilityHudArt.PlateOn;

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = face;
        button.onClick.AddListener(action);

        return rect;
    }

    private static Text Glyph(RectTransform parent, string text)
    {
        GameObject obj = new GameObject("Signo", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Text label = obj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 11;
        label.fontStyle = FontStyle.Bold;
        label.color = Ink;
        label.alignment = TextAnchor.MiddleCenter;
        label.raycastTarget = false;
        label.text = text;

        return label;
    }

    private void BuildTitle()
    {
        GameObject obj = new GameObject("Titulo", typeof(RectTransform));
        obj.transform.SetParent(root, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.offsetMin = new Vector2(Pad, TitleBottom);
        rect.offsetMax = new Vector2(-(Pad * 2f + ThumbSize), 0f);
        rect.sizeDelta = new Vector2(rect.sizeDelta.x, TitleHeight);

        title = obj.AddComponent<Text>();
        title.font = UiFont.Pixel;
        title.fontSize = 12;
        title.fontStyle = FontStyle.Bold;
        title.color = Ink;
        title.alignment = TextAnchor.MiddleLeft;
        title.horizontalOverflow = HorizontalWrapMode.Overflow;
        title.verticalOverflow = VerticalWrapMode.Truncate;

        // EL TITULO TAMBIEN ABRE EL APARATO. Lo pidio explicitamente, y es lo
        // que uno intenta cuando el nombre se corta: tocar el nombre para
        // leerlo entero.
        Button open = obj.AddComponent<Button>();
        open.targetGraphic = title;
        open.onClick.AddListener(() => WalkieTalkiePanel.Toggle(root));
    }

    /// <summary>El nombre recortado a tres palabras.
    ///
    /// Pedido: "la cantidad maxima de palabras que tendra cada cancion seran
    /// 3 hasta poner los '...' de que el nombre es mas largo".
    ///
    /// SE CUENTAN PALABRAS Y NO LETRAS a proposito: cortar por letras parte
    /// una palabra al medio y el nombre deja de poder leerse. Y los puntos
    /// solo salen si de verdad se quedo algo afuera.</summary>
    internal static string ShortTitle(string full)
    {
        if (string.IsNullOrEmpty(full)) return string.Empty;

        string[] words = full.Split(new[] { ' ' },
            System.StringSplitOptions.RemoveEmptyEntries);

        if (words.Length <= MaxWords) return string.Join(" ", words);

        return string.Join(" ", words, 0, MaxWords) + "…";
    }

    private void Update()
    {
        RefreshVisibility();
    }

    private void RefreshVisibility()
    {
        if (root == null) return;

        // ====================== CUANDO NO ESTA ======================
        //
        // Con un cartel arriba —que es de quien es esta franja—, con el
        // aparato grande abierto (seria la misma radio dos veces), y con
        // cualquier ventana que ocupe la pantalla.
        //
        // ====================== Y NO ANTES DE EMPEZAR A JUGAR ======================
        //
        // Pedido: "debe ser visible hasta que ya acabo la animacion cam y se
        // quito el ultimo cuadro de mensaje (explicando que el camino es hacia
        // abajo)". Los carteles de la presentacion del nivel se dibujan arriba
        // al centro, que es exactamente donde vive esta miniatura.
        //
        // SE PREGUNTA POR `BlocksGameplay` Y NO SE LLEVA UNA BANDERA PROPIA.
        // Una bandera habria que prenderla al empezar la presentacion y
        // apagarla al terminar, y la presentacion tiene cuatro salidas
        // distintas (ver `LevelIntroSequence`): la que se olvide de apagarla
        // deja la miniatura escondida para siempre. Preguntando por el estado,
        // no hay nada que apagar.
        //
        // Y CUBRE HASTA DESPUES DEL ULTIMO CARTEL: la presentacion destruye su
        // cartel —el de "EL CAMINO HACIA ABAJO"— y recien despues pregunta la
        // dificultad, que tambien entra en `BlocksGameplay`. Asi que la
        // miniatura aparece con el primer cuadro en que el jugador de verdad
        // esta jugando.
        //
        // `BannerStack.AnyLive` no alcanzaba para esto: el cartel de la
        // presentacion no pasa por esa pila, se arma con
        // `ScreenBannerFactory.Build` y lo maneja ella misma.
        // YA NO SE APARTA DE LOS CARTELES. Se apartaba porque vivía arriba al
        // centro, que es el carril de ellos; abajo a la izquierda no se cruzan,
        // y seguir escondiéndose por eso haría desaparecer la radio cada vez
        // que empieza una ronda, sin motivo visible para el jugador.
        bool show = TutorialProgress.WalkieTalkieAvailable && music.TrackCount > 0
            && !LevelIntroSequence.BlocksGameplay
            && !WalkieTalkiePanel.IsOpen && !WalkieTalkiePanel.BlockedByDeath
            && !FullScreenPanels.AnyOpen
            && !FullScreenPanels.ContentWindowOpen;

        if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
        if (!show) return;

        FollowArrowHud();
        Paint();
    }

    /// <summary>Se cuelga del borde de abajo del selector de flechas, y se
    /// corre con él.
    ///
    /// ====================== SE PREGUNTA, NO SE CALCULA ======================
    ///
    /// El selector crece y se achica según cuántos tipos de flecha tenga el
    /// jugador, y desde esta sesión además se queda clavado en tres filas con
    /// una barra (ver `ArrowTypeHud.FitViewport`). Repetir acá esa cuenta
    /// —filas por alto de celda, más el relleno, más el tope— sería tener dos
    /// versiones de la misma medida esperando a desincronizarse. Se le
    /// pregunta su borde de abajo y listo.
    ///
    /// ====================== Y NO SE LE SUBE A LA TORRE ======================
    ///
    /// Pedido: "cuidar que al haber 3 o más filas, que el walkie talkie no
    /// choque con la posición más alta del sprite de la torre que está arriba
    /// del minimapa".
    ///
    /// La torre se apoya sobre el minimapa, que se ancla ABAJO a la
    /// izquierda, mientras que esto cuelga de ARRIBA: las dos alturas no son
    /// comparables tal cual. Se comparan en coordenadas de mundo, que es lo
    /// único que las dos tienen en común — y de paso vale aunque mañana
    /// alguno se re-ancle distinto.</summary>
    private void FollowArrowHud()
    {
        float y = ArrowTypeHud.HasPanel
            ? ArrowTypeHud.BottomEdgeY - GapUnderArrows
            : Fallback.y;

        root.anchoredPosition = new Vector2(FallbackX, y);

        RectTransform tower = TowerProgressHud.TowerRect;
        if (tower == null) return;

        tower.GetWorldCorners(towerCorners);
        root.GetWorldCorners(miniCorners);

        // Esquina 1 = arriba a la izquierda; esquina 0 = abajo a la izquierda.
        float towerTop = towerCorners[1].y;
        float miniBottom = miniCorners[0].y;

        float overlap = towerTop + WorldGapOverTower() - miniBottom;
        if (overlap <= 0f) return;

        // Se sube lo justo. En puntos de interfaz, que es en lo que está
        // `anchoredPosition`: el mundo y la interfaz no miden igual.
        float scale = root.lossyScale.y;
        if (scale <= 0.0001f) return;

        root.anchoredPosition = new Vector2(FallbackX, y + overlap / scale);
    }

    private float WorldGapOverTower()
    {
        return GapOverTower * Mathf.Max(0.0001f, root.lossyScale.y);
    }

    private static readonly Vector3[] towerCorners = new Vector3[4];
    private static readonly Vector3[] miniCorners = new Vector3[4];

    private void Paint()
    {
        AudioClip clip = music.CurrentTrack;

        // La barra, en tiempo real.
        float fraction = clip != null && clip.length > 0f
            ? Mathf.Clamp01(music.TrackPosition / clip.length)
            : 0f;
        progress.anchorMax = new Vector2(fraction, 1f);

        playGlyph.text = clip != null && !music.RadioPaused ? "II" : "►";

        // El nombre y la caratula solo se rehacen al cambiar de pista: son
        // una cadena y un sprite, y rehacerlos por cuadro seria basura para
        // el recolector cuatro veces por segundo.
        int track = music.CatSongActive ? -1 : music.TrackIndex;
        if (track == paintedTrack) return;

        paintedTrack = track;

        string full = music.CatSongActive
            ? "Tema del gato"
            : clip != null ? music.TrackNameAt(music.TrackIndex) : "Radio";

        paintedTitle = ShortTitle(full);
        title.text = paintedTitle;
        thumb.sprite = ThumbFor(track);
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
