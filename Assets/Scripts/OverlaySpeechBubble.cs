using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// El globo de diálogo de algo del mundo, pero dibujado POR ENCIMA DE TODO.
///
/// ====================== POR QUÉ NO ES UN OBJETO DEL MUNDO ======================
///
/// Antes lo era: un `TextMesh` y un sprite que la cámara dibujaba junto a los
/// demás. Eso lo metía adentro del post-proceso del espejo roto, así que el
/// reflejo pedía que arreglaras el cristal... con el mensaje borroso y
/// corrido DETRÁS de ese mismo cristal. La frase que explica la salida era la
/// única que no se podía leer.
///
/// Esta versión es de interfaz, en un Canvas en Overlay (ver
/// `TopmostCanvas.Order.Speech`): el post-proceso se compone antes, así que
/// nada la toca. Sigue al dueño convirtiendo su posición a pantalla cuadro a
/// cuadro, así que se lee igual de pegada a él.
///
/// ====================== LOS DOS QUE HABLAN VIVEN ACÁ ======================
///
/// El reflejo del espejo y el gato de reaparición. Al gato lo mudé después,
/// y por la misma razón: podés morir con el espejo roto, así que el ánimo que
/// te da mientras te revive salía borroso y corrido detrás del vidrio — justo
/// en el momento en que esa frase importa.
///
/// Se perdió algo en el camino y conviene saberlo: el globo del mundo se
/// escalaba con el zoom junto a su dueño y pertenecía a la escena de una
/// forma que este no. Pero un globo que pertenece a la escena y no se puede
/// leer vale menos que uno de interfaz que sí.
///
/// ====================== Y POR DEBAJO DEL HUD ======================
///
/// Pedido: "estas ventanas forman parte del HUD, pero deben renderizarse en
/// un nivel inferior al HUD interactuable por el jugador (...) la Tienda, el
/// sprite de la torre, el minimapa, botones y controles siempre van encima".
///
/// Estaba en un Canvas en Overlay, y un Canvas en Overlay se compone DESPUES
/// de todo lo demás: no hay número de orden que lo pueda poner debajo del
/// HUD, porque el HUD vive en el Canvas del juego, que es Screen Space -
/// Camera. Así que el globo se muda al Canvas del juego y se cuelga como
/// PRIMER HIJO: en uGUI el orden de dibujo es el orden de la jerarquía, así
/// que el primero queda debajo de todos sus hermanos, y los que nazcan
/// después —que se agregan al final— también le quedan encima.
///
/// ESTO TIENE UN COSTO Y HAY QUE DECIRLO: el Canvas del juego sí pasa por el
/// post-proceso del espejo roto, que es justamente de lo que el globo se
/// había ido. Con el cristal partido, la frase del reflejo se va a ver igual
/// de partida que el minimapa y que la torre. Se eligió así porque es lo que
/// se pidió, y porque el tablero de emergencia del espejo —el que dice qué
/// hacer— sigue por encima de todo (ver `TopmostCanvas.Order.RepairHud`).
///
/// Los tres que hablan pasan por acá y por ningún otro lado —la Coneja
/// (`EasterRabbit`), la Araña (`SpiderPhrases`) y las Sombras
/// (`MirrorShade`)— así que la regla es una sola para los tres.
/// </summary>
[DefaultExecutionOrder(100)]
public class OverlaySpeechBubble : MonoBehaviour
{
    private const float FadeSeconds = 0.3f;
    private const float DefaultHeight = 1.2f;
    // ====================== LA VENTANA SE AJUSTA AL TEXTO ======================
    //
    // Reporte: "es muy grande la ventana para tan poquito dialogo (...)
    // eliminar espacios vacios y margenes excesivos".
    //
    // El marco adelgazó de 20 puntos por lado a 11 (ver
    // `MedievalMenuArt.BuildSpeechFrame`), y estos números lo acompañan: el
    // relleno de texto se mide desde el borde del rectángulo, así que tiene
    // que empezar justo adentro del marco y ni un punto más.
    //
    // CON 18 EL TEXTO SE METIA ADENTRO DEL MARCO VIEJO, que llegaba hasta 20.
    // Ahora el marco termina en 11 y el relleno es 14: tres puntos de aire
    // entre el adorno y la primera letra, que es lo que hace falta.
    // ====================== Y MAS ANGOSTA TODAVIA ======================
    //
    // Reporte: "hay que hacer mas chicos en width los dialogos del tutorial,
    // pues quedan encimados a la hoja de objetivos".
    //
    // La hoja de objetivos ocupa la columna derecha entera: 280 de ancho mas
    // 14 de margen, o 300 en el tutorial, que es justo donde pasa esto. Un
    // globo de 300 centrado sobre un personaje que camina por la mitad
    // derecha del mapa se le monta encima sin remedio.
    //
    // SE BAJAN LOS DOS NUMEROS JUNTOS Y NO SOLO EL TOPE. El ancho de verdad
    // sale del limite de caracteres por linea: con el corte en 30 el texto
    // pide sus 300 y el tope no recorta nada, solo lo trunca feo. Bajando el
    // corte, el mismo texto se reparte en mas renglones y la ventana sale
    // angosta y alta, que es la forma que no invade la columna.
    //
    // 22 y 220: un cuarto menos de ancho. Mas abajo el globo se vuelve una
    // tira de dos palabras por renglon y se lee peor que encimado.
    private const int LineCharacterLimit = 22;
    private const float MaxWindowWidth = 220f;
    private const float HorizontalPadding = 14f;
    private const float VerticalPadding = 8f;
    private const float MinimumHeight = 30f;
    private const float EdgeInset = 10f;
    private const float RevealDistanceInCells = 1f;
    private const float HideDistanceInCells = 1.4f;
    private static readonly List<OverlaySpeechBubble> activeBubbles =
        new List<OverlaySpeechBubble>();
    private static bool suppressedForGameOver;

