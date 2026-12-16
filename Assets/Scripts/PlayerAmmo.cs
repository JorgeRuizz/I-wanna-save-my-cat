using System;
using System.Collections.Generic;
using System.Globalization;

public static class PlayerAmmo
{
    public static int CurrentAmmo = -1;

    // Las especiales no tienen "capacidad máxima" comprable — solo suben por
    // loot, arrancan siempre en 0.
    public static int FireAmmo;
    public static int PoisonAmmo;
    public static int ExplosiveAmmo;
    public static int LightningAmmo;
    public static int IceAmmo;
    public static int PiercingAmmo;
    public static int WindAmmo;
    public static int VortexAmmo;
    public static int LightAmmo;
    public static int WebAmmo;
    public static int MirageAmmo;

    public static ArrowType EquippedType = ArrowType.Normal;

    /// <summary>Orden canónico del selector de flechas. Se guarda como IDs
    /// numéricos separados por comas para que StaticFieldDump lo incluya en
    /// el guardado por ranura sin añadir un segundo formato de persistencia.
    /// Vacío significa el orden original y es compatible con partidas viejas.</summary>
    public static string ArrowOrderIds = string.Empty;

    private static readonly ArrowType[] DefaultArrowOrder =
    {
        ArrowType.Normal, ArrowType.Fuego, ArrowType.Veneno,
        ArrowType.Explosiva, ArrowType.Rayo, ArrowType.Hielo,
        ArrowType.Perforante, ArrowType.Viento, ArrowType.Vortice,
        ArrowType.Luz, ArrowType.Telarana, ArrowType.Espejismo,
    };

    public static ArrowType[] GetArrowOrder()
    {
        List<ArrowType> order = new List<ArrowType>(DefaultArrowOrder.Length);
        HashSet<ArrowType> seen = new HashSet<ArrowType>();

        if (!string.IsNullOrEmpty(ArrowOrderIds))
        {
            string[] ids = ArrowOrderIds.Split(',');
            for (int i = 0; i < ids.Length; i++)
            {
                int value;
                if (!int.TryParse(ids[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out value)) continue;

                ArrowType type = (ArrowType)value;
                if (!Enum.IsDefined(typeof(ArrowType), type) || !seen.Add(type)) continue;
                order.Add(type);
            }
        }

        // Si se agrega un tipo nuevo o una partida vieja trae una lista
        // incompleta, lo anexamos en el orden original sin perder los válidos.
        for (int i = 0; i < DefaultArrowOrder.Length; i++)
        {
            ArrowType type = DefaultArrowOrder[i];
            if (seen.Add(type)) order.Add(type);
        }

        return order.ToArray();
    }

    /// <summary>Mueve una ficha al espacio que ocupa el destino y desplaza
    /// las demás sin cambiar su orden relativo. No toca munición ni equipada.</summary>
    public static bool MoveArrowTypeToPosition(ArrowType moving, ArrowType destination)
    {
        if (moving == destination) return false;

        ArrowType[] order = GetArrowOrder();
        int from = Array.IndexOf(order, moving);
        int destinationIndex = Array.IndexOf(order, destination);
        if (from < 0 || destinationIndex < 0 || from == destinationIndex) return false;

        List<ArrowType> reordered = new List<ArrowType>(order);
        reordered.RemoveAt(from);
        reordered.Insert(destinationIndex, moving);

        return SetArrowOrder(reordered);
    }

    public static bool SetArrowOrder(IList<ArrowType> order)
    {
        if (order == null || order.Count != DefaultArrowOrder.Length) return false;

        HashSet<ArrowType> seen = new HashSet<ArrowType>();
        List<string> ids = new List<string>(order.Count);
        for (int i = 0; i < order.Count; i++)
        {
            ArrowType type = order[i];
            if (!Enum.IsDefined(typeof(ArrowType), type) || !seen.Add(type)) return false;
            ids.Add(((int)type).ToString(CultureInfo.InvariantCulture));
        }

        if (seen.Count != DefaultArrowOrder.Length) return false;
        ArrowOrderIds = string.Join(",", ids.ToArray());
        return true;
    }

    public static void ResetArrowOrder()
    {
        ArrowOrderIds = string.Empty;
    }

    public static int GetAmmo(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return FireAmmo;
            case ArrowType.Veneno: return PoisonAmmo;
            case ArrowType.Explosiva: return ExplosiveAmmo;
            case ArrowType.Rayo: return LightningAmmo;
            case ArrowType.Hielo: return IceAmmo;
            case ArrowType.Perforante: return PiercingAmmo;
            case ArrowType.Viento: return WindAmmo;
            case ArrowType.Vortice: return VortexAmmo;
            case ArrowType.Luz: return LightAmmo;
            case ArrowType.Telarana: return WebAmmo;
            case ArrowType.Espejismo: return MirageAmmo;
            default: return Math.Max(0, CurrentAmmo);
        }
    }

    public static void ResetAll()
    {
        CurrentAmmo = -1;
        FireAmmo = 0;
        PoisonAmmo = 0;
        ExplosiveAmmo = 0;
        LightningAmmo = 0;
        IceAmmo = 0;
        PiercingAmmo = 0;
        WindAmmo = 0;
        VortexAmmo = 0;
        LightAmmo = 0;
        WebAmmo = 0;
        MirageAmmo = 0;
        EquippedType = ArrowType.Normal;
        ResetArrowOrder();
    }
}
