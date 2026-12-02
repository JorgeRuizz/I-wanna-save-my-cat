using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

/// <summary>
/// Lo que una partida guardada ES, en datos.
///
/// DE DÓNDE SALIÓ ESTA LISTA, que es lo que la hace confiable: no se escribió
/// adivinando qué habría que guardar. El juego ya tenía escrito, en un solo
/// lugar, exactamente qué cosas componen una partida — el botón **"Empezar de
/// Nuevo"** de la Tienda, que las borra todas para arrancar limpio (ver
/// `Shop`). Esa lista de reseteos es, palabra por palabra, la lista de lo que
/// hay que guardar. Cualquier cosa que haya que limpiar para empezar de cero es
/// cosa que define la partida en curso.
///
/// La consecuencia práctica importa: el día que se agregue algo nuevo al juego
/// que haya que resetear, va a aparecer en ese método — y entonces hay que
/// agregarlo acá. Son las dos caras de la misma moneda y conviene tocarlas
/// juntas.
///
/// POR QUÉ ALGUNAS COSAS VAN POR REFLEXIÓN Y OTRAS A MANO. `PlayerProgress`
/// tiene cuarenta y pico de campos públicos y crece cada vez que se agrega una
/// mejora. Copiarlos a mano garantiza que algún día alguien agregue el número
/// 45 y se olvide de esto — y un guardado al que le falta un campo no falla
/// ruidosamente: simplemente le devuelve al jugador una partida con una mejora
/// de menos, que es mucho peor que un error.
///
/// Por eso todo lo que son campos públicos sueltos se captura leyendo la clase
/// con reflexión: los campos nuevos entran solos. Lo que tiene estado privado
/// (diccionarios, conjuntos, enums) no se puede leer así, y para esos se
/// agregó un exportar/importar explícito en cada clase.
/// </summary>
[Serializable]
public class SaveData
{
    /// <summary>Versión del formato. Si algún día cambia la forma del archivo,
    /// esto permite leer los viejos en vez de tirarlos — y mientras tanto
    /// cuesta un int.</summary>
    public int version = 1;

    // ----------------------------------------------- para la tarjeta del slot
    /// <summary>El nombre que el jugador le puso a esta ranura. Vacio
    /// significa "todavia no lo toco", y entonces se muestra el nombre por
    /// defecto ("Ranura N") sin grabarlo: asi renombrar es siempre una decision
    /// del jugador y nunca algo que el juego hizo solo.
    ///
    /// VIVE EN EL MISMO ARCHIVO QUE LA PARTIDA y no en un indice aparte. Un
    /// segundo archivo con los nombres seria una segunda fuente de verdad que
    /// se puede desincronizar: borras una ranura y el nombre queda huerfano, o
    /// copias un guardado a otra maquina y llega sin nombre.</summary>
    public string slotName = "";

    public string savedAtUtc = "";
    public int difficulty;
    public bool difficultyChosen;

    /// <summary>Ver `GridMovementMode`. Un guardado viejo no trae estos dos
    /// campos, asi que al leerlo quedan en 0 y false: modo Libre y sin elegir,
    /// o sea el comportamiento de siempre y una pregunta al retomar. Es
    /// exactamente lo que corresponde para una partida que se jugo cuando el
    /// modo no existia.</summary>
    public int movementMode;
    public bool movementModeChosen;
    public int floorsCleared;
    public int totalFloors = 7;
    public int coins;
    public bool tutorialDone;

    /// <summary>Si el jugador se gano el goblin aliado del tutorial (ver
    /// `TutorialProgress.AllyGoblinRescued`). Va al lado de `tutorialDone`
    /// porque es lo mismo: estado del nivel 0 que sobrevive al nivel 0.</summary>
    public bool allyGoblinRescued;

    /// <summary>Una fila de defensas compradas. Es una clase y no un
    /// `bool[]` suelto porque `JsonUtility` no serializa arreglos de
    /// arreglos.</summary>
    [System.Serializable]
    public class EnergyCenterUpgradeRow
    {
        public bool[] unlocked;
    }

