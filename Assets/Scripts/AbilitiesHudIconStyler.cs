using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Estiliza y distribuye las filas de habilidades especiales arriba
/// a la derecha. Cada fila conserva sus controles y su indicador de recarga.</summary>
public class AbilitiesHudIconStyler : MonoBehaviour
{
    [SerializeField] private string canvasName = "Canvas";
    [SerializeField] private int fallbackIconSize = 32;
    [Tooltip("Debajo de LevelTimerDisplay (ancla arriba-derecha, alto 40 + offset -20 = termina en -60) para no taparlo.")]
    [SerializeField] private float topMarginY = -66f;
    [Tooltip("Escala de cada fila. Las filas vienen de la escena con íconos de 35-38 px; esto las achica para que la tira quede discreta.")]
    [SerializeField] private float rowScale = 0.62f;
    [Tooltip("Separación horizontal entre íconos ya escalados, en píxeles.")]
    [SerializeField] private float iconSpacing = 26f;
    [Tooltip("Margen desde el borde derecho de la pantalla hasta el primer ícono.")]
    [SerializeField] private float rightMargin = 14f;

    [System.Serializable]
    private struct RowEntry
    {
        /// <summary>Habilidad que no se puede perder de ningun modo. Lleva el
        /// candado dorado para distinguirse de las demas.</summary>
        public bool permanent;

        public string rowName;
        public SpecialAbilityType type;
    }

    [SerializeField]
    private RowEntry[] rows =
    {
        new RowEntry { rowName = "Auto Dagger Hud Row", type = SpecialAbilityType.DagaAutomatica },
        new RowEntry { rowName = "Boomerang Hud Row", type = SpecialAbilityType.Boomerang },
        new RowEntry { rowName = "Meteor Hud Row", type = SpecialAbilityType.LluviaDeMeteoros },
        new RowEntry { rowName = "Meteor2 Hud Row", type = SpecialAbilityType.MeteorosDirigidos },
        new RowEntry { rowName = "Axe Hud Row", type = SpecialAbilityType.HachaVoladora },
        new RowEntry { rowName = "Dagers Hud Row", type = SpecialAbilityType.DagasArrojadizas },
        new RowEntry { rowName = "Triple Shot Hud Row", type = SpecialAbilityType.DisparoTriple },
        new RowEntry { rowName = "Crosbow Hud Row", type = SpecialAbilityType.CrossbowAutomatico },
        new RowEntry { rowName = "Ventisca Hud Row", type = SpecialAbilityType.VentiscaHelada },
        new RowEntry { rowName = "Dash Hud Row", type = SpecialAbilityType.Dash },
        new RowEntry { rowName = "Bone throw Hud Row", type = SpecialAbilityType.HuesoRebotante },
        new RowEntry { rowName = "Bone burst Hud Row", type = SpecialAbilityType.RafagaDeHuesos },
        new RowEntry { rowName = "Rayo Hud Row", type = SpecialAbilityType.TormentaElectrica },
        new RowEntry { rowName = "Espinas Hud Row", type = SpecialAbilityType.AuraDeEspinas },
        new RowEntry { rowName = "Orbe Hud Row ", type = SpecialAbilityType.OrbeOrbital },
        new RowEntry { rowName = "Vampire Hud Row", type = SpecialAbilityType.VampiroAcompanante },
        // El Iman tampoco: es de interruptor y se fue arriba a la izquierda
        // con la Sombra y el Lazo. Su fila sigue en la escena y la apaga
        // `LootMagnetHud`; sacarla de aca es para que esto no se la vuelva a
        // prender cada cuadro. Ver "LAS DE INTERRUPTOR NO ENTRAN" mas abajo.
        new RowEntry { rowName = "Traps Hud Row", type = SpecialAbilityType.TrampasAlMorir },
        new RowEntry { rowName = "Ice Hit Hud Row", type = SpecialAbilityType.GolpeCongelante },
        new RowEntry { rowName = SombraRowName, type = SpecialAbilityType.Sombra, permanent = true },
        new RowEntry { rowName = CobraRowName, type = SpecialAbilityType.Cobra },
        new RowEntry { rowName = DesvioRowName, type = SpecialAbilityType.Desvio },
        new RowEntry { rowName = CetroRowName, type = SpecialAbilityType.Cetro },
        new RowEntry { rowName = VaritaRowName, type = SpecialAbilityType.VaritaDeCuracion },
        new RowEntry { rowName = LatigoRowName, type = SpecialAbilityType.Latigo },
        new RowEntry { rowName = EscudoRowName, type = SpecialAbilityType.Escudo },
        new RowEntry { rowName = ProyectadaRowName, type = SpecialAbilityType.Proyectada },
        new RowEntry { rowName = NinjaSolRowName, type = SpecialAbilityType.NinjaDelSol },
        // El Lazo Electrico NO va aca: ver el comentario "LAS DE
        // INTERRUPTOR NO ENTRAN" mas abajo.
    };

    /// <summary>La fila del Latigo tampoco existe en la escena: se agrega por
    /// codigo igual que la de la Sombra (ver mas abajo), porque la habilidad
    /// entera se engancha por codigo en `PlayerDeathHandler`.
    ///
    /// ====================== ESTABA DECLARADA Y NO SE CREABA ======================
    ///
    /// Figuraba en la tabla `rows` —o sea que el codigo creia tenerla— pero
    /// nadie llamaba a `EnsureClonedRow` con ella. `Find` devolvia null, el
    /// bucle la salteaba, y el Latigo era la unica habilidad del juego sin
    /// icono. Y era publica para nadie: tampoco se podia prender desde
    /// afuera.</summary>
    public const string LatigoRowName = "Latigo Hud Row";

    /// <summary>Lo mismo para el Escudo: su fila tampoco existe en la escena
    /// —la habilidad es nueva y no hay nada arrastrado en el Inspector— asi
    /// que se clona de otra (ver `EnsureClonedRow`).</summary>
    public const string EscudoRowName = "Escudo Hud Row";

    /// <summary>Y lo mismo para Proyectada: habilidad nueva, agregada por
    /// codigo, sin nada arrastrado en el Inspector — su fila se clona de otra
    /// (ver `EnsureClonedRow`).</summary>
    public const string ProyectadaRowName = "Proyectada Hud Row";

