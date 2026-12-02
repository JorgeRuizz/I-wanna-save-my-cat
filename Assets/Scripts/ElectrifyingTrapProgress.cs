using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Datos persistentes de una instancia de Trampa Electrificante.
/// Este registro no ejecuta el campo ni consume carga; esas operaciones
/// pertenecen a las fases posteriores.</summary>
[Serializable]
public class ElectrifyingTrapRecord
{
    public string id;
    public int floorSeed;
    public float x;
    public float y;
    public bool powered;
    public int batteryCharge;
    public int upgradeLevel;

    public Vector2 Position => new Vector2(x, y);

    public ElectrifyingTrapRecord Copy()
    {
        return new ElectrifyingTrapRecord
        {
            id = id,
            floorSeed = floorSeed,
            x = x,
            y = y,
            powered = powered,
            batteryCharge = batteryCharge,
            upgradeLevel = upgradeLevel,
        };
    }
}

/// <summary>
/// Registro de datos serializado como una cadena para usar el guardado
/// compatible con versiones anteriores de <see cref="SaveSlots"/>.
/// Una reserva pertenece a una trampa y a la semilla del piso en que fue
/// colocada; no se mezcla con el saldo de Currency ni con EnergyInUpgrades.
/// </summary>
public static class ElectrifyingTrapProgress
{
    /// <summary>Las mejoras de tienda del proyecto usan cinco niveles. La
    /// ralentización que corresponde a cada nivel sigue pendiente de fórmula.</summary>
    public const int MaxUpgradeLevel = 5;

    /// <summary>Campo primitivo compatible con StaticFieldDump, incluido en
    /// los slots de guardado. Se modifica solo mediante los métodos de esta clase.</summary>
    public static string StoredRecordsJson = string.Empty;

    [Serializable]
    private class RecordCollection
    {
        public List<ElectrifyingTrapRecord> records = new List<ElectrifyingTrapRecord>();
    }

    [NonSerialized] private static List<ElectrifyingTrapRecord> records;
    [NonSerialized] private static string loadedJson;

    /// <summary>Crea el identificador estable y guarda el estado inicial de
    /// una trampa recién confirmada: apagada, vacía y sin mejoras.</summary>
    public static string Create(int floorSeed, Vector2 position)
    {
        string id = Guid.NewGuid().ToString("N");
        Upsert(new ElectrifyingTrapRecord
        {
            id = id,
            floorSeed = floorSeed,
            x = position.x,
            y = position.y,
            powered = false,
            batteryCharge = 0,
            upgradeLevel = 0,
        });
        return id;
    }

    public static bool TryGet(string id, out ElectrifyingTrapRecord snapshot)
    {
        ElectrifyingTrapRecord record = Find(id);
        snapshot = record != null ? record.Copy() : null;
        return snapshot != null;
    }

