using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static StatusCardLayout;

/// <summary>La mesa del dado. Los sectores de loot siguen los resultados de
/// dos dados y la pestaña de magia comparte la pausa y el libro.</summary>
public class LuckyDicePanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private const float WindowWidth = 760f;
    private const float WindowHeight = 600f;

    private static readonly Color Shell = new Color(0.30f, 0.14f, 0.44f, 0.98f);
    private static readonly Color Panel = new Color(0.19f, 0.11f, 0.29f, 0.95f);
    private static readonly Color Ink = MedievalMenuArt.Text;
    private static readonly Color Lilac = new Color32(211, 183, 238, 255);
    private static readonly Color Gold = MedievalMenuArt.Gold;
    private static readonly Color Mint = new Color32(142, 236, 202, 255);
    private static bool English => GameLanguage.IsEnglish;

    private GameObject root;
    private RectTransform lootPage, magicPage;
    private Button lootTab, magicTab, closeButton;
    private MagicCardRoulette magic;
    private bool closing;
    private bool Busy => resolving || (magic != null && magic.Busy);
    private bool CardsOpen => magicPage != null && magicPage.gameObject.activeSelf;
    private RectTransform canvasRect;

    private List<LuckyDiceStake.Item> stake;
    private int stakedEnergy;
    private int stakeValue;

    /// <summary>La apuesta elegida ahora mismo. Arranca en el escalón medio:
    /// ni la más segura ni la más brava, así que el jugador tiene que mover el
    /// selector en cualquier dirección para decidir.</summary>
    private int riskLevel = 1;
    private int betIndex;
    private LuckyDiceOdds.Bet bet;

    /// <summary>EL CANDADO DE LA RESOLUCIÓN. El encargo pide que una apuesta se
    /// procese una sola vez y que no haya dos a la vez. Es un bool y no hace
    /// falta más: la mesa es modal y el botón se apaga, pero un clic en el
    /// cuadro justo entre el apretón y el apagado entraría igual.</summary>
    private bool resolving;
    private bool resolved;

    private Image wheelArc;
    private RectTransform shell, pointerPivot, guide;
    private Text wheelPercent, wheelState, betLabel, hint, rollLabel;
    private Button rollButton;
    private readonly Text[] numbers = new Text[LuckyDiceOdds.MaxSum + 1];
    private readonly Image[] dice = new Image[2];
    private readonly List<Button> riskButtons = new List<Button>();

    public static bool Open(List<LuckyDiceStake.Item> stake, int stakedEnergy)
    {
        if (IsOpen) return false;

        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return false;

        GameObject obj = new GameObject("RuletaDeApuestas", typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);

        LuckyDicePanel panel = obj.AddComponent<LuckyDicePanel>();
        panel.root = obj;
        panel.canvasRect = canvas.GetComponent<RectTransform>();
        panel.stake = stake;
        panel.stakedEnergy = stakedEnergy;
        panel.Build();

        return true;
    }

    // ==================================================== armado

    private void Build()
    {
        IsOpen = true;

        GameplayTimeScale.RequestPause(this);

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(WindowWidth, WindowHeight);

        Image shell = root.AddComponent<Image>();
        shell.sprite = BookPageSpriteFactory.Cover;
        shell.type = Image.Type.Simple;
        shell.color = Shell;

        BuildOpenBook(rect);

        // La mesa es modal: solo quedan visibles la apuesta y el desenfoque,
        // igual que al abrir un libro.
        // ====================== EN LA RULETA NO HAY NADA MAS QUE MIRAR ======================
        //
        // `Hide` apaga los hijos del Canvas que existen AHORA, y eso dejaba
        // dos agujeros: lo que nace despues (una alerta, una frase del Gato,
        // la carta de una maldicion) salia igual, y los paneles que reafirman
        // su visibilidad por cuadro —la lista de objetivos— se volvian a
        // prender solos al cuadro siguiente.
        //
        // Los dos se tapan con lo que ya existe: el supresor que usa el Game
        // Over para callar avisos y bocadillos, y una condicion mas en la
        // lista de objetivos (ver `LevelObjectivesPanel`).
        //
        // El criterio es el del pedido: apostar es una decision, y al lado de
        // ella el resto de la informacion no aporta nada.
        GameplayHudHider.Hide(root);
        AbilityUnlockBanner.SuppressForGameOver();
        OverlaySpeechBubble.SuppressForGameOver();
        if (root != null) GameplayBlur.Show(root.transform.parent);

        FitWindow();
        lootPage = Page("ApuestaDeLoot");
        magicPage = Page("CartasMagicas");
        lootTab = MenuButton(rect, "Loot", GameLanguage.IsEnglish ? "LOOT BET" : "APUESTA DE LOOT",
            185, 34, 324, 44, () => SwitchPage(false));
        magicTab = MenuButton(rect, "Magia", GameLanguage.IsEnglish ? "MAGIC CARDS" : "CARTAS MÁGICAS",
            517, 34, 324, 44, () => SwitchPage(true));
        closeButton = MenuButton(rect, "SALIR SIN APOSTAR", "X", 715, 34, 46, 44, Close);
        MedievalMenuArt.Style(closeButton.image, MedievalMenuArt.Button, new Color(1f, 0.62f, 0.58f));

        Wheel();
        TableFoot(lootPage);
        if (stake.Count > 0)
        {
            Trays();
            Controls();
            RebuildStakeValue();
        }
        else EmptyLoot();
        if (TutorialLevel.IsActive)
            Message(magicPage, GameLanguage.IsEnglish ? "Magic cards unlock after the tutorial."
                : "Las cartas mágicas se desbloquean al terminar el tutorial.");
        SwitchPage(stake.Count == 0 && !TutorialLevel.IsActive);
    }

    private void FitWindow()
    {
        if (canvasRect == null || shell == null) return;
        Vector2 size = canvasRect.rect.size;
        float fit = Mathf.Min((size.x - 16f) / WindowWidth, (size.y - 16f) / WindowHeight);
        if (fit > 0f) shell.localScale = Vector3.one * Mathf.Min(1f, fit);
    }

    private void OnRectTransformDimensionsChange() => FitWindow();

    private RectTransform Page(string name)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(shell, false);
        Fill(rect);
        return rect;
    }

    internal static Button MenuButton(RectTransform page, string name, string title,
        float x, float y, float w, float h, System.Action action)
    {
        var obj = MiniGameButton.Build(page, name, title, new Vector2(0.5f, 0.5f),
            new Vector2(x - WindowWidth/2f, WindowHeight/2f - y),
            new Vector2(w, h), Color.white, action);
        var text = obj.GetComponentInChildren<Text>(true);
        SelfLocalizedText.Mark(text);
        text.fontSize = 15;
        text.color = MedievalMenuArt.Text;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 10;
        text.resizeTextMaxSize = 15;
        return obj.GetComponent<Button>();
    }

    private static void Message(RectTransform page, string message)
    {
        var panel = StatusCardLayout.Picture(page, "Aviso", 88, 240, 584, 120);
        panel.preserveAspect = false;
        MedievalMenuArt.Style(panel, MedievalMenuArt.MagicPanel, Color.white);
        var label = StatusCardLayout.Label(panel.rectTransform, "Mensaje", 20, 10, 544, 100);
        label.resizeTextMaxSize = label.fontSize = 16;
        label.text = message;
        label.color = MedievalMenuArt.Text;
    }

    private void SwitchPage(bool cards)
    {
        if (closing || Busy) return;
        lootPage.gameObject.SetActive(!cards);
        magicPage.gameObject.SetActive(cards);
        MedievalMenuArt.Style(lootTab.image, cards ? MedievalMenuArt.Slot : MedievalMenuArt.RepairActive, Color.white);
        MedievalMenuArt.Style(magicTab.image, cards ? MedievalMenuArt.RepairActive : MedievalMenuArt.Slot, Color.white);
        if (cards && !TutorialLevel.IsActive)
        {
            if (magic == null) magic = new MagicCardRoulette(magicPage, LockNavigation);
            magic.Show();
        }
        if (!cards && stake.Count > 0 && stakedEnergy > Currency.SpendableAmount)
        {
            // El gasto de una carta no puede volver a apostarse con el loot.
            stakedEnergy = Currency.SpendableAmount;
            RebuildStakeValue();
        }
    }

    private void LockNavigation(bool locked)
    {
        closeButton.interactable = lootTab.interactable = magicTab.interactable = !locked;
    }

    private void Update()
    {
        if (magic != null && magic.Busy) magic.Tick(Time.unscaledDeltaTime);
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
    }

    private void BuildOpenBook(RectTransform shellRect)
    {
        const float padding = 14f;
        const float spine = 10f;
        const float gap = 6f;

        float pageWidth = (WindowWidth - padding * 2f - spine - gap * 2f) * 0.5f;
        float pageHeight = WindowHeight - padding * 2f;

        for (int side = -1; side <= 1; side += 2)
        {
            GameObject pageObject = new GameObject(
                side < 0 ? "HojaIzquierda" : "HojaDerecha",
                typeof(RectTransform), typeof(Image));
            pageObject.transform.SetParent(root.transform, false);

            RectTransform pageRect = pageObject.GetComponent<RectTransform>();
            pageRect.anchorMin = pageRect.anchorMax = new Vector2(0.5f, 0.5f);
            pageRect.pivot = new Vector2(0.5f, 0.5f);
            pageRect.sizeDelta = new Vector2(pageWidth, pageHeight);
            pageRect.anchoredPosition = new Vector2(
                side * (spine * 0.5f + gap + pageWidth * 0.5f), 0f);

            Image pageImage = pageObject.GetComponent<Image>();
            pageImage.sprite = BookPageSpriteFactory.Page;
            pageImage.color = Panel;
            pageImage.raycastTarget = false;

            pageObject.transform.SetAsFirstSibling();
        }

        GameObject spineObject = new GameObject("Lomo",
            typeof(RectTransform), typeof(Image));
        spineObject.transform.SetParent(root.transform, false);

        RectTransform spineRect = spineObject.GetComponent<RectTransform>();
        spineRect.anchorMin = new Vector2(0.5f, 0f);
        spineRect.anchorMax = new Vector2(0.5f, 1f);
        spineRect.pivot = new Vector2(0.5f, 0.5f);
        spineRect.sizeDelta = new Vector2(spine, -padding * 2f);
        spineRect.anchoredPosition = Vector2.zero;

        Image spineImage = spineObject.GetComponent<Image>();
        spineImage.sprite = BookPageSpriteFactory.Spine;

        // Apenas más oscuro que las hojas, pedido así: tiene que insinuarse,
        // no partir la interfaz en dos.
        spineImage.color = new Color(Panel.r * 0.82f, Panel.g * 0.82f,
            Panel.b * 0.82f, 0.75f);
        spineImage.raycastTarget = false;

        spineObject.transform.SetAsFirstSibling();

        // La magia saliéndole del contorno.
        ArcaneAura.AttachToUi(shellRect);

        // Se guarda para el estallido del tiro. Ver `Roll`.
        shell = shellRect;
    }

    // Las dos pestañas comparten el libro, el familiar y las medidas de la rueda.
    internal static RectTransform WheelBase(RectTransform page, out RectTransform cat)
    {
        var disc = Picture(page, "Órbita", 25, 87, 336, 336);
        disc.sprite = GambleWheelSpriteFactory.Disc;
        disc.color = new Color32(29, 17, 46, 255);
        var wheel = disc.rectTransform;
        var rim = Picture(wheel, "Aro", 0, 0, 336, 336);
        rim.sprite = GambleWheelSpriteFactory.Ring;
        rim.color = new Color32(77, 48, 102, 255);
        var inner = Picture(wheel, "Sello", 64, 64, 208, 208);
        inner.sprite = GambleWheelSpriteFactory.Ring;
        inner.color = new Color32(54, 36, 78, 255);
        var guide = Picture(wheel, "Guía", 108, 98, 120, 60);
        guide.sprite = CatManualArt.Familiar;
        cat = guide.rectTransform;
        return wheel;
    }

    internal static void TableFoot(RectTransform page)
    {
        var foot = Picture(page, "Mesa", 18, 438, 724, 144);
        MedievalMenuArt.Style(foot, MedievalMenuArt.MagicPanel, Color.white);
    }

    internal static Text Line(RectTransform parent, string name, int x, int y, int w, int h, int size, Color color)
    {
        var label = Label(parent, name, x, y, w, h);
        label.resizeTextMaxSize = label.fontSize = size;
        label.color = color;
        return label;
    }

    private void Wheel()
    {
        var wheel = WheelBase(lootPage, out guide);
        wheelArc = Picture(wheel, "Arco", 0, 0, 336, 336);
        wheelArc.sprite = GambleWheelSpriteFactory.Ring;
        wheelArc.color = new Color32(162, 100, 44, 255);
        wheelArc.type = Image.Type.Filled;
        wheelArc.fillMethod = Image.FillMethod.Radial360;
        wheelArc.fillOrigin = (int)Image.Origin360.Top;
        wheelArc.fillClockwise = true;
        wheelArc.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        wheelArc.rectTransform.anchoredPosition = new Vector2(168f, -168f);
        wheelArc.fillAmount = 0f;
        Picture(wheel, "Engaste", 0, 0, 336, 336).sprite = GambleWheelSpriteFactory.LootTrim;

        // No repartir en once partes iguales. El 7 ocupa seis veces el arco del 2.
        for (int sum = LuckyDiceOdds.MinSum; sum <= LuckyDiceOdds.MaxSum; sum++)
        {
            float a = LuckyDiceOdds.SlotCenter(sum) * 2f * Mathf.PI;
            int x = 168 + Mathf.RoundToInt(Mathf.Sin(a) * 143f);
            int y = 168 - Mathf.RoundToInt(Mathf.Cos(a) * 143f);
            int width = LuckyDiceOdds.WaysFor(sum) == 1 ? 22 : 30;
            var tile = Picture(wheel, "Suma" + sum, x - width/2, y - 15, width, 30);
            MedievalMenuArt.Style(tile, MedievalMenuArt.Slot, Color.white);
            numbers[sum] = Line(tile.rectTransform, "Número", 1, 1, width - 2, 28, 15, Lilac);
            numbers[sum].text = sum.ToString();
        }

        pointerPivot = new GameObject("PivoteDeLaPluma", typeof(RectTransform)).GetComponent<RectTransform>();
        pointerPivot.SetParent(wheel, false);
        pointerPivot.sizeDelta = Vector2.zero;
        var pointer = Picture(pointerPivot, "Pluma", -9, -130, 18, 48);
        pointer.sprite = GambleWheelSpriteFactory.Pointer;
        pointer.color = Gold;

        wheelPercent = Line(wheel, "Probabilidad", 90, 154, 156, 39, 25, Gold);
        wheelState = Line(wheel, "Estado", 96, 188, 144, 35, 12, Ink);
        for (int i = 0; i < dice.Length; i++)
        {
            dice[i] = Picture(wheel, "Dado" + i, 125 + i * 47, 112, 39, 39);
            dice[i].gameObject.SetActive(false);
        }
    }

    // Las seis caras se dibujan una vez con la paleta de los iconos del HUD.
    // La animación visual no consume números del generador de la partida.
    private static readonly Sprite[] faces = new Sprite[LuckyDiceOdds.Faces + 1];

    private static Sprite Die(int value)
    {
        if (faces[value] != null) return faces[value];
        string[] pixels =
        {
            "..oooooooooooo..", ".owiiiiiiiiiiio.", "oiaaaaaaaaaaaa9o", "oiaaaaaaaaaaaa9o",
            "oiaaaaaaaaaaaa9o", "oiaaaaaaaaaaaa9o", "oiaaaaaaaaaaaa9o", "oiaaaaaaaaaaaa9o",
            "oiaaaaaaaaaaaa9o", "oiaaaaaaaaaaaa9o", "oiaaaaaaaaaaaa9o", "oiaaaaaaaaaaaa9o",
            "o9aaaaaaaaaaaa9o", "o89999999999998o", ".o888888888888o.", "..oooooooooooo.."
        };
        for (int row = 0; row < 3; row++)
        {
            int y = 3 + 3 * row;
            bool left = row == 0 ? value >= 2 : row == 1 ? value == 6 : value >= 4;
            bool right = row == 0 ? value >= 4 : row == 1 ? value == 6 : value >= 2;
            string pips = (left ? "oo" : "aa") + "aa" + (row == 1 && value % 2 == 1 ? "oo" : "aa")
                + "aa" + (right ? "oo" : "aa");
            pixels[y] = pixels[y+1] = "oia" + pips + "a9o";
        }
        return faces[value] = AbilityHudArt.Render("DadoDeOro" + value, pixels);
    }

    private void ShowDice(int first, int second)
    {
        dice[0].sprite = Die(first);
        dice[1].sprite = Die(second);
    }

    private void EmptyLoot()
    {
        wheelPercent.text = English ? "NO LOOT" : "SIN LOOT";
        wheelState.text = English ? "Loot bet" : "Apuesta de loot";
        var info = Picture(lootPage, "Ayuda", 393, 84, 346, 340);
        MedievalMenuArt.Style(info, MedievalMenuArt.MagicPanel, Color.white);
        Picture(lootPage, "Caja", 524, 127, 84, 84).sprite = CatManualArt.Crate;
        bool magnet = PlayerProgress.LootMagnetUnlocked && PlayerProgress.LootMagnetEnabled;
        Line(lootPage, "Título", 410, 223, 312, 32, 17, Gold).text = magnet
            ? (English ? "MAGNET ON" : "IMÁN ACTIVO")
            : (English ? "NOTHING NEARBY" : "SIN OBJETOS CERCA");
        Line(lootPage, "Ayuda", 431, 260, 270, 116, 15, Ink).text = magnet
            ? (English ? "Turn off the magnet and leave some loot on the floor. Open the dice again to place a bet."
                : "Apaga el imán y deja algo de loot en el suelo. Vuelve a abrir los dados para apostar.")
            : (English ? "Break a crate or defeat an enemy. Open the dice before picking up the loot."
                : "Rompe una caja o derrota a un enemigo. Abre los dados antes de recoger el loot.");
        Line(lootPage, "Consejo", 40, 461, 404, 97, 15, Ink).text = TutorialLevel.IsActive
            ? (English ? "You can try magic cards after the tutorial." : "Podrás probar las cartas al terminar el tutorial.")
            : (English ? "You can buy a magic card with coins even if the floor is empty."
                : "Puedes comprar una carta con tus monedas aunque no haya loot en el suelo.");
        bool tutorial = TutorialLevel.IsActive;
        var button = MenuButton(lootPage, "Continuar", tutorial ? (English ? "BACK" : "VOLVER")
            : (English ? "SEE CARDS" : "VER CARTAS"), 589, 510, 274, 53,
            () => { if (tutorial) Close(); else SwitchPage(true); });
        MedievalMenuArt.Style(button.image, MedievalMenuArt.MagicHeader, Color.white);
    }

    // Las dos bandejas comparten página. La casilla de abajo corresponde
    // siempre a la de arriba, incluso si se excluye un objeto intermedio.
    private const int PerRow = 7;
    private const int PageSize = PerRow * 2;
    private int pageIndex;
    private Text chosen, breakdown, riskValue, prizeValue, fromWallet, profit, multiplierLabel, pageCount;
    private readonly List<LootSlot> slots = new List<LootSlot>();

    private sealed class LootSlot
    {
        public Image item, prize, icon, copy;
        public Text count;
    }

    private void Trays()
    {
        var top = Picture(lootPage, "Apuesta", 390, 69, 352, 176);
        var bottom = Picture(lootPage, "Premio", 390, 251, 352, 176);
        MedievalMenuArt.Style(top, MedievalMenuArt.MagicPanel, Color.white);
        MedievalMenuArt.Style(bottom, MedievalMenuArt.MagicPanel, Color.white);

        chosen = Line(lootPage, "Selección", 403, 76, 160, 31, 14, Gold);
        float allX = stake.Count > PageSize ? 610 : 690;
        var all = MenuButton(lootPage, "Todo", English ? "ALL" : "TODO", allX, 92, 78, 32, SelectAll);
        MedievalMenuArt.Style(all.image, MedievalMenuArt.MagicHeader, Color.white);
        if (stake.Count > PageSize)
        {
            var next = MenuButton(lootPage, "Página", "", 692, 92, 76, 32, NextPage);
            MedievalMenuArt.Style(next.image, MedievalMenuArt.Button, Color.white);
            pageCount = Line(next.image.rectTransform, "Página", 4, 1, 47, 30, 12, Ink);
            Picture(next.image.rectTransform, "Avanzar", 51, 9, 14, 14).sprite = CatManualArt.Arrow(false);
        }

        breakdown = Line(lootPage, "Detalle", 403, 193, 326, 20, 11, Lilac);
        riskValue = Line(lootPage, "Valor", 402, 211, 154, 26, 14, Gold);
        fromWallet = Line(lootPage, "Saldo", 584, 211, 145, 26, 12, Ink);
        Picture(lootPage, "Monedas", 559, 211, 25, 25).sprite = CatManualArt.Coins;

        Line(lootPage, "Premio", 403, 259, 156, 30, 14, Mint).text = English ? "IF YOU WIN" : "SI GANAS";
        multiplierLabel = Line(lootPage, "Multiplicador", 636, 256, 87, 36, 21, Mint);
        Line(lootPage, "Aviso", 404, 375, 324, 20, 11, Lilac).text =
            English ? "Preview of your winnings" : "Vista previa del premio";
        prizeValue = Line(lootPage, "Valor", 402, 393, 154, 26, 14, Mint);
        profit = Line(lootPage, "Ganancia", 584, 393, 145, 26, 12, Mint);
        Picture(lootPage, "Monedas", 559, 393, 25, 25).sprite = CatManualArt.Coins;

        // Reciclar los botones al pasar de página o cambiar la predicción.
        int capacity = Mathf.Min(PageSize, stake.Count);
        for (int i = 0; i < capacity; i++)
        {
            int index = i;
            var slot = new LootSlot();
            slot.item = Picture(lootPage, "Objeto", 0, 0, 40, 40);
            slot.item.raycastTarget = true;
            var button = slot.item.gameObject.AddComponent<Button>();
            button.targetGraphic = slot.item;
            button.onClick.AddListener(() =>
            {
                int key = pageIndex * PageSize + index;
                if (key < stake.Count) ToggleItem(stake[key]);
            });
            slot.icon = Picture(slot.item.rectTransform, "Icono", 0, 0, 30, 30);
            slot.prize = Picture(lootPage, "Copia", 0, 0, 40, 40);
            slot.copy = Picture(slot.prize.rectTransform, "Icono", 0, 0, 30, 30);
            slot.count = Line(slot.prize.rectTransform, "Cantidad", 0, 0, 40, 15, 12, Mint);
            slots.Add(slot);
        }
    }

    private void NextPage()
    {
        if (Busy) return;
        pageIndex = (pageIndex + 1) % ((stake.Count + PageSize - 1) / PageSize);
        PaintPage();
    }

    private static Sprite LootIcon(LuckyDiceStake.Item item, out Color tint)
    {
        // El sprite del suelo puede estar parpadeando cuando se pausa el juego.
        tint = Color.white;
        if (item.Pickup is ArrowPickup arrow) return ArrowSelectorIconFactory.Get(arrow.Type);
        if (item.Pickup is AbilityPickup ability)
        {
            Sprite icon = CatManualArt.Ability(ability.Type);
            if (icon != null) return icon;
        }
        if (item.Pickup is CoinPickup) return CatManualArt.Coins;
        // Los premios de los huevos son virtuales y ya traen su propio icono.
        if (item.Icon == null) return CatManualArt.Crate;
        tint = item.IconTint;
        return item.Icon;
    }

    private void PaintPage()
    {
        int first = pageIndex * PageSize;
        int count = Mathf.Min(PageSize, stake.Count - first);
        if (pageCount != null)
            pageCount.text = (pageIndex + 1) + "/" + ((stake.Count + PageSize - 1) / PageSize);
        bool twoRows = count > PerRow;
        int size = twoRows ? 39 : Mathf.Min(62, 322 / count - 4);
        int step = size + 4;
        for (int i = 0; i < slots.Count; i++)
        {
            LootSlot slot = slots[i];
            slot.item.gameObject.SetActive(i < count);
            slot.prize.gameObject.SetActive(i < count);
            if (i >= count) continue;

            var item = stake[first + i];
            int row = i / PerRow;
            int columns = Mathf.Min(PerRow, count - row * PerRow);
            int x = 566 - (columns * step - 4) / 2 + i % PerRow * step;
            int y = twoRows ? 111 + row * 42 : 152 - size/2;
            Place(slot.item.rectTransform, x, y, size, size);
            Place(slot.prize.rectTransform, x, y + 182, size, size);
            MedievalMenuArt.Style(slot.item, item.Selected ? MedievalMenuArt.RepairActive : MedievalMenuArt.Slot, Color.white);
            MedievalMenuArt.Style(slot.prize, MedievalMenuArt.Slot, item.Selected
                ? new Color32(145, 255, 199, 255) : new Color32(142, 129, 160, 150));
            slot.icon.sprite = slot.copy.sprite = LootIcon(item, out Color tint);
            slot.icon.color = item.Selected ? tint : tint * 0.45f;
            slot.copy.color = tint;
            slot.copy.enabled = slot.count.enabled = item.Selected;
            Place(slot.icon.rectTransform, 6, 6, size-12, size-12);
            int art = size - 17;
            Place(slot.copy.rectTransform, (size-art)/2, 3, art, art);
            Place(slot.count.rectTransform, 0, size-15, size, 13);
        }
    }

    private void RebuildStakeValue()
    {
        stakeValue = LuckyDiceStake.SelectedValue(stake) + stakedEnergy;
        int abilities = 0, arrows = 0, energy = 0;
        foreach (var item in stake)
        {
            if (!item.Selected) continue;
            if (item.IsAbility) abilities++;
            else if (item.Pickup is ArrowPickup) arrows++;
            else energy++;
        }
        chosen.text = (English ? "AT RISK  " : "EN JUEGO  ") + (abilities + arrows + energy) + "/" + stake.Count;
        breakdown.text = (English ? "Abilities " : "Habilidades ") + abilities
            + (English ? "  ·  Arrow packs " : "  ·  Paquetes de flechas ") + arrows
            + (English ? "  ·  Energy " : "  ·  Energía ") + energy;
        riskValue.text = (English ? "Value  " : "Valor  ") + stakeValue;
        fromWallet.text = (English ? "From wallet  " : "De tu saldo  ") + stakedEnergy;
        PaintPage();
        RefreshBet();
    }

    private void Controls()
    {
        Line(lootPage, "Riesgo", 34, 445, 396, 24, 13, Lilac).text =
            English ? "RISK LEVEL" : "NIVEL DE RIESGO";
        for (int level = 0; level < LuckyDiceOdds.TierCount; level++)
        {
            int captured = level;
            var button = MenuButton(lootPage, "Riesgo" + level, LuckyDiceOdds.TierName(level, English),
                82 + level * 100, 488, 94, 38, () => SelectRisk(captured));
            riskButtons.Add(button);
        }

        var back = MenuButton(lootPage, "Anterior", "", 58, 542, 46, 46, () => CycleBet(-1));
        var next = MenuButton(lootPage, "Siguiente", "", 406, 542, 46, 46, () => CycleBet(1));
        MedievalMenuArt.Style(back.image, MedievalMenuArt.Button, Color.white);
        MedievalMenuArt.Style(next.image, MedievalMenuArt.Button, Color.white);
        Picture(back.image.rectTransform, "Flecha", 12, 12, 22, 22).sprite = CatManualArt.Arrow(true);
        Picture(next.image.rectTransform, "Flecha", 12, 12, 22, 22).sprite = CatManualArt.Arrow(false);
        var cycle = MenuButton(lootPage, "CambiarPrediccion", "", 232, 542, 290, 46, () => CycleBet(1));
        MedievalMenuArt.Style(cycle.image, MedievalMenuArt.Slot, Color.white);
        betLabel = cycle.GetComponentInChildren<Text>(true);
        hint = Line(lootPage, "Aviso", 451, 448, 276, 55, 13, Ink);
        rollButton = MenuButton(lootPage, "Apostar", "", 589, 536, 274, 53, Roll);
        MedievalMenuArt.Style(rollButton.image, MedievalMenuArt.MagicHeader, Color.white);
        rollLabel = rollButton.GetComponentInChildren<Text>(true);
        Picture(rollButton.image.rectTransform, "Dado", 13, 8, 37, 37).sprite =
            AbilityHudArt.Get(SpecialAbilityType.DadosDeLaSuerte, 32);
    }

    private void SelectRisk(int level)
    {
        if (Busy) return;
        riskLevel = Mathf.Clamp(level, 0, LuckyDiceOdds.TierCount - 1);
        betIndex = 0;
        RefreshBet();
    }

    private void CycleBet(int step)
    {
        if (Busy) return;
        int count = LuckyDiceOdds.TierFor(riskLevel).Count;
        if (count == 0) return;
        betIndex = (betIndex + step + count) % count;
        RefreshBet();
    }

    private void RefreshBet()
    {
        var tier = LuckyDiceOdds.TierFor(riskLevel);
        if (tier.Count == 0) return;
        bet = tier[betIndex];
        for (int i = 0; i < riskButtons.Count; i++)
            MedievalMenuArt.Style(riskButtons[i].image,
                i == riskLevel ? MedievalMenuArt.RepairActive : MedievalMenuArt.Slot, Color.white);

        // La pluma y el sector dorado comparten el origen de las sumas.
        wheelArc.fillAmount = bet.Probability;
        wheelArc.rectTransform.localRotation = Quaternion.Euler(
            0f, 0f, -LuckyDiceOdds.WinStart(bet) * 360f);
        for (int sum = LuckyDiceOdds.MinSum; sum <= LuckyDiceOdds.MaxSum; sum++)
        {
            bool wins = bet.Wins(sum);
            var number = numbers[sum];
            var tile = number.transform.parent.GetComponent<Image>();
            MedievalMenuArt.Style(tile, wins ? MedievalMenuArt.RepairActive : MedievalMenuArt.Slot, Color.white);
            number.color = wins ? Gold : Lilac;
        }
        wheelPercent.text = (bet.Probability * 100f).ToString("0.00") + "%";
        wheelState.text = English ? "Win chance" : "Probabilidad de ganar";
        betLabel.text = bet.LabelFor(English);

        // Las copias y el saldo se pagan en enteros. Usar el mismo redondeo
        // que Multiply y Win para que el premio mostrado sea el que llega.
        int multiplier = Mathf.RoundToInt(bet.Payout);
        string factor = "x" + multiplier;
        multiplierLabel.text = factor;
        foreach (var slot in slots) slot.count.text = factor;
        prizeValue.text = (English ? "Value  " : "Valor  ") + stakeValue * multiplier;
        profit.text = (English ? "Net gain  +" : "Ganancia  +") + stakedEnergy * (multiplier - 1);
        rollButton.interactable = stakeValue > 0;
        rollLabel.text = English ? "PLACE BET" : "APOSTAR";
        hint.text = stakeValue == 0 ? (English ? "Choose at least one item." : "Selecciona al menos un objeto.")
            : (English ? "Gold numbers win. Otherwise you lose your stake."
                : "Ganas con los números dorados. Si fallas, pierdes lo apostado.");
    }

    private void Roll()
    {
        // LA PUERTA DE UNA SOLA ENTRADA. Dos clics en el mismo cuadro, o un
        // clic mientras ya gira, entran por acá y se van.
        if (resolving || resolved) return;

        if (closing || CardsOpen || stakeValue <= 0 || stakedEnergy > Currency.SpendableAmount) return;
        resolving = true;
        LockNavigation(true);

        if (shell != null) ArcaneAura.RingBurstUi(shell, 22, ArcaneAura.Spark, 240f);

        // Bloquear solo los controles para que el resultado conserve el contraste.
        lootPage.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;
        StartCoroutine(RollRoutine());
    }

    /// <summary>Pone la pluma en una fracción de vuelta. Los enteros se
    /// descartan solos, así que se le puede pasar "tres vueltas y cuarto".</summary>
    private void SetPointer(float turn)
    {
        if (pointerPivot == null) return;

        // Negativo porque el arco gira en sentido horario (`fillClockwise`) y
        // la pluma tiene que acompañarlo: con el signo al revés, la pluma
        // recorrería la rueda en contra de las casillas que está señalando.
        pointerPivot.localRotation = Quaternion.Euler(0f, 0f, -Mathf.Repeat(turn, 1f) * 360f);
    }

    /// <summary>Marca o desmarca un objeto de la apuesta y rehace las cuentas.
    ///
    /// TODO SE RECALCULA DESDE LA LISTA, no se suma y se resta a mano: el valor
    /// apostado, la ganancia posible y las dos columnas salen de volver a
    /// preguntar cuáles están marcados. Llevar un acumulador aparte sería el
    /// camino directo a que el número de arriba y los iconos de abajo digan
    /// cosas distintas.</summary>
    private void ToggleItem(LuckyDiceStake.Item item)
    {
        if (item == null || resolving || resolved) return;

        item.Selected = !item.Selected;

        RebuildStakeValue();
    }

    /// <summary>El botón de siempre: todo lo elegible entra.</summary>
    private void SelectAll()
    {
        if (resolving || resolved) return;

        for (int i = 0; i < stake.Count; i++)
        {
            if (stake[i] != null) stake[i].Selected = true;
        }

        RebuildStakeValue();
    }

    private IEnumerator RollRoutine()
    {
        rollLabel.text = English ? "SPINNING..." : "GIRANDO...";

        // ====================== LA MUSICA ENTRA ANTES QUE LA RUEDA ======================
        //
        // Lo mismo que en la ruleta de cartas (ver `RouletteSong`): la canción
        // de la fiesta del gato, entrando por un punto al azar, y un respiro
        // para que el relevo no llegue de golpe.
        //
        // EL GATO SE SIGUE ESCONDIENDO acá y no aletea, a diferencia de la otra
        // ruleta: en esta tirada el protagonista son los dados, y el gato deja
        // su sitio para que se vean (ver el `SetActive(false)` de abajo, que ya
        // estaba). Lo que esta ruleta gana es la música.
        float leadIn = RouletteSong.Begin();
        while (leadIn > 0f)
        {
            leadIn -= Time.unscaledDeltaTime;
            yield return null;
        }

        hint.text = English ? "Follow the golden feather." : "Sigue la pluma dorada.";
        guide.gameObject.SetActive(false);
        foreach (var face in dice) face.gameObject.SetActive(true);

        // Los dados se animan hacia una única tirada, aun con el juego en pausa.
        int first;
        int second;
        int sum = LuckyDiceOdds.Roll(out first, out second);

        float target = LuckyDiceOdds.SlotCenter(sum);
        float startTurn = Mathf.Repeat(-pointerPivot.localEulerAngles.z / 360f, 1f);
        float turnsToTarget = 3f + Mathf.Repeat(target - startTurn, 1f);

        // Tres vueltas completas y el tramo final hasta el resultado. Antes
        // se sumaban 3.5 vueltas y luego se corregía la media vuelta sobrante:
        // la pluma quedaba al lado opuesto y saltaba al destino al parar.
        const float duration = 1.6f;

        float spun = 0f;

        while (spun < duration)
        {
            spun += Time.unscaledDeltaTime;

            // Frenando sobre el final, como una ruleta: la última vuelta se
            // arrastra. Sin esto se para en seco y parece que se trabó.
            float t = Mathf.Clamp01(spun / duration);
            float eased = 1f - Mathf.Pow(1f - t, 3f);

            SetPointer(startTurn + eased * turnsToTarget);
            int step = Mathf.FloorToInt(eased * 30f);
            ShowDice(1 + step % LuckyDiceOdds.Faces, LuckyDiceOdds.Faces - (step * 5) % LuckyDiceOdds.Faces);

            yield return null;
        }

        SetPointer(target);

        // Se acabó el giro: la canción de antes vuelve por donde iba.
        RouletteSong.End();

        ShowDice(first, second);
        wheelPercent.text = sum.ToString();
        wheelState.text = first + " + " + second;
        numbers[sum].transform.parent.localScale = Vector3.one * 1.08f;
        hint.text = (English ? "Landed on " : "Cayó en ") + sum;

        yield return new WaitForSecondsRealtime(0.7f);

        bool won = bet.Wins(sum);

        resolved = true;

        if (won) Win();
        else yield return StartCoroutine(LoseRoutine());
    }

    private void Win()
    {
        int multiplier = Mathf.RoundToInt(bet.Payout);

        // LO NO APOSTADO NI SE MULTIPLICA NI SE TOCA: se queda en el piso tal
        // como estaba, que es exactamente lo que el jugador eligió al
        // desmarcarlo.
        int placed = LuckyDiceStake.Multiply(LuckyDiceStake.SelectedOnly(stake), bet.Payout);

        // LA ENERGÍA DEL BOLSILLO SÍ SE PAGA EN ENERGÍA, porque energía era.
        // Lo del PISO se paga en loot (ver `LuckyDiceStake.Multiply`); lo que
        // el jugador puso de su bolsillo no tiene forma de objeto, así que
        // devolverlo multiplicado en monedas es lo único coherente.
        if (stakedEnergy > 0) Currency.Add(stakedEnergy * (multiplier - 1));

        wheelPercent.text = English ? "YOU WIN!" : "¡GANASTE!";
        wheelPercent.color = Mint;
        wheelState.text = "x" + multiplier;
        rollLabel.text = English ? "BET WON" : "APUESTA GANADA";
        if (placed > 0 && stake[0].GrantCopies == null)
            hint.text = (English ? "New items on the floor  " : "Objetos nuevos en el suelo  ") + placed;
        ArcaneAura.RingBurstUi(guide.parent as RectTransform, 22, ArcaneAura.Spark, 140f);

        StartCoroutine(CloseAfter(2.2f));
    }

    private IEnumerator LoseRoutine()
    {
        wheelPercent.text = English ? "NO LUCK" : "SIN SUERTE";
        wheelPercent.color = MedievalMenuArt.Danger;
        rollLabel.text = English ? "BET LOST" : "APUESTA PERDIDA";

        // La energía del bolsillo se va acá, en la misma línea de tiempo: no
        // puede quedar un camino en el que el loot se pierda y la energía no, o
        // al revés.
        if (stakedEnergy > 0) Currency.Add(-stakedEnergy);

        List<LuckyDiceStake.Item> lost = LuckyDiceStake.SelectedOnly(stake);

        // ====================== NO SE DESTRUYE ACA, Y NO VUELA AL DADO ======================
        //
        // Antes pasaban las dos cosas: `LuckyDiceStake.Consume` destruía los
        // objetos en el acto y `LootAbsorption` hacía volar un dibujo de cada
        // uno hasta el ícono del dado, acá adentro del panel.
        //
        // Se pidió lo contrario, y el motivo es bueno: eso ocurría DENTRO de
        // la ventana, con el juego pausado, y terminaba antes de que el
        // jugador volviera al mundo — o sea que el piso cambiaba sin que
        // nadie viera el cambio. Ahora el loot sigue donde estaba, deja de
        // poder recogerse ya mismo, y se va del nivel por abajo cuando esta
        // mesa se cierra y el jugador puede mirarlo. Ver `LootWithdrawal`.
        //
        // La mesa no espera a nada de eso: la retirada ocurre después de que
        // se cierre, y el techo de tres segundos que había acá para esperar
        // el aviso de la animación se fue con ella.
        LootWithdrawal.Claim(lost);

        yield return new WaitForSecondsRealtime(1.1f);

        Close();
    }

    private IEnumerator CloseAfter(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);

        Close();
    }

    private void Close()
    {
        // CERRAR SIN APOSTAR NO TOCA NADA. `Consume` y `Multiply` solo se
        // llaman al resolver, así que salir de la mesa deja el piso exactamente
        // como estaba — que es lo que el encargo pide para la cancelación.
        if (closing || (Busy && !resolved)) return;
        closing = true;
        // Los huevos entregan premios virtuales a la mesa. Los que no se
        // apostaron siguen siendo del jugador aunque haya comprado una carta.
        foreach (var item in stake)
        {
            if (item == null || item.GrantCopies == null || (resolved && item.Selected)) continue;
            item.GrantCopies(1);
        }
        if (root != null) Destroy(root);
    }

    /// <summary>Devolver el tiempo va acá y no en `Close`, porque `Close` no es
    /// la única forma de que esta mesa desaparezca: la tecla R recarga la
    /// escena y destruye el panel sin pasar por ningún botón. Restaurándolo en
    /// `Close`, eso dejaría el juego congelado para siempre.</summary>
    private void OnDestroy()
    {
        if (magic != null) Currency.ReleaseReservation(magic);
        IsOpen = false;
        GameplayTimeScale.Release(this);
        GameplayHudHider.Show();

        // Y los iconos que estuvieran volando: cuelgan del Canvas y no de
        // esta mesa, asi que sin esto se quedan dando vueltas sobre el
        // gameplay (ver `LootAbsorption.StopCurrent`).
        LootAbsorption.StopCurrent();

        // Y se devuelve la voz. Va en `OnDestroy` y no en `Close` porque la
        // mesa se puede ir por varios caminos y todos pasan por destruirla.
        AbilityUnlockBanner.ResumeAfterGameOver();
        OverlaySpeechBubble.ResumeAfterGameOver();
        GameplayBlur.Hide();
    }

    // ==================================================== utilería

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
