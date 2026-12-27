using System.Collections.Generic;
using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El cartel de elección que sale al tocar un Centro de Energía dormido (ver
/// `DormantEnergyCenter`): cuánta energía le donás para despertarlo.
///
/// Usa el mismo estilo que el resto de los avisos del juego
/// (`ScreenBannerFactory` — panel oscuro arriba, titular dorado, subtítulo
/// gris, franjas rojas), y le agrega lo que ningún otro cartel tiene: un
/// resumen de lo que el Centro trae puesto, y botones.
///
/// Es la única pantalla del juego que PAUSA (`Time.timeScale = 0`): es una
/// decisión que no se puede deshacer en toda la partida, así que tomarla con
/// goblins encima sería una trampa. Todo acá corre con
/// `Time.unscaledDeltaTime` por el mismo motivo.
/// </summary>
public class EnergyDonationDialog : MonoBehaviour
{
    private static readonly Color RecommendedColor = new Color(0.35f, 0.75f, 0.4f);
    private static readonly Color NeutralColor = new Color(0.22f, 0.23f, 0.3f);
    private static readonly Color GreedColor = new Color(0.4f, 0.2f, 0.22f);

    private ScreenBannerFactory.Parts parts;
    private Action<EnergyDonationChoice, EnergyDonation.Plan> onChosen;
    private readonly Dictionary<EnergyDonationChoice, EnergyDonation.Plan> plans = new Dictionary<EnergyDonationChoice, EnergyDonation.Plan>();
    private bool pauseCaptured;
    private bool pauseRestored;

    /// <summary>Arma y muestra el cartel. El callback recibe lo que el
    /// jugador eligió; el cartel se cierra solo antes de llamarlo.</summary>
    public static EnergyDonationDialog Show(Action<EnergyDonationChoice, EnergyDonation.Plan> onChosen)
    {
        ScreenBannerFactory.Parts parts = ScreenBannerFactory.Build("CartelDeDonacion",
            new Vector2(0f, -40f), ScreenBannerFactory.StoryHeadlineFontSize, ScreenBannerFactory.StorySubtitleFontSize);

        if (parts == null)
        {
            if (onChosen != null) onChosen(EnergyDonationChoice.Nada, EnergyDonation.CreatePlan(EnergyDonationChoice.Nada, 1));
            return null;
        }

        EnergyDonationDialog dialog = parts.Root.AddComponent<EnergyDonationDialog>();
        dialog.parts = parts;
        dialog.onChosen = onChosen;
        dialog.Build();

        return dialog;
    }

    /// <summary>La pantalla que se abre cuando el Centro YA despertó: qué
    /// energía se fue y qué se compró con ella.
    ///
    /// POR QUE ES UNA PANTALLA Y NO UN CARTEL. Esto estaba como aviso
    /// temporizado arriba de la pantalla, de los que se van solos a los pocos
    /// segundos. Pero es el resultado de la única decisión irreversible del
    /// nivel —el jugador acaba de entregar su energía— y encima la lista de lo
    /// que compró puede ser larga. Un texto que se borra solo mientras lo estás
    /// leyendo es la peor forma posible de entregar justo esa información.
    ///
    /// SIN RELOJ: se cierra con el botón y no antes. Que el jugador decida
    /// cuándo terminó de leer es lo que convierte el momento en una
    /// recompensa en vez de en un aviso que se perdió.
    ///
    /// REUSA EL MISMO PANEL que la pregunta de la donación — es la segunda
    /// mitad de la misma escena, así que tiene que verse como su continuación y
    /// no como otra ventana.</summary>
    public static EnergyDonationDialog ShowAwakening(EnergyDonation.Result result, System.Action onClose)
    {
        ScreenBannerFactory.Parts parts = ScreenBannerFactory.Build("CartelDeDespertar",
            new Vector2(0f, -40f), ScreenBannerFactory.StoryHeadlineFontSize, ScreenBannerFactory.StorySubtitleFontSize);

        if (parts == null)
        {
            if (onClose != null) onClose();
            return null;
        }

        EnergyDonationDialog dialog = parts.Root.AddComponent<EnergyDonationDialog>();
        dialog.parts = parts;
        dialog.onClose = onClose;
        try
        {
            dialog.BuildAwakening(result);
        }
        catch (Exception exception)
        {
            dialog.RestorePreviousTimeScale();
            UnityEngine.Object.Destroy(parts.Root);
            Debug.LogException(exception);
        }

        return dialog;
    }

    private System.Action onClose;

    /// <summary>Cuántos dones se listan uno por uno antes de resumir. Ver
    /// `BuildAwakening`: el límite existe para que el panel no se salga de la
    /// pantalla.</summary>
    private const int MaxListedPurchases = 7;

    private void BuildAwakening(EnergyDonation.Result result)
    {
        parts.Headline.text = "DESPIERTA";
        parts.Subtitle.text = "Tu energía entra en él y el corazón vuelve a latir.";

        pauseCaptured = true;
        GameplayTimeScale.RequestPause(this);

        // LAS CUENTAS, UNA POR LINEA Y CON SU NUMERO.
        //
        // Antes esto era una frase sola con los tres números metidos adentro
        // ("donaste 40, se derramaron 6, despertó con 3 dones"). Leerla pedía
        // separar a mano lo que es una cuenta de lo que es relato. En renglones
        // la cuenta se lee de un vistazo, y el relato queda arriba donde
        // corresponde.
        CreateLine(18, FontStyle.Bold, new Color(1f, 0.92f, 0.65f)).text =
            "Energía donada:   " + result.Donated;

        if (result.Lost > 0)
        {
            CreateLine(16, FontStyle.Normal, new Color(1f, 0.6f, 0.55f)).text =
                "Se derramó en el camino:   " + result.Lost;
        }

        CreateLine(16, FontStyle.Normal, new Color(0.7f, 0.95f, 1f)).text =
            "Llegó a su corazón:   " + result.Spent;

        CreateLine(14, FontStyle.Normal, new Color(0.6f, 0.62f, 0.68f)).text = " ";

        // Y LO QUE COMPRO, UNO POR RENGLON.
        //
        // Antes iban todos pegados con comas en la misma frase. Con tres o
        // cuatro dones eso es un bloque de texto donde no se distingue dónde
        // termina uno y empieza el otro — justo lo que el jugador quiere mirar
        // con detalle, porque es lo que se llevó a cambio de su energía.
        if (result.Purchases.Count == 0)
        {
            CreateLine(16, FontStyle.Italic, new Color(0.78f, 0.8f, 0.85f)).text =
                "No alcanzó para ningún don. Late, y eso ya es algo.";
        }
        else
        {
            CreateLine(17, FontStyle.Bold, new Color(1f, 0.92f, 0.65f)).text =
                "Despertó sabiendo:";

            // CON MUCHOS DONES SE RESUME EL FINAL.
            //
            // "Darlo todo" puede comprar una lista larga, y una lista larga
            // estira el panel hasta salirse de la pantalla — con lo cual los
            // últimos renglones quedan fuera y el jugador no los ve nunca. Es
            // el mismo problema que el texto cortado, por el camino opuesto.
            //
            // Mostrando los primeros y contando el resto, la pantalla siempre
            // entra y no se pierde la información: el número final dice que
            // hubo más.
            int shown = Mathf.Min(result.Purchases.Count, MaxListedPurchases);

            for (int i = 0; i < shown; i++)
            {
                CreateLine(16, FontStyle.Normal, new Color(0.88f, 0.95f, 0.9f)).text =
                    "   •   " + result.Purchases[i];
            }

            int rest = result.Purchases.Count - shown;

            if (rest > 0)
            {
                CreateLine(16, FontStyle.Italic, new Color(0.78f, 0.8f, 0.85f)).text =
                    "   •   y " + rest + (rest == 1 ? " don más." : " dones más.");
            }
        }

        AddCloseButton("CONTINUAR");

        // `ScreenBannerFactory.Build` entrega el Root apagado y como aviso
        // pasivo. La pregunta ya lo activa en `Build`; esta segunda pantalla
        // omitía ambos pasos: pausaba el juego, pero dejaba oculto el único
        // botón que podía cerrarla. Habilitar el panel y sus raycasts permite
        // leer el resultado y continuar sin recurrir a una pausa manual.
        parts.TopAccent.transform.SetAsFirstSibling();
        parts.BottomAccent.transform.SetAsLastSibling();
        if (parts.Group != null)
        {
            parts.Group.blocksRaycasts = true;
            parts.Group.interactable = true;
        }

        parts.Root.SetActive(true);
        parts.Root.transform.SetAsLastSibling();
        ScreenBannerFactory.FitModal(parts);
    }

    /// <summary>Un botón que solo cierra. Mismo armado que `AddOption` para que
    /// se vea igual que los de la pregunta anterior.</summary>
    private void AddCloseButton(string title)
    {
        GameObject obj = new GameObject("BotonCerrar", typeof(RectTransform));
        obj.transform.SetParent(parts.Root.transform, false);

        Image background = obj.AddComponent<Image>();
        ScreenBannerFactory.StyleButton(background, RecommendedColor);
        ScreenBannerFactory.AddEmblem(obj.transform, PauseMenuGlyphs.Play, 20f);

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(CloseAwakening);

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.minHeight = 42f;
        layout.preferredWidth = 620f;

        VerticalLayoutGroup group = obj.AddComponent<VerticalLayoutGroup>();
        group.padding = new RectOffset(14, 14, 8, 8);
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = true;
        group.childForceExpandHeight = false;

        Text label = CreateLineIn(obj.transform, title, 18, FontStyle.Bold, new Color(1f, 0.97f, 0.85f));
        label.alignment = TextAnchor.MiddleCenter;
    }

    private void CloseAwakening()
    {
        RestorePreviousTimeScale();

        System.Action callback = onClose;
        onClose = null;

        Destroy(parts.Root);

        if (callback != null) callback();
    }

    private void Build()
    {
        parts.Headline.text = "UN CORAZÓN DORMIDO";
        parts.Subtitle.text =
            "Otro Centro de Energía espera en el umbral, frío y callado. No late solo: late con lo que le des.\n" +
            "Tienes " + PlayerProgress.EnergyInUpgrades + " de energía guardada en tus mejoras.";

        BuildCenterSummary();

        foreach (EnergyDonationChoice choice in Enum.GetValues(typeof(EnergyDonationChoice)))
        {
            int seed = unchecked((int)DateTime.UtcNow.Ticks) ^ ((int)choice * 7919);
            plans[choice] = EnergyDonation.CreatePlan(choice, seed);
        }

        AddOption(EnergyDonationChoice.Todo,
            "Darlo todo  (recomendado)",
            "Le entregas hasta la última chispa y subes desnudo. Él despierta rugiendo, y arriba te cubre la espalda mientras tú vuelves a crecer. Nada se pierde en el camino.",
            RecommendedColor);

        AddOption(EnergyDonationChoice.Mitad,
            "Partir la mitad",
            "Media chispa para cada uno. Él abre los ojos, tú conservas tu filo — pero el camino se queda con algo de lo que mandes.",
            NeutralColor);

        AddOption(EnergyDonationChoice.LoJusto,
            "Lo justo para que abra los ojos",
            "Apenas lo suficiente para despertarlo. Lo que mandes mezquino, mezquino llega: gran parte se derrama antes de tocarlo.",
            NeutralColor);

        AddOption(EnergyDonationChoice.Nada,
            "Seguir solo",
            "Subes entero y poderoso, y los primeros pisos caerán rápido. Él se queda aquí, apagado, y ya no vuelves por él en este viaje.",
            GreedColor);

        // Las franjas rojas tienen que quedar arriba y abajo de TODO,
        // botones incluidos, si no el cartel se ve partido al medio.
        parts.TopAccent.transform.SetAsFirstSibling();
        parts.BottomAccent.transform.SetAsLastSibling();

        // ARREGLO IMPRESCINDIBLE: `ScreenBannerFactory.Build` deja el
        // CanvasGroup con blocksRaycasts e interactable en FALSE, porque un
        // cartel común es un aviso pasivo que no debe comerse los clics del
        // juego que tiene detrás. Pero ESTE cartel tiene botones: con esos
        // dos en false, el raycast atraviesa todo el panel y además Unity
        // desactiva TODOS los Selectable hijos — o sea que los botones se
        // ven bien pero no reaccionan a nada. Hay que volver a prenderlos.
        if (parts.Group != null)
        {
            parts.Group.blocksRaycasts = true;
            parts.Group.interactable = true;
        }

        parts.Root.SetActive(true);
        parts.Root.transform.SetAsLastSibling();
        ScreenBannerFactory.FitModal(parts);

        pauseCaptured = true;
        GameplayTimeScale.RequestPause(this);
    }

    /// <summary>El resumen de lo que el Centro trae puesto hoy — su vida y
    /// cuáles de sus seis defensas están despiertas. Es lo que le permite al
    /// jugador decidir con información en vez de a ciegas: sin esto, donar
    /// "todo" es una apuesta sobre algo que no vio.</summary>
    private void BuildCenterSummary()
    {
        List<string> awake = new List<string>();
        List<string> asleep = new List<string>();

        foreach (SpecialAbilityType type in System.Enum.GetValues(typeof(SpecialAbilityType)))
        {
            if (!EnergyDonation.IsCenterAbility(type)) continue;

            if (AbilityPickup.IsUnlocked(type)) awake.Add(AbilityPickup.GetLabel(type));
            else asleep.Add(AbilityPickup.GetLabel(type));
        }

        Text summary = CreateLine(16, FontStyle.Normal, new Color(0.72f, 0.78f, 0.9f));

        string text = "<b>LO QUE TRAE</b>   Vida +" + PlayerProgress.EnergyCenterMaxHpBonus
            + "   ·   Defensas despiertas: " + awake.Count + " de " + (awake.Count + asleep.Count) + "\n";

        if (awake.Count > 0) text += "Despiertas: " + string.Join(", ", awake.ToArray()) + "\n";
        if (asleep.Count > 0) text += "Dormidas: " + string.Join(", ", asleep.ToArray());

        summary.text = text;
    }

    private void AddOption(EnergyDonationChoice choice, string title, string description, Color color)
    {
        GameObject obj = new GameObject("Opcion" + choice, typeof(RectTransform));
        obj.transform.SetParent(parts.Root.transform, false);

        Image background = obj.AddComponent<Image>();
        ScreenBannerFactory.StyleButton(background, color);

        Button button = obj.AddComponent<Button>();
        // Ver el mismo comentario en `DifficultyPrompt.AddOption`: por código
        // Unity no autoasigna targetGraphic, y sin él no hay feedback visual.
        button.targetGraphic = background;

        EnergyDonationChoice captured = choice;
        button.onClick.AddListener(() => Choose(captured));

        LayoutElement layout = obj.AddComponent<LayoutElement>();
        layout.minHeight = 58f;
        layout.preferredWidth = 620f;

        HorizontalLayoutGroup group = obj.AddComponent<HorizontalLayoutGroup>();
        group.padding = new RectOffset(14, 14, 8, 8);
        group.spacing = 8f;
        group.childControlWidth = true;
        group.childControlHeight = true;
        group.childForceExpandWidth = false;
        group.childForceExpandHeight = false;

        int donated = plans[choice].Donated;
        Vector2 merma = EnergyDonation.GetMermaRange(choice);

        string header = title;
        if (choice != EnergyDonationChoice.Nada)
        {
            header += "   —   dona " + donated;
            header += merma.y > 0f
                ? "   (se pierde " + Mathf.RoundToInt(merma.x * 100f) + "-" + Mathf.RoundToInt(merma.y * 100f) + "%)"
                : "   (no se pierde nada)";
        }

        GameObject copy = new GameObject("Texto", typeof(RectTransform));
        copy.transform.SetParent(obj.transform, false);
        LayoutElement copyLayout = copy.AddComponent<LayoutElement>();
        copyLayout.flexibleWidth = 1f;
        VerticalLayoutGroup copyGroup = copy.AddComponent<VerticalLayoutGroup>();
        copyGroup.spacing = 1f;
        copyGroup.childControlWidth = true;
        copyGroup.childControlHeight = true;
        copyGroup.childForceExpandWidth = true;
        copyGroup.childForceExpandHeight = false;
        CreateLineIn(copy.transform, header, 18, FontStyle.Bold, new Color(1f, 0.92f, 0.65f));
        CreateLineIn(copy.transform, description, 14, FontStyle.Normal, new Color(0.88f, 0.9f, 0.95f));
        BuildRewardIcons(obj.transform, plans[choice]);
    }

    private void BuildRewardIcons(Transform parent, EnergyDonation.Plan plan)
    {
        Dictionary<string, int> counts = new Dictionary<string, int>();
        Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        List<string> order = new List<string>();
        for (int i = 0; i < plan.Rewards.Count; i++)
        {
            EnergyDonation.PlannedReward reward = plan.Rewards[i];
            string key = reward.IsCenterHp ? "hp" : "ability:" + reward.Ability;
            if (!counts.ContainsKey(key))
            {
                counts[key] = 0;
                order.Add(key);
                sprites[key] = reward.IsCenterHp
                    ? QuickShopIconFactory.Heart(24, new Color(0.15f, 0.65f, 0.78f))
                    : AbilityIconRegistry.Get(reward.Ability, 24);
            }
            counts[key]++;
        }

        GameObject gridObject = new GameObject("IconosMejoras", typeof(RectTransform));
        gridObject.transform.SetParent(parent, false);
        LayoutElement layout = gridObject.AddComponent<LayoutElement>();
        layout.preferredWidth = 116f;
        layout.minWidth = 68f;
        layout.flexibleWidth = 0f;
        GridLayoutGroup grid = gridObject.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(24f, 24f);
        grid.spacing = new Vector2(3f, 3f);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 4;
        grid.childAlignment = TextAnchor.MiddleCenter;

        for (int i = 0; i < order.Count; i++)
        {
            string key = order[i];
            int count = counts[key];
            GameObject iconObject = new GameObject("Mejora", typeof(RectTransform));
            iconObject.transform.SetParent(gridObject.transform, false);
            Image icon = iconObject.AddComponent<Image>();
            icon.sprite = sprites[key];
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            if (count > 1)
            {
                Text badge = CreateLineIn(iconObject.transform, count.ToString(), 10, FontStyle.Bold, Color.white);
                RectTransform badgeRect = badge.rectTransform;
                badgeRect.anchorMin = new Vector2(0.45f, 0f);
                badgeRect.anchorMax = new Vector2(1f, 0.55f);
                badgeRect.offsetMin = Vector2.zero;
                badgeRect.offsetMax = Vector2.zero;
                badge.alignment = TextAnchor.LowerRight;
                badge.fontSize = 10;
                badge.horizontalOverflow = HorizontalWrapMode.Overflow;
                badge.verticalOverflow = VerticalWrapMode.Overflow;
                badge.color = Color.white;
            }
        }
    }

    private Text CreateLine(int fontSize, FontStyle style, Color color)
    {
        return CreateLineIn(parts.Root.transform, "", fontSize, style, color);
    }

    private static Text CreateLineIn(Transform parent, string content, int fontSize, FontStyle style, Color color)
    {
        GameObject obj = new GameObject("Linea", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.color = color;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.supportRichText = true;
        text.raycastTarget = false;
        text.text = content;

        return text;
    }

    private void Choose(EnergyDonationChoice choice)
    {
        RestorePreviousTimeScale();

        Action<EnergyDonationChoice, EnergyDonation.Plan> callback = onChosen;
        onChosen = null;

        Destroy(parts.Root);

        if (callback != null) callback(choice, plans[choice]);
    }

    /// <summary>Si el cartel se destruye por cualquier otro camino (recargar
    /// la escena en medio de la elección, por ejemplo) el juego NO puede
    /// quedarse pausado para siempre.</summary>
    private void OnDestroy()
    {
        RestorePreviousTimeScale();
    }

    private void RestorePreviousTimeScale()
    {
        if (!pauseCaptured) return;
        if (pauseRestored) return;
        pauseRestored = true;
        GameplayTimeScale.Release(this);
    }
}
