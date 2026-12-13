using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cuánto hay que meter los controles hacia adentro para que no queden debajo
/// del notch, de la cámara frontal, de las esquinas redondeadas ni de la barra
/// del sistema.
///
/// ====================== EL PEDIDO ======================
///
/// Fase 6 del plan: "ningún control esencial queda debajo del notch, bordes
/// redondeados, barra del sistema o cámara frontal".
///
/// ====================== POR QUE EN UNIDADES DE CANVAS ======================
///
/// `Screen.safeArea` viene en PIXELES de pantalla, y los controles están
/// puestos en unidades de Canvas. En modo celular el Canvas escala con la
/// pantalla (ver `MobileTouchHud`), así que un margen de 40 píxeles no son 40
/// unidades de Canvas: hay que dividir por el `scaleFactor`, o en un teléfono
/// grande el pad se correría al centro de la pantalla.
///
/// ====================== Y SE PREGUNTA CADA CUADRO ======================
///
/// No se guarda al construir: el área segura cambia al rotar el aparato y al
/// aparecer o esconderse la barra del sistema. Es una resta y dos divisiones,
/// así que preguntarla por cuadro no cuesta nada y evita todo un sistema de
/// eventos para algo que ya se sabe mirar.
/// </summary>
public static class SafeAreaInsets
{
    /// <summary>Lo que hay que meterse desde la esquina de abajo a la
    /// izquierda, en unidades de Canvas.</summary>
    public static Vector2 BottomLeft(Canvas canvas)
    {
        Rect safe = Screen.safeArea;
        float scale = Scale(canvas);

        return new Vector2(Mathf.Max(0f, safe.xMin) / scale,
            Mathf.Max(0f, safe.yMin) / scale);
    }

    /// <summary>Y desde la de abajo a la derecha. La X mira el borde derecho;
    /// la Y es la misma de abajo.</summary>
    public static Vector2 BottomRight(Canvas canvas)
    {
        Rect safe = Screen.safeArea;
        float scale = Scale(canvas);

        float right = Mathf.Max(0f, Screen.width - safe.xMax);

        return new Vector2(right / scale, Mathf.Max(0f, safe.yMin) / scale);
    }

    /// <summary>Y desde la de arriba a la derecha, para lo que cuelga del
    /// borde de arriba.</summary>
    public static Vector2 TopRight(Canvas canvas)
    {
        Rect safe = Screen.safeArea;
        float scale = Scale(canvas);

        float right = Mathf.Max(0f, Screen.width - safe.xMax);
        float top = Mathf.Max(0f, Screen.height - safe.yMax);

        return new Vector2(right / scale, top / scale);
    }

    private static float Scale(Canvas canvas)
    {
        // En la computadora `safeArea` es toda la pantalla y esto devuelve
        // cero, asi que el escalado no cambia nada — pero si el Canvas no esta
        // todavia, un scaleFactor de cero dividiria por cero.
        return canvas != null ? Mathf.Max(0.01f, canvas.scaleFactor) : 1f;
    }
}
