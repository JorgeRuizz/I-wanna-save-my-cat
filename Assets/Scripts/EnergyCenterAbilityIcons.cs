using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Indicador discreto de qué defensas tiene activas CADA Centro de Energía
/// — cuadritos chicos apilados a su derecha (el botón de la Tienda del
/// Centro, ver `EnergyCenterShopButton`, va a la izquierda; arriba ya está
/// su barra de vida, ver `GoblinAI.healthBarOffset`).
///
/// Las 6 habilidades de defensa son GLOBALES (`EnergyCenterProgress`, no
/// por-centro — ver el comentario de esa clase: hoy solo hay un Centro por
/// nivel), así que TODOS los Centros muestran exactamente la misma lista;
/// lo único que cambia entre uno y otro es dónde en pantalla se dibuja su
/// propia pila.
///
/// Apilado: la fila SIEMPRE queda centrada verticalmente contra la posición
/// del Centro (si hay 1 sola, esa queda justo al medio; si hay 2, las dos
/// se centran entre sí, la primera desbloqueada arriba) — nunca ancladas
/// desde arriba, que se vería descentrado con pocas desbloqueadas.
/// </summary>
public class EnergyCenterAbilityIcons : MonoBehaviour
{
    /// <summary>Las defensas de ESTE Centro: los iconos que le cuelgan tienen
    /// que mostrar lo que EL compro, no lo que compro el otro. Ver
    /// `EnergyCenterUpgrades`.</summary>
    private EnergyCenterUpgrades upgrades;

    private EnergyCenterUpgrades Upgrades =>
        upgrades != null ? upgrades : (upgrades = GetComponent<EnergyCenterUpgrades>());

    [Header("Ubicación y tamaño — homologado al tamaño del botón de la Tienda del Centro (EnergyCenterShopButton.buttonSize = 24), para que la fila de la izquierda (tienda) y la de la derecha (habilidades) no se vean de tamaños distintos")]
    [SerializeField] private float screenOffsetX = 30f;
    [SerializeField] private float iconSize = 24f;
    [SerializeField] private float iconSpacing = 4f;
    [SerializeField] private Color iconTint = new Color(1f, 1f, 1f, 0.92f);
    [SerializeField] private Color iconBackgroundColor = new Color(0.04f, 0.04f, 0.07f, 0.75f);
    [Tooltip("Qué habilidades están desbloqueadas no cambia todos los frames (solo al comprar una o encontrarla de loot) — no hace falta releerlo más seguido que esto.")]
    [SerializeField] private float refreshInterval = 0.5f;
    [Tooltip("Mismo radio que EnergyCenterShopButton.showRange — a pedido del usuario, la fila de habilidades se muestra exactamente cuando el botón de la Tienda también lo haría, ni antes ni después.")]
    [SerializeField] private float showRange = 2.6f;

    private static readonly SpecialAbilityType[] AllCentroAbilities =
    {
        SpecialAbilityType.CentroDagaAutomatica,
        SpecialAbilityType.CentroVampiroGuardia,
        SpecialAbilityType.CentroBarreraDeEspinas,
        SpecialAbilityType.CentroGolpeCongelante,
        SpecialAbilityType.CentroContragolpeElectrico,
        SpecialAbilityType.CentroCampoDeRalentizacion,
        SpecialAbilityType.CentroEsquiva,
        SpecialAbilityType.CentroEclipseLunar,
        SpecialAbilityType.CentroEcoLunar,
    };

    private struct CenterStack
    {
        public Transform center;
        public List<GameObject> iconRoots;
        public List<Image> iconImages;
    }

    private readonly List<CenterStack> stacks = new List<CenterStack>();
    private readonly List<SpecialAbilityType> unlockedBuffer = new List<SpecialAbilityType>();

    private GameObject canvasRoot;
    private Canvas uiCanvas;
    private RectTransform canvasRect;
    private Camera cam;
    private GameObject menuPanel;
    private GameObject shopPanel;
    private Transform player;
    private float refreshTimer;

    private Camera CanvasCamera => uiCanvas != null
        && uiCanvas.renderMode != RenderMode.ScreenSpaceOverlay
        ? (uiCanvas.worldCamera != null ? uiCanvas.worldCamera : cam)
        : null;

