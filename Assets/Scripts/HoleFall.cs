using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Dónde termina algo que se cae por un hueco, y de qué clase de caída se
/// trata. Lo comparten el jugador (ver `HoleFallHazard`) y el Centro de
/// Energía (ver `EnergyCenterEffects`), que caen distinto pero tienen que
/// estar de acuerdo en ADÓNDE caen.
///
/// EL PROBLEMA QUE RESUELVE. Un hueco de más de una fila tiene arriba de todo
/// una "ceja": el tile con el ladrillo dibujado, que es la pared del fondo del
/// pozo vista desde arriba (ver `ProceduralLevelGenerator.PaintHole`). Si se
/// entra al hueco POR AHÍ —caminando desde arriba, o pisando la escalera o las
/// vigas que asoman en ese borde— y la caída tira hacia el centro de esa misma
/// celda, el cuerpo se va hacia la PARED. En pantalla se lee como que se cae
/// contra el ladrillo, no como que se cae adentro del agujero, que es
/// exactamente al revés de lo que tiene que contar.
///
/// La solución es que la caída nunca apunte a la celda de entrada sino a lo que
/// hay DEBAJO. Así el movimiento tiene siempre una componente hacia abajo y el
/// cuerpo sale de la ceja antes de desaparecer.
///
/// Y DOS CLASES DE CAÍDA, porque abajo no siempre hay lo mismo:
///
/// - AL VACÍO: el fondo está lejos, así que se baja varias celdas por la
///   columna (ver `MaxDescent`) y la caída es larga; el cuerpo se va achicando
///   hasta perderse.
/// - A LA LAVA: la lava llega casi hasta el borde, así que no hay nada que
///   caer — se toca enseguida. Por eso la caída en lava apunta una sola celda
///   para abajo y dura unas décimas: alargarla sería mostrar un cuerpo
///   flotando sobre la lava sin tocarla.
/// </summary>
public static class HoleFall
{
    /// <summary>Cuántas celdas se baja al caer. UNA.
    ///
    /// PARA QUE EXISTE ESTE DESCENSO. No es para representar la profundidad del
    /// pozo: es para sacar al cuerpo DE LA CEJA. Se cae pisando el borde de
    /// arriba del agujero —ahí es donde hay piso aparente, donde asoman la
    /// escalera y las vigas— y apuntar a esa misma celda tiraba al jugador
    /// contra el ladrillo del fondo, como si se cayera hacia la pared en vez de
    /// adentro del pozo. Una celda hacia abajo lo mete en la parte oscura, que
    /// es todo lo que hacía falta.
    ///
    /// ESTABA EN TRES Y ERA DEMASIADO. Tres celdas más el hundimiento extra son
    /// casi tres unidades y media de recorrido, y en una zanja larga eso no se
    /// lee como caer: se lee como que al cuerpo lo arrastran a lo largo del
    /// agujero hasta la otra punta. Encima el tramo recorrido dependía de POR
    /// DONDE entraste —entrando por arriba bajaba las tres, entrando por el
    /// borde de abajo no bajaba ninguna— así que el mismo accidente se veía
    /// completamente distinto según el paso en falso.
    ///
    /// Y LA SENSACION DE HONDO NO SE PIERDE, porque nunca vino de acá: la
    /// ponen la animación —el cuerpo girando, achicándose y apagándose— y el
    /// estallido del impacto. Esos siguen igual.
    ///
    /// Como efecto secundario se va también el paneo de cámara: la cámara sigue
    /// al jugador, así que un recorrido de tres celdas durante la muerte movía
    /// media pantalla de golpe.</summary>
    private const int MaxDescent = 1;

    /// <summary>Cuánto se hunde de más, en unidades de mundo, por debajo del
    /// centro de la celda de destino.
    ///
    /// Existe por los huecos de UNA SOLA FILA: ahí no hay ninguna celda debajo
    /// a la que bajar, así que sin esto la caída no tendría ni un píxel de
    /// movimiento hacia abajo y volvería el mismo problema de "no parece que
    /// se cae". Con esto, toda caída baja algo sí o sí.</summary>
    public const float VoidExtraSink = 0.35f;

    /// <summary>Lo mismo para la lava, pero menos: la superficie está ahí
    /// nomás, y hundirse mucho se vería como atravesarla.</summary>
    public const float LavaExtraSink = 0.15f;

    /// <summary>Resuelve el punto de impacto de una caída que empieza en
    /// `entryCell`. Devuelve false si esa celda no es un hueco.</summary>
    public static bool TryResolve(Tilemap holes, Vector3Int entryCell, out Vector3 impact, out bool intoLava)
    {
        impact = Vector3.zero;
        intoLava = false;

        if (holes == null || holes.GetTile(entryCell) == null) return false;

        Vector3Int target = ResolveTargetCell(holes, entryCell, out intoLava);

        float sink = intoLava ? LavaExtraSink : VoidExtraSink;
        impact = holes.GetCellCenterWorld(target) + Vector3.down * sink;

        return true;
    }

    private static Vector3Int ResolveTargetCell(Tilemap holes, Vector3Int entry, out bool intoLava)
    {
        // Ya está parado SOBRE la lava (entró por un costado, no por la ceja):
        // se hunde ahí mismo.
        if (LavaPit.IsLava(entry))
        {
            intoLava = true;
            return entry;
        }

        // Entró por la ceja de un pozo de lava: una celda para abajo y listo.
        Vector3Int below = new Vector3Int(entry.x, entry.y - 1, entry.z);
        if (LavaPit.IsLava(below))
        {
            intoLava = true;
            return below;
        }

        // Hueco normal: se desliza hacia abajo por la columna. Bajar varias
        // celdas y no una sola es lo que hace que una caída desde la ceja de un
        // pozo hondo se vea como un desplome y no como un pasito.
        intoLava = false;

        Vector3Int target = entry;
        for (int i = 0; i < MaxDescent; i++)
        {
            Vector3Int next = new Vector3Int(target.x, target.y - 1, target.z);
            if (holes.GetTile(next) == null) break;

            target = next;
        }

        return target;
    }

    /// <summary>El estallido del impacto. Lo pide quien cae, para que las dos
    /// caídas se vean distintas sin que cada una tenga que acordarse de los
    /// colores: polvo violeta del vacío, o salpicadura naranja de lava.</summary>
    public static void SpawnImpact(Vector3 point, bool intoLava)
    {
        if (intoLava)
        {
            ArrowFx.Burst(point, 16, new Color(1f, 0.5f, 0.07f), 0.18f, 0.4f, 0.4f);
            ArrowFx.Burst(point, 8, new Color(1f, 0.85f, 0.35f), 0.12f, 0.26f, 0.22f);

            LavaFlash.Play(point, 1.1f);
            return;
        }

        ArrowFx.Burst(point, 10, new Color(0.1f, 0.05f, 0.15f), 0.1f, 0.35f, 0.25f);
    }
}
