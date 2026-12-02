using UnityEngine;

/// <summary>
/// Pone el Canvas por encima de todo lo que se dibuja en el mundo.
///
/// EL BUG QUE ARREGLA, QUE NO ERA DE LA OSCURIDAD SINO DE LA ESCENA. El Canvas
/// de este juego está en **Screen Space - Camera** con orden de dibujo **0**.
/// Ese modo no es el de "pantalla": la interfaz se mete en la MISMA cola de
/// dibujo que los sprites del mundo y se ordena con ellos. Con orden 0, el
/// Canvas quedaba debajo de casi cualquier cosa del juego.
///
/// Mientras no hubo nada oscuro encima no se notó. Con la penumbra pintando la
/// sala, se notó de la peor manera: el jugador moría en una zona a oscuras y
/// **el menú de muerte salía por debajo de la penumbra**, o sea gris y sin
/// poder leerse. Lo mismo con las alertas y con las guías del principio.
///
/// SE ARREGLA ACÁ Y NO SUBIENDO LA OSCURIDAD, y la diferencia importa. El
/// problema de fondo no es dónde está la penumbra: es que la interfaz no tenía
/// garantizado estar arriba de NADA. Dejarlo así significaba que el próximo
/// efecto de pantalla completa que alguien agregue vuelva a tapar el menú. Con
/// esto, cualquier cosa que se dibuje en el mundo —hoy o dentro de un año—
/// queda siempre por debajo del menú, del diálogo y de los carteles.
///
/// POR CÓDIGO Y NO EDITANDO LA ESCENA, por dos razones: así vale para
/// cualquier escena (el techo del tutorial, una escena de prueba) sin que nadie
/// tenga que acordarse de tocar un número en el Inspector, y así no depende de
/// un valor serializado que, si alguien vuelve a guardar la escena desde una
/// versión vieja, se pierde sin aviso.
/// </summary>
public static class UiAboveWorld
{
    /// <summary>Bien alto y redondo. No hay nada en el mundo ni cerca: lo más
    /// alto que dibuja el juego son los carteles de mundo en 10 y el candelabro
    /// encendido en 312.</summary>
    private const int UiSortingOrder = 1000;

    private static Canvas cached;

    /// <summary>Idempotente y barata: si el Canvas ya está arriba, no hace
    /// nada. La llaman el arranque del jugador y la creación de cada zona
    /// oscura, que son los dos momentos en que importa.</summary>
    public static void Ensure()
    {
        // Un Canvas destruido compara igual a null, que es como se detecta una
        // escena recargada sin guardar ninguna bandera.
        if (cached != null && cached.sortingOrder >= UiSortingOrder) return;

        GameObject obj = GameObject.Find("Canvas");
        if (obj == null) return;

        cached = obj.GetComponent<Canvas>();
        if (cached == null) return;

        // `overrideSorting` no hace falta en el Canvas raíz, pero el orden sí
        // tiene que escribirse explícitamente: en Screen Space - Camera es el
        // único dato que decide si la interfaz va antes o después del mundo.
        cached.sortingOrder = UiSortingOrder;
    }
}
