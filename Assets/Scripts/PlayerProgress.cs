public static class PlayerProgress
{
    /// <summary>Si el Iman de Loot esta PRENDIDO ahora mismo. Separado de
    /// `LootMagnetUnlocked` a proposito: uno es "lo tengo" y el otro es "lo
    /// estoy usando". Arranca en true para que nadie pierda nada al
    /// actualizar — ver `LuckyDiceAbility`, que es quien lo apaga con la M.</summary>
    public static bool LootMagnetEnabled = true;

    /// <summary>El orden de ayuda de la coneja, serializado. Vacio = el de
    /// fabrica.
    ///
    /// ====================== POR QUE VIVE ACA Y NO EN `RabbitHelpOrder` ======================
    ///
    /// Para que se guarde solo. `SaveSlots` captura los campos publicos
    /// estaticos de esta clase (`StaticFieldDump.Capture`), asi que un orden
    /// elegido por el jugador sobrevive a guardar y cargar sin agregarle un
    /// campo nuevo a `SaveData` ni una linea a `SaveSlots`. Y `ResetAll` lo
    /// devuelve a vacio con todo lo demas, que es lo correcto: empezar de
    /// nuevo es empezar de nuevo.
    ///
    /// La lista de verdad vive en `RabbitHelpOrder`, que usa esto de
    /// almacen.</summary>
    public static string RabbitHelpOrder = "";

    public static int PlayerHpPurchases;
    public static int EnergyCenterHpPurchases;
    public static int MoveSpeedPurchases;
    public static int DamagePurchases;
    public static int ChargeSpeedPurchases;
    public static int LuckPurchases;
    public static int RespawnSkipPurchases;
    public static int MeleeDamagePurchases;
    public static int MeleeRangePurchases;
    public static int MeleeSpeedPurchases;
    public static int MaxAmmoPurchases;
    public static int CritChancePurchases;
    public static int BoomerangUpgradePurchases;
    public static int MeteorRainUpgradePurchases;
    public static int FlyingAxesUpgradePurchases;
    public static int ThrowingDaggersUpgradePurchases;
    public static int DirectedMeteorsUpgradePurchases;
    public static int BoneThrowUpgradePurchases;
    public static int BoneBurstUpgradePurchases;
    public static int LightningStormUpgradePurchases;
    public static int OrbitalOrbsUpgradePurchases;
    public static int VampireCompanionUpgradePurchases;
    public static int CobraUpgradePurchases;
    public static int WhipUpgradePurchases;

    /// <summary>Mejoras compradas del Ninja del Sol (tope 5). La primera baja
    /// el enfriamiento; de la segunda a la quinta suman una estrella por
    /// ráfaga y siguen bajándolo. Ver `SunNinjaAbility`.</summary>
    public static int SunNinjaUpgradePurchases;

    /// <summary>Niveles de mejora del Escudo (ver `ShieldAbility`). Suben las
    /// dos cosas a la vez: cuánto daño se come y cuánto esquiva.</summary>
    public static int ShieldUpgradePurchases;

    /// <summary>Los 5 niveles de Proyectada (ver `ProjectedBeamAbility`):
    /// cada uno sube el golpe por segundo del rayo y baja su enfriamiento.
    /// Lo que NO cambia con los niveles es cuánto dura, porque eso lo manda
    /// la canción.</summary>
    public static int ProjectedBeamUpgradePurchases;

    /// <summary>Los 5 niveles de la Varita de Curacion (ver
    /// `HealingWandAbility`): cada uno sube el porcentaje curado y baja el
    /// cooldown.</summary>
    public static int HealingWandUpgradePurchases;
    public static int IceBlizzardUpgradePurchases;
    public static int AutoDaggerUpgradePurchases;
    public static int TripleShotUpgradePurchases;
    public static int CrossbowUpgradePurchases;
    public static int ThornsAuraUpgradePurchases;
    public static int DeathTrapsUpgradePurchases;
    public static int FreezeOnHitUpgradePurchases;
    public static int ShadowCloneUpgradePurchases;

    /// <summary>La mejora del Lazo Eléctrico.
    ///
    /// ====================== FALTABA, Y SE VENDIA IGUAL ======================
    ///
    /// `AbilityUpgradeRegistry.HasUpgrade` devuelve true para
    /// `EnergiaEstatica` —no está en su lista de exclusiones— así que la
    /// tienda la ofrece como mejorable. Pero `GetLevel` no tenía ningún
    /// `case` para ella y caía al `default: return 0`, y `SetLevel` tampoco:
    /// el nivel se compraba y no subía nunca.
    ///
    /// Salió a la luz al enganchar el ataque eléctrico del yo-yo, que escala
    /// con la mejora de esta habilidad (ver `EnergyCenterShock`).</summary>
    public static int StaticPullUpgradePurchases;

    public static int PlayerMaxHpBonus;
    public static int EnergyCenterMaxHpBonus;
    public static float MoveSpeedBonus;
    public static float DamageBonus;
    public static float ChargeSpeedBonus;
    public static int CoinDropBonus;
    public static float ArrowChanceBonus;
    public static int MeleeDamageBonus;
    public static float MeleeRangeBonus;
    public static float MeleeSpeedBonus;
    public static int MaxAmmoBonus;

    /// <summary>Probabilidad (0 a 1) de que CUALQUIER ataque del jugador (flecha
    /// normal, especial, daga, boomerang, meteoros, etc.) sea crítico. Empieza en
    /// 0 — sin comprar nada, los críticos no existen todavía. Los rangos del
    /// multiplicador (Crit Multiplier Min/Max) los configura Shop en el Inspector
    /// y no dependen de compras, solo la probabilidad sube por nivel.</summary>
    public static float CritChanceBonus;
    public static float CritMultiplierMin = 1.5f;
    public static float CritMultiplierMax = 2.5f;

    /// <summary>Energía (monedas) que el jugador lleva invertida EN MEJORAS,
    /// acumulada a medida que las compra (ver `Shop.TrySpendOnUpgrade`). No
    /// cuenta consumibles —flechas, barricadas, trampas, revivir una ronda—
    /// porque eso ya se gastó y no está "guardado" en ningún lado.
    ///
    /// Existe para la donación al Centro de Energía dormido del pasillo de
    /// salida (ver `EnergyDonation`): ahí hay que saber cuánta energía tiene
    /// el jugador ACUMULADA en sus mejoras para poder devolvérsela y pasarla
    /// al Centro. Se lleva como un contador y no se recalcula de los precios
    /// a propósito: los costos suben geométricamente y cada tipo tiene su
    /// propia base y su propio crecimiento, así que reconstruir el total a
    /// posteriori sería una suma frágil que se rompería en silencio el día
    /// que alguien toque un precio en el Inspector.</summary>
    public static int EnergyInUpgrades;

    public static int FurthestClearedRound;
    public static int PurchasedCheckpointRound = 1;

    /// <summary>Las rondas vuelven a empezar en cada piso.
    ///
    /// Es lo que separa un piso del siguiente: por mas que hayas llegado a la
    /// ronda 10 abajo, arriba hay que volver a hacerlas todas. Sin esto, el
    /// avance de rondas era global y un piso nuevo arrancaba donde habia
    /// quedado el anterior.
    ///
    /// SE REINICIAN LAS DOS, Y LA SEGUNDA ES LA QUE IMPORTA. `PurchasedCheckpointRound`
    /// es donde arranca el piso; `FurthestClearedRound` es hasta donde te deja
    /// COMPRAR la tienda ("solo podes saltar a una ronda que ya ganaste").
    /// Reiniciando solo la primera, en el piso 2 se podia comprar la ronda 9 de
    /// entrada —porque ya se habia ganado en el piso 1— y el reinicio no servia
    /// de nada.
    ///
    /// Lo que NO se toca es `RespawnSkipPurchases`, que lleva la cuenta de
    /// cuantas veces se compro y encarece la siguiente. Esa cuenta es de la
    /// PARTIDA: si se reiniciara por piso, comprar rondas volveria a costar
    /// barato en cada uno y dejaria de tener freno.</summary>
    public static void ResetRoundProgressForNewLevel()
    {
        FurthestClearedRound = 0;
        PurchasedCheckpointRound = 1;
    }

    /// <summary>Enemigos eliminados en TODA la partida — a diferencia de lo
    /// que era `RunStats.GoblinsKilled` antes, esto NO se resetea al morir
    /// ni al respawnear, solo acá (Empezar de Nuevo). Vive en
    /// `PlayerProgress` y no en `RunStats` justo por eso: es exactamente la
    /// misma semántica de persistencia que `FurthestClearedRound`.</summary>
    public static int EnemiesKilled;

    /// <summary>Cuantas veces murio el jugador en TODA la partida.
    ///
    /// ====================== POR QUE ACA Y NO EN `RunStats` ======================
    ///
    /// Misma razon que `EnemiesKilled`, justo arriba: `RunStats` son los
    /// numeros del intento y se borran al morir, que es exactamente lo
    /// contrario de lo que este contador tiene que hacer. Y este sitio ADEMAS
    /// se guarda solo: `SaveData` vuelca los estaticos de `PlayerProgress`
    /// por reflexion (ver `StaticFieldDump`), asi que un campo nuevo aca
    /// entra al archivo sin tocar el guardado.
    ///
    /// Pedido: "un contador de muertes que vaya sumando por partida y que se
    /// guarde en save (...) en un futuro serviran para sacar rates y
    /// rankings".</summary>
    public static int Deaths;

    /// <summary>Segundos JUGADOS en toda la partida, sumando pisos.
    ///
    /// ====================== QUE CUENTA Y QUE NO ======================
    ///
    /// Tiempo de juego real: lo mismo que mide `LevelTimer`, que corre sobre
    /// `Time.time` y por lo tanto se detiene con el juego. El rato que el
    /// jugador pasa en la Tienda, en el menu o leyendo un dialogo no cuenta,
    /// y es a proposito — lo que el numero dice es cuanto costo pasar el
    /// nivel y sus rondas, no cuanto estuvo el juego abierto.
    ///
    /// ====================== Y NO SE PIERDE ======================
    ///
    /// El cronometro de piso se reinicia al cruzar la puerta; esto no. Se le
    /// suma el tramo corrido al cambiar de piso y al guardar (ver
    /// `LevelTimer.Bank`), y como vive aca entra al archivo con el resto de
    /// `PlayerProgress`.</summary>
    public static float PlayedSeconds;

    public static bool FireArrowUnlocked;
    public static bool PoisonArrowUnlocked;
    public static bool ExplosiveArrowUnlocked;
    public static bool LightningArrowUnlocked;
    public static bool IceArrowUnlocked;
    public static bool PiercingArrowUnlocked;
    public static bool WindArrowUnlocked;
    public static bool VortexArrowUnlocked;
    public static bool LightArrowUnlocked;
    public static bool WebArrowUnlocked;
    public static bool MirageArrowUnlocked;

    public static bool AutoDaggerUnlocked;
    public static bool BoomerangUnlocked;
    public static bool MeteorRainUnlocked;
    public static bool DirectedMeteorsUnlocked;
    public static bool FlyingAxesUnlocked;
    public static bool ThrowingDaggersUnlocked;
    public static bool TripleShotUnlocked;
    public static bool CrossbowUnlocked;
    public static bool IceBlizzardUnlocked;
    public static bool DashUnlocked;
    public static bool BoneThrowUnlocked;
    public static bool BoneBurstUnlocked;
    public static bool LightningStormUnlocked;
    public static bool ThornsAuraUnlocked;
    public static bool OrbitalOrbsUnlocked;
    public static bool VampireCompanionUnlocked;
    public static bool CobraUnlocked;
    public static bool WhipUnlocked;

    /// <summary>Si el Ninja del Sol está disponible. Lo prende el primer
    /// pickup, y también el modo gatito mientras presta la habilidad (ver
    /// `AbilityPickup.SetUnlocked`).</summary>
    public static bool SunNinjaUnlocked;

    /// <summary>Habilidad "Escudo" (ver `ShieldAbility`). Pasiva defensiva,
    /// con mejora propia de 5 niveles.</summary>
    public static bool ShieldUnlocked;

    /// <summary>Habilidad "Proyectada" (ver `ProjectedBeamAbility`). Activa,
    /// con tecla y un enfriamiento muy alto.</summary>
    public static bool ProjectedBeamUnlocked;

    /// <summary>Habilidad "Varita de Curacion" (ver `HealingWandAbility`).
    /// Activa, con tecla y cooldown, y CON mejora propia de 5 niveles.</summary>
    public static bool HealingWandUnlocked;
    public static bool LootMagnetUnlocked;
    public static bool DeathTrapsUnlocked;
    public static bool TridentUnlocked;
    public static bool FreezeOnHitUnlocked;

    /// <summary>Habilidad "Desvío" (ver `DeflectAbility`). Sin niveles: es un
    /// desbloqueo y nada más.</summary>
    public static bool DeflectUnlocked;

    /// <summary>Habilidad "Cetro Persuasivo" (ver `ScepterAbility`). Sin
    /// niveles.</summary>
    public static bool ScepterUnlocked;
    public static bool StaticPullUnlocked;

    /// <summary>Si ya se explico que mide la barra morada de tension.
    ///
    /// SE EXPLICA UNA SOLA VEZ POR PARTIDA, la primera vez que la barra
    /// aparece en pantalla — o sea la primera vez que el jugador se suelta
    /// del Centro y la tension empieza a subir. Asi la explicacion llega con
    /// la barra a la vista y con su causa recien hecha.
    ///
    /// Va aca y no en `TutorialProgress` porque no es del tutorial: el
    /// primer enlace puede pasar bastante despues, y una partida importada
    /// sin esta bandera tiene que recibir la explicacion igual.</summary>
    public static bool LassoTensionExplained;
    public static bool ShadowCloneUnlocked;

    /// <summary>Si el jugador TIENE la Daga Doble.</summary>
    public static bool DoubleDaggerUnlocked;

    /// <summary>Y si la tiene PRENDIDA. Son dos cosas distintas, igual que
    /// con el Imán y el Renacer: una es "la tengo" y la otra "la estoy
    /// usando".
    ///
    /// Arranca prendida: quien la encontró no tiene por qué ir a buscarla a un
    /// panel para que le sirva la primera vez.</summary>
    public static bool DoubleDaggerEnabled = true;

    /// <summary>Si el jugador TIENE el renacer automático.</summary>
    public static bool AutoRespawnUnlocked;

    /// <summary>Y si lo tiene PRENDIDO. Son dos cosas distintas, igual que
    /// `LootMagnetEnabled` contra `LootMagnetUnlocked`: una es "lo tengo" y
    /// la otra "lo estoy usando".
    ///
    /// Arranca prendido: quien se lo ganó no tiene por qué ir a buscarlo a
    /// un panel para que le sirva la primera vez.</summary>
    public static bool AutoRespawnEnabled = true;

    /// <summary>Si el Gato ya le presto su coneja al jugador.
    ///
    /// ====================== LA MASCOTA ES DE LA PARTIDA, NO DEL PISO ======================
    ///
    /// Se prende al final del tutorial y desde ahi la coneja aparece en
    /// TODOS los pisos, que es textualmente lo que el Gato promete al
    /// despedirse ("aquí y en todos los pisos que sigan"). Sin una bandera
    /// de partida, la coneja moria con la escena del tutorial y la frase
    /// quedaba siendo mentira a partir del piso 2.
    ///
    /// Vive aca y no en `TutorialProgress` por la misma razon que
    /// `LassoTensionExplained`: no describe el tutorial, describe lo que el
    /// jugador TIENE. Una partida importada sin la bandera simplemente no
    /// tiene coneja hasta que la gane.</summary>
    public static bool RabbitGuideUnlocked;
    public static bool RabbitRebuyAvailable;
    public static bool InsecticidePlaced;
    public static int InsecticideFloorSeed;
    public static int InsecticideLevel;
    public static float InsecticideChargePercent;
    public static float InsecticideSecondsUntilDrain;
    public static bool InsecticideBatteryInitialized;
    public static float InsecticideWorldX;
    public static float InsecticideWorldY;

    public static void ResetAll()
    {
        PlayerHpPurchases = 0;
        EnergyCenterHpPurchases = 0;
        MoveSpeedPurchases = 0;
        DamagePurchases = 0;
        ChargeSpeedPurchases = 0;
        LuckPurchases = 0;
        RespawnSkipPurchases = 0;
        MeleeDamagePurchases = 0;
        MeleeRangePurchases = 0;
        MeleeSpeedPurchases = 0;
        MaxAmmoPurchases = 0;
        CritChancePurchases = 0;
        StaticPullUpgradePurchases = 0;
        BoomerangUpgradePurchases = 0;
        MeteorRainUpgradePurchases = 0;
        FlyingAxesUpgradePurchases = 0;
        ThrowingDaggersUpgradePurchases = 0;
        DirectedMeteorsUpgradePurchases = 0;
        BoneThrowUpgradePurchases = 0;
        BoneBurstUpgradePurchases = 0;
        LightningStormUpgradePurchases = 0;
        OrbitalOrbsUpgradePurchases = 0;
        VampireCompanionUpgradePurchases = 0;
        CobraUpgradePurchases = 0;
        HealingWandUpgradePurchases = 0;
        IceBlizzardUpgradePurchases = 0;
        AutoDaggerUpgradePurchases = 0;
        TripleShotUpgradePurchases = 0;
        CrossbowUpgradePurchases = 0;
        ThornsAuraUpgradePurchases = 0;
        DeathTrapsUpgradePurchases = 0;
        FreezeOnHitUpgradePurchases = 0;
        ShadowCloneUpgradePurchases = 0;
        ShieldUpgradePurchases = 0;
        ProjectedBeamUpgradePurchases = 0;

        // Y LA TERCERA QUE SE OLVIDABA. Ver el comentario "DOS QUE SE
        // OLVIDABAN" más abajo: ahí se arreglaron los dos FLAGS que
        // sobrevivían a empezar de nuevo, pero los NIVELES del Látigo se
        // quedaron afuera de esta lista. O sea que el Látigo volvía
        // bloqueado, como corresponde, y al reconseguirlo aparecía con las
        // mejoras de la partida anterior ya puestas.
        WhipUpgradePurchases = 0;
        SunNinjaUpgradePurchases = 0;

        PlayerMaxHpBonus = 0;
        EnergyCenterMaxHpBonus = 0;
        MoveSpeedBonus = 0f;
        DamageBonus = 0f;
        ChargeSpeedBonus = 0f;
        CoinDropBonus = 0;
        ArrowChanceBonus = 0f;
        RabbitHelpOrder = "";
        MeleeDamageBonus = 0;
        MeleeRangeBonus = 0f;
        MeleeSpeedBonus = 0f;
        MaxAmmoBonus = 0;
        CritChanceBonus = 0f;

        EnergyInUpgrades = 0;
        FurthestClearedRound = 0;
        PurchasedCheckpointRound = 1;
        EnemiesKilled = 0;
        Deaths = 0;
        PlayedSeconds = 0f;

        FireArrowUnlocked = false;
        PoisonArrowUnlocked = false;
        ExplosiveArrowUnlocked = false;
        LightningArrowUnlocked = false;
        IceArrowUnlocked = false;
        PiercingArrowUnlocked = false;
        WindArrowUnlocked = false;
        VortexArrowUnlocked = false;
        LightArrowUnlocked = false;
        WebArrowUnlocked = false;
        MirageArrowUnlocked = false;

        AutoDaggerUnlocked = false;
        BoomerangUnlocked = false;
        MeteorRainUnlocked = false;
        DirectedMeteorsUnlocked = false;
        FlyingAxesUnlocked = false;
        ThrowingDaggersUnlocked = false;
        TripleShotUnlocked = false;
        CrossbowUnlocked = false;
        IceBlizzardUnlocked = false;
        DashUnlocked = false;
        BoneThrowUnlocked = false;
        BoneBurstUnlocked = false;
        LightningStormUnlocked = false;
        ThornsAuraUnlocked = false;
        OrbitalOrbsUnlocked = false;
        VampireCompanionUnlocked = false;
        CobraUnlocked = false;
        HealingWandUnlocked = false;
        LootMagnetUnlocked = false;
        DeathTrapsUnlocked = false;
        TridentUnlocked = false;
        FreezeOnHitUnlocked = false;
        DeflectUnlocked = false;
        ScepterUnlocked = false;
        // EL LAZO ELECTRICO VIENE PUESTO. Es la habilidad con la que se
        // maneja el Centro —atraerlo y lanzarlo de un dagazo— y el juego te
        // pide mover el Centro desde el primer nivel; tenerla que ganar
        // primero dejaba ese rato inicial sin la herramienta basica. El
        // tutorial la sigue "entregando" (`StaticPullAbility.GrantFromTutorial`)
        // para los guardados viejos que la tengan bloqueada.
        StaticPullUnlocked = true;
        LassoTensionExplained = false;
        ShadowCloneUnlocked = false;
        AutoRespawnUnlocked = false;
        AutoRespawnEnabled = true;
        DoubleDaggerUnlocked = false;
        DoubleDaggerEnabled = true;

        // ====================== DOS QUE SE OLVIDABAN ======================
        //
        // `WhipUnlocked` y `StaticPullUnlocked` eran las UNICAS dos de las
        // treinta y nueve que no se limpiaban. Y los estaticos sobreviven a
        // la recarga de escena, asi que una vez conseguidas quedaban puestas
        // para siempre: empezar de nuevo arrancaba con el Latigo y con el
        // Lazo ya desbloqueados.
        //
        // Era el defecto reportado como "el latigo viene por defecto". No
        // venia por defecto: venia de la partida anterior.
        WhipUnlocked = false;
        SunNinjaUnlocked = false;
        ShieldUnlocked = false;
        ProjectedBeamUnlocked = false;
        StaticPullUnlocked = false;
        RabbitGuideUnlocked = false;
        RabbitRebuyAvailable = false;
        InsecticidePlaced = false;
        InsecticideFloorSeed = 0;
        InsecticideLevel = 0;
        InsecticideChargePercent = 0f;
        InsecticideSecondsUntilDrain = 0f;
        InsecticideBatteryInitialized = false;
        InsecticideWorldX = 0f;
        InsecticideWorldY = 0f;
    }
}
