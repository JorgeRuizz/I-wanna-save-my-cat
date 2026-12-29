using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static StatusCardLayout;

/// <summary>La pestaña de magia comparte la pausa y el cierre de LuckyDicePanel.</summary>
internal sealed class MagicCardRoulette
{
    internal const int Price = 10;
    private const float Speed = 0.88f;
    private const float AutoStop = 6f;
    private static readonly Color Pink = new Color32(255, 157, 199, 255);
    private static readonly Color Lilac = new Color32(202, 163, 255, 255);
    private static bool English => GameLanguage.IsEnglish;

    private struct Card
    {
        internal bool blessed;
        internal int art;
        internal RiftCurseKind curse;
    }

    // Miniaturas de 17 × 23. El borde de oro marca la carta bajo la pluma.
    private static readonly Sprite[] frames = new Sprite[3];

    private static Sprite Frame(int style)
    {
        if (frames[style] != null) return frames[style];
        string[] rows =
        {
            "..ooooooooooooo..",
            ".owAAABwwwBAAAwo.",
            "owBKKKKKAKKKKKBwo",
            "oABKKKKBBBKKKKBAo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKKKKKKKKBo",
            "oBKKKKKKAKKKKKKBo",
            "oABKKBBBwBBBKKBAo",
            "owBKKKKKAKKKKKBwo",
            ".oAAAAABABAAAAAo.",
            "..ooooooooooooo.."
        };
        for (int y = 0; y < rows.Length; y++)
            rows[y] = rows[y].Replace('A', "xqa"[style]).Replace('B', "zp9"[style])
                .Replace('K', "ZPO"[style]);
        return frames[style] = AbilityHudArt.Render("Naipe" + style, rows);
    }

    private readonly List<Card> deck = new List<Card>();
    private readonly List<Image> slots = new List<Image>();
    private readonly RectTransform wheel;
    private readonly System.Action<bool> lockNavigation;
    private readonly Text wallet, hint, actionText, caption, detail, oddsGood, oddsBad;
    private readonly Button action;
    private readonly CurseFace curseFace;
    private readonly BlessingFace blessingFace;
    private readonly RectTransform cat;
    private int winner, visible = -1;
    private float turn, elapsed, startTurn, distance, duration;
    private bool braking, dealt;
    internal bool Busy { get; private set; }

    internal MagicCardRoulette(RectTransform page, System.Action<bool> lockNavigation)
    {
        this.lockNavigation = lockNavigation;
        wheel = LuckyDicePanel.WheelBase(page, out cat);
        caption = LuckyDicePanel.Line(wheel, "Fase", 76, 165, 184, 26, 14, MedievalMenuArt.Gold);
        detail = LuckyDicePanel.Line(wheel, "PrecioOTiempo", 107, 196, 122, 28, 13, MedievalMenuArt.Text);

        var pointer = Picture(page, "Pluma", 186, 58, 14, 36);
        pointer.sprite = GambleWheelSpriteFactory.Pointer;
        pointer.color = MedievalMenuArt.Gold;
        pointer.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        pointer.rectTransform.anchoredPosition = new Vector2(193, -76);
        pointer.rectTransform.localEulerAngles = new Vector3(0, 0, 180);

        var holder = new GameObject("Carta", typeof(RectTransform)).GetComponent<RectTransform>();
        holder.SetParent(page, false);
        Place(holder, 564, 71, (int)AbilityCardFactory.CardWidth, (int)AbilityCardFactory.CardHeight);
        holder.pivot = new Vector2(0.5f, 1f);
        holder.localScale = Vector3.one * 1.54f;
        blessingFace = new BlessingFace(holder);
        curseFace = new CurseFace(holder);

        LuckyDicePanel.TableFoot(page);
        oddsGood = LuckyDicePanel.Line(page, "Benditas", 30, 450, 209, 29, 13, Pink);
        oddsBad = LuckyDicePanel.Line(page, "Malditas", 240, 450, 209, 29, 13, Lilac);
        Picture(page, "Monedas", 116, 504, 36, 36).sprite = CatManualArt.Coins;
        wallet = LuckyDicePanel.Line(page, "Saldo", 158, 503, 220, 39, 16, MedievalMenuArt.Gold);
        hint = LuckyDicePanel.Line(page, "Consejo", 451, 448, 276, 55, 12, MedievalMenuArt.Text);
        action = LuckyDicePanel.MenuButton(page, "ComprarODetener", "", 589, 536, 274, 53, Press);
        actionText = action.GetComponentInChildren<Text>(true);
        MedievalMenuArt.Style(action.image, MedievalMenuArt.MagicHeader, Color.white);
    }

