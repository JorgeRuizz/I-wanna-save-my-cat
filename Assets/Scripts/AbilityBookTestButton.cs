using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// BOTÓN DE PRUEBA, TEMPORAL. Abre el libro del primer minijuego como si el
/// jugador acabara de sacar un libro de un librero.
///
/// EXISTE PARA PODER APROBAR LA VENTANA ANTES DE QUE HAYA MINIJUEGOS, y se va
/// cuando los libreros empiecen a abrirla de verdad.
///
/// ================== POR QUÉ AHORA PARECE UNA HABILIDAD ==================
///
/// Antes era un cartel violeta que decía "PRUEBA · LIBRO DE HABILIDAD" arriba
/// a la izquierda, para que nadie lo confundiera con parte del juego. Ahora es
/// un ícono más de la tira de habilidades, al lado de la Sombra, y lo que
/// avisa que es de desarrollo es el cartelito que sale al pasarle el mouse por
/// encima.
///
/// La advertencia sigue estando, nada más que dejó de gritar: el botón se
/// evalúa en su lugar definitivo, con el tamaño y la vecindad que va a tener
/// de verdad, y eso no se puede juzgar desde una esquina vacía. SIGUE SIN
/// RESPLANDOR a propósito — el halo pulsante de la tira significa "esta
/// habilidad está lista para usarse" (ver `AbilitiesHudIconStyler`), y este
/// botón no es una habilidad.
///
/// ====================== LA FILA SE CLONA, NO SE ARMA ======================
///
/// El marco, el fondo y el tamaño salen de clonar la fila de la Sombra, que es
/// el mismo truco que usa `AbilitiesHudIconStyler.EnsureClonedRow` para las
/// filas que no existen en la escena. Clonando se heredan gratis todos los
/// detalles del diseño de una fila, y si mañana cambian en la escena, este
/// botón los hereda sin tocar una línea.
///
/// Y SE LE SACAN TRES COSAS AL CLON, que son las que no le corresponden: el
/// `Button` heredado (su OnClick del Inspector no se puede desenganchar en
/// runtime, así que apretar el libro habría lanzado otra habilidad — la misma
/// lección que ya documenta `EnsureClonedRow`), el candado dorado de
/// "permanente" que la Sombra sí tiene, y el resplandor de clickeable.
///
/// NO TOCA A LOS LIBREROS. `Bookshelf.DropLoot` sigue soltando habilidades
/// exactamente como siempre (ver `Bookshelf`); esto es una puerta paralela que
/// no le quita nada. Reemplazar el comportamiento del librero es la tarea
/// siguiente, no esta.
///
/// SE AGREGA SOLO, como las demás piezas que no se pueden arrastrar en el
/// Inspector (ver `CobraAbility` y los Dados en `PlayerDeathHandler`): así
/// aparece sin que haya que tocar la escena, y borrar este archivo lo borra
/// de todas partes.
/// </summary>
public class AbilityBookTestButton : MonoBehaviour
{
    private static AbilityBookTestButton instance;

    /// <summary>Lo crea el arranque del jugador. Idempotente.</summary>
    public static void Ensure()
    {
        if (instance != null) return;

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return;

        GameObject host = new GameObject("BotonDePruebaLibro", typeof(RectTransform));
        host.transform.SetParent(canvasObj.transform, false);

        instance = host.AddComponent<AbilityBookTestButton>();
    }

    /// <summary>El armado va en `Start` Y NO EN `Ensure`, y no es un detalle.
    ///
    /// INTENTA ARMARSE HASTA QUE PUEDE, y esto es lo que se rompió la primera
    /// vez: el botón no aparecía.
    ///
    /// El comentario que estaba acá decía que en `Start` ya existe la fila de
    /// la Sombra "seguro", y era falso. La fila la crea
    /// `AbilitiesHudIconStyler`, que NO está en la escena — lo agrega
    /// `Shop.Start()` con `AddComponent`. O sea que la fila no nace en la
    /// tanda de `Awake` sino en la de `Start`, la misma en la que corre esto,
    /// y entre dos `Start` Unity tampoco garantiza ningún orden. Cuando este
    /// salía primero no había nada que clonar, se hacía `return`, y como nadie
    /// volvía a intentarlo el botón no existía en toda la partida.
    ///
    /// Por eso ahora se reintenta cada cuadro hasta lograrlo. Es un
    /// `Transform.Find` por cuadro durante los pocos que tarda en aparecer la
    /// fila, y después nunca más.</summary>
    private void Start()
    {
        UiAboveWorld.Ensure();
        TryBuild();
    }

