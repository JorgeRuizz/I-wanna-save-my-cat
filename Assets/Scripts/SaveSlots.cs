using System.Collections.Generic;
using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Los slots de guardado: leer, escribir, borrar, y espiar sin cargar.
///
/// EN ARCHIVOS Y NO EN `PlayerPrefs`. `PlayerPrefs` existe para preferencias —
/// el volumen, la última dificultad elegida— y en Windows termina metido en el
/// registro, donde el jugador no lo puede ver, copiar ni respaldar. Una partida
/// guardada es del jugador: tiene que poder llevársela, hacerle una copia antes
/// de probar algo, o borrarla a mano si algo sale mal. Un archivo en
/// `persistentDataPath` hace las tres cosas gratis.
///
/// TRES SLOTS, y el número no es casual: con uno solo, guardar es sobrescribir
/// y el jugador no puede probar nada sin arriesgar lo que tiene. Con tres puede
/// tener su partida en serio, una para experimentar y una de respaldo, que es
/// lo que la gente hace igual.
///
/// ESCRITURA ATÓMICA. Se escribe a un archivo temporal y recién después se
/// reemplaza el bueno. Si el juego se cierra en el peor momento posible —justo
/// mientras guarda— lo que se rompe es el temporal, y el guardado anterior
/// sigue entero. Sin esto, cerrar el juego en ese instante deja un archivo a
/// medias, que es lo mismo que haber perdido la partida.
/// </summary>
public static class SaveSlots
{
    /// <summary>Cuantas ranuras se muestran siempre, aunque esten todas
    /// vacias. Son las tres de toda la vida.</summary>
    public const int DefaultSlots = 3;

    /// <summary>EL TOPE REAL, Y NO ES UNA DECISION DE DISENIO SINO UN FRENO.
    ///
    /// Antes aca habia una constante de valor 3, y ESA era la causa: el numero
    /// no estaba solo en la pantalla de seleccion, estaba metido en `Save`, en
    /// `Peek`, en `Delete`, en el recorte de `SetActiveSlot` y en
    /// `FirstFreeSlot`. O sea que la cuarta ranura no "fallaba al crearse": no
    /// habia forma de crearla, porque cinco funciones distintas la rechazaban.
    ///
    /// Y de ahi salia el segundo sintoma, que parecia otro bug y era el mismo:
    /// con las tres ocupadas, "PARTIDA NUEVA" dejaba la ranura activa en -1 y
    /// el guardado automatico pedia la primera libre, que ya no existia. El
    /// guardado se iba sin escribir nada y la partida nueva se jugaba entera
    /// sin guardarse en ningun lado, en silencio.
    ///
    /// 32 no es el numero de ranuras que el jugador va a usar: es el techo a
    /// partir del cual algo evidentemente anda mal (un bucle creando ranuras).
    /// Que exista un techo cuesta nada; que el techo fuera 3 costaba la
    /// funcion entera.</summary>
    public const int MaxSlots = 32;

    /// <summary>Cuantas ranuras hay que dibujar: las tres de siempre, o mas si
    /// el jugador creo mas. Se calcula mirando los archivos, que son la unica
    /// fuente de verdad — no hay un contador aparte que se pueda desincronizar
    /// de lo que hay en el disco.</summary>
    public static int Count
    {
        get
        {
            int highest = -1;

            // `File.Exists` y no `PeekRaw`: para CONTAR ranuras alcanza con
            // saber si el archivo esta, no hace falta leerlo ni parsearlo.
            // Leyendolos, esta propiedad abria y deserializaba hasta 32
            // archivos JSON — y como se la llamaba desde la condicion de un
            // `for`, eso pasaba una vez POR FILA dibujada. Cuatro ranuras eran
            // 128 lecturas de disco para dibujar un menu.
            for (int i = 0; i < MaxSlots; i++)
            {
                if (HasFile(i)) highest = i;
            }

            return Mathf.Max(DefaultSlots, highest + 1);
        }
    }

    /// <summary>El slot en el que está jugando ahora mismo, o -1 si la partida
    /// no salió de ningún slot (empezada sin elegir, o el tutorial).</summary>
    public static int ActiveSlot { get; private set; } = -1;

