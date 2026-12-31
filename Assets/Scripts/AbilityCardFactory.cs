using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Las habilidades presentadas como CARTAS VERTICALES, al estilo de las
/// pantallas de "elige una ventaja".
///
/// ====================== POR QUE UNA FABRICA Y NO UNA CARTA POR HABILIDAD ======================
///
/// Hay treinta y siete habilidades. Dibujar una carta para cada una serían
/// treinta y siete archivos que hay que acordarse de tocar cada vez que
/// cambia el marco, y el día que alguien agregue la treinta y ocho se vería
/// distinta sin que nadie se diera cuenta.
///
/// El dibujo de cada una YA EXISTE: `AbilityIconRegistry.Get(type, size)` lo
/// genera al tamaño que se le pida. La carta no es arte nuevo — es un MARCO
/// alrededor de ese dibujo, y el marco es el mismo para todas. Lo único que
/// cambia por habilidad es el color, que sale de su familia.
///
/// ====================== LAS CUATRO FRANJAS ======================
///
/// De arriba abajo, y el orden importa porque es el orden en que se lee:
///
/// 1. LA FAMILIA, en mayúsculas sobre fondo oscuro. Es lo primero que se
///    mira cuando hay tres cartas juntas: dice de qué va esto antes de que
///    el ojo llegue al dibujo.
/// 2. EL DIBUJO, grande, sobre el color saturado de la familia. Es el 55%
///    de la carta porque es lo que de verdad la identifica.
/// 3. EL NOMBRE, sobre una banda del mismo color pero más clara. Separada
///    del dibujo a propósito: pegada encima competiría con él.
/// 4. EL EFECTO, chico y abajo, con la forma `antes > después`. Es el dato
///    que se compara entre cartas, y va último porque solo importa una vez
///    que ya decidiste que esa carta te interesa.
///
/// ====================== EL COLOR ES LA FAMILIA ======================
///
/// Y no un adorno: con tres cartas al lado, el color es lo que deja agrupar
/// de un vistazo sin leer nada. Rojo pega, verde aguanta, ámbar corre.
/// </summary>
public static class AbilityCardFactory
{
    // ====================== MEDIDAS ======================
    //
    // Verticales y bastante más altas que anchas, como la referencia: una
    // carta cuadrada se lee como un botón, no como una carta.
    public const float CardWidth = 152f;
    public const float CardHeight = 232f;

    private const float FrameThickness = 4f;

    /// <summary>Qué fracción de la altura se lleva cada franja. Suman 1.</summary>
    private const float FamilyBandShare = 0.14f;
    private const float ArtShare = 0.55f;
    private const float NameBandShare = 0.16f;
    private const float EffectShare = 0.15f;

    private static readonly Color Backdrop = new Color(0.07f, 0.06f, 0.09f, 0.98f);
    private static readonly Color Ink = new Color(0.96f, 0.96f, 0.98f);
    private static readonly Color SoftInk = new Color(0.78f, 0.80f, 0.86f);

    /// <summary>Las piezas que cambian después de construida. Se guardan en
    /// vez de buscarlas por nombre: la ruleta las reescribe muchas veces por
    /// segundo mientras gira.</summary>
    public class Card
    {
        public RectTransform Root;
        public Image Frame;
        public Image ArtBand;
        public Image NameBand;
        public Image Art;
        public Text Family;
        public Text Name;
        public Text Effect;

        private ArcaneAura halo;

        /// <summary>El halo de la elegida. Reusa el aura morada de la mesa de
        /// apuestas y de la Calavera: una tercera forma de decir "esto está
        /// seleccionado" sería una tercera cosa que mantener.</summary>
        public void SetHighlighted(bool on)
        {
            if (on && halo == null && Root != null)
                halo = ArcaneAura.AttachToUi(Root);
            else if (!on && halo != null)
            {
                Object.Destroy(halo.gameObject);
                halo = null;
            }
        }
    }

