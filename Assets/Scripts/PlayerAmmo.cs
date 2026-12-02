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

    public static ArrowType EquippedType = ArrowType.Normal;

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
        EquippedType = ArrowType.Normal;
    }
}