    internal void Show()
    {
        if (Busy) return;
        if (deck.Count == 0)
        {
            PrepareDeck();
            Arrange();
            caption.text = English ? "PREVIEW" : "VISTA PREVIA";
            detail.text = English ? Price + " coins" : Price + " monedas";
        }
        RefreshPurchase();
    }

    private void RefreshPurchase()
    {
        wallet.text = (English ? "Balance  " : "Saldo  ") + Currency.SpendableAmount;
        actionText.text = (dealt ? (English ? "SPIN AGAIN" : "OTRA TIRADA")
            : (English ? "BUY A CARD" : "COMPRAR CARTA")) + "  ·  " + Price;
        action.interactable = false;
        if (RiftCurse.PendingMarkExists)
            hint.text = English ? "Wait for the pending curse to resolve." : "Espera a que se resuelva la marca pendiente.";
        else if (!RiftCurse.CanReceiveBlessing)
            hint.text = English ? "No upgrades can receive a blessing." : "No hay mejoras que puedan recibir una bendición.";
        else if (Currency.SpendableAmount < Price)
            hint.text = English ? "Not enough coins for a spin." : "Necesitas más monedas para girar.";
        else
        {
            hint.text = English ? "A new card replaces your active one." : "La nueva carta sustituye a la que tengas activa.";
            action.interactable = true;
        }
    }

    private void PrepareDeck()
    {
        // Cada ilustración bendita y cada maldición válida tienen un lugar.
        deck.Clear();
        for (int i = 0; i < BlessingFolio.Count; i++)
            deck.Add(new Card { blessed = true, art = i });
        foreach (var kind in RiftCurse.Available())
            deck.Add(new Card { curse = kind });

        int good = Mathf.RoundToInt(100f * BlessingFolio.Count / deck.Count);
        oddsGood.text = (English ? "Blessing  " : "Bendición  ") + good + "%";
        oddsBad.text = (English ? "Curse  " : "Maldición  ") + (100 - good) + "%";

        for (int i = deck.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            Card temp = deck[j];
            deck[j] = deck[i];
            deck[i] = temp;
        }

        while (slots.Count < deck.Count)
        {
            var slot = Picture(wheel, "Naipe", 0, 0, 34, 46);
            var rect = slot.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            var art = Picture(rect, "Emblema", 0, 0, 26, 26);
            var icon = art.rectTransform;
            icon.anchorMin = icon.anchorMax = icon.pivot = new Vector2(0.5f, 0.5f);
            icon.anchoredPosition = Vector2.zero;
            slots.Add(slot);
        }
        for (int i = 0; i < slots.Count; i++)
        {
            slots[i].gameObject.SetActive(i < deck.Count);
            if (i >= deck.Count) continue;
            Card card = deck[i];
            var frame = slots[i];
            frame.sprite = Frame(card.blessed ? 0 : 1);
            var art = frame.transform.GetChild(0).GetComponent<Image>();
            art.sprite = card.blessed ? BlessingFolio.Illustration(card.art) : CurseIconFactory.For(card.curse);
        }
        visible = -1;
        turn = 0f;
    }

    private void Press()
    {
        if (Busy)
        {
            if (!braking) Brake();
            return;
        }
        if (!action.interactable || TutorialLevel.IsActive) return;
        RefreshPurchase();
        if (!action.interactable) return;
        if (!Currency.TryReserve(this, Price))
        {
            hint.text = English ? "Another purchase is pending." : "Hay otra compra pendiente.";
            return;
        }
        Busy = true;
        lockNavigation(true);
        PrepareDeck();
        // La pluma llega a la carta sorteada aunque cambien los FPS o el tiempo de frenada.
        winner = Random.Range(0, deck.Count);
        braking = false;
        elapsed = 0f;
        Arrange();
        caption.text = English ? "SPINNING" : "GIRANDO";
        detail.text = English ? Price + " coins" : Price + " monedas";
        wallet.text = (English ? "Balance  " : "Saldo  ") + Currency.SpendableAmount;
        actionText.text = English ? "STOP" : "DETENER";
        hint.text = English ? "Stop the wheel or let it slow down on its own." : "Detén la rueda o deja que frene sola.";
    }

