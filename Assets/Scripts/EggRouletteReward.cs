using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Recompensa de la cacería de huevos: tres casillas de ruleta que muestran
/// iconos y nombres mientras giran, y se detienen una por una de arriba abajo.
/// Cada casilla entrega una habilidad nueva o un nivel de mejora válido.
/// </summary>
public class EggRouletteReward : MonoBehaviour
{
    private const int RewardCount = 3;
    private const float PanelWidth = 700f;
    private const float PanelHeight = 440f;

    /// <summary>Lo que se le deja al borde del Canvas cuando hay que achicar la
    /// ventana para que entre.</summary>
    private const float CanvasMargin = 16f;
    private const int IconSize = 48;
    private const int MaxUpgradeLevel = 5;

    private static readonly Color Gold = new Color(1f, 0.86f, 0.35f);
    private static readonly Color Ivory = new Color32(255, 237, 218, 255);
    private static readonly Dictionary<SpecialAbilityType, Sprite> IconCache = new Dictionary<SpecialAbilityType, Sprite>();
    private static Sprite energyIcon;

    private class Prize
    {
        public SpecialAbilityType Type;
        public bool IsUpgrade;
        public int LevelAfter;
        public int EnergyAmount;

        public string Label
        {
            get
            {
                if (EnergyAmount > 0) return "+" + EnergyAmount + " DE ENERGÍA";

                string name = AbilityPickup.GetLabel(Type).ToUpper();
                return IsUpgrade
                    ? "MEJORA · " + name + " · NIVEL " + LevelAfter
                    : "NUEVA · " + name;
            }
        }
    }

    // ====================== CADA PREMIO ES UNA CARTA ======================
    //
    // Eran tres filas horizontales apiladas: un icono chico, un texto al
    // lado, y las tres iguales salvo por el texto. Funcionaba como lista,
    // pero esto no es una lista — es una ELECCION, y una eleccion se lee
    // mejor en cartas lado a lado que en renglones uno debajo del otro.
    //
    // La carta la arma `AbilityCardFactory`, compartida: el marco es el
    // mismo para las treinta y siete habilidades y lo unico que cambia es el
    // color de su familia (ver `AbilityFamily`).
    private class Reel
    {
        public AbilityCardFactory.Card Card;
    }

    private ScreenBannerFactory.Parts parts;

    /// <summary>Cuantas ventanas de huevos hay abiertas. Lo mira la lista de
    /// objetivos para esconderse (ver `LevelObjectivesPanel`).
    ///
    /// ES UN CONTADOR Y NO UN BOOL por lo mismo que `PlayerInputLock`: si
    /// alguna vez se abren dos, la primera que cierre no puede devolver la
    /// lista mientras la otra siga arriba.</summary>
    private static int openCount;

    public static bool IsOpen => openCount > 0;
    private readonly List<Prize> prizes = new List<Prize>(RewardCount);
    private readonly List<Reel> reels = new List<Reel>(RewardCount);
    private bool ownsPause;
    private int grantedCount;

    /// <summary>Mientras el jugador este muerto, la ruleta no se abre.
    ///
    /// EL BUG: "cuando muere player justo rompiendo el ultimo huevo de
    /// pascua, no debe salir la animacion de recompensa de los huevos hasta
    /// que player respawnee porque se encaman los 2 menus: game over y
    /// ruleta de recompensa de huevos".
    ///
    /// El huevo tarda medio segundo en llamar a `Open` (ver
    /// `SecretEgg`): tiempo de sobra para morir en el medio.</summary>
    private static bool suppressedForGameOver;

    /// <summary>Que el premio quedo debiendose. La interfaz no puede borrar
    /// una recompensa: lo mismo que ya hace `Open` cuando no hay Canvas.</summary>
    private static bool pendingOpen;

    public static void SuppressForGameOver()
    {
        suppressedForGameOver = true;
    }

    /// <summary>El jugador volvio: si quedo un premio debiendose, ahora si.
    /// La llama `PlayerDeathHandler` al confirmar el reintento, junto a las
    /// otras dos supresiones de game over.</summary>
    public static void ResumeAfterGameOver()
    {
        suppressedForGameOver = false;

        if (!pendingOpen) return;

        pendingOpen = false;
        Open();
    }