    /// <summary>El dorado del gato de reaparición.</summary>
    public static readonly Color Gold = new Color(1f, 0.86f, 0.35f);

    private RectTransform rect;
    private Canvas canvas;
    private RectTransform canvasRect;
    private Transform follow;
    private CanvasGroup group;
    private Text label;
    private float height = DefaultHeight;
    private string fittedText;
    private float fittedWidth;
    private float fittedPixelScale;
    private Vector3 speakerPosition;
    private float cellSize;
    private bool speakerNearView;

    private float fadeRemaining = -1f;
    private float lingerRemaining;

    /// <summary>Cuántos segundos más se queda si su dueño desaparece.
    ///
    /// ====================== PARA QUE UNA ULTIMA FRASE SE LEA ======================
    ///
    /// Normalmente, un globo sin dueño se va: una frase flotando sola se lee
    /// como un objeto olvidado. Pero hay un caso en que el dueño desaparecer
    /// ES el motivo de la frase — la araña diciendo que volverá (ver
    /// `SpiderPhrases.Died`).
    ///
    /// Y ahí la cuenta no daba: un enemigo muerto se borra un segundo después
    /// (`GoblinAI`, `Destroy(gameObject, 1f)`), así que su despedida de
    /// sesenta caracteres se veía un segundo y se iba. Lo mismo que no
    /// mostrarla.
    ///
    /// El globo se queda quieto donde estaba el cuerpo —no hace falta nada
    /// más: `LateUpdate` solo lo mueve mientras haya a quién seguir— y recién
    /// entonces se desvanece.</summary>
    public void Linger(float seconds)
    {
        lingerRemaining = Mathf.Max(0f, seconds);
    }

    /// <summary>El Canvas del juego, que es donde vive el HUD.
    ///
    /// Se busca por nombre igual que en el resto del proyecto (ver
    /// `UiFind` y `TopmostCanvas`). Si no apareciera —una escena sin HUD—
    /// el globo cae en su Canvas de siempre antes que no salir: un
    /// personaje hablando sin globo es peor que un globo mal apilado.</summary>
    private static Canvas GameCanvas()
    {
        GameObject found = GameObject.Find("Canvas");
        Canvas game = found != null ? found.GetComponent<Canvas>() : null;

        return game != null ? game
            : TopmostCanvas.Get("CanvasDialogoEncima", TopmostCanvas.Order.Speech, false);
    }