    private void Brake()
    {
        braking = true;
        elapsed = 0f;
        startTurn = turn;
        distance = 0.65f + Mathf.Repeat(winner / (float)deck.Count - startTurn - 0.65f, 1f);
        duration = 2f * distance / Speed;
        action.interactable = false;
        actionText.text = English ? "SLOWING DOWN..." : "FRENANDO...";
        hint.text = English ? "The feather marks your card." : "La pluma señala tu carta.";
    }

    internal void Tick(float dt)
    {
        if (!Busy) return;
        elapsed += dt;
        if (!braking)
        {
            turn = Mathf.Repeat(turn + dt * Speed, 1f);
            Arrange();
            if (elapsed >= AutoStop) Brake();
            return;
        }
        float t = Mathf.Clamp01(elapsed / duration);
        turn = startTurn + distance * t * (2f - t);
        if (t >= 1f) turn = winner / (float)deck.Count;
        Arrange();
        if (t >= 1f) Settle();
    }

    private void Arrange()
    {
        int selected = Mathf.RoundToInt(turn * deck.Count) % deck.Count;
        for (int i = 0; i < deck.Count; i++)
        {
            float a = (i / (float)deck.Count - turn) * (2f * Mathf.PI);
            var rect = slots[i].rectTransform;
            rect.anchoredPosition = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * 137f;
            rect.localScale = Vector3.one * (i == selected ? 1.16f : 0.93f);
        }
        cat.anchoredPosition = new Vector2(108, -98 + 5f * Mathf.Sin(turn * 4f * Mathf.PI));
        if (visible == selected) return;
        if (visible >= 0) slots[visible].sprite = Frame(deck[visible].blessed ? 0 : 1);
        slots[selected].sprite = Frame(2);
        visible = selected;
        Card card = deck[visible];
        blessingFace.Card.Root.gameObject.SetActive(card.blessed);
        curseFace.Card.Root.gameObject.SetActive(!card.blessed);
        if (card.blessed) blessingFace.Preview(card.art);
        else curseFace.Show(card.curse, true);
    }

    private void Settle()
    {
        Card card = deck[winner];
        bool reserved = Currency.HasReservation(this);
        Currency.ReleaseReservation(this);
        bool paid = reserved && !TutorialLevel.IsActive && !RiftCurse.PendingMarkExists
            && Currency.TrySpend(Price);
        bool granted = paid && (card.blessed ? BlessingCard.Grant(card.art)
            : RiftCurse.ActivateFromWheel(card.curse));
        if (paid && !granted) Currency.Add(Price);
        Busy = false;
        lockNavigation(false);
        dealt = granted;
        RefreshPurchase();
        if (!granted)
        {
            caption.text = English ? "CANCELLED" : "CANCELADA";
            hint.text = English ? "No card was applied. No coins spent." : "La carta no se pudo aplicar. No se cobró la tirada.";
            return;
        }
        if (card.blessed)
        {
            blessingFace.Show(BlessingCard.Title, BlessingCard.Quote, BlessingCard.Art());
            blessingFace.Tick(BlessingCard.SecondsLeft);
        }
        else curseFace.Show(card.curse);
        int seconds = Mathf.CeilToInt(card.blessed ? BlessingCard.SecondsLeft : RiftCurse.SecondsLeft);
        detail.text = seconds / 60 + ":" + (seconds % 60).ToString("00");
        caption.text = card.blessed ? (English ? "BLESSING!" : "¡BENDICIÓN!")
            : (English ? "CURSE!" : "¡MALDICIÓN!");
        ArcaneAura.RingBurstUi(wheel, 22, ArcaneAura.Spark, 140f);
    }
}