    /// <summary>Y lo mismo para el Ninja del Sol: habilidad nueva, enganchada
    /// por codigo, sin nada arrastrado en el Inspector — su fila se clona de
    /// otra (ver `EnsureClonedRow`).</summary>
    public const string NinjaSolRowName = "Ninja Sol Hud Row";

    // ====================== LAS DE INTERRUPTOR NO ENTRAN ======================
    //
    // Esta tira es la de la DERECHA del jugador, y es de un solo tipo de
    // habilidad: las que se invocan y entran en enfriamiento. Lo que cada
    // fila tiene que decir es "ya se puede otra vez", y eso se cuenta con el
    // brillo, el latido y las chispas de `AddClickGlow` — no con una marca
    // fija, porque no hay dos estados que distinguir.
    //
    // Las de interruptor —la Sombra, el Lazo, el Iman— viven arriba a la
    // izquierda, en `SwitchableAbilityButtons`, que es donde se prenden y se
    // apagan y donde el tilde verde significa algo.
    //
    // Al Lazo se le habia dado fila ACA para tener donde colgarle el tilde.
    // Era el lugar equivocado: quedaba el mismo icono en los dos grupos, y el
    // unico tilde de toda la tira derecha, en la unica fila que no pertenecia
    // a la tira. La fila se fue; el tilde lo tiene arriba a la izquierda,
    // donde ya estaba.

    /// <summary>La fila de la Sombra NO EXISTE en la escena, a diferencia de
    /// las otras 19: `ShadowCloneAbility` se agrega por codigo y su campo
    /// `shadowHudRow` nunca quedo cableado, asi que la habilidad andaba sin
    /// ningun icono en el HUD. Se clona de una fila que si exista (ver
    /// `EnsureSombraRow`) en vez de armarla desde cero: clonando hereda gratis
    /// el fondo, el tamano y la estructura exacta que el resto de la tira
    /// espera, sin tener que repetir aca como esta hecha una fila.</summary>
    public const string SombraRowName = "Sombra Hud Row";

    /// <summary>Igual que la de la Sombra, la fila de la Cobra no existe en la
    /// escena: la habilidad se agrega por codigo. Se clona de otra (ver
    /// `EnsureClonedRow`).</summary>
    public const string CobraRowName = "Cobra Hud Row";

    /// <summary>Igual que las dos de arriba: la habilidad del Desvio se agrego
    /// por codigo y su fila no existe en la escena, asi que se clona de otra
    /// (ver `EnsureClonedRow`).</summary>
    public const string DesvioRowName = "Desvio Hud Row";

    /// <summary>Lo mismo para el Cetro Persuasivo.</summary>
    public const string CetroRowName = "Cetro Hud Row";

    /// <summary>Lo mismo para la Varita de Curacion.</summary>
    public const string VaritaRowName = "Varita Hud Row";

    [Header("Habilidades PERMANENTES — el candado dorado")]
    [Tooltip("Color del candado que marca una habilidad permanente. DORADO a proposito: un candado gris o rojo se lee como \"esto esta bloqueado\", que es justo lo contrario. En oro —el color que el juego ya usa para la energia y para lo valioso— se lee como \"esto es tuyo y no te lo pueden quitar\".")]
    [SerializeField] private Color permanentBadgeColor = new Color(1f, 0.82f, 0.25f);
    [Tooltip("Lado del candado como FRACCION del lado del icono, no en pixeles fijos: asi queda proporcionado aunque una fila traiga un icono de otro tamanio. 0.42 lo deja como una etiqueta de esquina; de 0.6 para arriba empieza a competir con el dibujo de la habilidad.")]
    [SerializeField] private float permanentBadgeScale = 0.42f;
    [Tooltip("Cuanto se mete el candado hacia ADENTRO desde la esquina de abajo a la derecha del icono. Chico: lo que se busca es que se apoye en la esquina, no que quede flotando en el medio.")]
    [SerializeField] private float permanentBadgeInset = 1f;

    [Header("Resplandor de las habilidades que se activan con clic — subido de intensidad a pedido (\"salen chispas pero apenas se alcanzan a distinguir\")")]
    [SerializeField] private Color glowColor = new Color(1f, 0.9f, 0.45f);
    [SerializeField] private float glowSizeFactor = 2.6f;
    [SerializeField] private float glowPulseSpeed = 4.2f;
    [Tooltip("El mínimo subió bastante: antes el resplandor casi se apagaba en el valle del pulso y la habilidad quedaba medio segundo pareciendo apagada. Ahora el pulso cambia de brillo, pero el ícono nunca deja de estar encendido.")]
    [SerializeField] [Range(0f, 1f)] private float glowMinAlpha = 0.38f;
    [SerializeField] [Range(0f, 1f)] private float glowMaxAlpha = 1f;

    [Header("Latido del ÍCONO — el efecto que de verdad se nota")]
    [Tooltip("Cuánto crece y se achica el ícono mientras la habilidad está lista, como fracción de su tamaño.\n\nEs lo que más aporta de los tres efectos, y no es casualidad: a tamaño de HUD, una chispa de cuatro píxeles se pierde contra el fondo, pero el MOVIMIENTO de una forma grande se ve por el rabillo del ojo sin estar mirándola. Las chispas y el resplandor acompañan; esto es lo que avisa.")]
    [SerializeField] [Range(0f, 0.5f)] private float readyPulseScale = 0.12f;

    [Header("Chispas saliendo del borde del ícono — además del resplandor de arriba, a pedido del usuario (\"ningún feedback le dice al jugador que puede clicar esa habilidad\")")]
    [SerializeField] private Color sparkColor = new Color(1f, 0.96f, 0.75f);
    [Tooltip("Cada cuánto sale una chispa nueva mientras la habilidad esté lista — un número al azar entre estos dos, para que no salgan todas al mismo ritmo de metrónomo.")]
    [SerializeField] private float sparkMinInterval = 0.05f;
    [SerializeField] private float sparkMaxInterval = 0.12f;
    [SerializeField] private float sparkLifetime = 0.55f;
    [Tooltip("Tamaño de cada chispa, como fracción del tamaño del ícono. Subido: a tamaño de HUD una chispa de un cuarto de ícono es literalmente un par de píxeles.")]
    [SerializeField] private float sparkMinSizeFraction = 0.3f;
    [SerializeField] private float sparkMaxSizeFraction = 0.45f;
    [Tooltip("Hasta dónde viaja cada chispa MÁS ALLÁ del borde del ícono, como fracción de su tamaño. Más lejos = la chispa se despega del ícono y se ve, en vez de confundirse con su borde.")]
    [SerializeField] private float sparkMinTravelFraction = 0.5f;
    [SerializeField] private float sparkMaxTravelFraction = 0.85f;

