using UnityEngine;

/// <summary>
/// Cuelga un ícono a la izquierda de una barra del mundo.
///
/// ====================== POR QUE ES COMPARTIDO ======================
///
/// Lo necesitan dos lugares que no se conocen entre sí: las dos barras del
/// jugador cuando tiene el Lazo puesto (`LassoStatusBars`) y las dos de la
/// Grieta —vida y tensión— que viven en `SpawnPointObjective` y en
/// `RiftAttackController`. Son cuatro llamadas a la misma cuenta de "ponelo
/// a la izquierda, centrado y del alto de la barra", y esa cuenta tiene dos
/// detalles fáciles de equivocar en una de las cuatro copias:
///
/// 1. EL ICONO NO SE ESCALA CON EL RELLENO. Las barras de este juego se
///    dibujan estirando un píxel sólido, así que el relleno cambia de escala
///    cuadro a cuadro. Un ícono colgado de ahí se estiraría con él. Por eso
///    se cuelga de la RAIZ de la barra, nunca del relleno.
///
/// 2. SE DIBUJA UN ESCALON ARRIBA DEL RELLENO. Si quedara por debajo, la
///    barra pintada encima se lo comería en cuanto llegue al tope.
/// </summary>
public static class BarIcon
{
    /// <summary>Cuánto mide el ícono respecto al alto de la barra. Más
    /// grande que la barra a propósito: a la altura exacta quedaría de dos o
    /// tres píxeles y no se leería nada.</summary>
    private const float HeightFactor = 2.6f;

    /// <summary>Cuánto se separa del borde izquierdo, en anchos de ícono.</summary>
    private const float Gap = 0.35f;

    /// <summary>Pone el ícono a la izquierda de una barra ya construida.
    ///
    /// `barRoot` es el objeto cuyo centro coincide con el centro de la barra;
    /// `barSize` es lo que mide en unidades de mundo.</summary>
    public static SpriteRenderer Attach(Transform barRoot, Sprite sprite,
        Vector2 barSize, int sortingOrder)
    {
        if (barRoot == null || sprite == null) return null;

        GameObject obj = new GameObject("IconoDeBarra");
        obj.transform.SetParent(barRoot, false);

        float height = barSize.y * HeightFactor;
        float width = height;

        obj.transform.localScale = new Vector3(height, height, 1f);
        obj.transform.localPosition = new Vector3(
            -barSize.x * 0.5f - width * (0.5f + Gap), 0f, -0.02f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = sortingOrder;
        obj.AddComponent<BarIconTintExempt>();

        return renderer;
    }
}
