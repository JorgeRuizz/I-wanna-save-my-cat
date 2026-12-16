using UnityEngine;

/// <summary>
/// El color de cada tipo de flecha, en un solo lugar.
///
/// ====================== POR QUÉ HIZO FALTA ======================
///
/// El color de una flecha estaba escrito en dos sitios: los de la estela en
/// vuelo (`Arrow.TryGetTrailColor`, campos serializados del prefab) y los de
/// los íconos del HUD (`ArrowTypeHud`, escritos a mano en la lista). Dos
/// tablas que dicen lo mismo son dos tablas que un día dicen distinto — y el
/// jugador vería una flecha de fuego naranja en el HUD soltando chispas de
/// otro naranja.
///
/// Al necesitar un TERCER sitio (la flecha que se ve acomodada en la cuerda
/// del arco, ver `PlayerBowVisual`), lo correcto era dejar de copiar.
///
/// LOS VALORES SON LOS DEL HUD, sin tocar ni uno: son los que el jugador ya
/// tiene aprendidos de mirar su propia barra de munición. Los de la estela
/// siguen saliendo del prefab, que es donde se pueden afinar sin recompilar;
/// esta tabla es la de la INTERFAZ y el arma.
/// </summary>
public static class ArrowTypeColors
{
    public static Color Of(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return new Color(0.95f, 0.4f, 0.1f);
            case ArrowType.Veneno: return new Color(0.3f, 0.8f, 0.25f);
            case ArrowType.Explosiva: return new Color(0.8f, 0.25f, 0.15f);
            case ArrowType.Rayo: return new Color(0.95f, 0.9f, 0.25f);
            case ArrowType.Hielo: return new Color(0.55f, 0.85f, 0.95f);
            case ArrowType.Perforante: return new Color(0.8f, 0.82f, 0.85f);
            case ArrowType.Viento: return new Color(0.75f, 0.95f, 0.75f);
            case ArrowType.Vortice: return new Color(0.65f, 0.4f, 0.9f);
            case ArrowType.Luz: return new Color(1f, 0.93f, 0.55f);
            case ArrowType.Telarana: return new Color(0.92f, 0.93f, 0.84f);
            case ArrowType.Espejismo: return new Color(0.94f, 0.55f, 0.73f);

            default: return new Color(0.85f, 0.85f, 0.9f);
        }
    }
}