    private void Start()
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null)
        {
            enabled = false;
            return;
        }

        canvasRoot = canvasObj;
        uiCanvas = canvasObj.GetComponent<Canvas>();
        canvasRect = canvasObj.transform as RectTransform;
        if (uiCanvas == null || canvasRect == null)
        {
            enabled = false;
            return;
        }
        menuPanel = UiFind.InCanvas("MenuPanel");
        shopPanel = UiFind.InCanvas("ShopPanel");

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        RefreshCenterList();
        RefreshUnlockedList();
        ApplyUnlockedListToAllStacks();
    }

    /// <summary>Apaga todos los iconos de todos los Centros. Ver el uso en
    /// `Update`.</summary>
    private void HideAllIcons()
    {
        for (int i = 0; i < stacks.Count; i++)
        {
            List<GameObject> roots = stacks[i].iconRoots;
            if (roots == null) continue;

            for (int j = 0; j < roots.Count; j++)
            {
                if (roots[j] != null && roots[j].activeSelf) roots[j].SetActive(false);
            }
        }
    }

    private void Update()
    {
        // Ver `EnergyCenterEffects.BeginDoorHack`: mientras un Centro fuerza
        // los candados, no se le ven las habilidades. Se apagan TODAS y no solo
        // las de ese Centro porque estos íconos son una sola fila compartida:
        // separar de cuál es cada uno seria rehacer el componente entero para
        // los trece segundos que dura, y durante esos trece segundos el jugador
        // no está mirando habilidades, está mirando la puerta.
        if (EnergyCenterEffects.HackingCenter != null)
        {
            HideAllIcons();
            return;
        }

        if (canvasRoot == null) return;

        bool paused = UiFind.AnyPanelOpen(menuPanel, shopPanel);
        if (paused)
        {
            SetAllStacksVisible(false);
            return;
        }

        refreshTimer -= Time.unscaledDeltaTime;
        if (refreshTimer <= 0f)
        {
            refreshTimer = refreshInterval;
            RefreshCenterList();
            RefreshUnlockedList();
            ApplyUnlockedListToAllStacks();
        }

        if (cam == null) cam = Camera.main;
        if (cam == null) return;

        for (int i = 0; i < stacks.Count; i++)
        {
            PositionStack(stacks[i]);
        }
    }

    private void RefreshCenterList()
    {
        EnergyCenterShop[] centers = FindObjectsOfType<EnergyCenterShop>();

        // Saca los centros que ya no existen (destruidos) de una.
        for (int i = stacks.Count - 1; i >= 0; i--)
        {
            if (stacks[i].center == null)
            {
                DestroyStack(stacks[i]);
                stacks.RemoveAt(i);
            }
        }

        foreach (EnergyCenterShop center in centers)
        {
            bool known = false;
            for (int i = 0; i < stacks.Count; i++)
            {
                if (stacks[i].center == center.transform) { known = true; break; }
            }
            if (known) continue;

            stacks.Add(new CenterStack
            {
                center = center.transform,
                iconRoots = new List<GameObject>(),
                iconImages = new List<Image>(),
            });
        }
    }

    private void RefreshUnlockedList()
    {
        unlockedBuffer.Clear();
        foreach (SpecialAbilityType type in AllCentroAbilities)
        {
            if (IsCentroAbilityUnlocked(type)) unlockedBuffer.Add(type);
        }
    }

    /// <summary>Dejo de ser `static`: la respuesta depende de QUE Centro
    /// pregunta. Ver `EnergyCenterUpgrades`.</summary>
    private bool IsCentroAbilityUnlocked(SpecialAbilityType type)
    {
        switch (type)
        {
            case SpecialAbilityType.CentroDagaAutomatica: return (Upgrades != null && Upgrades.AutoDagger);
            case SpecialAbilityType.CentroVampiroGuardia: return (Upgrades != null && Upgrades.VampireGuard);
            case SpecialAbilityType.CentroBarreraDeEspinas: return (Upgrades != null && Upgrades.ThornsBarrier);
            case SpecialAbilityType.CentroGolpeCongelante: return (Upgrades != null && Upgrades.FreezeBurst);
            case SpecialAbilityType.CentroContragolpeElectrico: return (Upgrades != null && Upgrades.ElectricBurst);
            case SpecialAbilityType.CentroCampoDeRalentizacion: return (Upgrades != null && Upgrades.SlowField);
            case SpecialAbilityType.CentroEsquiva: return (Upgrades != null && Upgrades.Dodge);
            case SpecialAbilityType.CentroEclipseLunar: return (Upgrades != null && Upgrades.Eclipse);
            case SpecialAbilityType.CentroEcoLunar: return (Upgrades != null && Upgrades.Echo);
            // El YoYo se fusiono en el Lazo Electrico, que es una habilidad
            // del JUGADOR y no del Centro: su estado sale de alla.
            case SpecialAbilityType.CentroYoYo: return PlayerProgress.StaticPullUnlocked;
            default: return false;
        }
    }

    /// <summary>Crea/saca íconos para que cada pila tenga exactamente uno
    /// por habilidad desbloqueada, en el mismo orden que `AllCentroAbilities`
    /// (así la primera desbloqueada siempre queda arriba, como pidió el
    /// usuario) — reusa los `GameObject` ya creados en vez de destruir y
    /// recrear cada vez que se compra una habilidad nueva.</summary>
    private void ApplyUnlockedListToAllStacks()
    {
        for (int s = 0; s < stacks.Count; s++)
        {
            CenterStack stack = stacks[s];

            while (stack.iconRoots.Count < unlockedBuffer.Count) AddIconSlot(stack);

            for (int i = 0; i < stack.iconRoots.Count; i++)
            {
                bool used = i < unlockedBuffer.Count;
                if (stack.iconRoots[i].activeSelf != used) stack.iconRoots[i].SetActive(used);
                if (!used) continue;

                stack.iconImages[i].sprite = AbilityIconRegistry.Get(unlockedBuffer[i], Mathf.RoundToInt(iconSize));
            }
        }
    }

    private void AddIconSlot(CenterStack stack)
    {
        GameObject root = new GameObject("CentroAbilityIcon", typeof(RectTransform));
        root.transform.SetParent(canvasRoot.transform, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = Vector2.zero;
        rootRect.anchorMax = Vector2.zero;
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.sizeDelta = new Vector2(iconSize, iconSize);

        Image bg = root.AddComponent<Image>();
        bg.color = iconBackgroundColor;

        GameObject iconObj = new GameObject("Icon", typeof(RectTransform));
        iconObj.transform.SetParent(root.transform, false);
        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = Vector2.one;
        iconRect.offsetMax = -Vector2.one;

        Image icon = iconObj.AddComponent<Image>();
        icon.color = iconTint;
        icon.raycastTarget = false;
        bg.raycastTarget = false;

        stack.iconRoots.Add(root);
        stack.iconImages.Add(icon);
    }

    private void PositionStack(CenterStack stack)
    {
        if (stack.center == null) return;

        EnergyCenterEffects effects = stack.center.GetComponent<EnergyCenterEffects>();
        if (effects == null) effects = stack.center.GetComponentInParent<EnergyCenterEffects>();
        if (effects == null) effects = stack.center.GetComponentInChildren<EnergyCenterEffects>(true);
        if (effects != null && effects.IsBookReadingAbsorbed)
        {
            SetStackVisible(stack, false);
            return;
        }

        Vector3 screen = cam.WorldToScreenPoint(stack.center.position);
        bool outsideCamera = screen.z < 0f || screen.x < 0f || screen.x > Screen.width
            || screen.y < 0f || screen.y > Screen.height;

        // Mismo rango que EnergyCenterShopButton — las dos filas (tienda a
        // la izquierda, habilidades a la derecha) tienen que aparecer y
        // desaparecer juntas según la cercanía del jugador, no solo según
        // si el Centro está en cámara.
        bool outOfRange = player == null || Vector2.Distance(player.position, stack.center.position) > showRange;

        int count = 0;
        for (int i = 0; i < stack.iconRoots.Count; i++)
        {
            if (stack.iconRoots[i].activeSelf) count++;
        }

        if (outsideCamera || outOfRange || count == 0)
        {
            SetStackVisible(stack, false);
            return;
        }

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect,
                new Vector2(screen.x, screen.y), CanvasCamera, out Vector2 localPoint))
        {
            SetStackVisible(stack, false);
            return;
        }

        SetStackVisible(stack, true);

        float totalHeight = count * iconSize + Mathf.Max(0, count - 1) * iconSpacing;
        Vector2 anchorReference = new Vector2(canvasRect.rect.xMin, canvasRect.rect.yMin);
        Vector2 center = localPoint - anchorReference;
        float scaleFactor = Mathf.Max(0.01f, uiCanvas.scaleFactor);
        float x = Mathf.Clamp(center.x + screenOffsetX / scaleFactor,
            iconSize * 0.5f, canvasRect.rect.width - iconSize * 0.5f);
        float bottomY = Mathf.Clamp(center.y - totalHeight * 0.5f,
            0f, Mathf.Max(0f, canvasRect.rect.height - totalHeight));
        float topY = bottomY + totalHeight - iconSize * 0.5f;

        int shown = 0;
        for (int i = 0; i < stack.iconRoots.Count; i++)
        {
            if (!stack.iconRoots[i].activeSelf) continue;

            RectTransform rect = stack.iconRoots[i].transform as RectTransform;
            float y = topY - shown * (iconSize + iconSpacing);
            rect.anchoredPosition = new Vector2(x, y);
            shown++;
        }
    }

    private void SetAllStacksVisible(bool visible)
    {
        for (int i = 0; i < stacks.Count; i++) SetStackVisible(stacks[i], visible);
    }

    private static void SetStackVisible(CenterStack stack, bool visible)
    {
        for (int i = 0; i < stack.iconRoots.Count; i++)
        {
            GameObject root = stack.iconRoots[i];
            if (root == null) continue;

            // "visible" solo prende los que YA corresponden según
            // ApplyUnlockedListToAllStacks (los que sobran quedan apagados
            // de por sí) — acá nunca se fuerza a true un slot sin uso.
            bool shouldShow = visible && root.activeSelf;
            Image img = root.GetComponent<Image>();
            if (img != null && img.enabled != shouldShow) img.enabled = shouldShow;

            Transform iconChild = root.transform.Find("Icon");
            if (iconChild != null)
            {
                Image iconImg = iconChild.GetComponent<Image>();
                if (iconImg != null && iconImg.enabled != shouldShow) iconImg.enabled = shouldShow;
            }
        }
    }

    private static void DestroyStack(CenterStack stack)
    {
        for (int i = 0; i < stack.iconRoots.Count; i++)
        {
            if (stack.iconRoots[i] != null) Destroy(stack.iconRoots[i]);
        }
    }
}