    public static OverlaySpeechBubble Show(Transform follow, string phrase, Color ink)
    {
        return Show(follow, phrase, ink, DefaultHeight);
    }

    public static OverlaySpeechBubble ShowAboveMirror(Transform follow, string phrase, Color ink)
    {
        return ShowInternal(follow, phrase, ink, DefaultHeight, true);
    }

    /// <summary>Igual, eligiendo a qué altura cuelga. El gato de reaparición
    /// es más alto que el reflejo y su globo tiene que despegarse más.</summary>
    public static OverlaySpeechBubble Show(Transform follow, string phrase,
        Color ink, float height)
    {
        return ShowInternal(follow, phrase, ink, height, false);
    }

    /// <summary>Si hay alguna frase en pantalla ahora mismo.
    ///
    /// La lista se limpia sola cuando un globo se va (ver `OnDestroy`), pero
    /// puede quedar con huecos de un cuadro: por eso se recorre en vez de
    /// mirar `Count`.</summary>
    internal static bool AnyLive
    {
        get
        {
            for (int i = activeBubbles.Count - 1; i >= 0; i--)
            {
                if (activeBubbles[i] != null) return true;

                activeBubbles.RemoveAt(i);
            }

            return false;
        }
    }

    /// <summary>Saca lo que haya para dejarle la pantalla a una cinemática.
    ///
    /// Existe por la regla de "una sola frase a la vez" de más abajo: con esa
    /// regla, la frase del Gato que te revive se perdería si justo había un
    /// globo de la coneja flotando. Una frase ambiental se puede perder; una
    /// cinemática, no — así que ella sí pisa.</summary>
    internal static void DismissForCinematic()
    {
        DismissForShop();
    }

