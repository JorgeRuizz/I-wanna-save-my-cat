using UnityEngine;

/// <summary>
/// Los colores de los candados de la puerta, y por lo tanto también los de sus
/// llaves.
///
/// ====================== EL COLOR ES LA RELACIÓN ======================
///
/// Llave roja abre candado rojo. Esa es toda la regla, y es a propósito que no
/// haya ninguna otra: el jugador no tiene que recordar qué guardián soltó qué,
/// ni leer ningún texto. Mira la llave, mira los candados, y ya sabe.
///
/// Eso vuelve al color un dato de JUEGO y no una decoración, y de ahí sale
/// todo lo demás de este archivo.
///
/// ====================== POR QUÉ ESTÁN ACÁ Y NO EN LA ESCENA ======================
///
/// Antes cada Grieta traía su `lockColor` como campo serializado, puesto a
/// mano. Con tres Grietas y un solo prefab, en la práctica se repetían: había
/// DOS colores para TRES candados, así que dos llaves eran indistinguibles
/// entre sí y la regla de arriba no se podía ni formular.
///
/// Asignados por código y por índice, son tres y son distintos por
/// construcción. No hay forma de que alguien agregue una cuarta Grieta y se
/// olvide de darle color: si algún día hay más candados que colores, la lista
/// de abajo es el único lugar donde hay que tocar.
///
/// ====================== POR QUÉ ESTOS TRES ======================
///
/// Rojo, cian y ámbar es el trío más separado que existe en el círculo de
/// color, y además el que casi cualquier juego usa para llaves — así que el
/// jugador ya sabe leerlo sin que nadie se lo explique.
///
/// Se evitaron dos combinaciones tentadoras y malas:
///
///   - ROJO Y VERDE juntos es el par que peor distingue un daltónico, que es
///     el tipo de ceguera al color más común. Con el color siendo la ÚNICA
///     pista de qué llave va en qué candado, ese par dejaría el acertijo sin
///     resolver para bastante gente.
///   - EL VIOLETA es el color de las Grietas en todo el juego (sus partículas,
///     su encantamiento, el Cetro). Un candado violeta se leería como "esto es
///     de la Grieta" en vez de como un candado más.
///
/// El ámbar roza el dorado de la energía, que es el otro color cargado del
/// juego. Se aceptó porque el contexto lo desambigua solo: una llave y un
/// candado no se parecen en nada a una moneda, y nunca aparecen en el mismo
/// sitio de la pantalla.
/// </summary>
public static class LockColors
{
    /// <summary>En el orden en que se reparten a las Grietas. El orden importa
    /// poco —lo que importa es que sean distintos— pero ser estable hace que
    /// dos partidas se parezcan lo suficiente como para que el jugador pueda
    /// aprender el mapa.</summary>
    private static readonly Color[] Palette =
    {
        new Color(0.91f, 0.30f, 0.27f),   // rojo
        new Color(0.33f, 0.79f, 0.95f),   // cian
        new Color(1f, 0.76f, 0.24f),      // ambar
    };

    public static int Count => Palette.Length;

    /// <summary>El color que le toca al candado número `index`.
    ///
    /// SE DA LA VUELTA EN VEZ DE ROMPERSE si algún día hay más candados que
    /// colores. Dos candados del mismo color sería un bug de diseño, pero es
    /// uno que se ve a simple vista y se arregla agregando un color acá; una
    /// excepción en tiempo de ejecución, en cambio, dejaría el nivel sin
    /// puerta.</summary>
    public static Color For(int index)
    {
        if (Palette.Length == 0) return Color.white;

        return Palette[((index % Palette.Length) + Palette.Length) % Palette.Length];
    }

    /// <summary>El nombre del color, para los textos que tengan que nombrar una
    /// llave ("la llave roja"). Vive acá, junto al color, para que no puedan
    /// decir cosas distintas.</summary>
    public static string NameOf(int index)
    {
        if (Palette.Length == 0) return "";

        switch (((index % Palette.Length) + Palette.Length) % Palette.Length)
        {
            case 0: return "roja";
            case 1: return "cian";
            default: return "ámbar";
        }
    }
}