    /// <summary>Partida nueva: lo que quedo debiendose de la anterior se
    /// olvida. Los huevos se reparten de nuevo, asi que arrastrar el premio
    /// seria regalarlo dos veces.</summary>
    public static void ForgetPending()
    {
        suppressedForGameOver = false;
        pendingOpen = false;
    }

    public static void Open()
    {
        if (suppressedForGameOver)
        {
            pendingOpen = true;
            return;
        }

        ScreenBannerFactory.Parts parts = ScreenBannerFactory.Build("RuletaDeHuevos",
            Vector2.zero, ScreenBannerFactory.StoryHeadlineFontSize,
            ScreenBannerFactory.StorySubtitleFontSize);

        if (parts == null)
        {
            // La interfaz no debe poder borrar una recompensa. Si no existe
            // Canvas, se entregan los tres premios sin mostrar la ruleta.
            EggRouletteReward silent = new GameObject("PremioSinCartel").AddComponent<EggRouletteReward>();
            silent.BuildPrizes();
            silent.GrantAll();
            Destroy(silent.gameObject);
            return;
        }

        // ScreenBannerFactory construye en el Canvas de juego, que recibe el
        // post-proceso del espejo roto. La ruleta es interactiva y debe quedar
        // en Overlay para verse completa y recibir los clics de sus botones.
        Canvas overlay = TopmostCanvas.GetMatchingGameCanvas(
            "CanvasRuletaHuevos", TopmostCanvas.Order.EggRoulette);
        if (overlay != null && parts.Rect != null)
            parts.Rect.SetParent(overlay.transform, false);

        CenterAndWiden(parts);

        EggRouletteReward show = parts.Root.AddComponent<EggRouletteReward>();
        show.parts = parts;
        show.Begin();
    }

    /// <summary>Lo que ocupa la ruleta ahora que abajo no queda nada.</summary>
    // El retablo tiene huecos fijos para sus tres naipes. Se escala como una pieza
    // para que la orla, los botones y las ilustraciones conserven sus proporciones.
    private static void CenterAndWiden(ScreenBannerFactory.Parts parts)
    {
        parts.Root.GetComponent<VerticalLayoutGroup>().enabled = false;
        parts.Root.GetComponent<ContentSizeFitter>().enabled = false;
        parts.Rect.anchorMin = new Vector2(0.5f, 0.5f);
        parts.Rect.anchorMax = new Vector2(0.5f, 0.5f);
        parts.Rect.pivot = new Vector2(0.5f, 0.5f);
        parts.Rect.sizeDelta = new Vector2(PanelWidth, PanelHeight);
        parts.Rect.anchoredPosition = Vector2.zero;

        // ====================== CENTRADA DE VERDAD, NO SOLO AL NACER ======================
        //
        // Pedido: "la interfaz de los huevos debe ir centrada en vertical, no
        // abajo".
        //
        // El cartel nace como una alerta de ARRIBA —`ScreenBannerFactory` las
        // hace todas asi— y con la alerta viene `TopAlertMargin`, que cada
        // cuadro le reescribe la Y para dejarle sitio al pulso del Centro. Esta
        // ventana deja de ser una alerta en la linea de arriba: se re-ancla al
        // centro, ocupa media pantalla y es modal. Si se le deja el componente,
        // el centrado dura hasta el primer `LateUpdate` que encuentre margen
        // reservado — y de ahi en mas la ventana vive corrida hacia abajo.
        //
        // Asi que se le quita. No es apagarlo: es que ya no le corresponde.
        TopAlertMargin guard = parts.Root.GetComponent<TopAlertMargin>();
        if (guard != null) Object.Destroy(guard);

        // Y SI NO ENTRA, SE ACHICA. Son 440 de alto fijos: en una ventana baja
        // sobresalen por los dos lados y lo que se ve es una ventana cortada
        // arriba, que es otra forma de "no esta centrada". Escalar la pieza
        // entera conserva las proporciones de la orla, los naipes y los
        // botones (ver el comentario de arriba).
        RectTransform canvasRect = parts.Root.transform.parent as RectTransform;
        if (canvasRect != null)
        {
            float fit = Mathf.Min(1f,
                (canvasRect.rect.height - CanvasMargin * 2f) / PanelHeight,
                (canvasRect.rect.width - CanvasMargin * 2f) / PanelWidth);

            if (fit > 0.2f && fit < 0.999f) parts.Rect.localScale = Vector3.one * fit;
        }
        var bg = parts.Root.GetComponent<Image>();
        bg.type = Image.Type.Simple;
        bg.sprite = EggReliquaryArt.Panel;
        bg.color = Color.white;
        parts.TopAccent.enabled = parts.BottomAccent.enabled = false;
        StatusCardLayout.Place(parts.Headline.rectTransform, 98, 15, 504, 42);
        StatusCardLayout.Place(parts.Subtitle.rectTransform, 80, 66, 540, 24);
        Fit(parts.Headline, 25, MedievalMenuArt.Gold);
        Fit(parts.Subtitle, 16, new Color32(232, 214, 255, 255));
    }