    private static OverlaySpeechBubble ShowInternal(Transform follow, string phrase,
        Color ink, float height, bool aboveMirror)
    {
        if (suppressedForGameOver || IsBlockingPanelOpen()
            || follow == null || string.IsNullOrEmpty(phrase)) return null;

        // ====================== UNA SOLA FRASE A LA VEZ ======================
        //
        // Pedido: "solo podrá aparecer 1 mensaje de motivación
        // (independientemente si es de la coneja, el gato, la araña, la
        // sombra, etc): si ya existe en escena una motivación en curso de
        // cualquier tipo la nueva motivación que iba a generarse debe ser
        // olvidada y no generarla; pues no se siente bien cuando hay 2 o más
        // mensajes al mismo tiempo aunque vengan de diferentes actores".
        //
        // SE DESCARTA LA NUEVA, no se encola ni se pisa la vieja. Encolarla
        // la haría aparecer tarde, cuando ya no viene a cuento de nada —
        // estas frases comentan lo que está pasando AHORA—. Y pisar a la que
        // está deja al jugador leyendo media frase.
        //
        // VA EN ESTE EMBUDO y no en cada actor: la coneja, la araña, el
        // reflejo y el Gato pasan todos por acá, y una regla repetida en
        // cuatro lados es una regla que el quinto actor no va a tener.
        if (AnyLive) return null;

        // NO INTERACTIVO: es un cartel, no un botón. Pidiéndole raycaster se
        // comería los clics de los pedazos del cristal, que están justo
        // debajo en la escala de órdenes.
        Canvas canvas = aboveMirror && MirrorShatterEffect.Active
            ? TopmostCanvas.Get("CanvasDialogoEncima", TopmostCanvas.Order.Speech, false)
            : GameCanvas();
        if (canvas == null) return null;

        GameObject obj = new GameObject("GloboEncima", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        obj.transform.SetParent(canvas.transform, false);

        // DEBAJO DE TODO EL HUD. Ver el comentario de la clase: en uGUI el
        // orden de dibujo es el orden de la jerarquía.
        obj.transform.SetAsFirstSibling();

        OverlaySpeechBubble bubble = obj.AddComponent<OverlaySpeechBubble>();
        activeBubbles.Add(bubble);
        bubble.follow = follow;
        bubble.speakerPosition = follow.position;
        bubble.cellSize = GridRails.CellWorldSize;
        bubble.canvas = canvas;
        bubble.canvasRect = (RectTransform)canvas.transform;
        bubble.group = obj.GetComponent<CanvasGroup>();
        bubble.group.blocksRaycasts = false;
        bubble.group.interactable = false;
        bubble.height = height;

        bubble.rect = (RectTransform)obj.transform;
        bubble.rect.anchorMin = new Vector2(0.5f, 0.5f);
        bubble.rect.anchorMax = new Vector2(0.5f, 0.5f);
        bubble.rect.pivot = new Vector2(0.5f, 0.5f);
        // ====================== LA MISMA CHAPA QUE TODO LO DEMAS ======================
        //
        // Pedido: "los cuadros de dialogo de motivaciones quiero que tengan
        // tambien el mismo estilo metalico rustico oxidado que se ha estado
        // usando homologado".
        //
        // Es la placa de `AbilityHudArt`, la que ya comparten el contenedor de
        // habilidades, el Timer, el contador de muertes y —desde el lote
        // pasado— el menu entero.
        //
        // ====================== Y NO SE MUEVE NI UN PUNTO ======================
        //
        // El marco viejo medidor 11.25 puntos por lado (4 texels a 2.81), y
        // esos numeros son los que `HorizontalPadding` acompaña. Dibujada a la
        // rejilla del juego, la placa da EXACTAMENTE el mismo borde: 4 texels
        // a 2.81. Asi que la ventana compacta que se pidio en su momento —"es
        // muy grande la ventana para tan poquito dialogo"— queda igual de
        // compacta, y no hay que retocar ningun relleno.
        //
        // Sin pasarle la rejilla, el mismo recuadro saldria de 16.7 puntos por
        // lado: mas que el relleno, o sea el texto pintado adentro del marco.
        //
        // ====================== EL COLOR DEL QUE HABLA SE QUEDA EN LA LETRA ======================
        //
        // El marco se teñia del color de cada actor. Teñirlo es lo contrario
        // de homologar —cada globo seria de otro color— y el dato no se
        // pierde: la letra ya va con esa misma tinta (ver `label.color`), que
        // es como lo resuelve el HUD y como quedo el menu.
        Image frame = obj.GetComponent<Image>();
        AbilityHudArt.StylePlate(frame, AbilityHudArt.PlateOn,
            AbilityHudArt.GamePixelPoints);
        frame.raycastTarget = false;

        GameObject labelObject = new GameObject("Texto", typeof(RectTransform));
        labelObject.transform.SetParent(obj.transform, false);

        RectTransform labelRect = (RectTransform)labelObject.transform;
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = new Vector2(HorizontalPadding, VerticalPadding);
        labelRect.offsetMax = -labelRect.offsetMin;

        bubble.label = labelObject.AddComponent<Text>();
        bubble.label.font = UiFont.Pixel;
        bubble.label.fontSize = 14;
        bubble.label.lineSpacing = 1.12f;
        bubble.label.alignment = TextAnchor.MiddleCenter;
        bubble.label.color = ink;
        bubble.label.raycastTarget = false;
        bubble.label.horizontalOverflow = HorizontalWrapMode.Wrap;
        bubble.label.verticalOverflow = VerticalWrapMode.Overflow;
        bubble.label.text = phrase;

        Outline textOutline = labelObject.AddComponent<Outline>();
        textOutline.effectColor = new Color(0.03f, 0.02f, 0.05f, 0.95f);
        textOutline.effectDistance = new Vector2(1f, -1f);

        bubble.group.alpha = bubble.LayoutOnScreen() ? 1f : 0f;

        return bubble;
    }

    /// <summary>Si hay una ventana grande tapando la pantalla.
    ///
    /// ANTES SOLO MIRABA LA TIENDA, y por eso las frases del Gato salían
    /// encimadas al Menú: el globo vive en un Canvas en Overlay con orden
    /// 5100 —por encima de todo, que es lo que necesita para escaparle al
    /// cristal roto— así que nada lo tapa. Si no se aparta él, no se aparta.
    ///
    /// Se pregunta por `AnyOpen` y no solo por el Menú porque el problema es
    /// de cualquier ventana que ocupe la pantalla; la Tienda ya estaba
    /// contemplada y el panel de trampas tenía el mismo bug sin reportar.</summary>
    private static bool IsBlockingPanelOpen()
    {
        return FullScreenPanels.AnyOpen || FullScreenPanels.ContentWindowOpen;
    }

    /// <summary>Quita los globos que ya estaban visibles al abrir una
    /// ventana. No conserva frases viejas para mostrarlas después.</summary>
    public static void DismissForShop()
    {
        for (int i = activeBubbles.Count - 1; i >= 0; i--)
        {
            OverlaySpeechBubble bubble = activeBubbles[i];
            if (bubble != null) bubble.DismissImmediately();
            else activeBubbles.RemoveAt(i);
        }
    }

    /// <summary>Quita los mensajes que ya estaban visibles al abrir una
    /// ventana de contenido y evita que nuevas frases se dibujen encima.</summary>
    public static void DismissForContentWindow()
    {
        DismissForShop();
    }

    /// <summary>Quita los globos de Gato y de la Sombra antes de abrir Game
    /// Over y evita que vuelvan a salir mientras el jugador decide si reintenta.</summary>
    public static void SuppressForGameOver()
    {
        suppressedForGameOver = true;
        for (int i = activeBubbles.Count - 1; i >= 0; i--)
        {
            OverlaySpeechBubble bubble = activeBubbles[i];
            if (bubble != null) bubble.DismissImmediately();
            else activeBubbles.RemoveAt(i);
        }
    }

    public static void ResumeAfterGameOver()
    {
        suppressedForGameOver = false;
    }

    public void Dismiss()
    {
        if (fadeRemaining < 0f) fadeRemaining = FadeSeconds;
    }

    private void DismissImmediately()
    {
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        activeBubbles.Remove(this);
    }

    private void FitToText(float availableWidth)
    {
        float maxWidth = Mathf.Min(availableWidth, MaxWindowWidth);
        float pixelScale = label.pixelsPerUnit;
        if (label.text == fittedText && Mathf.Approximately(maxWidth, fittedWidth)
            && Mathf.Approximately(pixelScale, fittedPixelScale)) return;

        fittedText = label.text;
        fittedWidth = maxWidth;
        fittedPixelScale = pixelScale;

        // El límite orienta el corte; la fuente hace el ajuste por palabras y ancho real.
        int longestLine = 0;
        int lineLength = 0;
        foreach (char letter in fittedText)
        {
            lineLength = letter == '\n' ? 0 : lineLength + 1;
            longestLine = Mathf.Max(longestLine, lineLength);
        }
        float lineFraction = Mathf.Min(1f, LineCharacterLimit / (float)Mathf.Max(1, longestLine));
        float contentWidth = Mathf.Ceil(label.preferredWidth * lineFraction);
        float width = Mathf.Min(maxWidth, Mathf.Max(68f, contentWidth + HorizontalPadding * 2f));
        rect.sizeDelta = new Vector2(width, MinimumHeight);
        rect.sizeDelta = new Vector2(width,
            Mathf.Max(MinimumHeight, Mathf.Ceil(label.preferredHeight) + VerticalPadding * 2f));
    }

    private bool LayoutOnScreen()
    {
        if (follow != null) speakerPosition = follow.position;

        Camera camera = Camera.main;
        if (camera == null || !TryGetSpeakerAnchor(camera, out Vector3 speakerAnchor)) return false;

        Rect view = camera.pixelRect;
        Rect safe = Screen.safeArea;
        Vector2 min = ToCanvas(Vector2.Max(view.min, safe.min)) + Vector2.one * EdgeInset;
        Vector2 max = ToCanvas(Vector2.Min(view.max, safe.max)) - Vector2.one * EdgeInset;
        Vector2 size = max - min;
        if (size.x <= HorizontalPadding * 2f || size.y <= 0f) return false;

        FitToText(size.x);
        float scale = Mathf.Min(1f, size.y / rect.sizeDelta.y);
        rect.localScale = Vector3.one * scale;
        Vector2 half = rect.sizeDelta * (0.5f * scale);
        // Junto al borde superior, el globo se acomoda debajo del hablante.
        float extra = Mathf.Max(0f, half.y - MinimumHeight * 0.5f);
        Vector3 offset = Vector3.up * height;
        Vector2 wanted = ToCanvas(camera.WorldToScreenPoint(speakerAnchor + offset)) + Vector2.up * extra;
        if (wanted.y + half.y > max.y)
            wanted = ToCanvas(camera.WorldToScreenPoint(speakerAnchor - offset)) - Vector2.up * extra;

        rect.anchoredPosition = new Vector2(
            Mathf.Clamp(wanted.x, min.x + half.x, max.x - half.x),
            Mathf.Clamp(wanted.y, min.y + half.y, max.y - half.y));
        return true;
    }

    private bool TryGetSpeakerAnchor(Camera camera, out Vector3 anchor)
    {
        anchor = speakerPosition;
        Vector3 screen = camera.WorldToScreenPoint(speakerPosition);
        if (screen.z < camera.nearClipPlane || screen.z > camera.farClipPlane)
        {
            speakerNearView = false;
            return false;
        }

        Rect view = camera.pixelRect;
        if (view.Contains(screen))
        {
            speakerNearView = true;
            return true;
        }

        // Usa el punto más cercano de la vista para que el globo acompañe
        // al personaje por la orilla y se despegue de ella al entrar.
        Vector3 edge = new Vector3(Mathf.Clamp(screen.x, view.xMin, view.xMax),
            Mathf.Clamp(screen.y, view.yMin, view.yMax), screen.z);
        anchor = camera.ScreenToWorldPoint(edge);

        // Dos distancias evitan alternar entre visible y oculto al rozar el límite.
        float range = cellSize * (speakerNearView ? HideDistanceInCells : RevealDistanceInCells);
        speakerNearView = (anchor - speakerPosition).sqrMagnitude <= range * range;
        return speakerNearView;
    }

    private Vector2 ToCanvas(Vector2 point)
    {
        // LA CAMARA DEL CANVAS, no `null`. `null` solo vale en Overlay, y
        // este Canvas es Screen Space - Camera: pasando `null` el globo
        // aparecía corrido respecto de quien habla.
        Camera uiCamera = canvas != null
            && canvas.renderMode != RenderMode.ScreenSpaceOverlay
            ? canvas.worldCamera
            : null;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, point, uiCamera, out Vector2 local);
        return local - canvasRect.rect.center;
    }

    private void LateUpdate()
    {
        // Respaldo para cualquier flujo que abra una ventana sin avisar —
        // el Menú se abre desde media docena de lugares y ninguno llama a
        // `DismissForShop`.
        if (IsBlockingPanelOpen())
        {
            DismissImmediately();
            return;
        }

        // Si el dueño desapareció, el globo se va con él: una frase flotando
        // sola se lee como un objeto olvidado. Salvo que haya pedido quedarse
        // un rato más, que es lo que hace una última frase (ver `Linger`).
        if (follow == null)
        {
            if (lingerRemaining > 0f) lingerRemaining -= Time.unscaledDeltaTime;
            else if (fadeRemaining < 0f) Dismiss();
        }
        float alpha = 1f;
        if (fadeRemaining >= 0f)
        {
            fadeRemaining -= Time.unscaledDeltaTime;
            alpha = Mathf.Clamp01(fadeRemaining / FadeSeconds);
            if (fadeRemaining <= 0f)
            {
                Destroy(gameObject);
                return;
            }
        }

        group.alpha = LayoutOnScreen() ? alpha : 0f;
    }
}
