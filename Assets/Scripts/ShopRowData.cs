using System;
using UnityEngine;

/// <summary>
/// Una fila genérica de cualquiera de las 2 tiendas (`Shop`/grande,
/// `EnergyCenterShop`) — pensada para que UN SOLO componente de UI
/// (`ShopRowListUI`) pueda dibujar y refrescar filas de cualquiera de las
/// dos sin duplicar código. `maxLevel` decide cómo se lee/dibuja la fila:
/// - 0: compra plana repetible, sin tope (Flechas/Barricada/Trampa) — solo
///   importa el costo, nunca se "agota" ni muestra pips.
/// - 1: desbloqueo único (las habilidades del Centro de Energía) —
///   `getPurchases` debe devolver 0 (no comprada) o 1 (comprada); sin pips,
///   el costo se reemplaza por "Comprado" al llegar a 1.
/// - N > 1: nivel con tope real (compras de siempre, 10 u 5 niveles) —
///   muestra pips 0..N.
/// </summary>
public class ShopRowData
{
    public string label;
    public Sprite icon;
    public Func<int> getCost;
    public Func<int> getPurchases;
    public int maxLevel;
    public Action buy;

    /// <summary>Opcional. Si devuelve true, la fila se dibuja BLOQUEADA y no
    /// se puede comprar por más energía que tenga el jugador.
    ///
    /// Lo usan las habilidades especiales: sus mejoras solo se compran si la
    /// habilidad ya te salió por suerte (cofre, estantería o baúl de ronda
    /// máxima). Sin esto, la tienda dejaba pagar las 5 mejoras de una
    /// habilidad que el jugador no tenía — plata tirada que no se nota hasta
    /// mucho después, y encima rompía la idea de que los powerups se GANAN y
    /// la energía solo los profundiza.</summary>
    public Func<bool> isLocked;
    public Func<bool> isVisible;

    public bool IsLocked => isLocked != null && isLocked();
}
