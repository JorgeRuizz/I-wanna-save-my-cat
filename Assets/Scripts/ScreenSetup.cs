using UnityEngine;

/// <summary>
/// Fuerza la ventana del juego a un tamaño fijo en modo ventana.
///
/// POR QUÉ NO ALCANZA CON PROJECT SETTINGS. Ahí se configura el tamaño y el
/// modo POR DEFECTO, y un build standalone de Windows GUARDA en el registro
/// la última resolución y el último modo que usó el jugador. O sea que ese
/// default solo manda la primera vez que se abre el juego en esa máquina: si
/// alguna vez corrió en pantalla completa, de ahí en más se sigue abriendo
/// así por más que el proyecto diga otra cosa. Esto lo pisa en cada arranque.
///
/// POR QUÉ IMPORTA MÁS QUE ESTÉTICA. El nivel se genera y la cámara se acota
/// a los bordes del mapa (ver `ProceduralLevelGenerator.PlaceGameplayObjects`
/// y `CameraFollow.SetBounds`), y cuánto mundo entra en pantalla depende de
/// la RELACIÓN DE ASPECTO. A pantalla completa en un monitor ancho entra
/// mucho más mundo a lo ancho que lo que el nivel está pensado para mostrar,
/// y el encuadre queda mal — que es justo lo que se veía como "no genera el
/// mapa o lo genera en otra parte".
///
/// Corre con `RuntimeInitializeOnLoadMethod`, así que no necesita ningún
/// GameObject ni componente puesto en la escena: Unity lo llama solo antes de
/// cargar la primera escena.
/// </summary>
public static class ScreenSetup
{
    public const int Width = 1280;
    public const int Height = 720;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Apply()
    {
        // En el Editor no se toca nada: la ventana de Game la maneja el propio
        // Editor, y forzarle una resolución desde acá solo pelearía con lo
        // que el usuario tenga elegido en su barra de aspect ratio.
#if !UNITY_EDITOR
        // Respeta lo ultimo que eligio el jugador con el boton de pantalla
        // completa (ver `FullscreenToggle`, que guarda la preferencia en
        // PlayerPrefs). Sin esto, el juego le sacaria la pantalla completa en
        // cada arranque y el boton se sentiria roto.
        //
        // Y sigue valiendo todo lo de arriba: lo que se pisa es la resolucion
        // que el build se guardo solo en el registro, no una eleccion del
        // jugador. Cuando el jugador no eligio nada, `PreferFullscreen` es
        // false y esto hace exactamente lo que hacia antes.
        FullscreenToggle.Apply(FullscreenToggle.PreferFullscreen);
#endif
    }
}