    private static void Fit(Text label, int size, Color color)
    {
        label.resizeTextForBestFit = true;
        label.resizeTextMinSize = Mathf.Max(9, size - 5);
        label.resizeTextMaxSize = label.fontSize = size;
        label.color = color;
        label.verticalOverflow = VerticalWrapMode.Truncate;
    }

    private void Begin()
    {
        BuildPrizes();

        parts.Headline.text = "¡LOS HUEVOS GUARDABAN PREMIOS!";
        parts.Subtitle.text = "Tres habilidades o mejoras · descubre qué te tocó";

        for (int i = 0; i < RewardCount; i++) AddReel();

        openCount++;
        parts.Root.SetActive(true);
        parts.Root.transform.SetAsLastSibling();

        ScreenBannerFactory.FitModal(parts);
        GameplayTimeScale.RequestPause(this);
        ownsPause = true;

        // ====================== LA RULETA SE QUEDA SOLA ======================
        //
        // Nada de carteles, globos del Gato ni frases de las sombras del
        // espejo encima: es el momento en que el jugador está mirando qué le
        // tocó, y cualquier otra cosa en pantalla le roba justo eso.
        //
        // Se reusan los tres apagadores que ya existen, los mismos que usa el
        // Game Over.
        GameplayHudHider.Hide(parts.Root, this);
        OverlaySpeechBubble.SuppressForGameOver();
        AbilityUnlockBanner.SuppressForGameOver();

        StartCoroutine(SpinRoutine());
    }

    // ============================================================ los premios

    private void BuildPrizes()
    {
        List<Prize> pool = BuildPool();
        Dictionary<SpecialAbilityType, int> plannedLevels = new Dictionary<SpecialAbilityType, int>();

        for (int i = 0; i < RewardCount; i++)
        {
            if (pool.Count == 0)
            {
                // Si ya no queda ninguna habilidad desbloqueable ni mejora
                // por debajo del tope, las tres casillas siguen teniendo un
                // resultado en vez de dejar al jugador con una ruleta vacía.
                prizes.Add(new Prize { EnergyAmount = 250 });
                continue;
            }

            int index = Random.Range(0, pool.Count);
            Prize selected = pool[index];
            pool.RemoveAt(index);

            // La misma habilidad puede salir varias veces si le faltan varios
            // niveles. Calcula el nivel en el orden en que se detendrán los
            // carretes, para que la etiqueta coincida con la mejora otorgada.
            if (selected.IsUpgrade)
            {
                int currentLevel;
                if (!plannedLevels.TryGetValue(selected.Type, out currentLevel))
                    currentLevel = AbilityUpgradeRegistry.GetLevel(selected.Type);

                selected.LevelAfter = Mathf.Min(MaxUpgradeLevel, currentLevel + 1);
                plannedLevels[selected.Type] = selected.LevelAfter;
            }

            prizes.Add(selected);
        }
    }

    /// <summary>Opciones válidas que todavía se pueden otorgar. Una mejora
    /// aparece una vez por cada nivel que aún le falte, así una misma habilidad
    /// puede salir más de una vez sin pasar su tope.</summary>
    private static List<Prize> BuildPool()
    {
        List<Prize> pool = new List<Prize>();

        foreach (SpecialAbilityType type in System.Enum.GetValues(typeof(SpecialAbilityType)))
        {
            if (type == SpecialAbilityType.DadosDeLaSuerte) continue;

            // Excluye valores del enum que aún no representan una recompensa
            // recogible completa (sin nombre/ícono en AbilityPickup).
            if (AbilityPickup.GetLabel(type) == "Habilidad") continue;
            if (GetAbilityIcon(type) == null) continue;

            if (!AbilityPickup.IsUnlocked(type))
            {
                pool.Add(new Prize { Type = type });
                continue;
            }

            // Energía Estática no tiene mejora de tienda; no debe aparecer como
            // una mejora fantasma en la ruleta.
            if (type == SpecialAbilityType.EnergiaEstatica) continue;
            if (!AbilityUpgradeRegistry.CanStillUpgrade(type)) continue;

            int currentLevel = AbilityUpgradeRegistry.GetLevel(type);
            for (int level = currentLevel + 1; level <= MaxUpgradeLevel; level++)
            {
                pool.Add(new Prize { Type = type, IsUpgrade = true, LevelAfter = level });
            }
        }

        return pool;
    }

