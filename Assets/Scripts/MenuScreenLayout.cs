using UnityEngine;

/// <summary>Mueve el menú completo a un Canvas por encima del cristal roto.</summary>
public sealed class MenuScreenLayout : MonoBehaviour
{
    private static MenuScreenLayout instance;

    private Transform menu;
    private Transform originalParent;
    private int originalSiblingIndex;
    private bool moved;
    private Transform shop;
    private Transform shopParent;
    private int shopIndex;
    private bool shopMoved;

    internal static void PrepareShop(GameObject panel)
    {
        if (panel == null) return;
        if (instance == null)
            instance = new GameObject("DisposicionConMenuAbierto").AddComponent<MenuScreenLayout>();
        if (instance.shop != panel.transform)
        {
            instance.RefreshShop(false);
            instance.shop = panel.transform;
        }
        instance.RefreshShop(true);
    }

    internal static void RestoreShop(GameObject panel)
    {
        if (instance != null && panel != null && instance.shop == panel.transform)
            instance.RefreshShop(false);
    }

    internal static GameObject ShopPanel => instance != null && instance.shop != null
        ? instance.shop.gameObject : null;

    private void RefreshShop(bool open)
    {
        bool shouldMove = open && MirrorShatterEffect.Active;
        if (shop == null || shouldMove == shopMoved) return;
        if (shouldMove)
        {
            Canvas canvas = TopmostCanvas.GetMatchingGameCanvas(
                "CanvasTiendaSobreCristal", TopmostCanvas.Order.Menu);
            if (canvas == null) return;
            shopParent = shop.parent;
            shopIndex = shop.GetSiblingIndex();
            shopMoved = true;
            shop.SetParent(canvas.transform, false);
        }
        else
        {
            shopMoved = false;
            if (shopParent != null)
            {
                shop.SetParent(shopParent, false);
                shop.SetSiblingIndex(shopIndex);
            }
        }
    }

    internal static GameObject MenuPanel => instance != null && instance.menu != null
        ? instance.menu.gameObject
        : null;

    internal static void PrepareToOpen(GameObject panel)
    {
        if (panel == null) return;

        if (instance == null)
            instance = new GameObject("DisposicionConMenuAbierto").AddComponent<MenuScreenLayout>();

        if (instance.menu != panel.transform)
        {
            instance.RefreshCanvas(false);
            instance.menu = panel.transform;
        }

        // Shop activa el menú después de moverlo. Sus gráficos y la máscara
        // táctil se registran directamente en el Canvas que los va a dibujar.
        instance.RefreshCanvas(true);
    }

    internal static void RestoreAfterClose(GameObject panel)
    {
        if (instance != null && panel != null && instance.menu == panel.transform)
            instance.RefreshCanvas(false);
    }

    private void Update()
    {
        // Cubre también un cambio del espejo con el menú ya abierto.
        if (menu != null) RefreshCanvas(menu.gameObject.activeInHierarchy);
        if (shop != null) RefreshShop(shop.gameObject.activeInHierarchy);
    }

    private void RefreshCanvas(bool open)
    {
        bool shouldMove = open && MirrorShatterEffect.Active;
        if (menu == null || shouldMove == moved) return;

        if (shouldMove)
        {
            Canvas canvas = TopmostCanvas.GetMatchingGameCanvas(
                "CanvasMenuSobreCristal", TopmostCanvas.Order.Menu);
            if (canvas == null) return;

            originalParent = menu.parent;
            originalSiblingIndex = menu.GetSiblingIndex();
            moved = true;
            Reparent(canvas.transform, -1);
        }
        else
        {
            moved = false;
            if (originalParent != null) Reparent(originalParent, originalSiblingIndex);
        }
    }

    private void Reparent(Transform parent, int siblingIndex)
    {
        // Puede ocurrir con el menú visible al romperse o repararse el espejo.
        // Conservar el estado activo evita reiniciar componentes del menú
        // cuando el espejo cambia mientras está abierto.
        bool wasActive = menu.gameObject.activeInHierarchy;

        menu.SetParent(parent, false);
        if (siblingIndex >= 0) menu.SetSiblingIndex(siblingIndex);

        // ====================== SI SE MUDÓ ABIERTO, HAY QUE REACOMODARLO ======================
        //
        // El camino normal muda el panel APAGADO y lo prende después (ver
        // `PrepareToOpen`, que `Shop.Open` llama antes del `SetActive`), y por
        // eso el panel se arma contra el Canvas que lo va a dibujar.
        //
        // Pero este método también corre por el otro camino: el espejo se
        // rompe o se repara con el menú YA abierto, y ahí la mudanza pasa con
        // el panel visible. Sin avisarle a quien lo acomoda, el panel se queda
        // con el tamaño y la posición que calculó para el Canvas anterior — y
        // en táctil, con el contenedor y su máscara medidos para ese otro
        // Canvas, que es cuando el marco se ve y el contenido no.
        //
        // Se le avisa en vez de apagarlo y prenderlo: apagarlo reiniciaría sus
        // componentes en mitad de la partida, que es justamente lo que el
        // comentario de arriba evita.
        if (!wasActive) return;

        MenuPanelUI layout = Object.FindObjectOfType<MenuPanelUI>();
        if (layout != null) layout.RefreshForOpen();
    }
}