    private struct Glow
    {
        public Image image;
        public Image cooldownFill;
        public float phase;
        public Transform rowTransform;
        public Transform iconTransform;
        public int iconSize;
        public float sparkTimer;
    }

    private readonly List<Glow> glows = new List<Glow>();
    private readonly List<RectTransform> placed = new List<RectTransform>();

    private static float stripBottomY = DefaultStripBottomY;

    /// <summary>Lo que vale el borde antes de que la tira se acomode por
    /// primera vez: el margen de arriba y nada más. Nunca es menos que esto,
    /// así que quien lo consulte antes de tiempo recibe una respuesta
    /// conservadora en vez de un cero que lo mandaría al techo de la
    /// pantalla.</summary>
    private const float DefaultStripBottomY = -66f;

    private float maxGlowSize;

    /// <summary>Dónde TERMINA la tira, en unidades del Canvas (negativo, que
    /// es hacia abajo). Lo pregunta la carta de maldición para no quedarle
    /// encima (ver `CurseStatusWindow`).
    ///
    /// ====================== POR QUE NO ALCANZA CON LA ALTURA DE LA FILA ======================
    ///
    /// Porque lo que sobresale no es la fila: es su RESPLANDOR. El halo de
    /// una habilidad lista mide `glowSizeFactor` veces el ícono —dos veces y
    /// media— y es hijo de la fila, así que cuelga bastante por debajo de su
    /// rectángulo. Medir la fila sola daba un borde que no era el que se ve,
    /// y por eso la carta a veces quedaba encimada.
    ///
    /// Por eso el número que sale de acá es el PEOR CASO —todos los
    /// resplandores encendidos y el latido en su pico— y no la medida del
    /// cuadro actual: ver `MeasureStripBottom`.
    ///
    /// Se recalcula en el acomodo y no por cuadro: el acomodo corre justo
    /// cuando cambia qué filas se ven, que es lo único que mueve este
    /// borde.</summary>
    public static float StripBottomY => stripBottomY;

