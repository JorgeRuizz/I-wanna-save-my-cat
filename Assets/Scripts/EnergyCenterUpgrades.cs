using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Las defensas compradas de UN Centro de Energía. Una copia por Centro.
///
/// ====================== POR QUE DEJO DE SER GLOBAL ======================
///
/// `EnergyCenterProgress` guardaba estas doce banderas en estáticos, con una
/// nota que decía que estaba bien "porque hoy solo hay un Centro por nivel".
/// Dejó de ser cierto: hay partidas con dos a la vez, y entonces comprarle
/// una defensa a uno se la regalaba al otro — la donación pagaba una Daga
/// Automática y aparecían dos.
///
/// Acá cada Centro lleva las suyas. El que compra es el que la tiene.
///
/// ====================== CADA CENTRO TIENE UNA RANURA ======================
///
/// Y hace falta para poder GUARDARLAS: al cargar la partida los Centros se
/// crean de nuevo, así que lo comprado tiene que poder volver a su dueño. La
/// ranura es el orden de aparición (0 el primero, 1 el segundo), que es
/// estable porque el generador los coloca siempre en el mismo orden para una
/// misma partida.
///
/// No es un identificador perfecto — si algún día los Centros se pudieran
/// crear en orden distinto, habría que darles un id propio— pero es el dato
/// que el proyecto ya tiene y no inventa nada nuevo.
///
/// ====================== EL ATAJO ESTATICO SIGUE EXISTIENDO ======================
///
/// `EnergyCenterProgress` se queda, y ahora apunta a la ranura 0: el Centro
/// del jugador. Lo usan la lista de habilidades de la tienda y el HUD, que
/// preguntan "¿tengo esto?" sin tener ningún Centro en la mano y cuya
/// respuesta correcta sigue siendo la del Centro propio.
/// </summary>
public class EnergyCenterUpgrades : MonoBehaviour
{
    /// <summary>Cuantas defensas hay. Se nombra para que `Import` y el
    /// guardado no tengan el numero escrito a mano en dos lados.</summary>
    public const int Count = 11;

    // ====================== LAS DIEZ ======================
    //
    // Mismos nombres que tenían en `EnergyCenterProgress`, para que el cambio
    // se lea como una mudanza y no como un rediseño.

    public bool AutoDagger;
    public bool VampireGuard;
    public bool ThornsBarrier;
    public bool FreezeBurst;
    public bool ElectricBurst;
    public bool SlowField;
    public bool Dodge;
    public bool Levitation;
    public bool Camouflage;
    public bool Eclipse;
    public bool Echo;

    /// <summary>Todos los Centros vivos, en orden de aparición. El índice ES
    /// la ranura. Ver el comentario de la clase.</summary>
    private static readonly List<EnergyCenterUpgrades> slots =
        new List<EnergyCenterUpgrades>();

    /// <summary>Lo comprado por ranura, aunque el Centro todavía no exista.
    ///
    /// HACE FALTA POR EL ORDEN DE ARRANQUE: al cargar una partida, los
    /// estáticos se restauran antes de que el generador cree los Centros. Sin
    /// un sitio donde esperar, lo cargado se perdería. Cada Centro recoge lo
    /// suyo al nacer.</summary>
    private static readonly List<bool[]> pending = new List<bool[]>();

    /// <summary>La ranura del Centro del jugador. Es la 0 por definición: el
    /// generador coloca el suyo primero (ver
    /// `ProceduralLevelGenerator.PlaceEnergyCenter`).</summary>
    public const int PlayerSlot = 0;

    private int slot = -1;

    public int Slot => slot;

    /// <summary>El Centro del jugador, o null si todavía no hay ninguno.</summary>
    public static EnergyCenterUpgrades Player => Of(PlayerSlot);

    public static EnergyCenterUpgrades Of(int slot)
    {
        if (slot < 0 || slot >= slots.Count) return null;

        return slots[slot];
    }

    public static void Ensure(GameObject center)
    {
        if (center == null) return;
        if (center.GetComponent<EnergyCenterUpgrades>() != null) return;

        center.AddComponent<EnergyCenterUpgrades>();
    }

    private void Awake()
    {
        // La ranura es el lugar libre más bajo: así un Centro que muere y
        // reaparece recupera la suya en vez de llevarse una nueva y perder lo
        // comprado.
        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null) continue;

            slot = i;
            slots[i] = this;
            break;
        }

        if (slot < 0)
        {
            slot = slots.Count;
            slots.Add(this);
        }

        Import(Load(slot));
    }

    private void OnDestroy()
    {
        // Lo comprado NO se va con el cuerpo: queda esperando en `pending` por
        // si el Centro revive. Lo único que se suelta es la ranura.
        Save(slot, Export());

        if (slot >= 0 && slot < slots.Count && slots[slot] == this)
            slots[slot] = null;
    }

    // ====================== guardar y cargar ======================

    /// <summary>Las doce como arreglo, en un orden fijo. Lo usan el guardado y
    /// la espera entre escenas.
    ///
    /// ES UN ARREGLO Y NO DOCE CAMPOS porque quien lo consume no necesita
    /// saber qué significa cada una: solo guardarlas y devolverlas. Agregar
    /// una defensa nueva es una línea acá y una allá, y nada más.</summary>
    public bool[] Export()
    {
        return new[]
        {
            AutoDagger, VampireGuard, ThornsBarrier, FreezeBurst,
            ElectricBurst, SlowField, Dodge, Levitation,
            Camouflage, Eclipse, Echo,
        };
    }

    public void Import(bool[] values)
    {
        // ====================== LOS GUARDADOS VIEJOS TIENEN MENOS ======================
        //
        // Acá decía `values.Length < Count` y se iba. Eso alcanzaba mientras el
        // número no cambiara; el día que entró la defensa once, cada partida
        // guardada con diez banderas se rechazaba ENTERA y el jugador perdía
        // todo lo comprado — no la defensa nueva: las diez viejas.
        //
        // Ahora se lee lo que haya. Lo que el guardado no trae queda en false,
        // que es exactamente lo correcto: una defensa que todavía no existía
        // cuando se guardó la partida no estaba comprada.
        if (values == null || values.Length == 0) return;

        AutoDagger = values.Length > 0 && values[0];
        VampireGuard = values.Length > 1 && values[1];
        ThornsBarrier = values.Length > 2 && values[2];
        FreezeBurst = values.Length > 3 && values[3];
        ElectricBurst = values.Length > 4 && values[4];
        SlowField = values.Length > 5 && values[5];
        Dodge = values.Length > 6 && values[6];
        Levitation = values.Length > 7 && values[7];
        Camouflage = values.Length > 8 && values[8];
        Eclipse = values.Length > 9 && values[9];

        if (values.Length > 10) Echo = values[10];
    }

    /// <summary>Lo guardado de una ranura, o null.</summary>
    public static bool[] Load(int slot)
    {
        if (slot < 0 || slot >= pending.Count) return null;

        return pending[slot];
    }

    public static void Save(int slot, bool[] values)
    {
        if (slot < 0) return;

        while (pending.Count <= slot) pending.Add(null);

        pending[slot] = values;
    }

    /// <summary>Cuántas ranuras hay guardadas. Lo usa el guardado a disco.</summary>
    public static int SavedSlotCount => pending.Count;

    /// <summary>Partida nueva: se borra todo, lo vivo y lo guardado.</summary>
    public static void ResetAll()
    {
        pending.Clear();

        for (int i = 0; i < slots.Count; i++)
        {
            if (slots[i] != null) slots[i].Import(new bool[Count]);
        }
    }
}