    /// <summary>Devuelve true cuando el botón quedó armado.</summary>
    private bool TryBuild()
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return false;

        // La tira tiene que estar, no solo la fila: es quien le va a dar
        // posición (ver `InsertNextToSombra`). Sin ella el botón quedaría
        // tirado en una esquina cualquiera.
        AbilitiesHudIconStyler styler = FindObjectOfType<AbilitiesHudIconStyler>();
        if (styler == null) return false;

        Transform template = canvasObj.transform.Find(AbilitiesHudIconStyler.SombraRowName);
        if (template == null || template.childCount < 2) return false;

        GameObject clone = Instantiate(template.gameObject, canvasObj.transform);
        clone.name = RowName;

        StripInheritedBits(clone);

        icon = AbilitiesHudIconStyler.FindStyledIcon(clone.transform);
        if (icon == null) icon = clone.transform.GetChild(1).GetComponent<Image>();
        if (icon == null)
        {
            Destroy(clone);
            return false;
        }

        Transform iconTransform = icon.transform;
        icon.sprite = BookPageSpriteFactory.ClosedBook;
        icon.preserveAspect = true;

        // EL CLIC VA EN EL ICONO Y NO EN LA FILA. La fila mide 100x100 pero el
        // dibujo son 35, y las filas de la tira se superponen entre sí: un área
        // clickeable del tamaño de la fila se comería los clics de los íconos
        // vecinos. Sobre el ícono, lo que se puede apretar es exactamente lo
        // que se ve.
        icon.raycastTarget = true;

        Button button = iconTransform.gameObject.AddComponent<Button>();
        button.targetGraphic = icon;
        button.onClick.AddListener(OpenFirstGame);

        AbilityBookTestButtonHover hover =
            iconTransform.gameObject.AddComponent<AbilityBookTestButtonHover>();
        hover.owner = this;

        tooltip = AbilityBookTestTooltip.Create(canvasObj.transform);

        clone.SetActive(true);

        // Y a la tira, que es quien sabe dónde hay lugar.
        styler.InsertNextToSombra(clone.transform as RectTransform);

        iconRect = iconTransform as RectTransform;
        return true;
    }

    /// <summary>Le saca al clon lo que era de la Sombra y no de esto.</summary>
    private static void StripInheritedBits(GameObject clone)
    {
        // SE APAGAN ADEMAS DE DESTRUIRSE. `Destroy` recién se hace efectivo al
        // final del cuadro, así que durante este cuadro el `Button` heredado
        // sigue vivo con su OnClick del Inspector cableado a OTRA habilidad.
        // Apagarlo lo deja inerte en el acto.
        foreach (Button inherited in clone.GetComponentsInChildren<Button>(true))
        {
            inherited.enabled = false;
            Destroy(inherited);
        }

        // EL CANVASGROUP HEREDADO ERA LA SEGUNDA RAZON POR LA QUE NO SE VEIA.
        // `ShadowCloneAbility.ApplyHudDim` le pega un `CanvasGroup` a la fila
        // de la Sombra y le baja el alfa mientras la habilidad está apagada
        // (ver `hudAlphaWhenOff`). Clonando la fila en ese estado, el libro
        // nacía con ese mismo alfa bajo — y nadie se lo iba a volver a subir,
        // porque quien lo maneja apunta a la fila original y no a esta copia.
        foreach (CanvasGroup inherited in clone.GetComponentsInChildren<CanvasGroup>(true))
        {
            Destroy(inherited);
        }

        // Por si la Sombra se hubiera cableado por código en vez del Inspector.
        foreach (ClickableAbilityRow inherited in clone.GetComponentsInChildren<ClickableAbilityRow>(true))
        {
            Destroy(inherited);
        }

        foreach (Transform child in clone.GetComponentsInChildren<Transform>(true))
        {
            if (child == null) continue;

            // "CandadoPermanente" es el sello de habilidad permanente y
            // "ClickGlow" el halo de "lista para usar": los dos dirían algo
            // falso sobre un botón de prueba.
            if (child.name == "CandadoPermanente" || child.name == "ClickGlow")
            {
                Destroy(child.gameObject);
            }
        }
    }

    private const string RowName = "Fila Libro De Prueba";

    private Image icon;
    private RectTransform iconRect;
    private AbilityBookTestTooltip tooltip;

    /// <summary>Apagado mientras el libro está cerrado, encendido mientras está
    /// abierto — lo mismo que hace cualquier habilidad activable de la tira.
    /// Es el único efecto del estado: el botón sigue siendo el interruptor de
    /// siempre.</summary>
    private void Update()
    {
        if (icon == null)
        {
            // Todavía no se pudo armar — ver `TryBuild`.
            TryBuild();
            return;
        }

        float alpha = AbilityBookWindow.IsOpen ? 1f : 0.72f;

        Color color = icon.color;
        if (!Mathf.Approximately(color.a, alpha))
        {
            icon.color = new Color(color.r, color.g, color.b, alpha);
        }
    }

    /// <summary>Lo llama el detector de mouse del ícono.</summary>
    public void NotifyHover(bool entered)
    {
        if (tooltip == null) return;

        tooltip.Show(entered ? iconRect : null);
    }

    private void OpenFirstGame()
    {
        // Abrir con el libro ya abierto lo cierra: el botón funciona como
        // interruptor y no apila ventanas.
        if (AbilityBookWindow.IsOpen)
        {
            AbilityBookWindow.CloseCurrent();
            return;
        }

        AbilityBookWindow.Open(FirstGameInfo());
    }

    /// <summary>Reutiliza la ficha central para que el botón de prueba y los
    /// libros muestren exactamente la misma información y carátula.</summary>
    private static AbilityBookGameInfo FirstGameInfo()
    {
        return BookshelfChallenge.InfoForGame(0);
    }
}