    /// <summary>Arma una carta vacía colgada de `parent`. Se la llena con
    /// `Fill`.</summary>
    public static Card Build(Transform parent)
    {
        Card card = new Card();

        GameObject root = new GameObject("CartaDeHabilidad",
            typeof(RectTransform), typeof(Image));
        root.transform.SetParent(parent, false);

        card.Root = root.GetComponent<RectTransform>();
        card.Root.sizeDelta = new Vector2(CardWidth, CardHeight);

        card.Frame = root.GetComponent<Image>();
        card.Frame.raycastTarget = false;

        // El fondo oscuro va DENTRO del marco: el marco es el borde grueso de
        // color, y lo que se ve por dentro es la carta.
        GameObject inner = Panel(card.Root, "Fondo", Backdrop,
            FrameThickness, FrameThickness, FrameThickness, FrameThickness);

        RectTransform innerRect = (RectTransform)inner.transform;

        float usable = CardHeight - FrameThickness * 2f;
        float y = 0f;

        // ---- 1. la familia ----
        float familyHeight = usable * FamilyBandShare;
        card.Family = BandText(innerRect, "Familia", familyHeight, y, 11,
            FontStyle.Bold, Ink, TextAnchor.MiddleCenter);
        y += familyHeight;

        // ---- 2. el dibujo, sobre el color de la familia ----
        float artHeight = usable * ArtShare;
        GameObject artBand = Band(innerRect, "Ilustracion", artHeight, y, Color.white);
        card.ArtBand = artBand.GetComponent<Image>();

        GameObject artObject = new GameObject("Dibujo",
            typeof(RectTransform), typeof(Image));
        artObject.transform.SetParent(artBand.transform, false);

        RectTransform artRect = (RectTransform)artObject.transform;
        artRect.anchorMin = Vector2.zero;
        artRect.anchorMax = Vector2.one;
        artRect.offsetMin = new Vector2(10f, 10f);
        artRect.offsetMax = new Vector2(-10f, -10f);

        card.Art = artObject.GetComponent<Image>();
        card.Art.preserveAspect = true;
        card.Art.raycastTarget = false;

        y += artHeight;

        // ---- 3. el nombre ----
        float nameHeight = usable * NameBandShare;
        GameObject nameBand = Band(innerRect, "BandaNombre", nameHeight, y, Color.white);
        card.NameBand = nameBand.GetComponent<Image>();

        card.Name = Label(nameBand.transform, 12, FontStyle.Bold, Ink,
            TextAnchor.MiddleCenter);

        y += nameHeight;

        // ---- 4. el efecto ----
        float effectHeight = usable * EffectShare;
        card.Effect = BandText(innerRect, "Efecto", effectHeight, y, 10,
            FontStyle.Normal, SoftInk, TextAnchor.MiddleCenter);

        return card;
    }

    /// <summary>Carga una habilidad en la carta.</summary>
    public static void Fill(Card card, SpecialAbilityType type, string effectLine, Sprite icon = null)
    {
        if (card == null) return;

        AbilityFamily.Entry family = AbilityFamily.Of(type);

        card.Frame.color = family.Deep;
        card.ArtBand.color = family.Main;
        card.NameBand.color = family.Light;

        card.Family.text = family.Name;
        card.Name.text = AbilityPickup.GetLabel(type).ToUpperInvariant();
        card.Name.color = InkOver(family.Light);
        card.Effect.text = effectLine;

        card.Art.sprite = icon != null ? icon : AbilityIconRegistry.Get(type, 96);
        card.Art.enabled = card.Art.sprite != null;
    }

    /// <summary>Y una carta que no es de habilidad: energía, por ejemplo.</summary>
    public static void FillPlain(Card card, string familyName, string name,
        string effectLine, Sprite art, Color main)
    {
        if (card == null) return;

        card.Frame.color = main * 0.45f;
        card.ArtBand.color = main;
        card.NameBand.color = Color.Lerp(main, Color.white, 0.25f);

        card.Family.text = familyName;
        card.Name.text = name;
        card.Name.color = InkOver(card.NameBand.color);
        card.Effect.text = effectLine;

        card.Art.sprite = art;
        card.Art.enabled = art != null;
    }

    /// <summary>Tinta clara u oscura, segun sobre que caiga.
    ///
    /// ====================== EL AMBAR LO HIZO NECESARIO ======================
    ///
    /// La banda del nombre es el color de la familia aclarado, y con blanco
    /// encima el rojo y el morado se leen bien... pero el ambar de MOVILIDAD
    /// no: blanco sobre amarillo claro es casi el mismo valor y el nombre
    /// desaparece. Se vio en el render antes de que llegara a pantalla.
    ///
    /// Se elige por LUMINANCIA y no por familia: asi vale tambien para los
    /// colores que alguien agregue manana, y para los premios que no son
    /// habilidades y traen su propio color.</summary>
    private static Color InkOver(Color background)
    {
        // Pesos de luminancia percibida: el ojo ve el verde mucho mas claro
        // que el azul al mismo valor.
        float luminance = background.r * 0.299f
            + background.g * 0.587f
            + background.b * 0.114f;

        return luminance > 0.55f ? Backdrop : Ink;
    }

    // ================================================== piezas

    private static GameObject Panel(RectTransform parent, string name, Color color,
        float left, float right, float bottom, float top)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(-right, -top);

        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        return obj;
    }

    /// <summary>Una franja horizontal, medida desde ARRIBA hacia abajo: así
    /// las cuatro se apilan sumando alturas sin tener que llevar la cuenta
    /// al revés.</summary>
    private static GameObject Band(RectTransform parent, string name,
        float height, float fromTop, Color color)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.offsetMin = new Vector2(0f, 0f);
        rect.offsetMax = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(0f, -fromTop);
        rect.sizeDelta = new Vector2(0f, height);

        Image image = obj.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;

        return obj;
    }

    private static Text BandText(RectTransform parent, string name, float height,
        float fromTop, int fontSize, FontStyle style, Color color, TextAnchor align)
    {
        GameObject band = Band(parent, name, height, fromTop, Backdrop);

        return Label(band.transform, fontSize, style, color, align);
    }

    private static Text Label(Transform parent, int fontSize, FontStyle style,
        Color color, TextAnchor align)
    {
        GameObject obj = new GameObject("Texto", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(4f, 2f);
        rect.offsetMax = new Vector2(-4f, -2f);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = align;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        return text;
    }
}
