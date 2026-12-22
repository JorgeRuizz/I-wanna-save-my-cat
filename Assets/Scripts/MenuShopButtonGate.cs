using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Esconde el botón de Tienda del menú mientras el cristal esté roto, y
/// cierra el hueco que deja.
///
/// ====================== POR QUÉ NO PUEDE ESTAR ======================
///
/// El espejo roto te quita la Tienda: ése es el castigo. Pero el menú de
/// Game Over sí tiene que poder abrirse encima del cristal —hay que poder
/// ver el resumen y reintentar— y ese menú lleva la Tienda adentro. Sin
/// esto, morir con el espejo roto era la puerta de atrás que vaciaba la
/// mecánica entera: romper un espejo dejaba de costar nada.
///
/// ====================== Y EL HUECO HAY QUE CERRARLO ======================
///
/// Un botón apagado deja su lugar vacío, y una columna de botones con un
/// agujero en el medio se lee como una pantalla rota — justo lo que no
/// conviene cuando acabás de morir.
///
/// LAS POSICIONES SE LEEN DE LA ESCENA, no se escriben acá. Al arrancar se
/// guarda dónde quedó cada botón tal como está puesto en el Editor, y el
/// reacomodo se calcula contra eso. Así nadie tiene que mantener una lista
/// de coordenadas en el código, y mover un botón a mano en el Editor sigue
/// funcionando.
///
/// Y ES REVERSIBLE: al repararse el cristal todo vuelve a donde estaba,
/// porque lo que se restaura son esas posiciones guardadas y no una cuenta
/// al revés.
/// </summary>
public class MenuShopButtonGate : MonoBehaviour
{
    /// <summary>Cómo se llama el botón en la escena.</summary>
    private const string ShopButtonName = "Tienda";

    private readonly List<RectTransform> siblings = new List<RectTransform>();
    private readonly List<Vector2> originalPositions = new List<Vector2>();

    private RectTransform shopButton;

    /// <summary>Quien manda sobre el tamaño del panel. El recorte se le pide
    /// a él y no se escribe a mano: `MenuPanelUI` le reescribe el tamaño al
    /// panel cada vez que cambia la resolución, así que un `sizeDelta`
    /// puesto por fuera se pierde en cuanto el jugador agranda la ventana.
    /// </summary>
    private MenuPanelUI panelOwner;

    /// <summary>Cuánto hay que subir a los de abajo: la distancia del botón
    /// de Tienda al que le sigue. Medida de la escena, no inventada.</summary>
    private float gap;

    private bool hidden;
    private bool ready;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        InstallNow();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InstallNow();
    }

    private static void InstallNow()
    {
        if (FindObjectOfType<MenuShopButtonGate>() != null) return;

        new GameObject("PuertaDeLaTienda").AddComponent<MenuShopButtonGate>();
    }

    private void Update()
    {
        if (!ready && !Capture()) return;

        // La tienda vuelve a estar disponible al reparar su zona del HUD.
        // Si el HUD aún no se construyó, conservamos el bloqueo.
        bool hide = MirrorShatterEffect.Active;
        RectTransform button = TopHud.ShopButtonRect;
        if (hide && button != null)
        {
            Canvas canvas = button.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay
                ? canvas.worldCamera : null;
            Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, button.TransformPoint(button.rect.center));
            hide = MirrorShardBlockers.IsUnrepairedAt(screen);
        }
        Apply(hide);
    }

    /// <summary>Guarda dónde está todo, tal como quedó en el Editor.
    /// Devuelve false mientras el menú no exista todavía.</summary>
    private bool Capture()
    {
        GameObject canvasObject = GameObject.Find("Canvas");
        if (canvasObject == null) return false;

        Transform menu = FindDeep(canvasObject.transform, "MenuPanel");
        if (menu == null) return false;

        Transform button = FindDeep(menu, ShopButtonName);
        if (button == null)
        {
            // No está en esta escena: nada que hacer, y no hay por qué seguir
            // buscándolo cada cuadro.
            ready = true;
            return true;
        }

        shopButton = (RectTransform)button;
        panelOwner = FindObjectOfType<MenuPanelUI>();
        if (panelOwner != null)
        {
            ready = true;
            return true;
        }

        menu = button.parent;
        // Todos los hermanos que sean botones, con su posición de origen.
        for (int i = 0; i < menu.childCount; i++)
        {
            RectTransform child = menu.GetChild(i) as RectTransform;
            if (child == null || child == shopButton) continue;
            if (child.GetComponent<UnityEngine.UI.Button>() == null) continue;

            siblings.Add(child);
            originalPositions.Add(child.anchoredPosition);
        }

        gap = MeasureGap();
        ready = true;

        return true;
    }

    /// <summary>Qué tan alto es el lugar que ocupa el botón: la distancia al
    /// botón que tiene justo debajo.
    ///
    /// SE MIDE, no se escribe. Un número fijo acá se despegaría el día que
    /// alguien mueva los botones en el Editor, y el menú quedaría con un
    /// salto o con dos botones encimados.</summary>
    private float MeasureGap()
    {
        if (shopButton == null) return 0f;

        float mine = shopButton.anchoredPosition.y;
        float best = float.MaxValue;

        for (int i = 0; i < siblings.Count; i++)
        {
            float distance = mine - originalPositions[i].y;
            if (distance > 1f && distance < best) best = distance;
        }

        // Sin nadie debajo, el botón es el último de la columna: no hay nada
        // que subir, pero el panel igual puede achicarse lo que medía él.
        return best < float.MaxValue ? best : shopButton.rect.height;
    }

    private void Apply(bool hide)
    {
        if (shopButton == null || hide == hidden) return;

        hidden = hide;
        shopButton.gameObject.SetActive(!hide);
        if (panelOwner != null) return;

        float mine = shopButton.anchoredPosition.y;

        for (int i = 0; i < siblings.Count; i++)
        {
            if (siblings[i] == null) continue;

            // Solo suben los que estaban DEBAJO: los de arriba no dependían
            // de este botón y moverlos sería reacomodar media pantalla por un
            // hueco que no les toca.
            if (originalPositions[i].y >= mine)
            {
                siblings[i].anchoredPosition = originalPositions[i];
                continue;
            }

            siblings[i].anchoredPosition = hide
                ? originalPositions[i] + Vector2.up * gap
                : originalPositions[i];
        }
    }

    /// <summary>Busca por nombre incluso si el objeto está apagado — el menú
    /// lo está casi siempre.</summary>
    private static Transform FindDeep(Transform root, string name)
    {
        if (root.name == name) return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindDeep(root.GetChild(i), name);
            if (found != null) return found;
        }

        return null;
    }
}
