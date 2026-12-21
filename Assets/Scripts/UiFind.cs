using UnityEngine;

/// <summary>
/// Dos utilidades de búsqueda en el Canvas que varios componentes de HUD
/// necesitaban por separado.
///
/// `GameObject.Find` NO encuentra objetos desactivados, y justo los paneles
/// que hace falta vigilar (el menú de pausa y la Tienda) arrancan apagados —
/// ese fue un bug recurrente en esta sesión. `FindInactive` recorre TODOS
/// los descendientes, prendidos o no.
/// </summary>
public static class UiFind
{
    public static GameObject FindInactive(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root.gameObject;

        foreach (Transform child in root)
        {
            GameObject found = FindInactive(child, name);
            if (found != null) return found;
        }

        return null;
    }

    /// <summary>Busca por nombre adentro del Canvas de la escena, incluidos
    /// los objetos apagados.</summary>
    public static GameObject InCanvas(string name)
    {
        // El mismo panel puede estar en el Canvas de pantalla del espejo.
        if (name == "MenuPanel" && MenuScreenLayout.MenuPanel != null)
            return MenuScreenLayout.MenuPanel;
        if (name == "ShopPanel" && MenuScreenLayout.ShopPanel != null)
            return MenuScreenLayout.ShopPanel;

        GameObject canvasObj = GameObject.Find("Canvas");
        return canvasObj != null ? FindInactive(canvasObj.transform, name) : null;
    }

    /// <summary>True si el menú de pausa o el panel de la Tienda están
    /// abiertos — o sea, si el juego está en pausa o en game over. Los HUD
    /// que estorban encima de esos paneles (minimapa, tira de habilidades)
    /// se esconden mirando esto.</summary>
    public static bool AnyPanelOpen(GameObject menuPanel, GameObject shopPanel)
    {
        if (menuPanel != null && menuPanel.activeInHierarchy) return true;
        if (shopPanel != null && shopPanel.activeInHierarchy) return true;
        return false;
    }
}