    public static void SetActiveSlot(int slot)
    {
        ActiveSlot = Mathf.Clamp(slot, -1, MaxSlots - 1);
    }

    private static string FolderPath => Path.Combine(Application.persistentDataPath, "partidas");

    /// <summary>Si la ranura tiene archivo, sin abrirlo. Lo unico que hace
    /// falta para contar.</summary>
    private static bool HasFile(int slot)
    {
        if (slot < 0 || slot >= MaxSlots) return false;

        try
        {
            return File.Exists(PathFor(slot));
        }
        catch
        {
            return false;
        }
    }

    private static string PathFor(int slot) => Path.Combine(FolderPath, $"slot{slot}.json");

    // ================================================================ guardar

    /// <summary>Guarda la partida en curso en un slot. Devuelve false si no se
    /// pudo escribir (disco lleno, permisos) — y en ese caso el guardado
    /// anterior queda intacto, ver la nota de escritura atómica arriba.</summary>
    public static bool Save(int slot)
    {
        if (slot < 0 || slot >= MaxSlots) return false;

        SaveData data = Capture();

        // EL NOMBRE SOBREVIVE AL GUARDADO. `Capture()` arma el estado del juego
        // y no sabe nada de como se llama la ranura, asi que sin esta linea el
        // primer autoguardado le borraba el nombre al jugador. Es el caso
        // clasico de "se corrompio la persistencia": no se rompe el archivo, se
        // pierde un campo.
        SaveData previous = PeekRaw(slot);
        if (previous != null) data.slotName = previous.slotName;

        if (!WriteRaw(slot, data)) return false;

        ActiveSlot = slot;
        return true;
    }

    /// <summary>Guarda en el slot activo. La usan los guardados automáticos,
    /// que no tienen por qué saber en cuál están.
    ///
    /// SI NO HAY SLOT ACTIVO, SE TOMA EL PRIMERO LIBRE. Sin esto el sistema
    /// tenía un agujero que lo volvía inútil justo cuando más importa: la
    /// primera partida de todas. No hay nada guardado, así que la pantalla de
    /// selección no aparece (bien: tres ranuras vacías no son una eleccion);
    /// entonces no hay slot activo; entonces el guardado automático no hace
    /// nada — y el jugador juega una partida entera que no se guarda en ningún
    /// lado y la descubre recién al volver.
    ///
    /// Tomar la primera libre resuelve eso sin pedirle nada: la partida empieza
    /// a guardarse sola, y la próxima vez que abra el juego la va a encontrar
    /// ahí esperándolo.
    ///
    /// Si las tres están ocupadas NO se pisa ninguna. Borrar la partida de
    /// alguien sin que lo haya pedido es peor que no guardar: ahí el jugador
    /// tiene que elegir a mano desde la pantalla de partidas, que es
    /// exactamente la decisión que le corresponde a él.</summary>
    public static void AutoSave()
    {
        if (ActiveSlot < 0) ActiveSlot = FirstFreeSlot();
        if (ActiveSlot < 0) return;

        Save(ActiveSlot);
    }

    /// <summary>La primera ranura SIN ARCHIVO. Distinta de `FirstFreeSlot`, y
    /// la diferencia importa:
    ///
    /// - `FirstFreeSlot` busca la primera sin PARTIDA CARGABLE, y la usa el
    ///   guardado automatico: una ranura reservada y todavia sin jugar es
    ///   justo donde tiene que caer lo que el jugador este jugando.
    /// - Esta busca la primera sin NADA, y la usa "PARTIDA NUEVA": sin la
    ///   distincion, apretar el boton dos veces seguidas devolvia la misma
    ///   ranura —porque la recien reservada sigue sin partida adentro— y la
    ///   segunda pisaba el nombre de la primera.</summary>
    private static int FirstUnusedSlot()
    {
        for (int i = 0; i < MaxSlots; i++)
        {
            if (PeekRaw(i) == null) return i;
        }

        return -1;
    }

    private static int FirstFreeSlot()
    {
        for (int i = 0; i < MaxSlots; i++)
        {
            if (Peek(i) == null) return i;
        }

        return -1;
    }

    // ================================================================= leer