    private void GrantAll()
    {
        for (int i = 0; i < prizes.Count; i++) Grant(prizes[i]);
    }

    private static void Grant(Prize prize)
    {
        if (prize.EnergyAmount > 0)
        {
            Currency.Add(prize.EnergyAmount);
            return;
        }

        if (prize.IsUpgrade) AbilityUpgradeRegistry.AddLevels(prize.Type, 1);
        else AbilityPickup.SetUnlocked(prize.Type);
    }

    private static Sprite IconFor(Prize prize)
    {
        if (prize.EnergyAmount > 0)
        {
            if (energyIcon == null) energyIcon = QuickShopIconFactory.Coin(IconSize, Gold);
            return energyIcon;
        }

        return GetAbilityIcon(prize.Type);
    }

    private static Sprite GetAbilityIcon(SpecialAbilityType type)
    {
        if (IconCache.TryGetValue(type, out Sprite icon)) return icon;

        icon = AbilityHudArt.Get(type, IconSize);
        IconCache[type] = icon;
        return icon;
    }

    // ============================================================== el giro

    private IEnumerator SpinRoutine()
    {
        List<Prize> displayPool = BuildPool();
        if (displayPool.Count == 0) displayPool.Add(new Prize { EnergyAmount = 250 });

        // La ruleta se detiene de arriba abajo, como tres carretes verticales.
        for (int settled = 0; settled < reels.Count; settled++)
        {
            float duration = 0.9f + settled * 0.16f;
            float elapsed = 0f;
            float swapTimer = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                swapTimer -= Time.unscaledDeltaTime;

                if (swapTimer <= 0f)
                {
                    swapTimer = Mathf.Lerp(0.045f, 0.11f, elapsed / duration);

                    for (int i = settled; i < reels.Count; i++)
                    {
                        Prize randomPrize = displayPool[Random.Range(0, displayPool.Count)];
                        ShowPrize(reels[i], randomPrize, false);
                    }
                }

                yield return null;
            }

            ShowPrize(reels[settled], prizes[settled], true);

            if (CatRainOverlay.Instance != null) CatRainOverlay.Instance.Pulse();
            yield return new WaitForSecondsRealtime(0.28f);
        }

