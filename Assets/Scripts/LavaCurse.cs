using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// La maldición "LA PIEDRA SE PUSO ROJA" (ver `RiftCurse`): mientras dura,
/// convierte el fondo de todos los huecos del mapa en lava activa.
///
/// REUSA `LavaPit` ENTERO en vez de dibujar lava nueva. Un pozo de lava ya sabe
/// brillar, burbujear, escupir bolas de fuego y anotarse en el registro de
/// celdas ardientes; hacer una "lava de maldición" aparte habría sido escribir
/// todo eso otra vez y, peor, habría quedado como una lava que no se comporta
/// como la lava. Acá se crean pozos de verdad sobre las celdas interiores y se
/// destruyen al terminar — `LavaPit` ya desanota sus celdas al morir.
///
/// NO MATA POR PISARLA, Y ESO NO ES UN DESCUIDO. En este juego la lava no hace
/// daño por contacto: lo que hace es ESCUPIR (ver `LavaPit.LaunchFireball`) y
/// matar al que se cae adentro de un hueco encendido (ver `HoleFall`). O sea
/// que agrandarla no puede matar a nadie que esté parado donde estaba parado
/// hace un segundo — sube la temperatura de la zona, que es lo que tiene que
/// hacer una maldición: cambiar cómo se pelea ahí, no cobrarse una vida por
/// sorpresa.
///
/// Solo se cubren las celdas interiores del hueco. La ceja superior puede ser
/// pared o escalera y no se tapa. Las celdas interiores se agrupan por hueco
/// para que cada pozo conserve su propio alcance de cámara y animación.
/// </summary>
public static class LavaCurse
{
    private static readonly List<LavaPit> created = new List<LavaPit>();

    /// <summary>Este piso tiene con qué: hay huecos con fondo interior.</summary>
    public static bool CanRun()
    {
        return CollectInteriorGroups().Count > 0;
    }

    public static void Begin()
    {
        // Evita reconstruir los mismos pozos por callbacks repetidos.
        created.RemoveAll(pit => pit == null);
        if (created.Count > 0) return;
        List<List<Vector3Int>> groups = CollectInteriorGroups();
        for (int i = 0; i < groups.Count; i++)
        {
            LavaPit pit = LavaPit.Create(groups[i], true);
            if (pit == null) continue;
            created.Add(pit);
            ArrowFx.Burst(LavaTerrain.CellCenter(groups[i][0]), 12,
                new Color(1f, 0.38f, 0.08f), 0.15f, 0.65f, 1.1f);
        }
    }

    public static void Tick(float dt)
    {
        // Los pozos se activan completos en Begin; se conserva esta entrada
        // porque RiftCurse.Tick la invoca mientras la maldición está activa.
    }

    /// <summary>Se apaga todo y los fondos vuelven a su estado visual anterior. `LavaPit` desanota
    /// sus propias celdas al destruirse, así que no queda ninguna celda
    /// marcada como ardiente sin lava encima.</summary>
    public static void End()
    {
        for (int i = 0; i < created.Count; i++)
        {
            if (created[i] != null) Object.Destroy(created[i].gameObject);
        }

        created.Clear();
    }

    // ========================================================= fondo del pozo

    private static List<List<Vector3Int>> CollectInteriorGroups()
    {
        List<List<Vector3Int>> groups = new List<List<Vector3Int>>();

        Tilemap holes = HolesTilemap;
        if (holes == null) return groups;

        HashSet<Vector3Int> remaining = new HashSet<Vector3Int>();
        BoundsInt bounds = holes.cellBounds;
        foreach (Vector3Int cell in bounds.allPositionsWithin)
        {
            if (!holes.HasTile(cell)) continue;
            // CarveHole marca como ceja la fila superior: no hay tile encima
            // y sí hay otro tile del hueco debajo. Esa ceja puede ser escalera.
            if (!holes.HasTile(cell + Vector3Int.up) && holes.HasTile(cell + Vector3Int.down)) continue;
            if (!LavaPit.IsLava(cell)) remaining.Add(cell);
        }

        Vector3Int[] directions = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };
        while (remaining.Count > 0)
        {
            Vector3Int seed = default;
            foreach (Vector3Int cell in remaining) { seed = cell; break; }

            List<Vector3Int> group = new List<Vector3Int>();
            Queue<Vector3Int> open = new Queue<Vector3Int>();
            remaining.Remove(seed);
            open.Enqueue(seed);
            while (open.Count > 0)
            {
                Vector3Int cell = open.Dequeue();
                group.Add(cell);
                for (int i = 0; i < directions.Length; i++)
                {
                    Vector3Int next = cell + directions[i];
                    if (remaining.Remove(next)) open.Enqueue(next);
                }
            }
            groups.Add(group);
        }
        return groups;
    }

    private static Tilemap holesTilemap;

    private static Tilemap HolesTilemap
    {
        get
        {
            // Un Tilemap destruido compara igual a null, que es como se detecta
            // una escena recargada sin guardar ninguna bandera. Mismo truco que
            // usa `GridRails`.
            if (holesTilemap != null) return holesTilemap;

            GameObject obj = GameObject.Find("Tilemap - Holes");
            holesTilemap = obj != null ? obj.GetComponent<Tilemap>() : null;

            return holesTilemap;
        }
    }

}