    public static List<ElectrifyingTrapRecord> GetForFloor(int floorSeed)
    {
        List<ElectrifyingTrapRecord> result = new List<ElectrifyingTrapRecord>();
        List<ElectrifyingTrapRecord> all = GetRecords();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && all[i].floorSeed == floorSeed)
                result.Add(all[i].Copy());
        }
        return result;
    }

    /// <summary>Inserta o actualiza una copia validada del registro.</summary>
    public static bool Upsert(ElectrifyingTrapRecord snapshot)
    {
        if (!IsValid(snapshot)) return false;

        ElectrifyingTrapRecord copy = snapshot.Copy();
        copy.batteryCharge = Mathf.Max(0, copy.batteryCharge);
        copy.upgradeLevel = Mathf.Clamp(copy.upgradeLevel, 0, MaxUpgradeLevel);

        List<ElectrifyingTrapRecord> all = GetRecords();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && all[i].id == copy.id)
            {
                all[i] = copy;
                Persist();
                return true;
            }
        }

        all.Add(copy);
        Persist();
        return true;
    }

    public static bool SetPowered(string id, bool powered)
    {
        ElectrifyingTrapRecord record = Find(id);
        if (record == null) return false;
        record.powered = powered;
        Persist();
        return true;
    }

    public static bool SetPosition(string id, Vector2 position)
    {
        if (!IsFinite(position.x) || !IsFinite(position.y)) return false;
        ElectrifyingTrapRecord record = Find(id);
        if (record == null) return false;
        record.x = position.x;
        record.y = position.y;
        Persist();
        return true;
    }

    /// <summary>Registra energía ya depositada; no cobra Currency. El flujo de
    /// cobro y confirmación se implementa con el panel en la Fase 4.</summary>
    public static int Deposit(string id, int amount)
    {
        if (amount <= 0) return 0;
        ElectrifyingTrapRecord record = Find(id);
        if (record == null) return 0;

        int accepted = (int)Math.Min((long)amount, int.MaxValue - (long)record.batteryCharge);
        if (accepted <= 0) return 0;
        record.batteryCharge += accepted;
        Persist();
        return accepted;
    }

    /// <summary>Retira como máximo la carga disponible. No decide cuándo ni a
    /// qué velocidad se consume.</summary>
    public static int Consume(string id, int amount)
    {
        if (amount <= 0) return 0;
        ElectrifyingTrapRecord record = Find(id);
        if (record == null || record.batteryCharge <= 0) return 0;

        int consumed = Mathf.Min(amount, record.batteryCharge);
        record.batteryCharge -= consumed;
        Persist();
        return consumed;
    }

    public static bool SetUpgradeLevel(string id, int level)
    {
        if (level < 0 || level > MaxUpgradeLevel) return false;
        ElectrifyingTrapRecord record = Find(id);
        if (record == null) return false;
        record.upgradeLevel = level;
        Persist();
        return true;
    }

    public static bool Remove(string id)
    {
        List<ElectrifyingTrapRecord> all = GetRecords();
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i] == null || all[i].id != id) continue;
            all.RemoveAt(i);
            Persist();
            return true;
        }
        return false;
    }

    /// <summary>Un piso nuevo reemplaza las trampas del anterior; al reabrir
    /// una partida, su semilla sigue siendo la misma y sus registros sobreviven.</summary>
    public static void KeepOnlyFloor(int floorSeed)
    {
        List<ElectrifyingTrapRecord> all = GetRecords();
        bool changed = false;
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i] != null && all[i].floorSeed == floorSeed) continue;
            all.RemoveAt(i);
            changed = true;
        }
        if (changed) Persist();
    }

    /// <summary>Limpia los datos al empezar una partida nueva.</summary>
    public static void ResetAll()
    {
        records = new List<ElectrifyingTrapRecord>();
        StoredRecordsJson = string.Empty;
        loadedJson = StoredRecordsJson;
    }

    /// <summary>Invalida la copia en memoria después de restaurar el campo
    /// serializado desde un slot.</summary>
    public static void ReloadFromSavedData()
    {
        records = null;
        loadedJson = null;
    }

    private static ElectrifyingTrapRecord Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        List<ElectrifyingTrapRecord> all = GetRecords();
        for (int i = 0; i < all.Count; i++)
        {
            if (all[i] != null && all[i].id == id) return all[i];
        }
        return null;
    }

    private static List<ElectrifyingTrapRecord> GetRecords()
    {
        if (records != null && loadedJson == StoredRecordsJson) return records;

        records = new List<ElectrifyingTrapRecord>();
        loadedJson = StoredRecordsJson ?? string.Empty;
        if (string.IsNullOrEmpty(loadedJson)) return records;

        try
        {
            RecordCollection collection = JsonUtility.FromJson<RecordCollection>(loadedJson);
            if (collection != null && collection.records != null)
                records = collection.records;
        }
        catch (Exception)
        {
            // Un registro ilegible no debe tumbar la partida; se inicia vacío.
            records = new List<ElectrifyingTrapRecord>();
            Persist();
        }

        return records;
    }

    private static void Persist()
    {
        StoredRecordsJson = JsonUtility.ToJson(new RecordCollection { records = GetRecords() });
        loadedJson = StoredRecordsJson;
    }

    private static bool IsValid(ElectrifyingTrapRecord record)
    {
        return record != null && !string.IsNullOrEmpty(record.id)
            && IsFinite(record.x) && IsFinite(record.y);
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
