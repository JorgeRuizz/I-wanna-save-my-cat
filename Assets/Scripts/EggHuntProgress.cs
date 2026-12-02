using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Persistencia de cantidad, posiciones y roturas de huevos por piso.
/// El snapshot se guarda como JSON dentro de un string porque StaticFieldDump
/// serializa campos primitivos pero no colecciones.</summary>
public static class EggHuntProgress
{
    public const int MinEggsPerFloor = 3;
    public const int MaxEggsPerFloor = 13;

    public static int EggCountFloor = -1;
    public static int EggCountForCurrentFloor;
    public static bool Decided;
    public static bool IsEggRun;
    public static int BrokenThisFloor;
    public static int PlacedThisFloor;
    public static bool RewardGivenThisFloor;
    public static bool CounterRevealed;

    // SaveSlots incluye este campo automáticamente vía StaticFieldDump.
    public static string SavedFloorStatesJson = "";

    [Serializable]
    private class FloorState
    {
        public int floor;
        public int count;
        public List<Vector2> positions = new List<Vector2>();
        public List<int> brokenIds = new List<int>();
        public bool counterRevealed;
        public bool rewardGiven;
    }

    [Serializable]
    private class StateCollection
    {
        public List<FloorState> floors = new List<FloorState>();
    }

    public static int Remaining => Mathf.Max(0, PlacedThisFloor - BrokenThisFloor);

    public static void DecideOnce()
    {
        Decided = true;
        IsEggRun = true;
    }

    /// <summary>Crea o recupera el snapshot del piso. Los guardados antiguos
    /// conservan el contador que tenían; al faltar IDs se infieren una sola vez
    /// los primeros N como rotos y luego se persiste ese estado migrado.</summary>
    public static int LoadFloor(int floor)
    {
        DecideOnce();
        StateCollection collection = ReadStates();
        FloorState state = Find(collection, floor);
        if (state == null)
        {
            int legacyCount = EggCountFloor == floor ? EggCountForCurrentFloor : 0;
            if (legacyCount < MinEggsPerFloor || legacyCount > MaxEggsPerFloor)
                legacyCount = UnityEngine.Random.Range(MinEggsPerFloor, MaxEggsPerFloor + 1);

            state = new FloorState { floor = floor, count = legacyCount };
            int legacyBroken = EggCountFloor == floor ? Mathf.Clamp(BrokenThisFloor, 0, legacyCount) : 0;
            for (int i = 0; i < legacyBroken; i++) state.brokenIds.Add(i);
            state.counterRevealed = EggCountFloor == floor && CounterRevealed;
            state.rewardGiven = EggCountFloor == floor && RewardGivenThisFloor;
            collection.floors.Add(state);
            WriteStates(collection);
        }

        SyncCurrent(state);
        return state.count;
    }

    public static bool HasLayout(int floor)
    {
        FloorState state = Find(ReadStates(), floor);
        return state != null && state.positions != null && state.positions.Count == state.count;
    }

    public static Vector2 PositionAt(int floor, int eggIndex)
    {
        FloorState state = Find(ReadStates(), floor);
        if (state == null || state.positions == null || eggIndex < 0 || eggIndex >= state.positions.Count)
            return Vector2.zero;
        return state.positions[eggIndex];
    }

    public static void StoreLayout(int floor, List<Vector2> positions)
    {
        FloorState state = Find(ReadStates(), floor);
        if (state == null || positions == null || positions.Count != state.count) return;
        state.positions = new List<Vector2>(positions);
        WriteStates(ReadStatesWith(state));
    }

    public static bool IsBroken(int floor, int eggIndex)
    {
        FloorState state = Find(ReadStates(), floor);
        return state != null && state.brokenIds != null && state.brokenIds.Contains(eggIndex);
    }

    public static void SetPosition(int floor, int eggIndex, Vector2 position)
    {
        StateCollection collection = ReadStates();
        FloorState state = Find(collection, floor);
        if (state == null || state.positions == null || eggIndex < 0 || eggIndex >= state.positions.Count) return;
        state.positions[eggIndex] = position;
        WriteStates(collection);
    }

    /// <summary>Activa el snapshot ya cargado para HUD/compatibilidad con los
    /// sistemas existentes. Nunca borra progreso al reconstruir el mapa.</summary>
    public static void BeginFloor(int floor)
    {
        LoadFloor(floor);
    }

    public static bool NotifyBrokenAndAskForReward(int floor, int eggIndex)
    {
        StateCollection collection = ReadStates();
        FloorState state = Find(collection, floor);
        if (state == null || state.brokenIds == null || state.brokenIds.Contains(eggIndex)) return false;

        state.brokenIds.Add(eggIndex);
        state.counterRevealed = true;
        bool wasLast = !state.rewardGiven && state.brokenIds.Count >= state.count;
        if (wasLast) state.rewardGiven = true;
        WriteStates(collection);
        SyncCurrent(state);
        return wasLast;
    }

    public static void ResetAll()
    {
        Decided = false;
        IsEggRun = false;
        CounterRevealed = false;
        BrokenThisFloor = 0;
        PlacedThisFloor = 0;
        RewardGivenThisFloor = false;
        EggCountFloor = -1;
        EggCountForCurrentFloor = 0;
        SavedFloorStatesJson = "";
    }

    private static StateCollection ReadStates()
    {
        if (string.IsNullOrEmpty(SavedFloorStatesJson)) return new StateCollection();
        try
        {
            StateCollection result = JsonUtility.FromJson<StateCollection>(SavedFloorStatesJson);
            if (result == null || result.floors == null) return new StateCollection();
            return result;
        }
        catch { return new StateCollection(); }
    }

    private static StateCollection ReadStatesWith(FloorState replacement)
    {
        StateCollection collection = ReadStates();
        for (int i = 0; i < collection.floors.Count; i++)
        {
            if (collection.floors[i].floor != replacement.floor) continue;
            collection.floors[i] = replacement;
            return collection;
        }
        collection.floors.Add(replacement);
        return collection;
    }

    private static FloorState Find(StateCollection collection, int floor)
    {
        if (collection == null || collection.floors == null) return null;
        for (int i = 0; i < collection.floors.Count; i++)
            if (collection.floors[i] != null && collection.floors[i].floor == floor) return collection.floors[i];
        return null;
    }

    private static void WriteStates(StateCollection collection)
    {
        SavedFloorStatesJson = JsonUtility.ToJson(collection);
    }

    private static void SyncCurrent(FloorState state)
    {
        EggCountFloor = state.floor;
        EggCountForCurrentFloor = state.count;
        PlacedThisFloor = state.count;
        BrokenThisFloor = state.brokenIds != null ? state.brokenIds.Count : 0;
        CounterRevealed = state.counterRevealed;
        RewardGivenThisFloor = state.rewardGiven;
        Decided = true;
        IsEggRun = true;
    }
}