    /// <summary>Lee un slot SIN aplicarlo — para dibujar su tarjeta en la
    /// pantalla de selección. Devuelve null si el slot está vacío.</summary>
    public static SaveData Peek(int slot)
    {
        if (slot < 0 || slot >= MaxSlots) return null;

        try
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) return null;

            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));

            return data != null && !data.IsEmpty ? data : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"No se pudo leer el slot {slot}: {e.Message}");
            return null;
        }
    }

    /// <summary>Lee el archivo de una ranura TAL CUAL, aunque no tenga una
    /// partida adentro.
    ///
    /// LA DIFERENCIA CON `Peek` ES EL NOMBRE. Una ranura puede estar vacia y
    /// tener nombre: el jugador la bautiza antes de jugarla, que es justo el
    /// flujo de "PARTIDA NUEVA". `Peek` sigue significando "hay una partida que
    /// se puede cargar" y devuelve null en ese caso; esta devuelve lo que haya
    /// en el disco, que es lo que necesita quien quiera pintar el nombre.</summary>
    public static SaveData PeekRaw(int slot)
    {
        if (slot < 0 || slot >= MaxSlots) return null;

        try
        {
            string path = PathFor(slot);
            if (!File.Exists(path)) return null;

            return JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
        }
        catch (Exception e)
        {
            Debug.LogWarning($"No se pudo leer el slot {slot}: {e.Message}");
            return null;
        }
    }

    /// <summary>El nombre a mostrar: el que puso el jugador, o "Ranura N".
    ///
    /// EL DEFECTO NO SE GRABA. Una ranura sin tocar tiene el campo vacio en el
    /// disco y el "Ranura 4" se arma al dibujarla. Grabarlo seria convertir en
    /// decision del jugador algo que el jugador no decidio — y ademas haria
    /// imposible distinguir "no le puso nombre" de "le puso justo ese".</summary>
    public static string NameOf(int slot)
    {
        SaveData data = PeekRaw(slot);

        if (data != null && !string.IsNullOrEmpty(data.slotName)) return data.slotName;

        return "Ranura " + (slot + 1);
    }

    /// <summary>Le cambia el nombre a una ranura SIN TOCAR NADA MAS.
    ///
    /// Se lee el archivo entero, se le cambia un campo y se vuelve a escribir
    /// con la misma escritura atomica que un guardado normal. Nunca se arma un
    /// `SaveData` nuevo: eso borraria la partida de adentro, que es
    /// precisamente lo que "sin corromper la persistencia" quiere decir.
    ///
    /// Y FUNCIONA EN UNA RANURA VACIA: si no hay archivo se crea uno que solo
    /// lleva el nombre. Esa ranura sigue sin ser cargable (`Peek` la ve vacia
    /// porque `savedAtUtc` esta en blanco), pero ya tiene identidad.</summary>
    public static bool Rename(int slot, string newName)
    {
        if (slot < 0 || slot >= MaxSlots) return false;

        SaveData data = PeekRaw(slot) ?? new SaveData();
        data.slotName = (newName ?? string.Empty).Trim();

        return WriteRaw(slot, data);
    }

    /// <summary>Crea la proxima ranura libre y la devuelve. Es lo que usa
    /// "PARTIDA NUEVA": reservar el lugar AHORA —escribiendo el archivo con su
    /// nombre— en vez de dejar la ranura activa en -1 y confiar en que el
    /// guardado automatico encuentre hueco despues. Confiar en eso era
    /// exactamente el bug de la partida que no se guardaba.</summary>
    public static int CreateSlot()
    {
        int slot = FirstUnusedSlot();
        if (slot < 0) return -1;

        Rename(slot, "Ranura " + (slot + 1));
        SetActiveSlot(slot);

        return slot;
    }

    /// <summary>La escritura atomica, compartida por el guardado y el
    /// renombrado. Estaba duplicada adentro de `Save`; sacarla aca es lo que
    /// hace que renombrar sea igual de seguro que guardar.</summary>
    private static bool WriteRaw(int slot, SaveData data)
    {
        try
        {
            Directory.CreateDirectory(FolderPath);

            string json = JsonUtility.ToJson(data, true);

            string finalPath = PathFor(slot);
            string tempPath = finalPath + ".tmp";

            File.WriteAllText(tempPath, json);

            if (File.Exists(finalPath)) File.Delete(finalPath);
            File.Move(tempPath, finalPath);

            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"No se pudo escribir el slot {slot}: {e.Message}");
            return false;
        }
    }

    /// <summary>Las defensas de cada Centro, una fila por ranura.
    ///
    /// SE LEEN DE LO GUARDADO Y NO DE LOS CENTROS VIVOS. Un Centro destruido
    /// deja lo suyo esperando en `EnergyCenterUpgrades`, y guardar justo
    /// despues de que muera uno no tiene por que perderle las compras.</summary>
    private static List<SaveData.EnergyCenterUpgradeRow> CaptureCenterUpgrades()
    {
        List<SaveData.EnergyCenterUpgradeRow> rows =
            new List<SaveData.EnergyCenterUpgradeRow>();

        // Primero se vuelca lo que cada Centro vivo tiene ahora mismo al
        // almacen, para que las dos fuentes digan lo mismo.
        EnergyCenterUpgrades[] alive =
            UnityEngine.Object.FindObjectsOfType<EnergyCenterUpgrades>();

        for (int i = 0; i < alive.Length; i++)
        {
            if (alive[i] == null) continue;

            EnergyCenterUpgrades.Save(alive[i].Slot, alive[i].Export());
        }

        for (int slot = 0; slot < EnergyCenterUpgrades.SavedSlotCount; slot++)
        {
            rows.Add(new SaveData.EnergyCenterUpgradeRow
            {
                unlocked = EnergyCenterUpgrades.Load(slot),
            });
        }

        return rows;
    }

    /// <summary>Devuelve las defensas a sus Centros.
    ///
    /// ====================== Y MIGRA LAS PARTIDAS VIEJAS ======================
    ///
    /// Antes esto era un volcado de estáticos globales. Una partida guardada
    /// con ese formato no tiene filas, pero sí tiene el volcado viejo: se
    /// restaura con él —lo que escribe en la ranura del jugador a traves de
    /// la fachada `EnergyCenterProgress`— y a partir de ahi la partida sigue
    /// en el formato nuevo.
    ///
    /// Sin esto, cargar una partida anterior al cambio dejaria al Centro sin
    /// ninguna de las defensas compradas.</summary>
    private static void RestoreCenterUpgrades(SaveData data)
    {
        if (data.energyCenterUpgrades != null && data.energyCenterUpgrades.Count > 0)
        {
            for (int slot = 0; slot < data.energyCenterUpgrades.Count; slot++)
            {
                SaveData.EnergyCenterUpgradeRow row = data.energyCenterUpgrades[slot];
                if (row == null) continue;

                EnergyCenterUpgrades.Save(slot, row.unlocked);

                EnergyCenterUpgrades live = EnergyCenterUpgrades.Of(slot);
                if (live != null) live.Import(row.unlocked);
            }

            return;
        }

        // Formato viejo: global. Va entero a la ranura del jugador.
        data.energyCenterProgress.Restore(typeof(EnergyCenterProgress));
    }

    public static bool Load(int slot)
    {
        SaveData data = Peek(slot);
        if (data == null) return false;

        Restore(data);
        ActiveSlot = slot;

        return true;
    }

    public static void Delete(int slot)
    {
        if (slot < 0 || slot >= MaxSlots) return;

        try
        {
            string path = PathFor(slot);
            if (File.Exists(path)) File.Delete(path);

            if (ActiveSlot == slot) ActiveSlot = -1;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"No se pudo borrar el slot {slot}: {e.Message}");
        }
    }

    // ============================================================== capturar

    private static SaveData Capture()
    {
        // ====================== EL TIEMPO JUGADO ENTRA AL ARCHIVO ======================
        //
        // El total vive en `PlayerProgress` y se vuelca con el resto, pero
        // el tramo que corre AHORA todavia no esta ahi: sin este deposito,
        // guardar a mitad de un piso escribiria el total de la ultima vez
        // que se cambio de nivel y se perderia todo lo jugado desde
        // entonces.
        LevelTimer.Bank();

        SaveData data = new SaveData
        {
            savedAtUtc = DateTime.UtcNow.ToString("o"),

            difficulty = (int)GameDifficulty.Current,
            difficultyChosen = GameDifficulty.HasChosen,
            movementMode = (int)GridMovementMode.Current,
            movementModeChosen = GridMovementMode.HasChosen,
            floorsCleared = ChakraProgress.FurthestLevelCleared,
            totalFloors = TowerSpriteFactory.FloorCount,
            coins = Currency.Amount,
            tutorialDone = TutorialProgress.Done,
            allyGoblinRescued = TutorialProgress.AllyGoblinRescued,

            // EL RESPALDO DE LA MALDICION GANA, SI LO HAY. La maldicion
            // "OLVIDASTE LO QUE SABIAS" pone todas las mejoras en cero
            // durante quince segundos (ver `RiftCurse.SuppressStats`).
            // Guardar la partida en esos quince segundos habria grabado los
            // ceros, y al cargar no habria nada que restaurar: el jugador
            // perdia TODO lo comprado, de verdad y para siempre. Es el unico
            // dano permanente que una maldicion podria hacer, y se tapa aca.
            //
            // Y LO MISMO POR ARRIBA, que faltaba. El "modo gatito" presta
            // habilidades y mejoras un rato (ver `LuckyCatBuff`): guardar en
            // ese rato grababa los poderes prestados como propios, y la foto
            // para devolverlos vive en memoria — o sea que cerrar el juego
            // con el gato activo te dejaba los superpoderes para siempre.
            // `CleanProgressForSave` entrega los numeros de verdad sin
            // cambiarle nada al jugador.
            playerProgress = RiftCurse.StatsBackupForSave
                             ?? LuckyCatBuff.CleanProgressForSave(),
            playerAmmo = StaticFieldDump.Capture(typeof(PlayerAmmo)),
            energyCenterUpgrades = CaptureCenterUpgrades(),
            chakraProgress = StaticFieldDump.Capture(typeof(ChakraProgress)),
            centerLore = StaticFieldDump.Capture(typeof(CenterLoreProgress)),
            abilityBooks = StaticFieldDump.Capture(typeof(AbilityBookProgress)),
            electrifyingTrapProgress = StaticFieldDump.Capture(typeof(ElectrifyingTrapProgress)),
            eggHunt = StaticFieldDump.Capture(typeof(EggHuntProgress)),

            seed = ProceduralLevelSeed.Seed,
            hasSeed = ProceduralLevelSeed.HasSeed,
            wallClimbStep = WallClimbProgress.ExportStep(),

            // El banco del Centro: el saldo y el porcentaje son del jugador y
            // tienen que sobrevivir a cerrar el juego. Ver `EnergyCenterBank`.
            bankBalance = EnergyCenterBank.Balance,
            bankPercent = EnergyCenterBank.AbsorbPercent,
            dormantDecided = DormantEnergyCenter.AlreadyDecidedThisRun,

            crateBroken = CrateProgress.ExportBroken(),
            doorPaid = DoorProgress.ExportPaid(),
            candelabraLit = CandelabraProgress.ExportLit(),
        };

        LockProgress.Export(out data.lockUnlocked, out data.lockKeyDropped, out data.lockKeyInserted);
        ChestProgress.Export(out data.chestIds, out data.chestPurchases, out data.chestLastAutoOpenRound);
        RiftAttackController.ExportTensionState(out data.riftTensionIds, out data.riftTensionValues);

        return data;
    }

    // ============================================================= restaurar

    /// <summary>Aplica un guardado al estado vivo del juego.
    ///
    /// EL ORDEN IMPORTA EN UN SOLO PUNTO: la semilla va antes que nada, porque
    /// es la que decide cómo se arma el mapa, y el generador la lee apenas
    /// despierta. Lo demás son valores sueltos y da igual en qué orden entren.
    ///
    /// Esto NO recarga la escena. Lo hace quien llama, justo después: cargar es
    /// poner los datos y volver a armar el nivel con ellos.</summary>
    private static void Restore(SaveData data)
    {
        ProceduralLevelSeed.Import(data.seed, data.hasSeed);

        GameDifficulty.Import((DifficultyLevel)data.difficulty, data.difficultyChosen);
        GridMovementMode.Import((MovementMode)data.movementMode, data.movementModeChosen);
        Currency.Import(data.coins);

        // Una pausa de recogida que sobreviviera a cargar una partida
        // dejaria el loot intocable para siempre. Ver `PickupBase`.
        PickupBase.ResumeAllCollection();
        DeathEnergyBurst.ResetForNewLife();
        TutorialProgress.Import(data.tutorialDone, data.allyGoblinRescued);

        // Un guardado anterior puede carecer de estos campos.
        //
        // HAY QUE PONERLOS EN CERO A MANO, y es importante: `Restore` ignora
        // en silencio los nombres que el archivo no trae (ver
        // `StaticFieldDump.Restore`), asi que un campo nuevo no se restaura
        // — se queda con lo que tuviera la partida anterior. Cargar una
        // ranura vieja despues de haber jugado otra devolveria la habilidad
        // que el dueño de esa ranura nunca consiguio.
        PlayerProgress.MirageArrowUnlocked = false;
        PlayerProgress.SunNinjaUnlocked = false;
        PlayerProgress.SunNinjaUpgradePurchases = 0;
        data.playerProgress.Restore(typeof(PlayerProgress));
        PlayerAmmo.MirageAmmo = 0;
        PlayerAmmo.ResetArrowOrder();
        data.playerAmmo.Restore(typeof(PlayerAmmo));
        RestoreCenterUpgrades(data);
        data.chakraProgress.Restore(typeof(ChakraProgress));
        data.centerLore.Restore(typeof(CenterLoreProgress));
        data.abilityBooks.Restore(typeof(AbilityBookProgress));
        // Un slot anterior a las trampas electrificantes no contiene este
        // campo; hay que vaciarlo antes de restaurar para no heredar registros
        // de otra partida que estuviera abierta en memoria.
        ElectrifyingTrapProgress.StoredRecordsJson = string.Empty;
        if (data.electrifyingTrapProgress != null)
            data.electrifyingTrapProgress.Restore(typeof(ElectrifyingTrapProgress));
        ElectrifyingTrapProgress.ReloadFromSavedData();

        // El sorteo de recompensas vive adentro de `AbilityBookProgress` como
        // texto, pero `MiniGameRewards` lo tiene parseado en memoria: hay que
        // avisarle que el texto cambio o seguiria mostrando el de la partida
        // anterior.
        MiniGameRewards.Reload();
        MiniGameCodes.Reload();
        CatCodexProgress.Reload();
        CatCodex.ResetAll();
        // Un slot anterior al snapshot por piso no contiene SavedFloorStatesJson.
        // Vaciarlo antes de restaurar evita heredar huevos de otra ranura que
        // se haya usado previamente en esta misma sesión.
        EggHuntProgress.ResetAll();
        if (data.eggHunt != null) data.eggHunt.Restore(typeof(EggHuntProgress));

        WallClimbProgress.ImportStep(data.wallClimbStep);
        EnergyCenterBank.Import(data.bankBalance, data.bankPercent);
        DormantEnergyCenter.Import(data.dormantDecided);
        // ImportLit limpia primero el conjunto. Así un slot antiguo sin este
        // dato carga con los candelabros apagados y no hereda otra ranura.
        CandelabraProgress.ImportLit(data.candelabraLit);

        CrateProgress.ImportBroken(data.crateBroken);
        DoorProgress.ImportPaid(data.doorPaid);
        LockProgress.Import(data.lockUnlocked, data.lockKeyDropped, data.lockKeyInserted);
        ChestProgress.Import(data.chestIds, data.chestPurchases, data.chestLastAutoOpenRound);
        RiftAttackController.ImportTensionState(data.riftTensionIds, data.riftTensionValues);

        // Lo que NO se guarda, y es a propósito:
        //
        // - `RunStats` son los números del resumen de game over. Pertenecen al
        //   intento, no a la partida: cargar y que te diga "moriste hace tres
        //   días por un goblin" no le sirve a nadie.
        // - `LevelTimer` es el cronómetro del piso en curso. Un guardado que
        //   recuerda el tiempo haría que el ranking premiara cerrar el juego.
        // - `BossTierAssignment` se rearma solo a partir de las Grietas del
        //   nivel; guardarlo sería guardar algo derivado.
        RunStats.ResetAll();
        LevelTimer.ResetAll();
        BossTierAssignment.ResetAll();
    }
}