    /// <summary>Al recargar la escena el valor viejo sobreviviría: es
    /// estático. Si el piso nuevo no tiene tira, la carta de maldición se
    /// colgaría de un borde que ya no existe.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        stripBottomY = DefaultStripBottomY;
    }
    private GameObject menuPanel;
    private GameObject shopPanel;
    private int lastVisibleSignature = -1;

    private void Awake()
    {
        // La tira viva, para que una fila que se vuelve clickeable despues
        // pueda avisar. Ver `NotifyClickable`.
        active = this;

        GameObject canvasObj = GameObject.Find(canvasName);
        if (canvasObj == null) return;

        menuPanel = UiFind.InCanvas("MenuPanel");
        shopPanel = UiFind.InCanvas("ShopPanel");

        EnsureClonedRow(canvasObj.transform, SombraRowName);
        EnsureClonedRow(canvasObj.transform, CobraRowName);
        EnsureClonedRow(canvasObj.transform, DesvioRowName);
        EnsureClonedRow(canvasObj.transform, CetroRowName);
        EnsureClonedRow(canvasObj.transform, VaritaRowName);
        EnsureClonedRow(canvasObj.transform, LatigoRowName);
        EnsureClonedRow(canvasObj.transform, EscudoRowName);
        EnsureClonedRow(canvasObj.transform, NinjaSolRowName);
        EnsureClonedRow(canvasObj.transform, ProyectadaRowName);

        // Hay filas antiguas duplicadas dentro del Canvas además de las filas
        // directas que esta tira recoloca. El hueso automático debe quedar sin
        // feedback de clic en ambas jerarquías, no solo en la que se estiliza.
        DisablePassiveAutomaticRows(canvasObj.transform);

        foreach (RowEntry entry in rows)
        {
            Transform rowTransform = canvasObj.transform.Find(entry.rowName);
            if (rowTransform == null || rowTransform.childCount < 2) continue;

            if (rowTransform is RectTransform rowRect)
            {
                rowRect.anchorMin = new Vector2(1f, 1f);
                rowRect.anchorMax = new Vector2(1f, 1f);
                rowRect.pivot = new Vector2(1f, 1f);
                rowRect.localScale = Vector3.one * rowScale;
                placed.Add(rowRect);
            }

            // La fila automática de hueso tiene una jerarquía distinta a las
            // filas simples: su icono puede no ser el hijo 1. Su feedback ya
            // se desactivó en todas las copias antes de procesar esta tira.
            // El Ninja del Sol entra en la misma bolsa que el Hueso: las
            // dos salen solas, asi que ninguna lleva el brillo de "clickeame"
            // (pedido: "sin boton, animacion de clic ni check de activacion
            // manual"). Lo que su fila tiene que decir es "ya se puede otra
            // vez", y eso lo dice el indicador de recarga.
            bool passiveAutomaticAbility = entry.type == SpecialAbilityType.HuesoRebotante
                || entry.type == SpecialAbilityType.NinjaDelSol;

            Transform iconTransform = rowTransform.GetChild(1);
            Image iconImage = iconTransform.GetComponent<Image>();
            if (iconImage == null) continue;

            RectTransform iconRect = iconTransform as RectTransform;
            int size = iconRect != null && iconRect.sizeDelta.x > 1f
                ? Mathf.RoundToInt(iconRect.sizeDelta.x)
                : fallbackIconSize;

            if (entry.permanent) AddPermanentBadge(iconTransform, size);

            Sprite icon = AbilityHudArt.Get(entry.type, size);
            if (icon == null) continue;

            StyleBackground(rowTransform);
            iconTransform.name = StyledIconName;
            iconImage.sprite = icon;
            iconImage.preserveAspect = true;
            iconImage.color = Color.white;

            // Hueso Rebotante se dispara automáticamente al encontrar un
            // enemigo. Su fila conserva un botón heredado que estaba conectado
            // por error al Dash; no debe anunciarse como activable ni permitir
            // que un clic ejecute esa otra habilidad.
            if (!passiveAutomaticAbility)
                AddClickGlow(rowTransform, iconTransform, size);
        }
    }

    private const string StyledIconName = "AbilityHudGlyph";

    internal static Image FindStyledIcon(Transform row)
    {
        Transform glyph = row.Find(StyledIconName);
        return glyph != null ? glyph.GetComponent<Image>() : null;
    }

    private static void StyleBackground(Transform row)
    {
        Image background = row.GetChild(0).GetComponent<Image>();
        if (background == null) return;

        // El relleno conserva su Image y su geometría para las recargas.
        if (background.type == Image.Type.Filled)
        {
            RectTransform source = background.rectTransform;
            GameObject frame = new GameObject("AbilityHudFrame", typeof(RectTransform), typeof(Image));
            RectTransform rect = (RectTransform)frame.transform;
            rect.SetParent(row, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = source.anchorMin;
            rect.anchorMax = source.anchorMax;
            rect.pivot = source.pivot;
            rect.anchoredPosition3D = source.anchoredPosition3D;
            rect.sizeDelta = source.sizeDelta;
            rect.localScale = source.localScale;
            rect.localRotation = source.localRotation;
            Image plate = frame.GetComponent<Image>();
            plate.sprite = AbilityHudArt.Plate;
            plate.raycastTarget = false;

            background.sprite = AbilityHudArt.Charge;
        }
        else
        {
            background.sprite = AbilityHudArt.Plate;
        }

        background.preserveAspect = false;
        background.color = Color.white;
    }

    /// <summary>A las habilidades que se activan con clic les pone un
    /// resplandor pulsante detrás del ícono, para que se note que son
    /// clickeables (las pasivas no llevan nada).
    ///
    /// Qué fila es clickeable se deduce de que tenga un `Button` adentro —
    /// no de una lista a mano, así que si mañana se le agrega o se le saca
    /// el botón a una habilidad, esto acompaña solo.
    ///
    /// Y para saber si está DISPONIBLE se lee el relleno de cooldown que
    /// esas filas ya tienen (`MeteorRainAbility.cooldownFillImage` y
    /// compañía lo llevan de 0 a 1 a medida que se recupera, o sea que 1 =
    /// lista). Así el brillo solo aparece cuando de verdad se puede
    /// clickear, sin tener que tocar ni un script de habilidad.</summary>
    /// <summary>La tira que esta armada ahora mismo, para que una fila que se
    /// vuelve clickeable tarde pueda avisarle. Ver `NotifyClickable`.</summary>
    private static AbilitiesHudIconStyler active;

    /// <summary>Una fila acaba de declararse clickeable (ver
    /// `ClickableAbilityRow`). Si la tira ya paso por ella sin brillo, se lo
    /// pone ahora.
    ///
    /// ES IDEMPOTENTE Y BARATO: se llama una vez por fila en toda la partida
    /// —cuando su habilidad se cablea— y si la fila ya tiene resplandor, se
    /// va sin tocar nada.</summary>
    internal static void NotifyClickable(Transform row)
    {
        if (active == null || row == null) return;

        active.AddGlowIfMissing(row);
    }

    private void OnDestroy()
    {
        if (active == this) active = null;
    }

    private void AddGlowIfMissing(Transform rowTransform)
    {
        // Ya lo tiene: la tira paso por aca con el cableado puesto.
        if (rowTransform.Find("ClickGlow") != null) return;

        // Sin icono no hay nada que iluminar. Es la misma forma que usa el
        // armado de la tira: el hijo 1 es el dibujo.
        if (rowTransform.childCount < 2) return;

        Transform iconTransform = rowTransform.GetChild(1);
        RectTransform iconRect = iconTransform as RectTransform;

        int size = iconRect != null && iconRect.sizeDelta.x > 1f
            ? Mathf.RoundToInt(iconRect.sizeDelta.x)
            : fallbackIconSize;

        AddClickGlow(rowTransform, iconTransform, size);
    }

    private void AddClickGlow(Transform rowTransform, Transform iconTransform, int iconSize)
    {
        Button button = rowTransform.GetComponentInChildren<Button>(true);
        if (button == null) return;

        // Que tenga un Button no alcanza: hay filas con un Button que quedó
        // ahí sin nada cableado en su OnClick (solo 3 habilidades tienen
        // método de activación). Pedir al menos una llamada persistente
        // —las que se arrastran en el Inspector— evita ponerle el
        // resplandor de "clickeame" a un botón que no hace nada.
        bool wiredInInspector = button.onClick.GetPersistentEventCount() > 0;
        bool wiredInCode = rowTransform.GetComponentInChildren<ClickableAbilityRow>(true) != null;

        if (!wiredInInspector && !wiredInCode) return;

        GameObject glowObj = new GameObject("ClickGlow", typeof(RectTransform));
        glowObj.transform.SetParent(rowTransform, false);
        RectTransform glowRect = glowObj.GetComponent<RectTransform>();
        glowRect.anchorMin = new Vector2(0.5f, 0.5f);
        glowRect.anchorMax = new Vector2(0.5f, 0.5f);
        glowRect.pivot = new Vector2(0.5f, 0.5f);
        glowRect.anchoredPosition = Vector2.zero;
        glowRect.sizeDelta = Vector2.one * (iconSize * glowSizeFactor);

        // Lo que mide el resplandor mas grande de la tira. Lo pregunta
        // `MeasureStripBottom`: es el que decide hasta donde baja lo que se
        // dibuja, y no la fila.
        if (iconSize * glowSizeFactor > maxGlowSize) maxGlowSize = iconSize * glowSizeFactor;

        Image glowImg = glowObj.AddComponent<Image>();
        glowImg.sprite = GlowSprite();
        glowImg.color = glowColor;
        glowImg.raycastTarget = false;

        // Detrás del ícono pero delante del fondo de la fila.
        glowObj.transform.SetSiblingIndex(iconTransform.GetSiblingIndex());

        glows.Add(new Glow
        {
            image = glowImg,
            cooldownFill = FindCooldownFill(rowTransform),
            phase = glows.Count * 0.7f,
            rowTransform = rowTransform,
            iconTransform = iconTransform,
            iconSize = iconSize,
            sparkTimer = Random.Range(sparkMinInterval, sparkMaxInterval),
        });
    }

    /// <summary>Hueso Rebotante es automático. Además de bloquear el botón
    /// heredado, limpia cualquier brillo/tilde residual que pudiera haber
    /// quedado en una fila reconstruida desde una versión anterior del HUD.</summary>
    private void DisableClickFeedback(Transform rowTransform)
    {
        if (rowTransform == null) return;

        Button[] passiveButtons = rowTransform.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < passiveButtons.Length; i++)
        {
            Button passiveButton = passiveButtons[i];
            if (passiveButton == null) continue;
            passiveButton.transition = Selectable.Transition.None;
            passiveButton.interactable = false;
            passiveButton.enabled = false;
        }

        Transform[] descendants = rowTransform.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            Transform child = descendants[i];
            if (child == null) continue;
            if (child.name == "ClickGlow" || child.name == "ClickSpark"
                || child.name == ReadyCheckName || child.name == "Check")
                child.gameObject.SetActive(false);
        }

        AbilityToggleCheck[] toggleChecks = rowTransform.GetComponentsInChildren<AbilityToggleCheck>(true);
        for (int i = 0; i < toggleChecks.Length; i++)
            if (toggleChecks[i] != null) toggleChecks[i].enabled = false;

        for (int i = glows.Count - 1; i >= 0; i--)
        {
            if (glows[i].rowTransform != rowTransform) continue;
            if (glows[i].image != null) glows[i].image.gameObject.SetActive(false);
            glows.RemoveAt(i);
        }

    }

    private void DisablePassiveAutomaticRows(Transform canvasRoot)
    {
        if (canvasRoot == null) return;

        Transform[] descendants = canvasRoot.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < descendants.Length; i++)
        {
            Transform row = descendants[i];
            if (row == null || (row.name != "Bone throw Hud Row"
                && row.name != NinjaSolRowName)) continue;
            DisableClickFeedback(row);
        }
    }

    private static Sprite sparkSprite;

    /// <summary>Un destello de 4 puntas (rombo con las puntas infladas, no un
    /// rombo liso) — a diferencia de `GlowSprite` (un disco difuso, pensado
    /// para quedarse quieto detrás del ícono), esta forma tiene que leerse
    /// como una chispa aunque se la vea solo un instante mientras vuela.</summary>
    private static Sprite GetSparkSprite()
    {
        if (sparkSprite != null) return sparkSprite;

        const int size = 20;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float half = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - half) / half;
                float dy = (y + 0.5f - half) / half;

                // Manhattan (rombo) en vez de distancia euclídea (círculo) —
                // así las 4 puntas quedan afiladas en vez de redondeadas.
                float diamond = Mathf.Abs(dx) + Mathf.Abs(dy);
                float a = Mathf.Clamp01(1f - diamond);
                a *= a;

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        sparkSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return sparkSprite;
    }

    /// <summary>Nace justo en el borde del ícono (a un ángulo al azar) y
    /// muere un poco más afuera — "sale disparada del borde", no "aparece
    /// flotando cerca". `HudSparkParticle` se encarga de animarla y
    /// autodestruirse sola (mismo patrón que `ArrowFxParticle`, pero en
    /// coordenadas de UI en vez de mundo).</summary>
    private void SpawnSpark(Transform rowTransform, int iconSize)
    {
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));

        float edgeRadius = iconSize * 0.5f;
        float travel = iconSize * Random.Range(sparkMinTravelFraction, sparkMaxTravelFraction);
        Vector2 from = dir * edgeRadius;
        Vector2 to = dir * (edgeRadius + travel);

        GameObject go = new GameObject("ClickSpark", typeof(RectTransform));
        go.transform.SetParent(rowTransform, false);
        go.transform.SetAsLastSibling(); // por encima del ícono, se tiene que ver aunque pase por delante

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = Vector2.one * (iconSize * Random.Range(sparkMinSizeFraction, sparkMaxSizeFraction));
        rect.anchoredPosition = from;

        Image img = go.AddComponent<Image>();
        img.sprite = GetSparkSprite();
        img.color = sparkColor;
        img.raycastTarget = false;

        go.AddComponent<HudSparkParticle>().Setup(from, to, sparkLifetime, sparkColor, Random.Range(-220f, 220f));
    }

    /// <summary>El Image de relleno radial/lineal del cooldown, si la fila
    /// tiene uno. Se lo reconoce por el tipo `Filled`, que no usa ningún
    /// otro Image de estas filas.</summary>
    private static Image FindCooldownFill(Transform rowTransform)
    {
        foreach (Image candidate in rowTransform.GetComponentsInChildren<Image>(true))
        {
            if (candidate.type == Image.Type.Filled) return candidate;
        }

        return null;
    }

    private static Sprite glowSprite;

    /// <summary>Disco con degradé hacia afuera — un resplandor suave en vez
    /// de un círculo de borde duro.</summary>
    private static Sprite GlowSprite()
    {
        if (glowSprite != null) return glowSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float r = size * 0.5f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f - r) / r;
                float dy = (y + 0.5f - r) / r;
                float d = Mathf.Sqrt(dx * dx + dy * dy);

                // Cuadrático: cae rápido cerca del borde, así el centro
                // queda lleno y el contorno difuminado.
                float a = Mathf.Clamp01(1f - d);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        glowSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
        return glowSprite;
    }

    /// <summary>El tilde verde de "ya se puede" de una fila con enfriamiento.
    ///
    /// Se cuelga la primera vez y despues solo se prende y se apaga: armarlo
    /// por cuadro seria crear y destruir un objeto sesenta veces por
    /// segundo.</summary>
    private void ShowReadyCheck(Glow glow, bool ready)
    {
        if (glow.rowTransform == null || glow.iconTransform == null) return;

        // Las filas de escena miden 100x100 y su icono visible es un hijo
        // desplazado dentro de ellas. El check debe anclarse al rect del
        // icono, no a la esquina inferior de la fila, para que siga al dibujo
        // aunque cambien sus offsets o la escala del HUD.
        Transform existing = glow.iconTransform.Find(ReadyCheckName);

        // Limpiar el check antiguo, que se anclaba a la fila y quedaba
        // desplazado respecto al icono.
        Transform misplaced = glow.rowTransform.Find(ReadyCheckName);
        if (misplaced != null && misplaced.parent != glow.iconTransform)
        {
            misplaced.gameObject.SetActive(false);
            Destroy(misplaced.gameObject);
        }

        if (existing == null)
        {
            Image mark = AbilityToggleCheck.Mark(glow.iconTransform, glow.iconSize,
                AbilityToggleCheck.Green);

            if (mark == null) return;

            mark.gameObject.name = ReadyCheckName;
            existing = mark.transform;
        }

        if (existing.gameObject.activeSelf != ready)
            existing.gameObject.SetActive(ready);
    }

    private const string ReadyCheckName = "TildeListo";

    private void UpdateGlows(bool paused)
    {
        for (int i = 0; i < glows.Count; i++)
        {
            Glow glow = glows[i];
            if (glow.image == null) continue;

            bool ready = glow.cooldownFill == null || glow.cooldownFill.fillAmount >= 0.999f;
            bool visible = ready && !paused && glow.image.transform.parent.gameObject.activeSelf;

            // ====================== Y EL TILDE DE "YA SE PUEDE" ======================
            //
            // Un lote atras se sacaron TODOS los tildes de esta tira, con el
            // argumento de que son habilidades sin dos estados que marcar.
            // Ese argumento valia para el tilde que significaba "prendida",
            // que es el de los interruptores.
            //
            // Este significa otra cosa: "ya se puede clickear". Y eso SI son
            // dos estados — enfriando y lista — asi que la marca corresponde.
            // Va ADEMAS del brillo y el latido, no en su lugar: el pedido
            // dice "adicional a la animacion que ya tienen".
            //
            // El dibujo sale de la unica fabrica del tilde del proyecto
            // (`AbilityToggleCheck.Mark`), asi que es exactamente el mismo
            // verde que el del boton de la tele y el de los interruptores.
            ShowReadyCheck(glow, visible);

            if (!visible)
            {
                if (glow.image.enabled) glow.image.enabled = false;

                // Sin esto, una habilidad que entra en cooldown justo en el
                // pico del latido se queda agrandada hasta que vuelva a estar
                // lista — y una fila más grande que las demás se lee como
                // "esta está lista", o sea exactamente al revés.
                ResetReadyPulse(glow.rowTransform);
                continue;
            }

            if (!glow.image.enabled) glow.image.enabled = true;

            // Fases distintas por ícono para que no latan todos a la vez.
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * glowPulseSpeed + glow.phase);
            Color color = glowColor;
            color.a = Mathf.Lerp(glowMinAlpha, glowMaxAlpha, pulse);
            glow.image.color = color;

            // El ícono entero late. Es el efecto que más se nota de los tres:
            // a tamaño de HUD una chispa son dos píxeles, pero una forma grande
            // moviéndose se ve sin estar mirándola.
            ApplyReadyPulse(glow.rowTransform, pulse);

            // Chispas saliendo del borde — solo mientras la habilidad esté
            // lista y visible, mismo chequeo de arriba. Tiempo SIN escalar,
            // igual que el pulso: así el intervalo entre chispas no depende
            // de si algo pausó el juego (no debería pasar, visible ya exige
            // !paused, pero por consistencia con el resto de este efecto).
            glow.sparkTimer -= Time.unscaledDeltaTime;
            if (glow.sparkTimer <= 0f)
            {
                glow.sparkTimer = Random.Range(sparkMinInterval, sparkMaxInterval);
                SpawnSpark(glow.rowTransform, glow.iconSize);
            }

            glows[i] = glow;
        }
    }

    /// <summary>Hace latir la fila mientras la habilidad está lista, y la
    /// devuelve a su escala normal cuando deja de estarlo.
    ///
    /// Toca la escala de la FILA entera y no la del ícono suelto porque la fila
    /// es lo que ya tiene la escala base aplicada (ver `rowScale`): multiplicar
    /// sobre ella mantiene la proporción con el resto de la tira sin tener que
    /// saber nada de cómo está armada por dentro.</summary>
    private void ApplyReadyPulse(Transform row, float pulse)
    {
        if (row == null || readyPulseScale <= 0f) return;

        float factor = 1f + readyPulseScale * pulse;
        row.localScale = Vector3.one * (rowScale * factor);
    }

    private void ResetReadyPulse(Transform row)
    {
        if (row == null) return;
        row.localScale = Vector3.one * rowScale;
    }

    /// <summary>Crea la fila de la Sombra clonando otra, si todavia no existe.
    ///
    /// Se clona la PRIMERA fila que se encuentre de la lista, cualquiera, y lo
    /// unico que se le cambia es el nombre: el icono se lo pone el recorrido de
    /// abajo como a todas, y la posicion se la pone `Update` al reacomodar la
    /// tira. O sea que no hay nada hardcodeado sobre como se ve una fila — si
    /// manana cambia el diseno de las filas en la escena, esta lo hereda sola.
    ///
    /// Arranca APAGADA porque la Sombra puede no estar desbloqueada todavia;
    /// quien decide si se ve es `ShadowCloneAbility`, igual que con las
    /// demas.</summary>
    private void EnsureClonedRow(Transform canvas, string rowName)
    {
        if (canvas.Find(rowName) != null) return;

        Transform template = null;
        foreach (RowEntry entry in rows)
        {
            // Ninguna de las clonadas sirve de molde: todavia no existen.
            if (entry.rowName == SombraRowName || entry.rowName == CobraRowName
                || entry.rowName == DesvioRowName || entry.rowName == CetroRowName
                || entry.rowName == VaritaRowName
                || entry.rowName == LatigoRowName
                || entry.rowName == EscudoRowName
                || entry.rowName == NinjaSolRowName
                || entry.rowName == ProyectadaRowName) continue;

            Transform candidate = canvas.Find(entry.rowName);
            if (candidate != null && candidate.childCount >= 2)
            {
                template = candidate;
                break;
            }
        }

        if (template == null) return;

        GameObject clone = Instantiate(template.gameObject, canvas);
        clone.name = rowName;

        // EL BOTON HEREDADO SE DESTRUYE, y esto es lo mas importante de todo el
        // clonado. La fila de la que se copia puede tener un `Button` con su
        // OnClick cableado en el Inspector hacia OTRA habilidad — y un listener
        // persistente NO se puede quitar en tiempo de ejecucion. O sea que el
        // clon se quedaria con el clic de la habilidad original: apretar el
        // icono de la Cobra habria lanzado una Ventisca.
        //
        // Quien quiera clic se pone el suyo (ver `CobraAbility.BuildHudButton`).
        foreach (UnityEngine.UI.Button inherited in clone.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            Destroy(inherited);
        }

        clone.SetActive(false);
    }

    /// <summary>Mete en la tira una fila que NO es de una habilidad, pegada a
    /// la izquierda de la Sombra.
    ///
    /// EXISTE PARA NO TENER QUE ADIVINAR DONDE PONERLA. La tira se empaqueta
    /// sola desde el borde derecho y solo cuenta las filas prendidas (ver
    /// `Update`), asi que una posicion calculada desde afuera queda mal apenas
    /// el jugador desbloquea una habilidad mas: o se superpone con el vecino o
    /// deja un hueco. Entrando a la lista, la fila ajena se acomoda con las
    /// demas y hereda tambien el apartarse de pantalla cuando se abre un panel.
    ///
    /// NO LE PONE ICONO NI RESPLANDOR: de eso se ocupa quien la trae. Aca solo
    /// se le fijan el anclaje y la escala que usan todas, que es lo que la hace
    /// medir y alinearse igual.</summary>
    public void InsertNextToSombra(RectTransform row)
    {
        if (row == null || placed.Contains(row)) return;

        row.anchorMin = new Vector2(1f, 1f);
        row.anchorMax = new Vector2(1f, 1f);
        row.pivot = new Vector2(1f, 1f);
        row.localScale = Vector3.one * rowScale;

        int index = -1;
        for (int i = 0; i < placed.Count; i++)
        {
            if (placed[i] != null && placed[i].name == SombraRowName)
            {
                index = i;
                break;
            }
        }

        // A la IZQUIERDA de la Sombra, que es lo que significa el lugar
        // siguiente: la tira se arma de derecha a izquierda.
        if (index >= 0) placed.Insert(index + 1, row);
        else placed.Add(row);

        // Obliga a reacomodar ahora. `Update` solo recalcula cuando cambia que
        // filas estan visibles, y meter una no cambia el activeSelf de ninguna:
        // sin esto la fila nueva se quedaria donde cayo hasta que el jugador
        // desbloquee algo.
        lastVisibleSignature = -1;
    }

    /// <summary>Le pega el candado dorado a una fila de habilidad permanente.
    ///
    /// EL CANDADO ES DORADO Y ESO NO ES DECORACION. Un candado gris o rojo
    /// significa "bloqueado" en cualquier juego, que es exactamente lo
    /// contrario de lo que esta fila quiere decir. En oro —el color que este
    /// juego ya usa para la energia y para todo lo valioso— el mismo dibujo
    /// pasa a significar "esto ya es tuyo y no hay forma de perderlo".
    ///
    /// CUELGA DEL ICONO, NO DE LA FILA. Este era el bug, y no se veia leyendo el
    /// codigo: la fila es un `RectTransform` de **100x100**, pero el icono que se
    /// ve es un hijo de **35**. Colgado de la fila, el candado se anclaba a la
    /// esquina de una caja invisible tres veces mas grande que el dibujo, o sea a
    /// unos sesenta pixeles de distancia del icono que supuestamente estaba
    /// marcando. Por eso se veia "volando en el aire", que fue exactamente como lo
    /// describio el usuario.
    ///
    /// Y ADEMAS iba por FUERA de la esquina de arriba a la derecha. La tira se
    /// empaqueta contra el borde DERECHO de la pantalla (ver `Reflow`: arranca en
    /// `-rightMargin`, 14 pixeles), asi que al icono de mas a la derecha ni
    /// siquiera le quedaba lugar: el candado se salia de pantalla.
    ///
    /// Apoyado ADENTRO de la esquina del icono no hay nada que pueda salirse ni
    /// dudas sobre a que icono pertenece. Tapa un pedacito del dibujo de la
    /// habilidad, y esta bien que lo tape: es la misma esquina donde cualquier
    /// interfaz pone sus sellos, y un candado que no se ve no marca nada.</summary>
    private void AddPermanentBadge(Transform icon, int iconSize)
    {
        const string name = "CandadoPermanente";
        if (icon.Find(name) != null) return;

        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(icon, false);

        float size = Mathf.Max(8f, iconSize * permanentBadgeScale);

        RectTransform rect = obj.GetComponent<RectTransform>();

        // Anclado a la esquina de abajo a la derecha del icono, con el pivote en
        // esa misma esquina: desde ahi el candado crece hacia ADENTRO, asi que
        // entra entero pase lo que pase con el tamanio de la fila.
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-permanentBadgeInset, permanentBadgeInset);
        rect.sizeDelta = new Vector2(size, size);

        Image image = obj.AddComponent<Image>();

        // SIN oscurecer. El candado de la puerta de salida se dibuja apagado
        // porque marca algo pendiente; este marca lo contrario —"esto ya es
        // tuyo"— y en oro apagado esa lectura se pierde entera.
        image.sprite = PadlockSpriteFactory.BuildLocked(permanentBadgeColor, dim: false);
        image.preserveAspect = true;
        image.raycastTarget = false;
    }

    /// <summary>Reacomoda la tira. Las filas son 19 y cada habilidad prende
    /// o apaga la suya según si está desbloqueada, así que con posiciones
    /// fijas (como venían en la escena) quedaban huecos enormes entre los
    /// pocos íconos visibles. Acá se empaquetan pegaditas contra el borde
    /// derecho, solo las que están prendidas.
    ///
    /// Se recalcula solo cuando CAMBIA qué filas están visibles — mientras
    /// nada se desbloquea ni se esconde, esto son 19 comparaciones y nada
    /// más.</summary>
    /// <summary>Si la primera fila visible esta en el lugar que esta tira le
    /// habria dado. Ver el comentario de adentro de `Update`.</summary>
    private bool FirstVisibleIsInPlace(bool paused)
    {
        for (int i = 0; i < placed.Count; i++)
        {
            RectTransform row = placed[i];
            if (row == null || !row.gameObject.activeSelf) continue;

            Vector2 wanted = paused
                ? new Vector2(400f, topMarginY)
                : new Vector2(-rightMargin, topMarginY);

            return (row.anchoredPosition - wanted).sqrMagnitude < 0.01f;
        }

        // Ninguna visible: no hay nada que acomodar.
        return true;
    }

    private void Update()
    {
        // El libro o la apuesta cuentan como panel abierto: la tira estorba
        // igual que con el menu. Se suma a la condicion que ya existia en vez
        // de apagar las filas desde afuera, porque el activeSelf de cada una
        // lo maneja el script de su habilidad todos los cuadros (ver el
        // comentario de mas abajo) y pelearselo es una guerra que se pierde.
        // Esta era la mas completa de las tres copias —ya tenia los dados—
        // pero igual le faltaba la ruleta de huevos. Ahora las tres preguntan
        // lo mismo: ver `FullScreenPanels.ContentWindowOpen`.
        bool paused = UiFind.AnyPanelOpen(menuPanel, shopPanel)
            || FullScreenPanels.ContentWindowOpen;
        UpdateGlows(paused);

        int signature = paused ? 0 : 17;
        for (int i = 0; i < placed.Count; i++)
        {
            if (placed[i] == null) continue;
            if (placed[i].gameObject.activeSelf) signature = signature * 31 + i + 1;
        }

        // ====================== LA CACHE NO PUEDE SER LA UNICA VERDAD ======================
        //
        // El atajo era: si no cambio QUE filas estan visibles, no recalcular
        // nada. Y eso da por hecho que las filas siguen donde las dejamos —
        // cosa que no se puede dar por hecha, porque la propia pausa las
        // manda fuera de pantalla (x = 400, mas abajo) y porque cualquier
        // otro script que toque una fila no cambia ningun `activeSelf`.
        //
        // O sea que bastaba con que una fila quedara parkeada afuera en el
        // momento equivocado para que la tira entera se quedara invisible
        // hasta el proximo desbloqueo. Y si el jugador ya tenia todo
        // desbloqueado, no habia proximo desbloqueo.
        //
        // Ahora la cache solo evita trabajo cuando ADEMAS la primera fila
        // visible esta donde tiene que estar. Es una comparacion de dos
        // floats por cuadro: mas barata que el bucle que ahorra, y le quita
        // a la cache la unica forma que tenia de mentir.
        bool placedWhereExpected = FirstVisibleIsInPlace(paused);

        if (signature == lastVisibleSignature && placedWhereExpected) return;
        lastVisibleSignature = signature;

        // En pausa / game over la tira estorba encima del panel: se corre
        // fuera de pantalla en vez de desactivarse, porque quien manda sobre
        // el activeSelf de cada fila es el script de su habilidad (lo pisa
        // todos los frames) y pelearle sería una guerra de SetActive.
        float x = -rightMargin;
        foreach (RectTransform row in placed)
        {
            if (row == null) continue;

            if (paused)
            {
                row.anchoredPosition = new Vector2(400f, topMarginY);
                continue;
            }

            if (!row.gameObject.activeSelf) continue;

            row.anchoredPosition = new Vector2(x, topMarginY);
            x -= iconSpacing;
        }

        MeasureStripBottom();
    }

    /// <summary>Anota hasta dónde baja la tira, resplandores incluidos.
    ///
    /// ====================== SE CALCULA, NO SE MIDE ======================
    ///
    /// Lo obvio era preguntarle a `CalculateRelativeRectTransformBounds`
    /// cuánto ocupa cada fila con todo lo que le cuelga. Y da el número
    /// exacto del cuadro actual, que es justamente el problema: el
    /// resplandor se prende y se apaga según si la habilidad está lista, y
    /// la fila además LATE (ver `ApplyReadyPulse`). El borde medido así sube
    /// y baja varias veces por segundo, y la carta de maldición que lo sigue
    /// se pondría a saltar sola.
    ///
    /// Así que se calcula el PEOR CASO, que no cambia nunca: la fila con el
    /// resplandor encendido y el latido en su punto más alto. La carta queda
    /// quieta y nunca la tapa nada, que es lo que se pidió.
    ///
    /// LA CUENTA. Las filas tienen pivote arriba a la derecha, así que su
    /// `anchoredPosition.y` ES su borde de arriba y todo crece hacia abajo:
    ///
    ///   - la fila sola baja su propio alto;
    ///   - el resplandor está centrado en la fila y mide `maxGlowSize`, así
    ///     que baja medio alto de fila más medio resplandor — que es más,
    ///     porque el resplandor mide dos veces y media el ícono;
    ///   - y todo eso escalado por `rowScale` y por el pico del latido.</summary>
    private void MeasureStripBottom()
    {
        float pulseTop = 1f + Mathf.Max(0f, readyPulseScale);
        float lowest = topMarginY;

        foreach (RectTransform row in placed)
        {
            if (row == null || !row.gameObject.activeSelf) continue;

            float height = row.rect.height;
            float reach = Mathf.Max(height, height * 0.5f + maxGlowSize * 0.5f);
            float bottom = row.anchoredPosition.y - rowScale * pulseTop * reach;

            if (bottom < lowest) lowest = bottom;
        }

        stripBottomY = lowest;
    }
}