    // ----------------------------------------------- campos públicos sueltos
    public StaticFieldDump playerProgress = new StaticFieldDump();
    public StaticFieldDump playerAmmo = new StaticFieldDump();
    /// <summary>Lo comprado por CADA Centro, una fila por ranura y en el
    /// orden de `EnergyCenterUpgrades.Export`.
    ///
    /// ====================== POR QUE DEJO DE SER UN StaticFieldDump ======================
    ///
    /// `StaticFieldDump` captura CAMPOS estáticos por reflexión, y las
    /// defensas del Centro dejaron de serlo: ahora son instancia, una copia
    /// por Centro (ver `EnergyCenterUpgrades`). Si esto se hubiera dejado
    /// como estaba, el volcado habría seguido compilando y capturando CERO
    /// campos — o sea, el guardado perdería las defensas en silencio.
    ///
    /// El campo viejo se queda abajo, vacío, solo para que las partidas
    /// guardadas antes de este cambio sigan cargando sin romperse.</summary>
    public List<EnergyCenterUpgradeRow> energyCenterUpgrades =
        new List<EnergyCenterUpgradeRow>();

    /// <summary>El formato VIEJO de las defensas del Centro, cuando eran
    /// estáticas y globales. Solo se lee, nunca se escribe: ver
    /// `SaveSlots.Restore`, que lo usa para migrar una partida vieja a la
    /// ranura del jugador.</summary>
    public StaticFieldDump energyCenterProgress = new StaticFieldDump();
    public StaticFieldDump chakraProgress = new StaticFieldDump();

    /// <summary>Qué le explicó ya el Centro de Energía al jugador (ver
    /// `CenterLoreProgress`) — para que una partida retomada no vuelva a
    /// contarle qué es una grieta.</summary>
    public StaticFieldDump centerLore = new StaticFieldDump();

    /// <summary>Los minijuegos de librero ganados y el desafio dejado a
    /// medias (ver `AbilityBookProgress`).</summary>
    public StaticFieldDump abilityBooks = new StaticFieldDump();

    /// <summary>Instancias, batería, interruptor y mejoras de las trampas
    /// electrificantes de este piso.</summary>
    public StaticFieldDump electrifyingTrapProgress = new StaticFieldDump();

    /// <summary>La cacería de huevos secretos (ver `EggHuntProgress`): cantidad
    /// elegida para el piso actual y cuántos van rotos.</summary>
    public StaticFieldDump eggHunt = new StaticFieldDump();

    // ----------------------------------------------- estado privado, a mano
    public int seed;
    public bool hasSeed;
    public int wallClimbStep;

    /// <summary>El banco del Centro de Energia: lo guardado y el porcentaje
    /// que el jugador eligio. Ver `EnergyCenterBank`.</summary>
    public int bankBalance;
    public int bankPercent;
    public bool dormantDecided;

    public string[] crateBroken = new string[0];
    public string[] lockUnlocked = new string[0];
    public string[] lockKeyDropped = new string[0];
    public string[] lockKeyInserted = new string[0];
    public string[] doorPaid = new string[0];

    public string[] chestIds = new string[0];
    public int[] chestPurchases = new int[0];
    public int[] chestLastAutoOpenRound = new int[0];

    /// <summary>IDs por piso de candelabros encendidos. Los slots antiguos no
    /// contienen este campo; al importar null se inicia ese estado vacío.</summary>
    public string[] candelabraLit = new string[0];

    /// <summary>Tensión actual de las grietas, asociada a sus IDs por piso.
    /// Campos vacíos en slots anteriores equivalen a tensión inicial 0.</summary>
    public string[] riftTensionIds = new string[0];
    public float[] riftTensionValues = new float[0];

    /// <summary>Qué fracción de la torre lleva vencida, de 0 a 1. Es la
    /// métrica que la tarjeta del slot muestra — ver `PLAN.md` 7.9, donde se
    /// pidió el porcentaje y no "nivel 3 de 7": es el mismo dato pero conectado
    /// con el HUD de la torre que el jugador ya mira todo el tiempo.</summary>
    public float TowerFraction => totalFloors > 0
        ? Mathf.Clamp01(floorsCleared / (float)totalFloors)
        : 0f;

