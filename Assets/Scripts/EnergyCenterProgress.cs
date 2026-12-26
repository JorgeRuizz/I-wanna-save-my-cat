/// <summary>
/// Atajo a las defensas del Centro DEL JUGADOR.
///
/// ====================== YA NO GUARDA NADA ======================
///
/// Esto era un montón de estáticos con las doce banderas adentro, y una nota
/// que decía que estaba bien "porque hoy solo hay un Centro por nivel". Dejó
/// de ser cierto: con dos Centros a la vez, comprarle una defensa a uno se la
/// regalaba al otro.
///
/// Ahora las banderas viven en `EnergyCenterUpgrades`, una copia por Centro.
/// Esta clase se queda como ATAJO: las propiedades leen y escriben la ranura
/// 0, que es el Centro del jugador.
///
/// ====================== Y EL ATAJO NO SOBRA ======================
///
/// Hay dos clases de lugares que preguntan por estas banderas:
///
/// - LOS QUE TIENEN UN CENTRO EN LA MANO —cada defensa, que es un componente
///   del propio Centro— y ésos ya no pasan por acá: leen el suyo.
/// - LOS QUE NO LO TIENEN: la lista de habilidades de la Tienda, el HUD, el
///   guardado. Preguntan "¿el jugador tiene esto?" sin ningún Centro
///   concreto, y para ellos la respuesta correcta sigue siendo la del Centro
///   propio.
///
/// Los segundos entran por acá, y por eso el atajo existe en vez de obligar a
/// cada uno a buscarse un Centro y elegir mal.
///
/// SI NO HAY CENTRO TODAVIA, leer devuelve false y escribir se GUARDA para
/// cuando aparezca (ver `EnergyCenterUpgrades.Save`). Hace falta: al cargar
/// una partida, los estáticos se restauran antes de que el generador cree
/// nada.
/// </summary>
public static class EnergyCenterProgress
{
    private static bool Get(int index)
    {
        EnergyCenterUpgrades player = EnergyCenterUpgrades.Player;
        if (player != null) return player.Export()[index];

        bool[] saved = EnergyCenterUpgrades.Load(EnergyCenterUpgrades.PlayerSlot);

        return saved != null && index < saved.Length && saved[index];
    }

    private static void Set(int index, bool value)
    {
        EnergyCenterUpgrades player = EnergyCenterUpgrades.Player;

        bool[] values = player != null
            ? player.Export()
            : (EnergyCenterUpgrades.Load(EnergyCenterUpgrades.PlayerSlot)
                ?? new bool[EnergyCenterUpgrades.Count]);

        if (index >= values.Length) return;

        values[index] = value;

        if (player != null) player.Import(values);
        else EnergyCenterUpgrades.Save(EnergyCenterUpgrades.PlayerSlot, values);
    }

    // El orden es el de `EnergyCenterUpgrades.Export`.

    public static bool AutoDaggerUnlocked
    {
        get { return Get(0); }
        set { Set(0, value); }
    }

    public static bool VampireGuardUnlocked
    {
        get { return Get(1); }
        set { Set(1, value); }
    }

    public static bool ThornsBarrierUnlocked
    {
        get { return Get(2); }
        set { Set(2, value); }
    }

    public static bool FreezeBurstUnlocked
    {
        get { return Get(3); }
        set { Set(3, value); }
    }

    public static bool ElectricBurstUnlocked
    {
        get { return Get(4); }
        set { Set(4, value); }
    }

    public static bool SlowFieldUnlocked
    {
        get { return Get(5); }
        set { Set(5, value); }
    }

    /// <summary>Ver `EnergyCenterDodge` — el Centro se aparta solo de un saque
    /// cuando lo estan moliendo a golpes.</summary>
    public static bool DodgeUnlocked
    {
        get { return Get(6); }
        set { Set(6, value); }
    }

    /// <summary>Ver `EnergyCenterEffects.RollsOnTheFloor` — el Centro deja de
    /// rodar por el piso y vuelve a flotar.
    ///
    /// ES LA UNICA DE LA LISTA QUE NO ES UN ATAQUE. Las otras le agregan una
    /// defensa; esta le cambia como se MUEVE, que es lo que el jugador tiene
    /// entre manos todo el nivel. Flotar era el comportamiento de fabrica y
    /// ahora hay que comprarlo: un Centro que rueda se cae a los pozos, y
    /// esta es la forma de dejar de preocuparse por eso.</summary>
    public static bool LevitationUnlocked
    {
        get { return Get(7); }
        set { Set(7, value); }
    }

    /// <summary>Ver `EnergyCenterCamouflage` — el Centro se hace pasar por
    /// enemigo y los goblins dejan de atacarlo.
    ///
    /// ES LA MAS CARA DE LA LISTA (100) y tiene que serlo: las otras le dan al
    /// Centro una forma de pelear, esta hace que la pelea no ocurra.</summary>
    public static bool CamouflageUnlocked
    {
        get { return Get(8); }
        set { Set(8, value); }
    }

    /// <summary>"Eclipse Lunar" (ver `EnergyCenterEclipse`): la gravedad del
    /// Centro lunar arrastra y aturde. Comprable desde que existe, pero solo
    /// trabaja en el piso de la Luna en adelante.</summary>
    public static bool EclipseUnlocked
    {
        get { return Get(9); }
        set { Set(9, value); }
    }

    /// <summary>"Eco Lunar" (ver `EnergyCenterEcho`): el Centro repite un
    /// golpe tuyo cada tanto, mas debil. Comprable desde que existe, pero solo
    /// trabaja en el piso de la Luna en adelante.</summary>
    public static bool EchoUnlocked
    {
        get { return Get(10); }
        set { Set(10, value); }
    }

    // `YoYoUnlocked` se fue: el YoYo se fusiono con Energia Estatica en el
    // Lazo Electrico, que vive en `PlayerProgress.StaticPullUnlocked` porque
    // es una habilidad del jugador y no una defensa comprable del Centro.

    /// <summary>Borra lo comprado de TODOS los Centros, no solo del jugador:
    /// "Empezar de Nuevo" empieza de nuevo para todos.</summary>
    public static void ResetAll()
    {
        EnergyCenterUpgrades.ResetAll();
    }
}