        // ====================== AHORA DECIDE EL JUGADOR ======================
        //
        // Antes los tres premios se otorgaban solos mientras giraban y la
        // ventana se cerraba sola. Ahora quedan EN SUSPENSO hasta que el
        // jugador elija: recogerlos, o apostarlos enteros.
        //
        // Por eso `Grant` se sacó de este bucle: otorgar primero y apostar
        // después habría sido apostar algo que el jugador ya tenía, y perder
        // le habría quitado algo que ya era suyo. Sin otorgar, perder es
        // simplemente no ganar.
        parts.Subtitle.text = "Tres premios · recógelos o apuéstalos enteros";
        BuildChoiceButtons();
    }

    // ============================================================ la decisión

    private GameObject choiceRow;

    private void BuildChoiceButtons()
    {
        if (parts.Root == null) return;

        // Sin esto los dos botones no responden al clic: el cartel viene
        // apagado para los raycasts. Ver `ScreenBannerFactory.MakeInteractive`.
        ScreenBannerFactory.MakeInteractive(parts);

        // El aura morada, la misma de la mesa de apuestas y de la Calavera.
        // Es lo que ata visualmente las dos pantallas: de los huevos se pasa
        // a la ruleta con un boton, y antes la segunda no se parecia en nada
        // a la primera.
        ArcaneAura.AttachToUi((RectTransform)parts.Root.transform);

        choiceRow = new GameObject("Decision", typeof(RectTransform));
        choiceRow.transform.SetParent(parts.Root.transform, false);

        RectTransform rowRect = choiceRow.GetComponent<RectTransform>();
        rowRect.anchorMin = rowRect.anchorMax = new Vector2(0.5f, 0f);
        rowRect.pivot = new Vector2(0.5f, 0f);
        rowRect.anchoredPosition = new Vector2(0f, 28f);
        rowRect.sizeDelta = new Vector2(488f, 47f);

        GameObject collect = MiniGameButton.Build(choiceRow.transform, "Recoger",
            GameLanguage.IsEnglish ? "COLLECT REWARDS" : "RECOGER RECOMPENSA",
            new Vector2(0f, 0.5f), Vector2.zero, new Vector2(234f, 47f), Color.white, CollectAll);
        DressButton(collect, true);

        GameObject bet = MiniGameButton.Build(choiceRow.transform, "Apostar",
            GameLanguage.IsEnglish ? "BET ON THE WHEEL" : "APOSTAR EN LA RULETA",
            new Vector2(1f, 0.5f), Vector2.zero, new Vector2(234f, 47f), Color.white, GambleAll);
        DressButton(bet, false);
    }

    private static void DressButton(GameObject button, bool collect)
    {
        var plate = button.GetComponent<Image>();
        plate.sprite = EggReliquaryArt.Action(collect);
        var icon = StatusCardLayout.Picture(plate.rectTransform, "Sello", 9, 7, 33, 33);
        icon.sprite = collect ? CatManualArt.Coins : GetAbilityIcon(SpecialAbilityType.DadosDeLaSuerte);
        Text text = button.GetComponentInChildren<Text>(true);
        StatusCardLayout.Place(text.rectTransform, 45, 5, 174, 37);
        Fit(text, 15, Ivory);
    }

    private void CollectAll()
    {
        GrantAll();
        grantedCount = prizes.Count;
        Destroy(parts.Root);
    }

    /// <summary>Manda los tres premios a la rueda de apuestas.
    ///
    /// ====================== SOLO ESTOS TRES ======================
    ///
    /// Subrayado en el pedido: la rueda se abre ÚNICAMENTE con los premios de
    /// esta ruleta, ya seleccionados. No se junta nada del piso —que es lo
    /// que hace `LuckyDiceStake.Gather` cuando la apuesta se abre por su
    /// camino normal— porque esto no es "apostar lo que tengo", es "apostar
    /// lo que acabo de ganar".
    ///
    /// Van como premios ABSTRACTOS (ver `LuckyDiceStake.Item.GrantCopies`):
    /// no existen en el piso, así que no hay pickup que multiplicar. Ganar
    /// los otorga multiplicados; perder es no otorgarlos.</summary>
    private void GambleAll()
    {
        List<LuckyDiceStake.Item> stake = new List<LuckyDiceStake.Item>();

        for (int i = 0; i < prizes.Count; i++)
        {
            Prize prize = prizes[i];

            stake.Add(new LuckyDiceStake.Item
            {
                Name = NameOf(prize),
                Value = ValueOf(prize),
                IsAbility = prize.EnergyAmount <= 0,
                Icon = IconFor(prize),
                IconTint = Color.white,
                Selected = true,
                GrantCopies = copies =>
                {
                    for (int c = 0; c < copies; c++) Grant(prize);
                },
            });
        }

        // Los premios ya no son responsabilidad de esta ventana: los tiene la
        // apuesta. Se marca como otorgados para que `OnDestroy` no los
        // regale por su cuenta (ver su red de seguridad).
        grantedCount = prizes.Count;

        LuckyDicePanel.Open(stake, 0);

        Destroy(parts.Root);
    }

    private static string NameOf(Prize prize)
    {
        if (prize.EnergyAmount > 0) return prize.EnergyAmount + " de energía";

        string label = AbilityPickup.GetLabel(prize.Type);

        return prize.IsUpgrade ? label + " (mejora)" : label;
    }

    /// <summary>Cuánto "vale" para la apuesta. La energía vale lo suyo; una
    /// habilidad se tasa alto porque no tiene precio en monedas y dejarla en
    /// cero haría que apostar tres habilidades valiera nada.</summary>
    private static int ValueOf(Prize prize)
    {
        return prize.EnergyAmount > 0 ? prize.EnergyAmount : 300;
    }

    private static void ShowPrize(Reel reel, Prize prize, bool settled)
    {
        if (reel == null || reel.Card == null) return;

        if (prize.EnergyAmount > 0)
        {
            AbilityCardFactory.FillPlain(reel.Card, "TESORO",
                prize.EnergyAmount + " DE ENERGÍA", "al bolsillo",
                IconFor(prize), Gold);
        }
        else
        {
            AbilityCardFactory.Fill(reel.Card, prize.Type, EffectLineFor(prize), IconFor(prize));
        }

        // El halo solo en la que ya se detuvo: mientras giran, las tres
        // iguales; al asentar, esa se enciende. Es lo que marca el momento.
        // Fill actualiza los textos y el icono. La ilustración del marco reemplaza
        // las bandas planas y distingue los premios fijos de los que aún giran.
        var card = reel.Card;
        card.Frame.sprite = EggReliquaryArt.Frame(settled);
        card.Frame.color = Color.white;
        card.Family.color = settled ? MedievalMenuArt.Gold : MedievalMenuArt.Magic;
        card.Name.color = Ivory;
        card.SetHighlighted(settled);
    }

    /// <summary>La linea de abajo de la carta, con la forma `antes > después`
    /// de la referencia.
    ///
    /// Es el dato que se compara entre cartas, y por eso se escribe igual en
    /// las tres: una que diga "nivel 3" y otra "+25%" obligan a traducir
    /// mentalmente antes de poder elegir.</summary>
    private static string EffectLineFor(Prize prize)
    {
        if (!prize.IsUpgrade) return "nueva  ·  nivel 0 > 1";

        return "nivel " + Mathf.Max(0, prize.LevelAfter - 1) + " > " + prize.LevelAfter;
    }

    // ============================================================= armazón UI

    private RectTransform cardRow;

    private RectTransform CardRow()
    {
        if (cardRow != null) return cardRow;

        GameObject row = new GameObject("FilaDeCartas", typeof(RectTransform));
        row.transform.SetParent(parts.Root.transform, false);

        cardRow = row.GetComponent<RectTransform>();

        StatusCardLayout.Place(cardRow, 0, 104, PanelWidth, AbilityCardFactory.CardHeight);
        HorizontalLayoutGroup layout = row.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 30f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        return cardRow;
    }

    private void AddReel()
    {
        Reel card = new Reel
        {
            Card = AbilityCardFactory.Build(CardRow()),
        };

        var face = card.Card;
        face.ArtBand.transform.parent.GetComponent<Image>().enabled = false;
        face.ArtBand.enabled = false;
        StatusCardLayout.Place(face.ArtBand.rectTransform, 28, 38, 88, 88);
        face.Art.rectTransform.offsetMin = face.Art.rectTransform.offsetMax = Vector2.zero;
        PrepareBand(face.Family, 10, 20, 22, 11);
        PrepareBand(face.Name, 144, 34, 13, 13);
        PrepareBand(face.Effect, 184, 26, 11, 11);
        face.Effect.color = new Color32(234, 211, 255, 255);
        reels.Add(card);
    }

    /// <summary>Restaura la pausa incluso si el panel se destruye antes de que
    /// termine la corrutina.</summary>
    private static void PrepareBand(Text text, int y, int height, int margin, int size)
    {
        var band = text.transform.parent.GetComponent<Image>();
        band.enabled = false;
        // Fondo está insertado cuatro puntos dentro del marco.
        StatusCardLayout.Place(band.rectTransform, margin - 4, y - 4,
            AbilityCardFactory.CardWidth - 2 * margin, height);
        text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
        Fit(text, size, Ivory);
    }

    private void OnDestroy()
    {
        // Se descuenta ACA y no en cada camino de cierre: la ventana se puede
        // ir por el boton de recoger, por el de apostar, o porque algo
        // destruyo el Canvas. Los tres pasan por destruir este objeto.
        openCount = Mathf.Max(0, openCount - 1);

        GameplayHudHider.Show(this);
        OverlaySpeechBubble.ResumeAfterGameOver();
        AbilityUnlockBanner.ResumeAfterGameOver();

        if (!ownsPause) return;

        // Si otro sistema cierra el panel antes de que termine la ruleta, no
        // se pierden los premios de los carretes que todavía no alcanzaron a
        // detenerse.
        for (int i = grantedCount; i < prizes.Count; i++) Grant(prizes[i]);

        GameplayTimeScale.Release(this);
    }
}