    public bool IsEmpty => string.IsNullOrEmpty(savedAtUtc);
}

/// <summary>
/// Los campos públicos estáticos de una clase, volcados como pares
/// nombre/valor.
///
/// Guarda el NOMBRE y no la posición a propósito. Guardando posiciones, agregar
/// un campo en el medio de la clase correría todos los de abajo y un guardado
/// viejo devolvería los valores cambiados de lugar — el jugador abriría su
/// partida y tendría la vida que le correspondía a la munición. Por nombre, un
/// campo que ya no existe se ignora y uno nuevo simplemente se queda en su
/// valor por defecto.
/// </summary>
[Serializable]
public class StaticFieldDump
{
    public string[] names = new string[0];
    public string[] values = new string[0];

    /// <summary>Qué tipos se guardan. Deliberadamente pocos: lo que una partida
    /// necesita recordar son números, banderas y elecciones. Un `Sprite` o una
    /// referencia a un objeto de la escena no tienen sentido en un archivo (ver
    /// `RunStats`, que mezcla las dos cosas) y guardarlos seria guardar basura.
    ///
    /// LOS ENUM ENTRAN, y hubo que agregarlos. Al principio no estaban, y eso
    /// se comio en silencio el tipo de flecha equipado
    /// (`PlayerAmmo.EquippedType`): el jugador cargaba su partida y volvia con
    /// las flechas normales puestas, sin que nada avisara.
    ///
    /// Es la peor forma de fallar que puede tener un guardado — no revienta,
    /// devuelve una partida con algo de menos. Por eso la lista se amplia por
    /// FAMILIA de tipo (cualquier enum) y no agregando el caso que fallo: asi
    /// el enum que alguien agregue manana ya entra.</summary>
    private static bool IsSupported(Type type)
    {
        return type == typeof(int) || type == typeof(bool)
            || type == typeof(float) || type == typeof(string)
            || type.IsEnum;
    }

    public static StaticFieldDump Capture(Type source)
    {
        StaticFieldDump dump = new StaticFieldDump();

        List<string> keys = new List<string>();
        List<string> vals = new List<string>();

        foreach (FieldInfo field in source.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            if (field.IsLiteral || field.IsInitOnly) continue;
            if (!IsSupported(field.FieldType)) continue;

            object value = field.GetValue(null);

            // Los enum se guardan como su numero y no como su nombre: un
            // nombre cambia si alguien renombra un valor del enum, y entonces
            // los guardados viejos dejan de entenderse.
            if (field.FieldType.IsEnum) value = Convert.ToInt32(value);

            keys.Add(field.Name);
            vals.Add(Convert.ToString(value, CultureInfo.InvariantCulture));
        }

        dump.names = keys.ToArray();
        dump.values = vals.ToArray();

        return dump;
    }

    public void Restore(Type target)
    {
        if (names == null || values == null) return;

        for (int i = 0; i < names.Length && i < values.Length; i++)
        {
            FieldInfo field = target.GetField(names[i], BindingFlags.Public | BindingFlags.Static);

            // Un campo que ya no existe se ignora en silencio: pasa cuando se
            // abre un guardado hecho con una version anterior del juego, y no
            // es motivo para perder el resto de la partida.
            if (field == null || field.IsLiteral || field.IsInitOnly) continue;
            if (!IsSupported(field.FieldType)) continue;

            try
            {
                object parsed;

                if (field.FieldType == typeof(string))
                {
                    parsed = values[i];
                }
                else if (field.FieldType.IsEnum)
                {
                    parsed = Enum.ToObject(field.FieldType,
                        Convert.ToInt32(values[i], CultureInfo.InvariantCulture));
                }
                else
                {
                    parsed = Convert.ChangeType(values[i], field.FieldType, CultureInfo.InvariantCulture);
                }

                field.SetValue(null, parsed);
            }
            catch (Exception)
            {
                // Mismo criterio: un valor ilegible no puede tumbar la carga
                // entera. Ese campo se queda con su default y la partida sigue.
            }
        }
    }
}
