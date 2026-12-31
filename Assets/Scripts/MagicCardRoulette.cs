using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using static StatusCardLayout;

/// <summary>La pestaña de magia comparte la pausa y el cierre de LuckyDicePanel.</summary>
internal sealed class MagicCardRoulette
{
    internal const int Price = 10;
    // Una casilla por dibujo. El anillo interior se intercala con el exterior.
    // Con un total impar queda un hueco interior, nunca una carta de premio extra.
    private int Positions => deck.Count + (deck.Count & 1);
    private float Speed => 24f / Positions;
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
    private readonly Button action, previous, next;
    private readonly Text position;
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
        caption = LuckyDicePanel.Line(wheel, "Fase", 92, 155, 152, 25, 14, MedievalMenuArt.Gold);
        detail = LuckyDicePanel.Line(wheel, "PrecioOTiempo", 107, 181, 122, 23, 13, MedievalMenuArt.Text);

        position = LuckyDicePanel.Line(wheel, "NúmeroDeCarta", 118, 206, 100, 22, 12, Lilac);
        previous = LuckyDicePanel.MenuButton(page, "CartaAnterior", "<", 407, 250, 52, 60, () => Browse(-1));
        next = LuckyDicePanel.MenuButton(page, "CartaSiguiente", ">", 719, 250, 52, 60, () => Browse(1));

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
            Browse(1);
        }
        RefreshPurchase();
    }

    // Leer una ficha no reserva monedas ni ejecuta su efecto.
    private void Browse(int delta)
    {
        if (Busy || deck.Count == 0) return;
        int index = (visible + delta + deck.Count) % deck.Count;
        turn = index / (float)Positions;
        Arrange();
        caption.text = English ? "PREVIEW" : "VISTA PREVIA";
        detail.text = English ? Price + " coins" : Price + " monedas";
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
            var art = Picture(rect, "Emblema", 0, 0, 28, 26);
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
        previous.interactable = next.interactable = false;
        lockNavigation(true);
        PrepareDeck();

        // ====================== LA MUSICA ENTRA ANTES QUE LA RUEDA ======================
        //
        // Pedido: la canción de la fiesta del gato mientras gira, entrando por
        // un punto al azar, y un respiro antes de mover la rueda para que el
        // relevo con la canción anterior no se sienta de golpe.
        //
        // `leadIn` es lo que `RouletteSong` pide esperar — y es cero cuando no
        // hubo nada que poner, así que una partida sin el archivo de música
        // gira igual de rápido que antes.
        leadIn = RouletteSong.Begin();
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
        // Recorre al menos seis fichas. La velocidad inicial del frenado
        // coincide con el giro, incluso si se pulsa Detener muy pronto.
        float minimum = 6f / Positions;
        distance = minimum + Mathf.Repeat(winner / (float)Positions - startTurn - minimum, 1f);
        duration = 2f * distance / Speed;
        action.interactable = false;
        actionText.text = English ? "SLOWING DOWN..." : "FRENANDO...";
        hint.text = English ? "The feather marks your card." : "La pluma señala tu carta.";
    }

    /// <summary>Lo que falta de la entrada de la música antes de que la rueda
    /// se mueva. Ver `RouletteSong.LeadInSeconds`.</summary>
    private float leadIn;

    internal void Tick(float dt)
    {
        if (!Busy) return;

        // LA RUEDA ESPERA, PERO EL GATO NO: durante la entrada de la música el
        // gato ya está aleteando. Una rueda quieta con un gato quieto parece
        // que el juego se colgó; aleteando se lee como que está tomando
        // impulso, que es exactamente lo que está pasando.
        if (leadIn > 0f)
        {
            leadIn -= dt;
            flap += dt;
            Arrange();
            return;
        }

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
        if (t >= 1f) turn = winner / (float)Positions;
        Arrange();
        if (t >= 1f) Settle();
    }

    private void Arrange()
    {
        int count = Positions;
        float cursor = Mathf.Repeat(turn, 1f) * count;
        int selected = Mathf.RoundToInt(cursor) % count;
        if (selected == deck.Count)
            selected = cursor < deck.Count ? deck.Count - 1 : 0;

        for (int i = 0; i < deck.Count; i++)
        {
            bool outer = (i & 1) == 0;
            float a = (i / (float)count - turn) * (2f * Mathf.PI);
            var rect = slots[i].rectTransform;
            rect.anchoredPosition = new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (outer ? 148f : 111f);
            // La diagonal de cada miniatura cabe en su cuerda del círculo,
            // también al resaltar la seleccionada. Los dibujos se mantienen verticales.
            float scale = outer ? 0.64f : 0.48f;
            rect.localScale = Vector3.one * (i == selected ? scale + 0.035f : scale);
        }
        // ====================== EL GATO VUELA, NO FLOTA ======================
        //
        // Antes esto era solo la Y: subía y bajaba con las alas clavadas. El
        // bamboleo se queda —es lo que lo despega del disco— pero ahora las
        // alas baten, y las dos cosas van al MISMO ritmo: el cuerpo sube
        // cuando el ala termina de bajar, que es de donde sale el empuje.
        flap += Time.unscaledDeltaTime;

        int frame = Mathf.FloorToInt(flap * FlapsPerSecond) % CatManualArt.FlapFrames;

        // `WheelBase` devuelve el recuadro, no el dibujo. Se pide una vez y se
        // guarda: buscarlo cada cuadro sería un `GetComponent` por frame para
        // algo que no cambia nunca.
        if (catImage == null && cat != null) catImage = cat.GetComponent<Image>();
        if (catImage != null) catImage.sprite = CatManualArt.FamiliarFlap(frame);

        cat.anchoredPosition = new Vector2(108, -95 + 4f * Mathf.Sin(turn * 4f * Mathf.PI));
        if (visible == selected) return;
        if (visible >= 0) slots[visible].sprite = Frame(deck[visible].blessed ? 0 : 1);
        slots[selected].sprite = Frame(2);
        visible = selected;
        position.text = (selected + 1) + " / " + deck.Count;
        Card card = deck[visible];
        blessingFace.Card.Root.gameObject.SetActive(card.blessed);
        curseFace.Card.Root.gameObject.SetActive(!card.blessed);
        if (card.blessed) blessingFace.Preview(card.art);
        else curseFace.Show(card.curse, true);
    }

    /// <summary>Cuántas posturas de ala pasan por segundo. Seis cuadros a
    /// nueve por segundo son vuelta y media de aleteo por segundo: el ritmo de
    /// un pájaro chico, que es lo que un gato de este tamaño necesitaría para
    /// sostenerse.</summary>
    private const float FlapsPerSecond = 9f;

    private float flap;
    private Image catImage;

    private void Settle()
    {
        // La fiesta se acaba con el giro: la canción vuelve a ser la de antes,
        // desde el compás en el que se había quedado.
        RouletteSong.End();

        Card card = deck[winner];
        bool reserved = Currency.HasReservation(this);
        Currency.ReleaseReservation(this);
        bool paid = reserved && !TutorialLevel.IsActive && !RiftCurse.PendingMarkExists
            && Currency.TrySpend(Price);
        bool granted = paid && (card.blessed ? BlessingCard.Grant(card.art)
            : RiftCurse.ActivateFromWheel(card.curse));
        if (paid && !granted) Currency.Add(Price);
        Busy = false;
        previous.interactable = next.interactable = true;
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