/// <summary>
/// Una sola chispa del borde de un ícono clickeable (ver
/// `AbilitiesHudIconStyler.SpawnSpark`) — nace en el borde, vuela un poco más
/// afuera en línea recta mientras gira y se achica, y se apaga sola. Mismo
/// patrón que `ArrowFxParticle` (anima su propio Update y se destruye), pero
/// en coordenadas de UI (`RectTransform.anchoredPosition`) en vez de mundo.
/// </summary>
public class HudSparkParticle : MonoBehaviour
{
    private RectTransform rect;
    private Image image;
    private Vector2 fromPos;
    private Vector2 toPos;
    private float lifetime;
    private float t;
    private Color startColor;
    private float spinDegrees;

    public void Setup(Vector2 from, Vector2 to, float life, Color color, float spin)
    {
        rect = GetComponent<RectTransform>();
        image = GetComponent<Image>();
        fromPos = from;
        toPos = to;
        lifetime = Mathf.Max(0.01f, life);
        startColor = color;
        spinDegrees = spin;
    }

    private void Update()
    {
        // Sin escalar: tiene que seguir volando aunque algo pause el juego
        // justo cuando salió (de nuevo, no debería pasar porque la fila que
        // la generó ya chequea !paused, pero así nunca queda una chispa
        // congelada a mitad de vuelo si el timing cae justo en el borde).
        t += Time.unscaledDeltaTime;
        float frac = Mathf.Clamp01(t / lifetime);

        // Ease-out: sale rápido del borde y se va frenando, como una chispa
        // de verdad perdiendo impulso — no un movimiento a velocidad pareja.
        float eased = 1f - (1f - frac) * (1f - frac);
        rect.anchoredPosition = Vector2.Lerp(fromPos, toPos, eased);
        rect.localRotation = Quaternion.Euler(0f, 0f, frac * spinDegrees);
        rect.localScale = Vector3.one * Mathf.Lerp(1f, 0.1f, frac);

        Color c = startColor;
        c.a = startColor.a * (1f - frac);
        image.color = c;

        if (t >= lifetime) Destroy(gameObject);
    }
}
