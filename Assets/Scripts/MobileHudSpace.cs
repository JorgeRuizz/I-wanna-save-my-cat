using UnityEngine;

/// <summary>
/// El hueco que el botón de daga reserva en la esquina de abajo a la derecha,
/// y lo que eso obliga a subir.
///
/// ====================== POR QUE LA DAGA VA EN LA ESQUINA ======================
///
/// Pedido: "poner el botón de daga en otra posición más cómoda para el pulgar
/// derecho — determina tú cuál es esa posición".
///
/// Seguía al mago por la pantalla, pegada a su derecha. Para ver dónde pegar
/// era perfecto y para APRETARLO era lo peor posible: el botón principal de
/// ataque se movía mientras uno estiraba el pulgar, y cuando el mago caminaba
/// hacia una esquina el botón terminaba arriba a la izquierda — del lado del
/// otro pulgar.
///
/// Un control se aprieta sin mirar, y eso pide que esté SIEMPRE en el mismo
/// sitio. Y el sitio es la esquina de abajo a la derecha, que es el espejo de
/// donde ya vive el otro pulgar: el izquierdo descansa sobre el minimapa, que
/// es la palanca de caminar (ver `MobileMoveStick`). Con el teléfono agarrado
/// con las dos manos en horizontal, los dos pulgares caen en las dos esquinas
/// de abajo sin que la mano se mueva.
///
/// Que la daga apunte sola al enemigo más cercano es lo que lo hace posible:
/// no hay que llevarla a ningún lado, solo apretarla.
///
/// ====================== Y POR QUE ESTO VIVE EN UN SOLO LADO ======================
///
/// Porque esa esquina ya estaba ocupada: el contador de huevos, el del banco,
/// el de la deuda y el panel de objetivos. Los cuatro suben, y tienen que
/// subir LO MISMO.
///
/// Escrito en cada uno, el día que la daga cambie de tamaño habría que
/// acordarse de cuatro archivos y alguno quedaría debajo del botón. Acá es
/// un número.
/// </summary>
public static class MobileHudSpace
{
    /// <summary>Lado del botón de daga.
    ///
    /// ====================== DE DONDE SALE EL 88 ======================
    ///
    /// El principio 6 de `PLAN_VERSION_MOVIL.md` pide "al menos 48 dp" de
    /// blanco táctil, que son los ~9 mm de yema que el propio plan cita. Y 48
    /// dp NO son 48 píxeles de este Canvas: hay que pasar por la escala del
    /// `CanvasScaler` táctil (1280x720 en `Expand`, o sea `min(ancho/1280,
    /// alto/720)`) y después dividir por la densidad del teléfono.
    ///
    /// La cuenta, en los tamaños de pantalla que existen:
    ///
    ///              pantalla        escala  densidad    88 px dan
    ///     720 x 1280  ~294 ppp      1.00     1.84       47.9 dp
    ///    1080 x 1920  ~403 ppp      1.50     2.52       52.4 dp
    ///    1080 x 2400  ~405 ppp      1.50     2.53       52.2 dp
    ///    1440 x 3200  ~525 ppp      2.00     3.28       53.7 dp
    ///
    /// El caso que manda es el teléfono de 720, donde el Canvas no escala
    /// nada: ahí 88 es lo que hace falta para llegar a los 48 dp. Los 62 que
    /// tenía el botón cuando perseguía al mago daban 34 dp — dos tercios de
    /// lo que pide el plan.
    ///
    /// Y es el control más grande del HUD táctil a propósito: la palanca usa
    /// el minimapa entero y el resto son botones de 54, pero éste es el que
    /// más se aprieta y el único que se aprieta APURADO.</summary>
    public const float DaggerSize = 88f;

    /// <summary>Lo que se separa del borde. Suficiente para no caer bajo la
    /// barra de gestos del teléfono; el área segura de verdad se le suma
    /// encima (ver `SafeAreaInsets`).</summary>
    public const float DaggerMargin = 18f;

    /// <summary>El aire entre el botón y lo que se le corra al lado.</summary>
    private const float Gap = 10f;

    /// <summary>Si la esquina está reservada ahora mismo. En computadora no
    /// hay botón de daga, así que el HUD se queda exactamente donde
    /// siempre.</summary>
    public static bool Reserved => InputMode.IsTouch;

    /// <summary>Cuánto sube TODO lo que vive en la columna de abajo a la
    /// derecha: el contador de huevos, el del banco, el de la deuda y el
    /// panel de objetivos.
    ///
    /// ====================== SUBE, NO SE CORRE A LA IZQUIERDA ======================
    ///
    /// Correrlos era lo primero que se probó y la cuenta no cierra: la barra
    /// de compra rápida está centrada abajo y mide 558 píxeles con sus once
    /// celdas (ver `QuickShopBar`), o sea que su borde derecho llega a 919.
    /// El contador de la deuda, corrido lo que mide el botón, empezaría en
    /// 912: se le monta encima por siete píxeles.
    ///
    /// Hacia arriba hay sitio de sobra y además no toca nada: ese lado está
    /// vacío hasta la carta de maldición, que empieza bastante más arriba.
    ///
    /// ====================== Y SUBEN TODOS LO MISMO ======================
    ///
    /// Un solo número sumado a la altura de cada uno. Así el aire que ya
    /// había entre ellos se mantiene solo: los ocho píxeles entre los
    /// contadores y los objetivos siguen siendo ocho sin que nadie los
    /// recalcule.</summary>
    public static float ColumnLift =>
        Reserved ? DaggerMargin + DaggerSize + Gap : 0f;
}
