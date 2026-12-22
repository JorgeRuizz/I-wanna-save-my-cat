using UnityEngine;

/// <summary>
/// ESC cierra lo que esté abierto, sea lo que sea.
///
/// ====================== POR QUÉ EN UN SOLO LUGAR ======================
///
/// Cada panel del juego traía (o no) su propio `Input.GetKeyDown(Escape)`: el
/// menú y la tienda de habilidades sí, la ventana del libro sí, el panel de
/// la trampa eléctrica sí — pero la tienda del Centro, el panel del cañón y
/// las trampas desplegables no. El resultado es una tecla que a veces cierra
/// y a veces no hace nada, y eso es peor que si no cerrara nunca: el jugador
/// no puede aprender la regla.
///
/// Acá la regla es una sola: **ESC cierra lo de más arriba**. Un panel nuevo
/// se suma agregando su caso a `TryClose`, no copiando otra vez el `if` de la
/// tecla.
///
/// ====================== EL ORDEN IMPORTA ======================
///
/// Si hay dos cosas abiertas se cierra la de encima, no las dos: apretar ESC
/// una vez no puede barrer la pantalla entera, porque lo que el jugador
/// espera es deshacer UN paso. De ahí el `return` tras el primer cierre.
///
/// El orden va de lo más específico a lo más general: un panelcito que se
/// abrió sobre la tienda se cierra antes que la tienda.
///
/// ====================== LO QUE NO TOCA ======================
///
/// Los paneles que YA manejan su propia tecla (la ventana del libro, el
/// archivo, el códice, la trampa eléctrica) se quedan como están: cierran
/// igual, y duplicar el manejo acá los cerraría dos veces en el mismo cuadro.
/// Esto cubre los que no tenían a nadie.
/// </summary>
[DisallowMultipleComponent]
public class EscapeCloser : MonoBehaviour
{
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
        if (FindObjectOfType<EscapeCloser>() != null) return;

        GameObject obj = new GameObject("EscapeCloser");
        obj.AddComponent<EscapeCloser>();
    }

    private void Update()
    {
        if (!Input.GetKeyDown(KeyCode.Escape)) return;

        // Mientras se escribe el nombre de la partida, ESC es del teclado y no
        // del juego — la misma excepción que respetan todos los demás.
        if (SaveSlotPanel.IsNamingRun) return;

        TryClose();
    }

    /// <summary>Cierra lo de más arriba. Devuelve true si cerró algo.</summary>
    private static bool TryClose()
    {
        if (WalkieTalkiePanel.CloseIfOpen()) return true;

        ProjectReviewsMenu reviews = FindObjectOfType<ProjectReviewsMenu>();
        if (reviews != null && reviews.CloseIfOpen()) return true;
        if (ProjectReviewsMenu.BlocksEscape) return true;

        // La ficha de créditos vive por encima del menú pausado; ESC debe
        // cerrarla primero y dejar el menú de juego abierto debajo.
        ProjectCreditsMenu credits = FindObjectOfType<ProjectCreditsMenu>();
        if (credits != null && credits.CloseIfOpen()) return true;

        // 1. El panel de una trampa desplegable (el cañón entre ellas): es lo
        //    más chico y lo que se abre encima de todo lo demás.
        if (TrapPanelUI.IsOpen)
        {
            TrapPanelUI.Hide();
            return true;
        }

        // 2. La tienda del Centro de Energía.
        EnergyCenterShop centerShop = FindObjectOfType<EnergyCenterShop>();
        if (centerShop != null && centerShop.IsOpen)
        {
            centerShop.Close();
            return true;
        }

        // 3. El menú (que es también el resumen y el Game Over) y la tienda de
        //    habilidades. `Shop` ya tiene su propia tecla para estos dos, así
        //    que acá solo se cubre el caso en que esa no corra — y como el
        //    cierre es idempotente, que lo atiendan los dos no hace daño.
        Shop shop = FindObjectOfType<Shop>();
        if (shop != null && shop.AnyPanelOpen)
        {
            shop.Continue();
            return true;
        }

        return false;
    }
}
