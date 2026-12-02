using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Qué jefe ("último intento de defensa") le toca a cada Grieta — aleatorio
/// entre las 3 (Goblin de Fuego, Goblin, Goblin Espada), pero FIJO durante
/// toda la partida (solo se resetea en Shop.StartOver, "Empezar de
/// Nuevo") — a pedido del usuario: así el jugador puede probarse contra
/// una Grieta, encontrarse con un jefe que todavía no puede vencer, morir,
/// e ir a probar otra Grieta en el mismo intento sabiendo que esa primera
/// sigue teniendo el MISMO jefe para cuando quiera volver por la revancha.
/// Una partida nueva puede tocar un reparto distinto.
///
/// Cada SpawnPointObjective se anota solo al despertar (RegisterRift, pasa
/// el prefab que YA tenía puesto de siempre en el Editor — nunca hace
/// falta cablear nada nuevo a mano, ni en el Inspector ni en el YAML de la
/// escena) con su propio `objectId` (el mismo identificador estable que ya
/// usa CrateProgress para saber si esta Grieta en particular ya se rompió
/// antes). La primera vez que algún jefe necesita saber qué prefab le toca
/// de verdad (GetAssignedPrefab), se baraja una sola vez el conjunto de
/// prefabs ya registrados entre los objectId conocidos hasta ese momento —
/// como la generación procedural del nivel ya corrió el Awake de las 3
/// Grietas mucho antes de que el jugador pueda llegar a romper ninguna,
/// para esa primera consulta ya están las 3 anotadas.
/// </summary>
public static class BossTierAssignment
{
    private static readonly Dictionary<string, GoblinAI> nativePrefabs = new Dictionary<string, GoblinAI>();
    private static readonly List<string> registrationOrder = new List<string>();
    private static Dictionary<string, GoblinAI> shuffledAssignment;

    /// <summary>True solo mientras se instancia el jefe de una Grieta. Su
    /// `GoblinAI.Awake` corre dentro de esa llamada, así puede omitir el nuevo
    /// multiplicador general de vida sin excluir a los mismos prefabs cuando
    /// aparecen como enemigos normales de una ronda.</summary>
    public static bool IsSpawningLastStandBoss { get; private set; }

    public static GoblinAI InstantiateBoss(GoblinAI prefab, Vector3 position, Quaternion rotation)
    {
        if (prefab == null) return null;

        bool previous = IsSpawningLastStandBoss;
        IsSpawningLastStandBoss = true;
        try
        {
            return Object.Instantiate(prefab, position, rotation);
        }
        finally
        {
            IsSpawningLastStandBoss = previous;
        }
    }

    public static void RegisterRift(string objectId, GoblinAI nativePrefab)
    {
        if (string.IsNullOrEmpty(objectId) || nativePrefab == null) return;

        if (!nativePrefabs.ContainsKey(objectId)) registrationOrder.Add(objectId);
        nativePrefabs[objectId] = nativePrefab;

        // Una Grieta recién anotada que el barajado actual no conocía
        // todavía invalida ese barajado — la próxima consulta arma uno
        // completo de nuevo con el conjunto real. En el flujo normal
        // (recargar la MISMA partida) esto no debería disparar nunca: las
        // 3 Grietas ya estaban anotadas de antes y siguen anotadas igual.
        if (shuffledAssignment != null && !shuffledAssignment.ContainsKey(objectId)) shuffledAssignment = null;
    }

    /// <summary>"fallback" es el prefab nativo de ESTA Grieta puntual (el
    /// que ya tenía puesto de siempre) — se usa tal cual si por lo que sea
    /// el barajado no tiene entrada para este objectId (nunca debería
    /// pasar en el flujo normal, pero mejor un jefe nativo que ninguno).</summary>
    public static GoblinAI GetAssignedPrefab(string objectId, GoblinAI fallback)
    {
        if (shuffledAssignment == null) BuildShuffledAssignment();

        if (shuffledAssignment != null && shuffledAssignment.TryGetValue(objectId, out GoblinAI prefab) && prefab != null)
        {
            return prefab;
        }

        return fallback;
    }

