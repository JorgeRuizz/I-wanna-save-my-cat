using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Repinta/completa el "MenuPanel" (Continuar/Respawn/Empezar de Nuevo/
/// Tienda/Salir + el resumen de la partida) con el mismo estilo que el resto
/// de la UI nueva de esta sesión (`QuickShopBar`/`TopHud`) — a pedido del
/// usuario, que quería un diseño homologado, incluyendo el contenedor del
/// panel y un mejor acomodo de los stats.
///
/// A propósito NO reconstruye los botones ni las filas de stats desde cero
/// (a diferencia de `ShopPanelUI`) — los nombres de estos objetos no
/// coinciden con su función actual (ej. "SiguienteNivelBoton" en realidad
/// llama a `Shop.OpenShop()`), señal de que esto se fue reacomodando con el
/// tiempo y hay lógica (la confirmación de "SALIR", el resumen de
/// `GameOverStats` escribiendo directo en los `Text` de cada fila) que no
/// investigué a fondo. Reconstruir arriesgaba romper esa lógica sin querer.
/// En cambio esto solo:
/// - Retiñe el fondo de cada botón (vía `Button.targetGraphic`) al panel
///   redondeado (`UIPanelFactory`) con un color temático.
/// - Le agrega un ícono nuevo a los botones que no tenían uno ya puesto a
///   mano (Continuar/Tienda/Salir — Respawn y Empezar de Nuevo ya traían el
///   candado/ícono de reinicio propios, no se tocan).
/// - Retiñe el fondo del panel entero y le pone un zócalo dorado detrás del
///   título "MENU" (que en la escena se llama "SettingsText").
/// - Le agrega un recuadro redondeado de fondo al resumen de la partida
///   ("GameOverPanel") para que se vea como un grupo, sin tocar ninguno de
///   sus `Text` (esos siguen escritos en vivo por `GameOverStats`).
/// - Reacomoda la fila de abajo (SiguienteNivelBoton/Exit) y achica el panel
///   si falta algún botón del grupo (ver `ReflowBottomButtonStack`) — el
///   usuario sacó "SeleccionarNivel" de la escena (quedaba de una función
///   vieja, mal nombrada: en realidad llamaba a `Shop.ExitGame()`, lo mismo
///   que "Exit") y pidió que el hueco que dejaba se cerrara solo.
/// </summary>
public class MenuPanelUI : MonoBehaviour
{
    [SerializeField] private string menuPanelName = "MenuPanel";
    [SerializeField] private string titleName = "SettingsText";
    [SerializeField] private string statsName = "GameOverPanel";
    [Tooltip("Fila de \"cómo perdiste\" dentro de los stats — se esconde sola en una pausa normal y aparece solo en el game over.")]
    [SerializeField] private string causeRowName = "ComoPerdiste";

    [Header("Botón \"Comprar ronda\"")]
    [SerializeField] private string buyRespawnButtonName = "BuyRespawnButton";
    [SerializeField] private string buyRespawnLockIconName = "Image";
    [SerializeField] private string buyRespawnCostName = "Cost Text (1)";
    [SerializeField] private Color lockColor = new Color(0.95f, 0.82f, 0.35f);
    [SerializeField] private Color checkColor = new Color(0.45f, 0.95f, 0.5f);
    [SerializeField] private Color costColor = new Color(1f, 0.85f, 0.25f);
    [SerializeField] private float costRightInset = 8f;
    [Tooltip("Ancho reservado para el precio en el borde derecho. La etiqueta del botón se corta justo antes de acá, así que nunca puede encimarse con el número.")]
    [SerializeField] private float costReservedWidth = 54f;
    [Tooltip("Mismo tamaño que los números del resumen de partida (ver StyleStats/GameOverStats en la escena, fontSize 16) — antes era más chico (12) \"porque es el dato secundario\", pero terminó siendo tan chico que no se alcanzaba a leer la cifra. Legible primero, jerarquía después.")]
    [SerializeField] private int costFontSize = 16;
    [SerializeField] private string buyRespawnLabelName = "Texto";
    [Tooltip("Dónde empieza la etiqueta, después del candado/check (que va a 14 y mide 22).")]
    [SerializeField] private float buyRespawnLabelLeftInset = 40f;
    [Tooltip("Hasta dónde puede achicarse sola la etiqueta si el texto no entra en la franja que le queda.")]
    [SerializeField] private int buyRespawnLabelMinFontSize = 10;
    [Tooltip("Entre estos dos colores pulsa el borde del botón mientras SÍ se puede comprar — para que se note de lejos que ya está disponible, sin tener que fijarse en el candado/check.")]
    [SerializeField] private Color unlockedGlowLow = new Color(0.6f, 0.48f, 0.15f);
    [SerializeField] private Color unlockedGlowHigh = new Color(1f, 0.85f, 0.25f);
    [SerializeField] private float unlockedGlowSpeed = 3.2f;

    [Header("Etiquetas / stats del resumen de partida")]
    [SerializeField] private string coinsRowName = "Monedas en el suelo";
    [SerializeField] private string roundsRowName = "Rondas sobrevividas";
    [SerializeField] private string enemiesRowName = "GoblinsEliminados";
    [SerializeField] private string timeRowName = "TiempoSobrevivido";
    [Tooltip("\"Goblins Eliminados\" ahora es un contador de TODA la partida (antes se reseteaba en cada respawn) — el nombre viejo ya no describía bien qué es.")]
    [SerializeField] private string enemiesLabel = "Enemigos eliminados:";
    [Tooltip("\"Tiempo Sobrevivido\" ahora tampoco se resetea en cada respawn — es cuánto lleva la partida entera, no lo sobrevivido en este intento puntual.")]
    [SerializeField] private string timeLabel = "Tiempo de partida:";
    [SerializeField] private string maxRoundLabel = "Ronda máxima:";
    [SerializeField] private float statsCoinIconSize = 18f;
    [Tooltip("Separación entre filas de stats, dentro del VerticalLayoutGroup — ver SetupStatsLayout. Apretado a propósito: con la fila nueva de Ronda Máxima son 6 filas en vez de 5, y el bloque de stats NO tiene mucho margen libre por abajo antes de tocar el botón \"Continuar\" (que queda a una posición fija, sin layout).")]
    [SerializeField] private float statsRowSpacing = 2f;
    [Tooltip("Alto de cada fila de stats — todas comparten el mismo tamaño de fuente (16), así que un alto uniforme alcanza para todas.")]
    [SerializeField] private float statsRowHeight = 18f;
    [Header("Íconos de \"Cómo perdiste\" — quién pegó y, si fue por un Centro, quién cayó")]
    [Tooltip("Alto de cada ícono de la fila. Un toque más grande que el alto de fila para que un goblin de 16px se distinga, pero no tanto como para desbordarla (el valor que traía la escena, 26, se salía y empujaba la fila de abajo).")]
    [SerializeField] private float causeIconSize = 20f;
    [Tooltip("Separación entre el ícono de quien pegó y el de quien cayó.")]
    [SerializeField] private float causeIconGap = 4f;

    [SerializeField] private float coinsValueRightInset = 8f;

    [Header("Contenedor")]
    [Tooltip("Tamaño fijo del panel, centrado en pantalla. El contenido (título arriba de todo, botón de Salir abajo de todo) ocupa unos 500 de alto y 308 de ancho, así que esto le deja un margen parejo alrededor.")]
    [SerializeField] private Vector2 panelSize = new Vector2(344f, 560f);
    [SerializeField] private float panelBorderThickness = 3f;
    [Tooltip("Margen mínimo contra el borde de la pantalla — si la ventana es más chica que Panel Size, el panel se achica hasta dejar este margen en vez de salirse.")]
    [SerializeField] private float panelScreenMargin = 12f;
    [Tooltip("Aire entre el contenido visible y el borde del contenedor. El panel se ajusta solo a lo que hay adentro, así que esto es lo único que decide qué tan \"apretado\" queda.")]
    [SerializeField] private Vector2 contentPadding = new Vector2(20f, 18f);
    [Tooltip("Aire entre las filas de stats y su recuadro de fondo.")]
    [SerializeField] private Vector2 statsPadding = new Vector2(12f, 8f);

    [Header("Colores")]
    [SerializeField] private Color panelBackgroundColor = new Color(0.07f, 0.08f, 0.12f, 0.96f);
    [SerializeField] private Color panelBorderColor = new Color(0.32f, 0.34f, 0.44f, 1f);
    [SerializeField] private Color titleBarColor = new Color(0.55f, 0.42f, 0.12f, 0.9f);
    [Tooltip("Tiene que despegarse del fondo del panel (0.07, 0.08, 0.12): antes era casi el mismo color, así que el recuadro de los stats era invisible y lo único que se veía era el Image viejo del contenedor — el mismo que tapaba \"Continuar\" y que ahora se apaga (ver StyleStats).")]
    [SerializeField] private Color statsBackgroundColor = new Color(0.16f, 0.17f, 0.24f, 0.92f);
    [Tooltip("Color de las ETIQUETAS de la izquierda de cada fila de stats (\"Monedas en el suelo:\", \"Tiempo de partida:\"...).\n\nVenían en NEGRO desde la escena, de cuando el panel era claro. Sobre el fondo oscuro de ahora (0.07, 0.08, 0.12) eso es negro sobre negro: el usuario reportó que no se leían, mientras los números de la derecha sí.\n\nEl mismo tono del encabezado \"MENU\" (0.9, 0.9, 0.95), un punto más apagado para que la etiqueta no le gane al número, que es el dato que se viene a mirar.")]
    [SerializeField] private Color statsLabelColor = new Color(0.88f, 0.89f, 0.94f);

    [System.Serializable]
    private struct ButtonStyle
    {
        public string objectName;
        public Color color;
        public bool hasOwnIcon;
    }

    [SerializeField]
    private ButtonStyle[] buttons =
    {
        new ButtonStyle { objectName = "Continuar", color = new Color(0.22f, 0.45f, 0.78f), hasOwnIcon = false },
        new ButtonStyle { objectName = "BuyRespawnButton", color = new Color(0.2f, 0.32f, 0.5f), hasOwnIcon = true },
        new ButtonStyle { objectName = "Reset", color = new Color(0.2f, 0.32f, 0.5f), hasOwnIcon = true },
        new ButtonStyle { objectName = "SiguienteNivelBoton", color = new Color(0.18f, 0.5f, 0.28f), hasOwnIcon = false },
        new ButtonStyle { objectName = "Créditos", color = new Color(0.32f, 0.34f, 0.42f), hasOwnIcon = true },
        new ButtonStyle { objectName = "Exit", color = new Color(0.72f, 0.18f, 0.18f), hasOwnIcon = false },
    };

    [Header("Fila de abajo (nivel, créditos y salir) — se reacomoda sola, ver ReflowBottomButtonStack")]
    [Tooltip("Orden visual de ARRIBA hacia ABAJO de este grupo de botones. No hace falta que todos existan en la escena — los que falten simplemente se saltean y los de abajo suben a ocupar el hueco. Así, si el día de mañana se saca o se agrega otro de este mismo grupo, no hay que volver a tocar código ni reacomodar nada a mano.")]
    [SerializeField] private string[] bottomButtonStackOrder = { "SiguienteNivelBoton", "Créditos", "Exit" };
    [Tooltip("Distancia vertical entre el centro de un botón de este grupo y el siguiente, medida de cómo quedaron puestos a mano en el Editor (SiguienteNivelBoton a SeleccionarNivel: 61; SeleccionarNivel a Exit: 63 — el promedio es este número).")]
    [SerializeField] private float bottomButtonStackRowPitch = 62f;

    private void Awake()
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        GameObject menuPanelObj = canvasObj != null ? FindInactive(canvasObj.transform, menuPanelName) : null;
        if (menuPanelObj == null) return;

        menuPanel = menuPanelObj;

        // Esta escena no tiene una pantalla de inicio separada. La opción se
        // agrega al menú ya existente antes de aplicar estilos y apilar la fila.
        ProjectCreditsMenu.EnsureMenuButton(menuPanelObj);

        // Ver `ForceReadableText`: el negro de la escena no se lee sobre el gris
        // del panel, y menos todavía con el filtro de tele encima.
        ForceReadableText(menuPanelObj);

        StylePanelBackground(menuPanelObj);
        StyleTitle(menuPanelObj);
        StyleButtons(menuPanelObj);
        ReflowBottomButtonStack(menuPanelObj);
        ProjectReviewsMenu.AttachMenuButton(menuPanelObj);
        StyleStats(menuPanelObj);

        StyleBuyRespawnButton(menuPanelObj);

        Transform cause = menuPanelObj.transform.Find(statsName + "/" + causeRowName);
        if (cause == null && statsRect != null) cause = statsRect.Find(causeRowName);
        if (cause != null)
        {
            causeRow = cause.gameObject;
            causeImage = cause.GetComponentInChildren<Image>(true);

            NormalizeCauseRow(cause);
        }

        // Va DESPUÉS de todo lo de arriba a propósito: clona "Rondas
        // sobrevividas" (StyleStats ya lo dejó con el texto en blanco) y
        // renombra dos etiquetas que cambiaron de sentido — todo esto tiene
        // que pasar con las filas ya en su estado final.
        RelabelStatRow(menuPanelObj, enemiesRowName, enemiesLabel);
        RelabelStatRow(menuPanelObj, timeRowName, timeLabel);
        AddMaxRoundRow(menuPanelObj);

        // Cada valor ("Text", el hijo de cada fila que escribe GameOverStats
        // o este mismo script) traía de la escena un offset Y propio y
        // distinto (pensado para cuando cada fila ocupaba un alto enorme,
        // antes del VerticalLayoutGroup de SetupStatsLayout) y alineación
        // ARRIBA-derecha en vez de MEDIO-derecha. Con las filas ahora
        // comprimidas a `statsRowHeight` (18px), esos offsets viejos
        // mandaban el número bien afuera de su fila — eso era el "números
        // desalineados hacia arriba, chocando con la fila de abajo" que se
        // reportó, y de paso inflaba la medición de `FitStatsBackdrop`
        // (contaba esos números fuera de lugar) lo suficiente como para
        // tapar "Continuar". Se normalizan TODAS acá, a mano, con un
        // esquema explícito — ninguna hereda nada de la escena.
        NormalizeStatValue(menuPanelObj, coinsRowName, coinsValueRightInset + statsCoinIconSize + 4f);
        NormalizeStatValue(menuPanelObj, roundsRowName, coinsValueRightInset);
        NormalizeStatValue(menuPanelObj, enemiesRowName, coinsValueRightInset);
        NormalizeStatValue(menuPanelObj, timeRowName, coinsValueRightInset);
        NormalizeStatValue(menuPanelObj, "RondaMaxima", coinsValueRightInset);

        // Va DESPUÉS de normalizar: la moneda se mide contra dónde el valor
        // YA quedó anclado (borde derecho fijo), no al revés.
        AddCoinIconToStats(menuPanelObj);

        // El panel arranca INACTIVO (el menú recién se abre con pausa), y
        // todo lo de arriba se armó mientras estaba así — mismo motivo que
        // `ShopRowListBuilder.ForceRebuildLayout`: sin esto, el primer
        // frame real en que se ve el menú podía quedar con el layout a
        // medio calcular.
        if (statsRect != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(statsRect);
        }

        // La pestaña de Facebook se agrega al final para que quede por encima
        // del fondo y fuera del borde del panel, sin entrar al reflow de botones.
        ProjectCreditsMenu.EnsureFacebookButton(menuPanelObj);
        ProjectCreditsMenu.EnsureTikTokButton(menuPanelObj);
        ProjectCreditsMenu.EnsureYouTubeButton(menuPanelObj);
    }

    /// <summary>Contenedor cuadrado con borde liso (nada de esquinas
    /// redondeadas, que es lo que no gustó) y centrado de verdad en
    /// pantalla.
    ///
    /// Lo de centrarlo: en la escena el panel venía estirado a TODO el
    /// Canvas (anclas 0,0–1,1) con `sizeDelta` (-776, -45.7), o sea alto casi
    /// completo, y encima corrido 22.8 hacia arriba — por eso quedaba pegado
    /// al borde de arriba y con un hueco abajo. Ahora es una caja de tamaño
    /// fijo anclada al centro. Es seguro cambiarle el tamaño porque TODOS
    /// sus hijos están anclados al centro (0.5, 0.5), así que se reacomodan
    /// solos con el panel.</summary>
    /// <summary>Pasa a BLANCO cualquier texto oscuro del menú.
    ///
    /// POR QUE HIZO FALTA. Los textos del panel venían en negro desde la
    /// escena, apoyados sobre el gris del fondo. Ya era poco contraste, y con
    /// el efecto de tele vieja aplicado también al HUD (ver `CRTEffect`, que
    /// baja todo a un solo tono) dejó de leerse directamente: negro sobre gris,
    /// pasados los dos por el mismo filtro, quedan a un paso uno del otro.
    ///
    /// SE CAMBIAN SOLO LOS OSCUROS, y eso es a propósito. En el panel también
    /// hay textos con color propio —el dorado del costo, los acentos— que
    /// significan algo; blanquearlos todos borraría esa información. La regla
    /// es por LUMINANCIA percibida, no por "es negro": un gris oscuro tiene el
    /// mismo problema que el negro y hay que arreglarlo igual, mientras que el
    /// dorado ya se lee bien y se deja en paz.
    ///
    /// Se hace por código y no editando la escena porque un color de la escena
    /// no llega al juego hasta que alguien la recarga, y además esto vale para
    /// cualquier texto que se le agregue al panel de ahora en más.</summary>
    private static void ForceReadableText(GameObject menuPanelObj)
    {
        Text[] texts = menuPanelObj.GetComponentsInChildren<Text>(true);

        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] == null) continue;

            Color c = texts[i].color;

            // Rec. 601, igual que el fósforo del CRT: el ojo ve el verde mucho
            // más que el azul, así que promediar los tres por igual daría por
            // "claro" un azul que en pantalla se ve oscuro.
            float luminance = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            if (luminance > DarkTextLuminance) continue;

            texts[i].color = new Color(1f, 1f, 1f, c.a);
        }
    }

    /// <summary>Por debajo de esto, un texto se considera demasiado oscuro para
    /// el fondo gris del panel. Ver `ForceReadableText`.</summary>
    private const float DarkTextLuminance = 0.45f;

    /// <summary>Cómo se llama, en la escena, el hijo de cada fila de stats que
    /// lleva el NÚMERO. Es el mismo nombre que ya buscan `GameOverStats` desde
    /// el Inspector y `NormalizeStatValue` acá abajo.</summary>
    private const string StatValueName = "Text";

    private void StylePanelBackground(GameObject menuPanelObj)
    {
        panelRect = menuPanelObj.transform as RectTransform;
        if (panelRect != null)
        {
            panelRect.anchorMin = new Vector2(0.5f, 0.5f);
            panelRect.anchorMax = new Vector2(0.5f, 0.5f);
            panelRect.pivot = new Vector2(0.5f, 0.5f);
            panelRect.anchoredPosition = Vector2.zero;
            ApplyPanelSize();
        }

        Image panelBg = menuPanelObj.GetComponent<Image>();
        if (panelBg == null) return;

        // El Image del panel pasa a ser el BORDE (un rectángulo liso: sin
        // sprite, Unity dibuja un cuadrado parejo) y el relleno va en un
        // hijo metido hacia adentro. Dos rectángulos cuadrados, borde
        // perfectamente recto.
        panelBg.sprite = null;
        panelBg.type = Image.Type.Simple;
        panelBg.color = panelBorderColor;

        Transform existing = menuPanelObj.transform.Find(FillName);
        if (existing != null) return;

        GameObject fill = new GameObject(FillName, typeof(RectTransform));
        fill.transform.SetParent(menuPanelObj.transform, false);
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(panelBorderThickness, panelBorderThickness);
        fillRect.offsetMax = new Vector2(-panelBorderThickness, -panelBorderThickness);

        Image fillImg = fill.AddComponent<Image>();
        fillImg.color = panelBackgroundColor;
        fillImg.raycastTarget = false;

        // Primero de todo, así queda detrás del título, los stats y los
        // botones (que ya eran hijos de antes).
        fill.transform.SetAsFirstSibling();
    }

    private const string FillName = "PanelFill";

    /// <summary>El botón de "COMPRAR RONDA N" ya traía de la escena un
    /// candado (el hijo "Image", que `Shop.UpdateRetryButtons` prende y
    /// apaga según si la ronda se puede comprar) y un texto de precio
    /// ("Cost Text (1)"), pero el candado estaba SIN sprite —por eso era el
    /// único botón del menú sin ícono— y el precio no seguía el estilo de
    /// la tienda.
    ///
    /// Acá se le pone al candado el dibujo de `PadlockSpriteFactory` y se
    /// reacomoda el precio al final del botón, con el mismo tratamiento que
    /// las filas de la tienda: número en dorado y negrita, con una monedita
    /// pegada a la derecha. No se toca nada de la lógica: quién se ve y
    /// cuándo lo sigue decidiendo `Shop`.</summary>
    private void StyleBuyRespawnButton(GameObject menuPanelObj)
    {
        Transform button = menuPanelObj.transform.Find(buyRespawnButtonName);
        if (button == null) return;

        buyRespawnButton = button.GetComponent<Button>();
        buyRespawnBorder = button.GetComponent<Image>();
        // El color que `StyleButtons` le acaba de pintar es el de "bloqueado"
        // — se guarda tal cual para poder volver a él cuando se cierra la
        // ventana de "se puede comprar" (no se hardcodea de nuevo acá, así
        // nunca se puede desincronizar del array `buttons`).
        if (buyRespawnBorder != null) buyRespawnLockedBorderColor = buyRespawnBorder.color;

        Transform lockIcon = button.Find(buyRespawnLockIconName);
        if (lockIcon != null)
        {
            buyRespawnLockIcon = lockIcon.GetComponent<Image>();
            if (buyRespawnLockIcon != null)
            {
                buyRespawnLockIcon.sprite = PadlockSpriteFactory.BuildLocked(lockColor);
                buyRespawnLockIcon.color = Color.white;
                buyRespawnLockIcon.raycastTarget = false;

                // Misma posición y tamaño que los íconos generados del
                // resto de los botones (ver AddButtonIcon).
                RectTransform lockRect = lockIcon as RectTransform;
                if (lockRect != null)
                {
                    lockRect.anchorMin = new Vector2(0f, 0.5f);
                    lockRect.anchorMax = new Vector2(0f, 0.5f);
                    lockRect.pivot = new Vector2(0f, 0.5f);
                    lockRect.anchoredPosition = new Vector2(14f, 0f);
                    lockRect.sizeDelta = new Vector2(22f, 22f);
                }

                // El check va en la MISMA posición/tamaño que el candado —
                // se turnan prendido/apagado en Update según
                // `buyRespawnButton.interactable`, nunca los dos a la vez.
                GameObject checkObj = new GameObject("GeneratedCheckIcon", typeof(RectTransform));
                checkObj.transform.SetParent(button, false);
                RectTransform checkRect = checkObj.GetComponent<RectTransform>();
                if (lockRect != null)
                {
                    checkRect.anchorMin = lockRect.anchorMin;
                    checkRect.anchorMax = lockRect.anchorMax;
                    checkRect.pivot = lockRect.pivot;
                    checkRect.anchoredPosition = lockRect.anchoredPosition;
                    checkRect.sizeDelta = lockRect.sizeDelta;
                }

                buyRespawnCheckIcon = checkObj.AddComponent<Image>();
                buyRespawnCheckIcon.sprite = QuickShopIconFactory.Check(22, checkColor);
                buyRespawnCheckIcon.raycastTarget = false;
                buyRespawnCheckIcon.enabled = false;
            }
        }

        Transform cost = button.Find(buyRespawnCostName);
        if (cost == null) return;

        buyRespawnCost = cost.GetComponent<Text>();
        if (buyRespawnCost == null) return;

        // A diferencia de las filas de la tienda, acá NO va monedita al lado
        // del precio: este botón ya tiene su propia etiqueta larga
        // ("COMPRAR RONDA 10") y el precio arranca donde termina ella, así
        // que cada píxel de más era un choque entre los dos. Sin moneda, el
        // número puede irse hasta el borde derecho y achicarse, que es lo
        // único que hace falta para que se entienda.
        buyRespawnCost.alignment = TextAnchor.MiddleRight;
        buyRespawnCost.color = costColor;
        buyRespawnCost.fontStyle = FontStyle.Bold;
        buyRespawnCost.fontSize = costFontSize;
        buyRespawnCost.horizontalOverflow = HorizontalWrapMode.Overflow;
        buyRespawnCost.raycastTarget = false;

        RectTransform costRect = cost as RectTransform;
        if (costRect != null)
        {
            costRect.anchorMin = new Vector2(1f, 0.5f);
            costRect.anchorMax = new Vector2(1f, 0.5f);
            costRect.pivot = new Vector2(1f, 0.5f);
            costRect.anchoredPosition = new Vector2(-costRightInset, 0f);
            costRect.sizeDelta = new Vector2(costReservedWidth, 24f);
        }

        FitBuyRespawnLabel(button);
    }

    /// <summary>La etiqueta del botón venía centrada sobre TODO el ancho, o
    /// sea que al crecer ("COMPRAR RONDA 10") se metía derecho abajo del
    /// precio y se leían los dos encimados. Acá se la encierra en la franja
    /// que queda libre de verdad —después del candado y antes del precio— y
    /// se la deja achicarse sola si hace falta, así no hay largo de texto ni
    /// precio que puedan volver a pisarse.</summary>
    private void FitBuyRespawnLabel(Transform button)
    {
        Transform label = button.Find(buyRespawnLabelName);
        if (label == null) return;

        RectTransform labelRect = label as RectTransform;
        if (labelRect != null)
        {
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.offsetMin = new Vector2(buyRespawnLabelLeftInset, 0f);
            labelRect.offsetMax = new Vector2(-(costRightInset + costReservedWidth), 0f);
        }

        Text labelText = label.GetComponent<Text>();
        if (labelText == null) return;

        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.horizontalOverflow = HorizontalWrapMode.Wrap;
        labelText.verticalOverflow = VerticalWrapMode.Truncate;
        labelText.resizeTextForBestFit = true;
        labelText.resizeTextMinSize = buyRespawnLabelMinFontSize;
        labelText.resizeTextMaxSize = labelText.fontSize;
    }

    private const string TitleBarName = "TitleBar";
    private const string BackdropName = "StatsBackdrop";

    private RectTransform panelRect;
    private Vector2Int lastScreenSize;
    private GameObject menuPanel;
    private RectTransform statsRect;
    private RectTransform statsBackdrop;
    private GameObject causeRow;
    private Image causeImage;
    private Image causeVictimImage;
    private Text titleTextComponent;
    private string defaultTitle;
    private Color defaultTitleColor;
    private Text buyRespawnCost;
    private Button buyRespawnButton;
    private Image buyRespawnBorder;
    private Color buyRespawnLockedBorderColor;
    private Image buyRespawnLockIcon;
    private Image buyRespawnCheckIcon;

    private Text maxRoundValueText;

    /// <summary>El tamaño fijo del panel, pero sin pasarse nunca de la
    /// pantalla. Hace falta acotarlo porque el Canvas de esta escena está en
    /// Constant Pixel Size, o sea que una unidad de UI es un píxel de
    /// pantalla de verdad: con la ventana del Editor en ~566 de alto, un
    /// panel de 560 fijo quedaría al ras o directamente cortado. Antes esto
    /// no pasaba porque el panel estaba estirado al Canvas (se adaptaba
    /// solo) — al pasarlo a tamaño fijo para poder centrarlo, hay que
    /// reponer esa adaptación a mano.</summary>
    // ====================== EL RECORTE DE AFUERA ======================
    //
    // Un alto extra que se le resta al panel y que decide otro (hoy
    // `MenuShopButtonGate`, cuando esconde el botón de Tienda porque el
    // cristal está roto).
    //
    // PASA POR ACÁ Y NO SE ESCRIBE DIRECTO EN EL `RectTransform`, y es
    // obligatorio: este componente le reescribe el tamaño al panel cada vez
    // que cambia la resolución (ver el `Update` de más abajo). Cualquiera que
    // toque `sizeDelta` por su cuenta ve cómo su cambio desaparece la próxima
    // vez que el jugador agranda la ventana.
    private float extraShrink;
    private Vector2 panelBaseAnchored;
    private bool panelBaseCaptured;

    /// <summary>Cuánto achicar el panel de más, en puntos. Cero lo deja como
    /// estaba.</summary>
    public void SetExtraShrink(float amount)
    {
        amount = Mathf.Max(0f, amount);
        if (Mathf.Approximately(amount, extraShrink)) return;

        extraShrink = amount;
        ApplyPanelSize();
    }

    private void ApplyPanelSize()
    {
        if (panelRect == null) return;

        if (!panelBaseCaptured)
        {
            // Se guarda DESPUÉS de `ReflowBottomButtonStack`, que ya pudo
            // haberlo movido: lo que vale como origen es dónde quedó, no
            // dónde estaba en el Editor.
            panelBaseAnchored = panelRect.anchoredPosition;
            panelBaseCaptured = true;
        }

        lastScreenSize = new Vector2Int(Screen.width, Screen.height);

        Vector2 pantalla = ScreenInCanvasUnits();
        panelRect.sizeDelta = new Vector2(
            Mathf.Min(panelSize.x, pantalla.x - panelScreenMargin * 2f),
            Mathf.Min(panelSize.y - extraShrink, pantalla.y - panelScreenMargin * 2f));

        // El panel está centrado, así que para que el recorte salga SOLO de
        // abajo hay que subir su centro la mitad de lo que se achicó — si no,
        // se come lo mismo de arriba, donde están el título y las
        // estadísticas. Es el mismo criterio de `ReflowBottomButtonStack`.
        panelRect.anchoredPosition = panelBaseAnchored + Vector2.up * (extraShrink * 0.5f);
    }

    /// <summary>La pantalla medida en las unidades en las que estan escritos
    /// los tamaños de este panel.
    ///
    /// NO SON PIXELES. Acá se comparaba `panelSize` contra `Screen.width`
    /// directo, y eso solo da lo mismo mientras el `CanvasScaler` esté en
    /// `ConstantPixelSize`. En celular NO lo está: escala contra 1280x720
    /// (ver `MobileTouchHud`), así que en un teléfono de 2400x1080 la pantalla
    /// mide 1280x720 unidades y no 2400x1080 — comparar contra los píxeles
    /// crudos deja el recorte dormido y el panel se sale por abajo.</summary>
    private Vector2 ScreenInCanvasUnits()
    {
        Canvas canvas = panelRect != null
            ? panelRect.GetComponentInParent<Canvas>()
            : null;

        float scale = canvas != null ? canvas.scaleFactor : 1f;
        if (scale <= 0.0001f) scale = 1f;

        return new Vector2(Screen.width / scale, Screen.height / scale);
    }

    private void Update()
    {
        if (panelRect == null) return;

        // Solo mientras el menú está a la vista: si está cerrado no hay nada
        // que medir y los rects ni siquiera son confiables.
        if (menuPanel == null || !menuPanel.activeInHierarchy)
        {
            if (Screen.width != lastScreenSize.x || Screen.height != lastScreenSize.y) ApplyPanelSize();
            return;
        }

        // ANTES de medir: `FitToContent` ajusta el contenedor a donde
        // quedaron los hijos, asi que primero hay que acomodarlos.
        ApplyInputLayout();

        UpdateCauseRowVisibility();
        UpdateBuyRespawnButtonState();

        if (maxRoundValueText != null) maxRoundValueText.text = PlayerProgress.FurthestClearedRound.ToString();

        FitToContent();
    }

    /// <summary>Solo decide candado-vs-check y el brillo del borde, leyendo
    /// `Button.interactable`, que YA es la fuente de verdad de "se puede
    /// comprar" que pone `Shop` todos los frames. (El precio se muestra
    /// siempre, y desde que se le sacó la monedita de al lado no hay nada
    /// más que prender o apagar acá.)</summary>
    private void UpdateBuyRespawnButtonState()
    {
        if (buyRespawnButton == null) return;

        bool unlocked = buyRespawnButton.interactable;

        if (buyRespawnLockIcon != null && buyRespawnLockIcon.enabled == unlocked) buyRespawnLockIcon.enabled = !unlocked;
        if (buyRespawnCheckIcon != null && buyRespawnCheckIcon.enabled != unlocked) buyRespawnCheckIcon.enabled = unlocked;

        if (buyRespawnBorder == null) return;

        if (unlocked)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * unlockedGlowSpeed);
            buyRespawnBorder.color = Color.Lerp(unlockedGlowLow, unlockedGlowHigh, pulse);
        }
        else if (buyRespawnBorder.color != buyRespawnLockedBorderColor)
        {
            buyRespawnBorder.color = buyRespawnLockedBorderColor;
        }
    }

    /// <summary>Cambia el encabezado del panel.
    ///
    /// POR QUÉ ACÁ Y NO UN CARTEL APARTE. El primer intento fue un "GAME OVER"
    /// propio, dibujado encima del panel — y quedó mal por la razón que se ve
    /// apenas aparece: el panel YA tenía un encabezado, así que había dos
    /// títulos pisándose y el de arriba tapaba las filas de abajo.
    ///
    /// Este panel es el resumen de la partida y ya sabe cuándo es un game over
    /// (es lo que decide si la fila de "Cómo perdiste" se muestra). Así que el
    /// game over no necesita interfaz nueva: necesita que la que ya existe diga
    /// otra cosa.</summary>
    public void SetHeader(string text, Color color)
    {
        if (titleTextComponent == null) return;
        if (string.IsNullOrEmpty(text))
        {
            ResetHeader();
            return;
        }

        titleTextComponent.text = GameLanguage.Translate(text);
        titleTextComponent.color = color;
    }

    /// <summary>Devuelve el encabezado a como venía de la escena ("MENU").</summary>
    public void ResetHeader()
    {
        if (titleTextComponent == null) return;

        titleTextComponent.text = GameLanguage.Translate(defaultTitle);
        titleTextComponent.color = defaultTitleColor;
    }

    /// <summary>Los dos íconos de "Cómo perdiste": quién pegó y, cuando la
    /// partida terminó porque reventaron un Centro de Energía, también el
    /// Centro que cayó.
    ///
    /// LOS DOS JUNTOS SON LA EXPLICACIÓN. Con uno solo, la muerte por Centro
    /// mostraba un goblin y se leía "me mató ese goblin" — cuando el jugador
    /// podía estar en la otra punta del mapa sin un rasguño. Es la única muerte
    /// del juego que no se puede deducir mirando. Puestos en orden, primero el
    /// goblin y después el Centro, la fila cuenta "este goblin tiró este
    /// Centro" sin una sola palabra, que es como el resto del juego explica las
    /// cosas.</summary>
    public void SetCauseIcons(Sprite killer, Sprite victim)
    {
        if (causeImage != null)
        {
            causeImage.sprite = killer;
            causeImage.enabled = killer != null;
        }

        if (causeVictimImage != null)
        {
            causeVictimImage.sprite = victim;
            causeVictimImage.enabled = victim != null;
        }

        LayoutCauseIcons(victim != null);
    }

    /// <summary>Pone los íconos contra el borde derecho de la fila, con el
    /// mismo margen que los números de las otras filas.
    ///
    /// La fila traía de la escena una posición absoluta medida a mano, igual
    /// que los números de las otras filas antes de `NormalizeStatValue`, y con
    /// el mismo problema: se midió cuando cada fila era mucho más alta, así que
    /// el ícono quedaba fuera de su fila y empujaba a la de abajo.</summary>
    private void NormalizeCauseRow(Transform row)
    {
        Text label = row.GetComponent<Text>();
        if (label != null) label.alignment = TextAnchor.MiddleLeft;

        if (causeImage == null) return;

        causeImage.preserveAspect = true;
        causeImage.raycastTarget = false;

        causeVictimImage = BuildCauseVictimIcon(row);

        LayoutCauseIcons(false);
    }

    private Image BuildCauseVictimIcon(Transform row)
    {
        const string name = "IconoVictima";

        Transform existing = row.Find(name);
        if (existing != null) return existing.GetComponent<Image>();

        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(row, false);

        Image image = obj.AddComponent<Image>();
        image.preserveAspect = true;
        image.raycastTarget = false;
        image.enabled = false;

        return image;
    }

    /// <summary>Acomoda uno o dos íconos pegados a la derecha.
    ///
    /// Cuando hay dos, el de quien PEGÓ va a la izquierda y el de quien CAYÓ a
    /// la derecha: se lee en el mismo orden en que se lee la frase. Cuando hay
    /// uno solo, ocupa el lugar de la derecha, así la fila se ve igual que
    /// cualquier otra del resumen.</summary>
    private void LayoutCauseIcons(bool hasVictim)
    {
        float step = causeIconSize + causeIconGap;

        if (causeImage != null)
        {
            PinCauseIcon(causeImage.rectTransform, hasVictim ? coinsValueRightInset + step : coinsValueRightInset);
        }

        if (causeVictimImage != null) PinCauseIcon(causeVictimImage.rectTransform, coinsValueRightInset);
    }

    private void PinCauseIcon(RectTransform rect, float rightInset)
    {
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(causeIconSize, causeIconSize);
        rect.anchoredPosition = new Vector2(-rightInset, 0f);
    }

    /// <summary>"Cómo perdiste" solo tiene sentido en el game over. En una
    /// pausa normal no hay causa de muerte que mostrar, y la fila quedaba
    /// ahí ocupando lugar con la etiqueta vacía.
    ///
    /// La señal la da `GameOverStats`: en `RefreshLive` (pausa) deja el
    /// sprite de la causa en null, y en `RefreshDeathSnapshot` (game over)
    /// le pone el del enemigo que te mató. Así que no hace falta ningún
    /// estado nuevo ni tocar `GameOverStats`.</summary>
    private void UpdateCauseRowVisibility()
    {
        if (causeRow == null) return;

        bool show = (causeImage != null && causeImage.sprite != null)
            || (causeVictimImage != null && causeVictimImage.sprite != null);
        if (causeRow.activeSelf == show) return;

        causeRow.SetActive(show);

        // El VerticalLayoutGroup de `SetupStatsLayout` reapila solo todo lo
        // que quedó debajo (típicamente "Ronda Máxima") apenas esto cambia
        // — pero recién en el próximo layout pass. Se fuerza ACÁ, antes de
        // que `FitStatsBackdrop`/`FitToContent` midan este mismo frame, para
        // no medir una posición de un frame atrás.
        if (statsRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(statsRect);
    }

    /// <summary>Encoge/agranda el contenedor para que abrace a lo que de
    /// verdad está visible adentro, en vez de dejar el hueco raro de abajo.
    /// Al aparecer la fila de "cómo perdiste" se agranda solo lo justo.
    ///
    /// Dos detalles que importan:
    /// - El zócalo del título y el relleno del panel se EXCLUYEN del cálculo.
    ///   El zócalo se estira al ancho del panel, así que medirlo para después
    ///   dimensionar el panel sería un bucle que lo agranda cada frame.
    /// - Del bloque de stats se mide su fondo (que ya abraza a las filas
    ///   visibles) y no el "GameOverPanel", cuyo rect es de tamaño fijo y no
    ///   se encogería nunca.</summary>
    private void FitToContent()
    {
        FitStatsBackdrop();

        bool any = false;
        float minX = 0f, maxX = 0f, minY = 0f, maxY = 0f;

        foreach (Transform child in panelRect)
        {
            if (!child.gameObject.activeSelf) continue;
            if (child.name == FillName || child.name == TitleBarName) continue;

            RectTransform rect = child as RectTransform;
            if (rect == null) continue;

            // Del bloque de stats se mide el fondo recién ajustado.
            if (statsRect != null && rect == statsRect)
            {
                if (statsBackdrop == null) continue;
                rect = statsBackdrop;
            }

            Accumulate(rect, ref any, ref minX, ref maxX, ref minY, ref maxY);
        }

        if (!any) return;

        Vector2 wanted = new Vector2(
            (maxX - minX) + contentPadding.x * 2f,
            (maxY - minY) + contentPadding.y * 2f);
        Vector2 pantalla = ScreenInCanvasUnits();
        wanted = new Vector2(
            Mathf.Min(wanted.x, pantalla.x - panelScreenMargin * 2f),
            Mathf.Min(wanted.y, pantalla.y - panelScreenMargin * 2f));

        // El contenido no está centrado respecto del panel (el título está
        // más arriba de lo que baja el último botón), así que además de
        // redimensionar hay que correr el panel para que lo que se ve quede
        // centrado en pantalla. Es estable: los hijos están anclados al
        // centro, así que su posición relativa no depende ni del tamaño ni
        // de la posición del panel, y esto converge en un solo paso.
        Vector2 contentCenter = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);

        if ((panelRect.sizeDelta - wanted).sqrMagnitude > 0.25f) panelRect.sizeDelta = wanted;
        if ((panelRect.anchoredPosition + contentCenter).sqrMagnitude > 0.25f) panelRect.anchoredPosition = -contentCenter;

        lastScreenSize = new Vector2Int(Screen.width, Screen.height);
    }

    private void FitStatsBackdrop()
    {
        if (statsRect == null || statsBackdrop == null) return;

        bool any = false;
        float minX = 0f, maxX = 0f, minY = 0f, maxY = 0f;

        foreach (Transform child in statsRect)
        {
            if (!child.gameObject.activeSelf) continue;
            if (child.name == BackdropName) continue;

            RectTransform rect = child as RectTransform;
            if (rect == null) continue;

            AccumulateIn(statsRect, rect, ref any, ref minX, ref maxX, ref minY, ref maxY);
        }

        if (!any) return;

        statsBackdrop.sizeDelta = new Vector2(
            (maxX - minX) + statsPadding.x * 2f,
            (maxY - minY) + statsPadding.y * 2f);
        statsBackdrop.anchoredPosition = new Vector2((minX + maxX) * 0.5f, (minY + maxY) * 0.5f);
    }

    private void Accumulate(RectTransform rect, ref bool any, ref float minX, ref float maxX, ref float minY, ref float maxY)
    {
        AccumulateIn(panelRect, rect, ref any, ref minX, ref maxX, ref minY, ref maxY);
    }

    /// <summary>Suma las 4 esquinas de "rect" a la caja envolvente, medidas
    /// en el espacio local de "space". Se usan las esquinas en el mundo en
    /// vez de anchoredPosition/sizeDelta para no tener que asumir nada sobre
    /// cómo está anclado cada hijo (los de la escena son de hace rato y no
    /// todos siguen el mismo criterio).</summary>
    private static readonly Vector3[] cornerBuffer = new Vector3[4];

    private static void AccumulateIn(RectTransform space, RectTransform rect, ref bool any, ref float minX, ref float maxX, ref float minY, ref float maxY)
    {
        rect.GetWorldCorners(cornerBuffer);

        for (int i = 0; i < 4; i++)
        {
            Vector3 local = space.InverseTransformPoint(cornerBuffer[i]);

            if (!any)
            {
                minX = maxX = local.x;
                minY = maxY = local.y;
                any = true;
                continue;
            }

            if (local.x < minX) minX = local.x;
            if (local.x > maxX) maxX = local.x;
            if (local.y < minY) minY = local.y;
            if (local.y > maxY) maxY = local.y;
        }
    }

    /// <summary>"SettingsText" es solo texto (el nombre quedó de alguna
    /// versión vieja) — le pone un zócalo dorado DETRÁS, mismo lenguaje
    /// visual que las cabeceras de sección de `ShopPanelUI`.</summary>
    private void StyleTitle(GameObject menuPanelObj)
    {
        Transform title = menuPanelObj.transform.Find(titleName);
        if (title == null) return;

        RectTransform titleRect = title as RectTransform;
        if (titleRect == null) return;

        // Se guarda cómo venía para poder volver a dejarlo así: el mismo
        // encabezado dice "MENU" en una pausa y "GAME OVER" cuando perdiste
        // (ver SetHeader), y abrir el menú estando vivo tiene que devolverlo.
        titleTextComponent = title.GetComponent<Text>();
        if (titleTextComponent != null)
        {
            defaultTitle = titleTextComponent.text;
            defaultTitleColor = titleTextComponent.color;
        }

        // Ancho completo (con un inset chico), no un cuadro fijo alrededor
        // del texto — un tamaño fijo se salía de los bordes del panel en
        // paneles angostos. Estirado así, nunca puede desbordar.
        GameObject bar = new GameObject(TitleBarName, typeof(RectTransform));
        bar.transform.SetParent(menuPanelObj.transform, false);
        RectTransform barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, titleRect.anchorMin.y);
        barRect.anchorMax = new Vector2(1f, titleRect.anchorMax.y);
        barRect.pivot = new Vector2(0.5f, titleRect.pivot.y);
        barRect.anchoredPosition = new Vector2(0f, titleRect.anchoredPosition.y);
        barRect.sizeDelta = new Vector2(-16f, titleRect.sizeDelta.y + 10f);

        Image barImg = bar.AddComponent<Image>();
        barImg.color = titleBarColor;
        barImg.raycastTarget = false;

        // Justo detrás del título, pero encima del fondo del panel.
        bar.transform.SetSiblingIndex(title.GetSiblingIndex());
    }

    private void StyleButtons(GameObject menuPanelObj)
    {
        foreach (ButtonStyle entry in buttons)
        {
            Transform buttonTransform = menuPanelObj.transform.Find(entry.objectName);
            if (buttonTransform == null) continue;

            Button button = buttonTransform.GetComponent<Button>();
            if (button == null || !(button.targetGraphic is Image img)) continue;

            img.sprite = UIPanelFactory.RoundedWhite();
            img.type = Image.Type.Sliced;
            img.color = entry.color;

            if (!entry.hasOwnIcon)
            {
                AddButtonIcon(buttonTransform, entry.objectName);
            }
        }
    }

    private void AddButtonIcon(Transform buttonTransform, string objectName)
    {
        Sprite icon;
        switch (objectName)
        {
            case "Continuar": icon = QuickShopIconFactory.Play(22, Color.white); break;
            case "SiguienteNivelBoton": icon = QuickShopIconFactory.Bag(22, new Color(0.95f, 0.85f, 0.5f)); break;
            case "Exit": icon = QuickShopIconFactory.Close(22, Color.white); break;
            default: icon = null; break;
        }
        if (icon == null) return;

        GameObject iconObj = new GameObject("GeneratedIcon", typeof(RectTransform));
        iconObj.transform.SetParent(buttonTransform, false);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = new Vector2(14f, 0f);
        iconRect.sizeDelta = new Vector2(22f, 22f);

        Image iconImg = iconObj.AddComponent<Image>();
        iconImg.sprite = icon;
        iconImg.raycastTarget = false;
    }

    /// <summary>Reacomoda el grupo de botones de ABAJO DEL TODO
    /// (`bottomButtonStackOrder`, nivel/Créditos/Exit) para que no
    /// quede un hueco vacío si falta alguno, y achica el panel esa misma
    /// cantidad para no dejar un margen de sobra abajo.
    ///
    /// Nace de un pedido puntual: el usuario sacó "SeleccionarNivel" de la
    /// escena (un botón mal nombrado de una función vieja — en realidad
    /// llamaba a lo mismo que "Exit", `Shop.ExitGame()`) y pidió reajustar el
    /// tamaño del menú para que no quedara ese hueco. En vez de mover a mano
    /// la posición de "Exit" y recalcular el alto del panel a ojo (exactamente
    /// el error que el propio comentario de `SetupStatsLayout` ya describe
    /// para las filas de stats: "agregar/esconder una fila significaba
    /// RECALCULAR a mano la posición de todas las de abajo"), esto reacomoda
    /// SOLO a partir de qué nombres de `bottomButtonStackOrder` existen de
    /// verdad en la escena — así que si el día de mañana se agrega o se saca
    /// otro botón de este mismo grupo, no hay que tocar ni una línea más acá.
    ///
    /// Solo toca esta fila de abajo (no el bloque de arriba — título, stats,
    /// Continuar, Respawn/Reset) a propósito: ese bloque de arriba ya tiene su
    /// propia lógica de layout/visibilidad (`SetupStatsLayout`,
    /// `UpdateBuyRespawnButtonState`) ya probada, y no hacía falta tocarla
    /// para este pedido.</summary>
    private void ReflowBottomButtonStack(GameObject menuPanelObj)
    {
        if (bottomButtonStackOrder == null || bottomButtonStackOrder.Length == 0) return;

        List<RectTransform> present = new List<RectTransform>();
        foreach (string name in bottomButtonStackOrder)
        {
            Transform found = menuPanelObj.transform.Find(name);
            if (found is RectTransform rect) present.Add(rect);
        }

        if (present.Count == 0) return;

        // El primero que exista marca el Y de arranque — así la posición de
        // ARRIBA de este grupo se sigue editando a mano en el Editor (sobre
        // el PRIMER botón que haya) sin que este método la pise.
        float startY = present[0].anchoredPosition.y;
        for (int i = 0; i < present.Count; i++)
        {
            Vector2 pos = present[i].anchoredPosition;
            pos.y = startY - i * bottomButtonStackRowPitch;
            present[i].anchoredPosition = pos;
        }

        int missingCount = bottomButtonStackOrder.Length - present.Count;
        if (missingCount <= 0 || panelRect == null) return;

        // El panel está centrado (pivot 0.5,0.5) — si solo se achica
        // panelSize.y, el recuadro se come lo mismo de arriba que de abajo, y
        // arriba hay título/stats que NO se movieron (no hace falta: nada de
        // ese bloque dependía del botón que se sacó). Para que el recorte
        // salga SOLO de abajo, el alto se achica Y el centro del panel sube
        // la mitad de lo que se achicó — así el borde de ARRIBA queda clavado
        // donde estaba y todo el ajuste se nota únicamente en el margen de
        // abajo, que es justo el hueco que había que cerrar.
        float shrink = missingCount * bottomButtonStackRowPitch;
        panelSize.y -= shrink;
        ApplyPanelSize();

        Vector2 anchored = panelRect.anchoredPosition;
        anchored.y += shrink * 0.5f;
        panelRect.anchoredPosition = anchored;
    }

    /// <summary>Un recuadro redondeado DETRÁS de todo "GameOverPanel" (sin
    /// tocar ninguna fila/Text suya) para que el resumen de la partida se
    /// lea como un grupo propio en vez de texto suelto, y un
    /// `VerticalLayoutGroup` de verdad para apilar las filas.
    ///
    /// Esto ÚLTIMO es un cambio de diseño respecto de lo que había antes:
    /// cada fila traía su propia posición Y puesta a mano en el Editor, y
    /// agregar/esconder una fila significaba RECALCULAR a mano la posición
    /// de todas las de abajo — exactamente lo que salió mal al agregar
    /// "Ronda Máxima" (quedó superpuesta con otra fila y con un hueco donde
    /// debía ir). Con un layout de verdad, Unity apila SOLO las filas
    /// activas, sin huecos ni superposición, sin importar cuál esté
    /// prendida/apagada ni cuántas haya.</summary>
    private void StyleStats(GameObject menuPanelObj)
    {
        Transform stats = menuPanelObj.transform.Find(statsName);
        if (stats == null) return;

        statsRect = stats as RectTransform;

        // El "GameOverPanel" de la escena trae su PROPIO Image de fondo (era
        // el recuadro de la pantalla de game over original). Quedó de sobra y
        // encima molestando: el fondo del bloque ahora lo dibuja
        // `statsBackdrop`, que SÍ se ajusta a las filas que de verdad están
        // visibles, mientras que este viejo ocupa el rect ENTERO (de tamaño
        // fijo, más el crecimiento del ContentSizeFitter) y es
        // semitransparente — o sea que todo lo que caiga debajo suyo se ve
        // lavado, como a través de un vidrio. Eso era lo que ensuciaba el
        // botón "Continuar", que es justo el que queda abajo del bloque.
        Image containerImage = stats.GetComponent<Image>();
        if (containerImage != null) containerImage.enabled = false;

        GameObject backdrop = new GameObject(BackdropName, typeof(RectTransform));
        backdrop.transform.SetParent(stats, false);
        statsBackdrop = backdrop.GetComponent<RectTransform>();
        // Anclado al CENTRO y con tamaño propio, no estirado al
        // "GameOverPanel": su rect es de tamaño fijo y no se encoge al
        // esconder la fila de "cómo perdiste", así que si el fondo se
        // estirara a él quedaría el hueco vacío igual. Ahora el tamaño se
        // calcula en `FitToContent` a partir de las filas que de verdad
        // están visibles.
        statsBackdrop.anchorMin = new Vector2(0.5f, 0.5f);
        statsBackdrop.anchorMax = new Vector2(0.5f, 0.5f);
        statsBackdrop.pivot = new Vector2(0.5f, 0.5f);

        // INVISIBLE a propósito (el usuario lo confirmó mirando la escena en
        // vivo: este es el recuadro gris semitransparente que quedaba mal
        // acomodado, desfasado del texto, encima de "Continuar"/"Respawnear
        // Ronda"). El RectTransform SIGUE vivo y se sigue midiendo/ajustando
        // en FitStatsBackdrop/FitToContent — lo necesitan para calcular el
        // tamaño del panel entero — pero el Image nunca dibuja nada. Apagar
        // el componente (no solo poner alpha 0) evita además cualquier
        // costo de relleno/batching por una capa que total nunca se ve.
        Image backdropImg = backdrop.AddComponent<Image>();
        backdropImg.color = statsBackgroundColor;
        backdropImg.raycastTarget = false;
        backdropImg.enabled = false;

        backdrop.transform.SetAsFirstSibling();

        // El panel ERA claro y el texto de las etiquetas oscuro (se leía
        // bien); ahora que el panel es oscuro, ese mismo texto quedaba casi
        // invisible encima. Aclarar el color BASE es seguro — no toca `.text`
        // (que sigue escribiendo `GameOverStats`) y no pisa el `<color=...>`
        // por rich text que ya tiene el número en rojo (las etiquetas con tag
        // propio ganan sobre el color base).
        //
        // LA ETIQUETA Y EL VALOR VAN POR SEPARADO, y eso es lo que se arregló
        // acá. Antes los dos quedaban en blanco puro, así que la fila entera
        // tenía el mismo peso visual y no se distinguía de un vistazo el
        // nombre del dato de su cifra. Ahora la etiqueta va un punto más
        // apagada y el número se queda en blanco: la jerarquía que cualquier
        // tabla de resultados tiene.
        //
        // Y SE ARREGLÓ TAMBIÉN EN LA ESCENA. Esto solo corre si
        // `MenuPanelUI` llegó a armarse; las etiquetas venían en NEGRO PURO
        // serializado, así que cualquier camino que no pase por acá las
        // dejaba ilegibles. Ahora los dos lados dicen lo mismo y ninguno
        // depende del otro.
        foreach (Text text in stats.GetComponentsInChildren<Text>(true))
        {
            // El valor es el hijo llamado "Text" de cada fila; la etiqueta es
            // el Text que vive en la raíz de la fila (ver `RelabelStatRow`).
            bool esValor = text.transform.parent != stats && text.name == StatValueName;

            // Algunas etiquetas llegaron de la escena con saltos de línea
            // sobrantes al final. Al usar desbordamiento libre, esas líneas
            // vacías ocupaban visualmente las filas siguientes y se encimaban
            // con sus nombres. Los valores numéricos conservan su contenido.
            if (!esValor) text.text = (text.text ?? string.Empty).Trim();

            text.color = esValor ? Color.white : statsLabelColor;

            if (esValor) continue;

            // ====================== Y LAS ETIQUETAS NO SE RECORTAN ======================
            //
            // Esto es lo que las hacía desaparecer del todo. Venían de la
            // escena con desbordamiento horizontal en WRAP y vertical en
            // TRUNCATE, que es la combinación que borra un texto entero en vez
            // de dejarlo asomar:
            //
            //   - La ETIQUETA es un `Text` puesto en la raíz de la fila, así
            //     que su rect ES la fila, y el `VerticalLayoutGroup` de abajo
            //     le fija el alto en `statsRowHeight` (18) con fuente 16. Entre
            //     el ascendente, el descendente y el interlineado, una línea de
            //     16 pide más de 18 píxeles — y con TRUNCATE, una línea que no
            //     entra ENTERA no se dibuja. No se ve cortada: no se ve.
            //   - El VALOR, en cambio, es un hijo con rect propio que el layout
            //     no gobierna. Por eso los números seguían viéndose y las
            //     etiquetas no: no era un problema de color ni de referencias,
            //     era que medían distinto.
            //
            // Con desbordamiento libre en los dos ejes, la etiqueta se dibuja
            // siempre, mida lo que mida la fuente. Lo que sobre asoma un píxel
            // y no se nota; lo que se notaba era la fila vacía.
            //
            // SE ARREGLA ACÁ Y NO SUBIENDO EL ALTO DE LA FILA a propósito: seis
            // filas dos píxeles más altas son doce píxeles más de bloque, y el
            // bloque crece hacia abajo contra el botón "Continuar", que está a
            // una posición fija. Esto no mueve nada.
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;

            // Y CENTRADA EN VERTICAL. Con el texto anclado arriba, lo que
            // sobresale cae todo del mismo lado y la etiqueta queda pegada al
            // borde superior de su fila, desalineada del número que tiene al
            // lado. Centrada, el sobrante se reparte y las dos mitades de la
            // fila quedan a la misma altura. Solo cambia el eje vertical: el
            // horizontal se respeta tal como viene de la escena.
            text.alignment = VerticalCenterOf(text.alignment);
        }

        SetupStatsLayout(stats);
    }

    /// <summary>Convierte las filas (cada una con su Text de etiqueta propio
    /// más un hijo "Text" con el valor — ver `RelabelStatRow`/
    /// `AddCoinIconToStats`) de "posición Y fija puesta a mano" a filas
    /// manejadas por un `VerticalLayoutGroup`. El fondo decorativo
    /// (`statsBackdrop`) se excluye con `ignoreLayout` — si no, el layout
    /// también trataría de apilarlo como si fuera una fila más.</summary>
    /// <summary>La misma alineación pero centrada en vertical, respetando si
    /// el texto estaba a la izquierda, al centro o a la derecha.
    ///
    /// Se hace así y no poniendo `MiddleLeft` a secas porque las filas de
    /// stats no tienen todas la misma alineación horizontal, y pisarla sería
    /// cambiar el diseño en vez de arreglar el recorte.</summary>
    private static TextAnchor VerticalCenterOf(TextAnchor anchor)
    {
        switch (anchor)
        {
            case TextAnchor.UpperLeft:
            case TextAnchor.LowerLeft:
                return TextAnchor.MiddleLeft;

            case TextAnchor.UpperCenter:
            case TextAnchor.LowerCenter:
                return TextAnchor.MiddleCenter;

            case TextAnchor.UpperRight:
            case TextAnchor.LowerRight:
                return TextAnchor.MiddleRight;

            default:
                return anchor;
        }
    }

    private void SetupStatsLayout(Transform stats)
    {
        // Pivot ARRIBA (no al centro, que es como venía) con el mismo
        // anchor de siempre: así, cuando el ContentSizeFitter de abajo haga
        // crecer este rect por la fila nueva, el borde de ARRIBA se queda
        // fijo (pegado al título) y TODO el crecimiento es hacia abajo —
        // nada más predecible de acomodar que "crece para los dos lados a
        // la vez". El borde de arriba se recalcula ANTES de tocar el pivot,
        // para que ese primer cambio no mueva nada todavía.
        RectTransform statsRectT = stats as RectTransform;
        if (statsRectT != null)
        {
            float originalTopEdge = statsRectT.anchoredPosition.y + statsRectT.sizeDelta.y * (1f - statsRectT.pivot.y);
            statsRectT.pivot = new Vector2(0.5f, 1f);
            statsRectT.anchoredPosition = new Vector2(statsRectT.anchoredPosition.x, originalTopEdge);
        }

        VerticalLayoutGroup layout = stats.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = statsRowSpacing;
        layout.padding = new RectOffset(0, 0, 4, 4);
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        ContentSizeFitter fitter = stats.gameObject.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        foreach (Transform child in stats)
        {
            if (child.name == BackdropName)
            {
                LayoutElement skip = child.gameObject.GetComponent<LayoutElement>();
                if (skip == null) skip = child.gameObject.AddComponent<LayoutElement>();
                skip.ignoreLayout = true;
                continue;
            }

            LayoutElement rowLayout = child.gameObject.GetComponent<LayoutElement>();
            if (rowLayout == null) rowLayout = child.gameObject.AddComponent<LayoutElement>();
            rowLayout.preferredHeight = statsRowHeight;
            rowLayout.flexibleWidth = 1f;
        }
    }

    /// <summary>Cambia el texto de la ETIQUETA de una fila (no el valor que
    /// escribe `GameOverStats` — ese es un hijo "Text" aparte, acá se toca
    /// el Text que vive en la raíz de la fila). Solo renombra: la fila, su
    /// posición y el valor dinámico siguen intactos.</summary>
    private void RelabelStatRow(GameObject menuPanelObj, string rowName, string newLabel)
    {
        Transform row = menuPanelObj.transform.Find(statsName + "/" + rowName);
        if (row == null) return;

        Text label = row.GetComponent<Text>();
        if (label != null) label.text = GameLanguage.Translate(newLabel);
    }

    /// <summary>Cada valor ("Text", hijo de la fila) traía de la escena su
    /// propio offset Y y alineación ARRIBA-derecha, pensados para cuando
    /// cada fila ocupaba un alto enorme — antes de que `SetupStatsLayout`
    /// las comprimiera a `statsRowHeight`. Esto resetea TODO a un esquema
    /// explícito y parejo (ancla/pivot al borde derecho, Y=0 = centrado
    /// contra la fila, alineación MEDIO-derecha) para que el valor quede
    /// centrado contra su propia fila sin importar qué traía la escena.
    ///
    /// La etiqueta (el Text que vive en la raíz de la fila, no acá) también
    /// se recentra — venía ARRIBA-izquierda, que en una fila de 18px alta
    /// se notaba corrida contra un valor centrado al medio.</summary>
    private void NormalizeStatValue(GameObject menuPanelObj, string rowName, float rightInset)
    {
        Transform row = menuPanelObj.transform.Find(statsName + "/" + rowName);
        if (row == null) return;

        Text label = row.GetComponent<Text>();
        if (label != null) label.alignment = TextAnchor.MiddleLeft;

        Transform valueChild = row.Find("Text");
        if (valueChild == null) return;

        RectTransform valueRect = valueChild as RectTransform;
        if (valueRect != null)
        {
            valueRect.anchorMin = new Vector2(1f, 0.5f);
            valueRect.anchorMax = new Vector2(1f, 0.5f);
            valueRect.pivot = new Vector2(1f, 0.5f);
            valueRect.anchoredPosition = new Vector2(-rightInset, 0f);
        }

        Text valueText = valueChild.GetComponent<Text>();
        if (valueText != null)
        {
            valueText.alignment = TextAnchor.MiddleRight;
            valueText.horizontalOverflow = HorizontalWrapMode.Overflow;
            valueText.verticalOverflow = VerticalWrapMode.Overflow;
        }
    }

    /// <summary>Le agrega una monedita al lado de "Monedas en el suelo"
    /// (ver `GameOverStats`) —
    /// a pedido del usuario, para que llame más la atención. Se llama
    /// DESPUÉS de `NormalizeStatValue` a propósito: el valor YA quedó
    /// anclado con lugar reservado para esto (ver el `rightInset` más
    /// grande que se le pasó en `Awake`), así que la moneda solo tiene que
    /// ir a buscar ese hueco, no calcular nada de cero.</summary>
    private void AddCoinIconToStats(GameObject menuPanelObj)
    {
        Transform row = menuPanelObj.transform.Find(statsName + "/" + coinsRowName);
        if (row == null) return;

        GameObject coin = new GameObject("CoinIcon", typeof(RectTransform));
        coin.transform.SetParent(row, false);
        RectTransform coinRect = coin.GetComponent<RectTransform>();
        coinRect.anchorMin = new Vector2(1f, 0.5f);
        coinRect.anchorMax = new Vector2(1f, 0.5f);
        coinRect.pivot = new Vector2(1f, 0.5f);
        coinRect.anchoredPosition = new Vector2(-coinsValueRightInset, 0f);
        coinRect.sizeDelta = new Vector2(statsCoinIconSize, statsCoinIconSize);

        Image coinImg = coin.AddComponent<Image>();
        coinImg.sprite = QuickShopIconFactory.Coin(18, new Color(1f, 0.85f, 0.2f));
        coinImg.raycastTarget = false;
    }

    /// <summary>Nueva fila "Ronda Máxima" — clonada de "Rondas sobrevividas"
    /// en vez de armada desde cero, así hereda EXACTO el mismo estilo
    /// (fuente, tamaño, blanqueado, y el `LayoutElement` que le puso
    /// `SetupStatsLayout`, que ya corrió antes que esto) sin tener que
    /// adivinarlo a mano. El valor lo escribe este mismo script en Update
    /// (`PlayerProgress.FurthestClearedRound` — a diferencia de los demás
    /// stats, `GameOverStats` no sabe nada de esta fila nueva, no hacía
    /// falta tocarlo).
    ///
    /// La POSICIÓN ya no hay que calcularla a mano: al ser la última fila
    /// agregada, queda last-sibling, y el `VerticalLayoutGroup` del padre la
    /// apila sola justo debajo de lo último que esté visible arriba —
    /// "Cómo Perdiste" en Game Over, "Tiempo de partida" si no.</summary>
    private void AddMaxRoundRow(GameObject menuPanelObj)
    {
        Transform template = menuPanelObj.transform.Find(statsName + "/" + roundsRowName);
        if (template == null) return;

        GameObject clone = Instantiate(template.gameObject, template.parent);
        clone.name = "RondaMaxima";
        clone.transform.SetAsLastSibling();

        Text label = clone.GetComponent<Text>();
        if (label != null) label.text = GameLanguage.Translate(maxRoundLabel);

        Transform valueChild = clone.transform.Find("Text");
        maxRoundValueText = valueChild != null ? valueChild.GetComponent<Text>() : null;
    }

    private static GameObject FindInactive(Transform root, string name)
    {
        if (root.name == name) return root.gameObject;

        foreach (Transform child in root)
        {
            GameObject found = FindInactive(child, name);
            if (found != null) return found;
        }

        return null;
    }

    // ================================================================
    // EL ACOMODO DEL CELULAR
    // ================================================================
    //
    // Pedido: "los textos del menú casi no se miran en móvil, hay que hacer
    // el menú game over y stats de partida más grandes adaptados a que se
    // miren bien en una pantalla móvil promedio cuidando también el tamaño
    // del container, puede ser más grande o direccionarlo en horizontal (me
    // gusta más esto)".
    //
    // ====================== POR QUE NO SE VEIA ======================
    //
    // En celular el Canvas se escala contra 1280x720 (ver `MobileTouchHud`),
    // así que lo que vale no son los píxeles sino la fracción de pantalla. Un
    // texto de 16 sobre 720 de alto, en un teléfono cuyo lado corto mide unos
    // 68 mm, son 1.5 mm de letra. La guía de accesibilidad pide 14 dp — unos
    // 2.6 mm — así que hacía falta casi el doble.
    //
    // ====================== Y POR QUE EN DOS COLUMNAS ======================
    //
    // El panel medía 344 de ancho por 560 de alto: una columna angosta y
    // altísima, que es la forma de un teléfono DE PIE. Pero el juego está
    // trabado en paisaje (ver `PLAN_VERSION_MOVIL`), así que esa forma
    // desperdicia los 1280 de ancho y pelea por los 720 de alto — justo al
    // revés de lo que hay.
    //
    // Acostado, los seis botones entran en una columna a la derecha con
    // 70 de alto cada uno (unos 38 dp en el teléfono más chico) y el resumen
    // de la partida queda entero a la izquierda, con letra de 24. Nada se
    // achica para cuadrar: hay sitio de sobra.
    //
    // ====================== EL CONTENEDOR SE ACOMODA SOLO ======================
    //
    // No hay que calcularlo: `FitToContent` ya mide a todos los hijos y
    // ajusta el panel alrededor, todos los cuadros. Mover los hijos alcanza.

    private const float TouchButtonWidth = 340f;
    private const float TouchButtonHeight = 70f;
    private const float TouchButtonGap = 10f;
    private const float TouchColumnGap = 28f;
    private const float TouchStatsWidth = 460f;
    private const float TouchStatsRowHeight = 36f;
    private const float TouchStatsRowSpacing = 4f;
    private const int TouchStatsFont = 28;
    private const int TouchButtonFont = 28;
    private const int TouchTitleFont = 34;

    private struct SavedRect
    {
        public RectTransform Rect;
        public Vector2 Position;
        public Vector2 Size;
    }

    private struct SavedFont
    {
        public Text Label;
        public int Size;
        public bool Resize;
        public int ResizeMax;
    }

    private readonly List<SavedRect> savedRects = new List<SavedRect>();
    private readonly List<SavedFont> savedFonts = new List<SavedFont>();
    private readonly List<float> savedRowHeights = new List<float>();

    /// <summary>Si el acomodo que está puesto es el de celular. `null`
    /// mientras no se puso ninguno.</summary>
    private bool? layoutIsTouch;

    /// <summary>Cambia entre el acomodo de computadora y el de celular.
    ///
    /// SE PREGUNTA POR CUADRO Y NO UNA SOLA VEZ AL ARRANCAR. Este panel se
    /// construye al cargar la escena y el cartel de "¿PC o celular?" aparece
    /// después (ver `InputModePrompt.ShowAtRunStart`): decidido en `Awake`,
    /// probar el HUD móvil desde la computadora dejaba el menú con el
    /// acomodo de escritorio hasta reiniciar el juego.
    ///
    /// Y SE GUARDA COMO VENIA, para poder volver. Si no, elegir celular y
    /// después computadora dejaría el menú acostado para siempre.</summary>
    private void ApplyInputLayout()
    {
        bool touch = InputMode.IsTouch;
        if (layoutIsTouch.HasValue && layoutIsTouch.Value == touch) return;

        if (!layoutIsTouch.HasValue) CaptureLayout();

        layoutIsTouch = touch;

        if (touch) ApplyTouchLayout();
        else RestoreLayout();

        if (statsRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(statsRect);
    }

    private void Remember(RectTransform rect)
    {
        if (rect == null) return;

        savedRects.Add(new SavedRect
        {
            Rect = rect,
            Position = rect.anchoredPosition,
            Size = rect.sizeDelta,
        });
    }

    private void RememberFonts(Transform root)
    {
        if (root == null) return;

        foreach (Text label in root.GetComponentsInChildren<Text>(true))
        {
            savedFonts.Add(new SavedFont
            {
                Label = label,
                Size = label.fontSize,
                Resize = label.resizeTextForBestFit,
                ResizeMax = label.resizeTextMaxSize,
            });
        }
    }

    private void CaptureLayout()
    {
        Remember(TitleRect());
        Remember(TitleBarRect());
        Remember(statsRect);

        foreach (RectTransform button in TouchButtons()) Remember(button);

        RememberFonts(TitleRect());
        RememberFonts(statsRect);
        foreach (RectTransform button in TouchButtons()) RememberFonts(button);

        savedRowHeights.Clear();
        foreach (LayoutElement row in StatRows()) savedRowHeights.Add(row.preferredHeight);
    }

    private void RestoreLayout()
    {
        foreach (SavedRect saved in savedRects)
        {
            if (saved.Rect == null) continue;

            saved.Rect.anchoredPosition = saved.Position;
            saved.Rect.sizeDelta = saved.Size;
        }

        foreach (SavedFont saved in savedFonts)
        {
            if (saved.Label == null) continue;

            saved.Label.fontSize = saved.Size;
            saved.Label.resizeTextForBestFit = saved.Resize;
            saved.Label.resizeTextMaxSize = saved.ResizeMax;
        }

        int index = 0;
        foreach (LayoutElement row in StatRows())
        {
            if (index < savedRowHeights.Count) row.preferredHeight = savedRowHeights[index];
            index++;
        }

        VerticalLayoutGroup group = statsRect != null
            ? statsRect.GetComponent<VerticalLayoutGroup>()
            : null;
        if (group != null) group.spacing = statsRowSpacing;
    }

    private void ApplyTouchLayout()
    {
        List<RectTransform> column = TouchButtons();
        if (column.Count == 0) return;

        float stackHeight = column.Count * TouchButtonHeight
            + (column.Count - 1) * TouchButtonGap;

        float contentWidth = TouchStatsWidth + TouchColumnGap + TouchButtonWidth;
        float leftCenter = -contentWidth * 0.5f + TouchStatsWidth * 0.5f;
        float rightCenter = contentWidth * 0.5f - TouchButtonWidth * 0.5f;

        // ---- la columna de botones, a la derecha ----
        for (int i = 0; i < column.Count; i++)
        {
            RectTransform button = column[i];

            button.sizeDelta = new Vector2(TouchButtonWidth, TouchButtonHeight);
            button.anchoredPosition = new Vector2(rightCenter,
                stackHeight * 0.5f - TouchButtonHeight * 0.5f
                    - i * (TouchButtonHeight + TouchButtonGap));

            foreach (Text label in button.GetComponentsInChildren<Text>(true))
            {
                // El precio del botón de comprar ronda tiene su propio
                // tamaño y su propia franja: lo maneja `StyleBuyRespawnButton`.
                if (buyRespawnCost != null && label == buyRespawnCost) continue;

                label.fontSize = TouchButtonFont;
                if (label.resizeTextForBestFit) label.resizeTextMaxSize = TouchButtonFont;
            }
        }

        // ---- el resumen de la partida, a la izquierda ----
        if (statsRect != null)
        {
            foreach (LayoutElement row in StatRows()) row.preferredHeight = TouchStatsRowHeight;

            VerticalLayoutGroup group = statsRect.GetComponent<VerticalLayoutGroup>();
            if (group != null) group.spacing = TouchStatsRowSpacing;

            foreach (Text label in statsRect.GetComponentsInChildren<Text>(true))
            {
                label.fontSize = TouchStatsFont;
                if (label.resizeTextForBestFit) label.resizeTextMaxSize = TouchStatsFont;
            }

            int rows = statsRect.childCount;
            float statsHeight = rows * TouchStatsRowHeight
                + Mathf.Max(0, rows - 1) * TouchStatsRowSpacing + 8f;

            statsRect.sizeDelta = new Vector2(TouchStatsWidth, statsRect.sizeDelta.y);

            // El pivote del bloque de stats es el borde de ARRIBA (lo pone
            // `SetupStatsLayout`), así que su `y` es ese borde y no su
            // centro: para dejarlo centrado contra la columna de botones hay
            // que subirlo medio bloque.
            statsRect.anchoredPosition = new Vector2(leftCenter, statsHeight * 0.5f);
        }

        // ---- el título, encima de las dos columnas ----
        RectTransform title = TitleRect();
        if (title != null)
        {
            Text titleLabel = title.GetComponent<Text>();
            if (titleLabel != null)
            {
                titleLabel.fontSize = TouchTitleFont;
                if (titleLabel.resizeTextForBestFit) titleLabel.resizeTextMaxSize = TouchTitleFont;
            }

            float titleHeight = Mathf.Max(title.sizeDelta.y, TouchTitleFont + 12f);
            title.sizeDelta = new Vector2(title.sizeDelta.x, titleHeight);
            title.anchoredPosition = new Vector2(0f,
                stackHeight * 0.5f + TouchColumnGap + titleHeight * 0.5f);

            // La barra dorada se dibujó detrás del título con la posición que
            // el título tenía entonces (ver `StyleTitle`): no lo sigue sola.
            RectTransform bar = TitleBarRect();
            if (bar != null)
            {
                bar.anchoredPosition = new Vector2(0f, title.anchoredPosition.y);
                bar.sizeDelta = new Vector2(bar.sizeDelta.x, titleHeight + 10f);
            }
        }
    }

    private RectTransform TitleRect()
    {
        if (menuPanel == null) return null;

        Transform title = menuPanel.transform.Find(titleName);
        return title as RectTransform;
    }

    private RectTransform TitleBarRect()
    {
        if (menuPanel == null) return null;

        Transform bar = menuPanel.transform.Find(TitleBarName);
        return bar as RectTransform;
    }

    /// <summary>Los botones del menú, de arriba hacia abajo y SOLO LOS QUE
    /// ESTAN. El de la Tienda se esconde con el cristal roto (ver
    /// `MenuShopButtonGate`): contándolo igual, la columna quedaría con un
    /// hueco en el medio.</summary>
    private List<RectTransform> TouchButtons()
    {
        List<RectTransform> found = new List<RectTransform>();
        if (menuPanel == null) return found;

        foreach (ButtonStyle entry in buttons)
        {
            Transform button = menuPanel.transform.Find(entry.objectName);
            if (button == null || !button.gameObject.activeSelf) continue;

            RectTransform rect = button as RectTransform;
            if (rect != null) found.Add(rect);
        }

        return found;
    }

    private List<LayoutElement> StatRows()
    {
        List<LayoutElement> rows = new List<LayoutElement>();
        if (statsRect == null) return rows;

        foreach (Transform child in statsRect)
        {
            if (child.name == BackdropName) continue;

            LayoutElement row = child.GetComponent<LayoutElement>();
            if (row != null) rows.Add(row);
        }

        return rows;
    }

}
