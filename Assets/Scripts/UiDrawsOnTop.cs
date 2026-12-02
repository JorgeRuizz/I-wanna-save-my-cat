using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// La interfaz va SIEMPRE por delante del mundo.
///
/// POR QUÉ HIZO FALTA ESCRIBIRLO. Mientras el Canvas estuvo en "Screen Space -
/// Overlay" esto no era una regla que alguien tuviera que sostener: ese modo
/// dibuja la interfaz DESPUÉS de la cámara, pase lo que pase. Al pasarlo a
/// "Screen Space - Camera" —para que el filtro de fósforo verde alcance también
/// al HUD, ver `CRTEffect`— la interfaz dejó de ser un caso aparte y pasó a ser
/// geometría más, compitiendo contra cada sprite del juego por capa y orden.
///
/// Y competía desde el peor lugar posible: el Canvas venía en orden 0, que es
/// exactamente el del piso. Con el empate resuelto por distancia, el resultado
/// era un revoltijo — el menú de dificultad con el jugador y los huecos
/// encimados, los carteles de alerta por debajo de las baldosas, y partes del
/// HUD adelante y atrás de la pantalla gris de pausa al mismo tiempo.
///
/// EL NÚMERO. Lo más alto que dibuja el mundo hoy es 21 (los meteoritos y las
/// Grietas andan por 15–21; la escena y los prefabs no pasan de 6). 100 deja
/// margen de sobra para que nadie tenga que acordarse de esto al agregar un
/// efecto nuevo.
///
/// POR QUÉ EN CÓDIGO Y NO EN EL INSPECTOR. Es una invariante, no una
/// preferencia: no existe una partida en la que esté bien que el piso tape el
/// menú. Puesto acá vale para cualquier Canvas, en cualquier escena, sin que
/// haya que acordarse de configurarlo — y no se pierde si alguien reabre la
/// escena sin guardar.
/// </summary>
public static class UiDrawsOnTop
{
    /// <summary>Ver el comentario de la clase: bien por encima de 21.</summary>
    public const int CanvasSortingOrder = 100;

    /// <summary>Se engancha a la carga de escena y no corre una sola vez,
    /// porque el juego recarga la escena entera (la tecla R, y el reintento
    /// después de morir). Un arreglo que vale solo para el primer arranque es
    /// peor que ninguno: funciona mientras se prueba y se cae al rato.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        Apply();

        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Apply();
    }

    private static void Apply()
    {
        Canvas[] canvases = Object.FindObjectsOfType<Canvas>();

        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas canvas = canvases[i];
            if (canvas == null) continue;

            // Solo los Canvas raíz. Uno anidado hereda el orden del padre salvo
            // que pida lo contrario (Override Sorting), y escribirle el suyo le
            // rompería esa herencia: pasaría a dibujarse al margen del grupo al
            // que pertenece.
            if (!canvas.isRootCanvas) continue;

            // En Overlay no hace falta y además no significa lo mismo: ahí el
            // orden solo desempata entre Canvas, no contra el mundo.
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay) continue;

            canvas.sortingOrder = CanvasSortingOrder;
        }
    }
}