/// <summary>
/// Avisa cuándo el mouse entra y sale del ícono del libro. Mismo reparto de
/// tareas que `QuickShopButtonView`: el detector no sabe nada de carteles, solo
/// avisa, y quien decide qué mostrar es uno solo.
/// </summary>
public class AbilityBookTestButtonHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [HideInInspector] public AbilityBookTestButton owner;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (owner != null) owner.NotifyHover(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (owner != null) owner.NotifyHover(false);
    }
}

/// <summary>
/// La etiqueta emergente que acompaña un objetivo al pasarle el mouse.
///
/// La usa el ícono de prueba del libro y ahora también la dificultad bloqueada.
/// Mantiene texto con contorno negro, apagado por defecto, y se coloca debajo
/// de lo señalado, corrido hacia adentro si se saldría de la pantalla.
///
/// CUELGA DEL CANVAS Y NO DEL OBJETIVO. Así no hereda su escala ni sus
/// movimientos; se calcula la posición en coordenadas del Canvas.
/// </summary>
public class AbilityBookTestTooltip : MonoBehaviour
{
    /// <summary>El texto predeterminado del ícono de prueba.</summary>
    private const string Message = "Minijuego 1 — Función de prueba en desarrollo";

    private const float DefaultWidth = 260f;
    private const float DefaultHeight = 22f;

    /// <summary>Cuánto por DEBAJO del ícono. Debajo y no encima porque la tira
    /// de habilidades va pegada al borde de arriba de la pantalla: encima del
    /// ícono no hay lugar, y lo poco que hay ya lo ocupa el reloj del nivel
    /// (ver `topMarginY` en `AbilitiesHudIconStyler`). Hacia abajo el cartel
    /// cae sobre el mapa, que es lo que un cartel de un instante puede
    /// tapar.</summary>
    private const float Margin = 10f;

    private RectTransform rect;
    private Text label;
    private RectTransform canvasRect;
    private RectTransform target;
    private float tooltipWidth;
    private float tooltipHeight;

    /// <summary>Si sale por ARRIBA del botón en vez de por debajo.
    ///
    /// Debajo es lo que corresponde para la tira de habilidades, que vive
    /// pegada al borde de arriba. Pero el mismo cartel lo usan ahora los
    /// contadores de abajo a la derecha (ver `HoverTip`), y debajo de ellos
    /// no hay pantalla: el cartel quedaba aplastado contra el borde y encima
    /// del contador que explica.</summary>
    public bool PlaceAbove { get; set; }

    public static AbilityBookTestTooltip Create(Transform canvas)
    {
        return Create(canvas, Message, DefaultWidth, DefaultHeight, "TooltipLibroDePrueba");
    }

    public static AbilityBookTestTooltip Create(Transform canvas, string message,
        float width, float height, string objectName)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.transform.SetParent(canvas, false);

