using UnityEngine;
using UnityEngine.UI;
using static StatusCardLayout;

/// <summary>Una segunda cara de la carta de estado. Comparte el anclaje,
/// el reloj de juego y la visibilidad con la maldición.</summary>
internal sealed class BlessingFace
{
    internal readonly AbilityCardFactory.Card Card;
    private readonly Text benefit;
    private readonly Text time;
    private readonly Image icon;
    private readonly Image[] gems = new Image[10];
    private int lastSecond, lastBase, lastExtra;
    private bool english;
    private static readonly Color Ivory = new Color32(255, 237, 218, 255);

    internal BlessingFace(RectTransform parent)
    {
        Card = AbilityCardFactory.Build(parent);
        Prepare(Card, "CartaDeBendicion", BlessingFolio.Frame, false);
        RectTransform root = Card.Root;
        icon = Picture(root, "Premio", 13, 188, 28, 28);
        benefit = Label(root, "Mejora", 43, 184, 97, 21);
        benefit.color = Ivory;
        for (int i = 0; i < gems.Length; i++)
            gems[i] = Picture(root, "Nivel" + i, 0, 0, 9, 11);
        time = Label(parent, "Duración", 112, 231, 40, 16);
        time.gameObject.SetActive(false);
    }

    internal void SetVisible(bool visible)
    {
        Card.Root.gameObject.SetActive(visible);
        time.gameObject.SetActive(visible);
    }

    internal void Preview(int index)
    {
        Show(BlessingFolio.Title(index), BlessingFolio.Quote(index),
            BlessingFolio.Illustration(index), true);
    }

    internal void Show(string title, string quote, Sprite art, bool preview = false)
    {
        english = GameLanguage.IsEnglish;
        AbilityCardFactory.FillPlain(Card, english ? "BLESSING" : "BENDICIÓN", title, quote,
            art, BlessingIconFactory.Pink);
        Card.Frame.color = Color.white;
        Card.Name.color = Ivory;
        Card.Family.color = MedievalMenuArt.Gold;
        Card.Effect.color = new Color32(63, 23, 48, 255);
        icon.sprite = preview ? BlessingIconFactory.Heart : BlessingCard.BonusIcon;
        Place(benefit.rectTransform, 43, 184, 97, preview ? 36 : 21);
        if (preview)
        {
            benefit.text = english ? "Random boost" : "Mejora al azar";
            foreach (Image pip in gems) pip.enabled = false;
        }
        lastSecond = lastBase = lastExtra = -1;
    }

    internal void Tick(float seconds)
    {
        if (english != GameLanguage.IsEnglish)
            Show(BlessingCard.Title, BlessingCard.Quote, BlessingCard.Art());
        int count = Mathf.Max(0, Mathf.CeilToInt(seconds));
        if (lastSecond != count)
        {
            lastSecond = count;
            time.text = count/60 + ":" + (count%60).ToString("00");
            time.color = count <= 10 ? BlessingIconFactory.Light : Ivory;
        }
        int owned, extra, max;
        BlessingCard.Levels(out owned, out extra, out max);
        if (lastBase == owned && lastExtra == extra) return;
        lastBase = owned;
        lastExtra = extra;
        benefit.text = BlessingCard.BonusName + "  +" + extra;
        int step = max == 5 ? 17 : 10;
        for (int i = 0; i < gems.Length; ++i)
        {
            Image pip = gems[i];
            pip.enabled = i < max;
            if (!pip.enabled) continue;
            pip.sprite = BlessingFolio.Pip(i < owned ? 1 : i < owned + extra ? 2 : 0);
            Place(pip.rectTransform, 42 + (100 - step * max)/2 + step*i, 206, step-1, 12);
        }
    }
}