    /// <summary>Reparte los jefes entre las Grietas DEL PISO ACTUAL, con un
    /// sorteo que siempre sale igual.
    ///
    /// DOS COSAS QUE ANTES ESTABAN MAL, y las dos se notaban al cargar.
    ///
    /// 1. EL SORTEO USABA `Random` Y NO SE GUARDABA. Este reparto es estatico:
    ///    sobrevive a recargar la escena (morir, apretar R), asi que durante una
    ///    sesion parecia fijo. Pero cerrar el juego borra los estaticos, y al
    ///    cargar la partida se volvia a sortear: la Grieta que tenia al Goblin
    ///    Espada podia volver con otro jefe. Era un estado del que la partida se
    ///    acordaba a medias — el `objectId` si se guardaba, el jefe que le toca
    ///    no.
    ///
    ///    Ahora el sorteo sale de la semilla de la partida, que SI se guarda
    ///    (ver `ProceduralLevelSeed`), mezclada con el numero de piso. Mismo
    ///    reparto siempre, sin agregarle un campo nuevo al archivo de guardado:
    ///    se deduce de lo que ya estaba guardado.
    ///
    /// 2. EL POOL MEZCLABA PISOS. Desde que los ID llevan el piso adentro (ver
    ///    `LevelScopedId`), aca se registran tres Grietas por cada piso jugado.
    ///    Sorteando todas juntas, un piso podia quedarse con dos jefes iguales y
    ///    ninguno del tercero. Se reparte por piso, que es lo que el reparto
    ///    siempre quiso decir: cada Grieta del piso, un jefe distinto.
    ///
    /// Se usa `System.Random` y no `UnityEngine.Random` a proposito: el de Unity
    /// es un estado global compartido, y sortear aca le correria la secuencia al
    /// generador del mapa.</summary>
    private static void BuildShuffledAssignment()
    {
        shuffledAssignment = new Dictionary<string, GoblinAI>();
        if (registrationOrder.Count == 0) return;

        // Solo las de este piso. Las de los pisos anteriores siguen anotadas y
        // no molestan: simplemente no entran en este reparto.
        string prefix = LevelScopedId.CurrentPrefix;

        var ids = new List<string>();
        foreach (string id in registrationOrder)
        {
            if (id.StartsWith(prefix)) ids.Add(id);
        }

        // Si ninguna lleva el prefijo del piso, se reparten todas. Antes de
        // dejar un piso entero sin jefes por no reconocer sus ID, se hace lo
        // de siempre.
        if (ids.Count == 0) ids.AddRange(registrationOrder);

        var pool = new List<GoblinAI>(ids.Count);
        foreach (string id in ids) pool.Add(nativePrefabs[id]);

        var rng = new System.Random(ProceduralLevelSeed.Seed + 7919 * ChakraProgress.FurthestLevelCleared);

        // Fisher-Yates sobre el POOL de prefabs — qué objectId se queda con
        // cuál es lo único que cambia entre partidas; el conjunto de
        // prefabs disponibles (uno por tier, los mismos de siempre) no.
        for (int i = pool.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            GoblinAI temp = pool[i];
            pool[i] = pool[j];
            pool[j] = temp;
        }

        for (int i = 0; i < ids.Count; i++)
        {
            shuffledAssignment[ids[i]] = pool[i];
        }
    }

    /// <summary>Solo Shop.StartOver ("Empezar de Nuevo") — las Grietas
    /// quedan anotadas de nuevo solas en la próxima carga (cada
    /// SpawnPointObjective.Awake llama a RegisterRift), y la próxima vez
    /// que se consulte un jefe arma un barajado fresco.</summary>
    public static void ResetAll()
    {
        nativePrefabs.Clear();
        registrationOrder.Clear();
        shuffledAssignment = null;
    }
}