        AbilityBookTestTooltip tooltip = obj.AddComponent<AbilityBookTestTooltip>();
        tooltip.Build(canvas, message, width, height);

        return tooltip;
    }

    private void Build(Transform canvas, string message, float width, float height)
    {
        canvasRect = canvas as RectTransform;
        tooltipWidth = width;
        tooltipHeight = height;

        rect = GetComponent<RectTransform>();

        // Anclado abajo a la izquierda del Canvas: desde ahí la posición que
        // calcula `Place` es directamente la del cartel, sin tener que
        // descontar dónde cae el ancla.
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 1f);
        rect.sizeDelta = new Vector2(tooltipWidth, tooltipHeight);

        label = gameObject.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 13;
        label.alignment = TextAnchor.UpperCenter;
        label.color = new Color(0.96f, 0.92f, 1f);
        label.raycastTarget = false;
        label.horizontalOverflow = HorizontalWrapMode.Wrap;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.text = message;

        Outline outline = gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
        outline.effectDistance = new Vector2(1.2f, -1.2f);

        gameObject.SetActive(false);
    }

    /// <summary>Cambia lo que dice sin recrearlo.
    ///
    /// Hace falta desde que un mismo cartel sirve a varios botones (ver
    /// `SwitchableAbilityButtons.ShowSwitchHint`): antes el texto se fijaba
    /// al crearlo porque cada cartel era de una cosa sola.</summary>
    public void SetMessage(string message)
    {
        if (label != null) label.text = message;
    }

    /// <summary>Lo muestra encima de `over`, o lo esconde si viene null.</summary>
    public void Show(RectTransform over)
    {
        target = over;

        bool show = over != null;
        if (gameObject.activeSelf != show) gameObject.SetActive(show);

        if (show)
        {
            transform.SetAsLastSibling();
            Place();
        }
    }

    /// <summary>Se reposiciona todos los cuadros MIENTRAS SE VE, que son los
    /// únicos en los que cuesta algo. Hace falta porque la tira se reacomoda
    /// sola cuando el jugador desbloquea una habilidad, y también se va de
    /// pantalla al abrir un panel: sin esto el cartel se quedaría flotando
    /// donde estaba el ícono.</summary>
    private void LateUpdate()
    {
        if (target != null) Place();
    }

    private void Place()
    {
        if (rect == null || canvasRect == null || target == null) return;

        Vector3[] corners = new Vector3[4];
        target.GetWorldCorners(corners);

        // El medio del borde que corresponda del ícono, en coordenadas del
        // Canvas: el de abajo normalmente, el de arriba para los botones
        // pegados al piso de la pantalla.
        Vector3 bottomCenter = canvasRect.InverseTransformPoint(
            PlaceAbove
                ? (corners[1] + corners[2]) * 0.5f
                : (corners[0] + corners[3]) * 0.5f);

        Rect area = canvasRect.rect;

        // SI EL ICONO NO ESTA EN PANTALLA, NO HAY NADA QUE SEÑALAR. Al abrir el
        // menú o la tienda, la tira entera se corre fuera de pantalla en vez de
        // apagarse (ver `AbilitiesHudIconStyler.Update`), y el mouse nunca
        // "sale" del ícono porque es el ícono el que se fue: sin esto el cartel
        // se quedaría colgado en el borde, encima del panel.
        if (bottomCenter.x < area.xMin || bottomCenter.x > area.xMax)
        {
            gameObject.SetActive(false);
            return;
        }

        // Adentro de la pantalla. Centrado bajo un ícono pegado al borde
        // derecho, un cartel de 260 píxeles se sale medio cartel; empujado
        // hacia adentro queda descentrado pero ENTERO, que es lo que importa.
        float half = tooltipWidth * 0.5f;
        float x = Mathf.Clamp(bottomCenter.x, area.xMin + half, area.xMax - half);

        // El pivote del cartel está arriba al medio, así que saliendo hacia
        // arriba hay que sumarle su propio alto: si no, el borde de abajo del
        // cartel quedaría sobre el borde de arriba del botón y se taparían.
        float y = PlaceAbove
            ? Mathf.Min(bottomCenter.y + Margin + tooltipHeight, area.yMax)
            : Mathf.Max(bottomCenter.y - Margin, area.yMin + tooltipHeight);

        rect.anchoredPosition = new Vector2(x - area.xMin, y - area.yMin);
    }
}
