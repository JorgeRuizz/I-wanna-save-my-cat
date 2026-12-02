/// <summary>
/// Le pone el piso adelante a un identificador persistente.
///
/// ====================== EL PROBLEMA QUE RESUELVE ======================
///
/// Todo lo que este juego recuerda de un objeto del mapa —que una Grieta ya
/// está rota (`CrateProgress`), que su candado ya se abrió (`LockProgress`),
/// que una puerta ya se pagó (`DoorProgress`), cuántas veces se compró en un
/// cofre (`ChestProgress`)— se guarda bajo un ID.
///
/// Y esos ID no llevaban el piso. Eran el nombre del objeto en la escena
/// ("SpawnPoint1", "SpawnPoint2") o su celda en la grilla
/// ("ProceduralDoor_31_12"). Las tres Grietas son objetos de la escena, así que
/// se llaman igual en TODOS los pisos; y como la semilla del mapa se sortea una
/// sola vez por partida (ver `ProceduralLevelSeed`), la puerta del piso 2 cae
/// en la misma celda que la del piso 1 y saca el mismo ID.
///
/// O sea que los cuatro registros estaban mezclando pisos. Romper la Grieta
/// "SpawnPoint2" en el piso 1 dejaba anotado "SpawnPoint2 está rota" para toda
/// la partida — y al llegar al piso 2, SU "SpawnPoint2" nacía YA ROTA, sin
/// jefe y sin llave que soltar. Si su candado estaba cerrado, no había forma de
/// abrirlo: ni la Grieta se podía romper otra vez, ni la llave existía. La
/// partida quedaba trabada, que es justo el síntoma reportado.
///
/// Guardar y cargar no causaba el problema, pero lo hacía permanente: los
/// cuatro registros SÍ se guardan, así que la mezcla viajaba al archivo y
/// volvía igual.
///
/// ====================== POR QUÉ ESTO Y NO OTRA COSA ======================
///
/// Se podría haber limpiado los registros al bajar de piso. Es peor: borrar al
/// cambiar de piso deja el intervalo "ya bajé pero todavía no se recargó la
/// escena" donde el estado no existe, y sobre todo pierde la capacidad de
/// recordar un piso al que se vuelva. Poniéndole el piso al ID, nada se borra
/// nunca y cada piso tiene su propio cajón: las entradas de otros pisos siguen
/// ahí, simplemente no coinciden con nada.
///
/// Y NO ES UN INVENTO: la cacería de huevos ya lo hacía. Sus ID son
/// "p{piso}_{n}" (ver `ProceduralLevelGenerator.PlaceSecretEggs`), justamente
/// para que los huevos de un piso no se confundan con los de otro. Esto es esa
/// misma regla, puesta donde faltaba.
///
/// ======================= QUÉ SIGNIFICA AHORA CARGAR =======================
///
/// Con el piso adentro del ID, el comportamiento queda explícito y en una sola
/// frase: **lo que se recuerda se recuerda POR PISO**.
///
/// - Recargar el piso en el que estás —morir, apretar R, cargar la partida—
///   lo devuelve tal como estaba: las Grietas rotas siguen rotas, los candados
///   abiertos siguen abiertos, las llaves sueltas se reponen
///   (`LockProgress.IsKeyPending`).
/// - Bajar a un piso nuevo lo encuentra entero: Grietas vivas, candados
///   cerrados, llaves por ganar. Que es lo que un piso nuevo tiene que ser.
///
/// EL PISO SE PREGUNTA A `ChakraProgress`, que es quien ya lleva la cuenta y
/// —lo importante— se guarda y se restaura con la partida. Si el número
/// viniera de otro lado, cargar podría devolver un piso con los ID de otro, que
/// es exactamente el error que esto viene a cerrar.
/// </summary>
public static class LevelScopedId
{
    /// <summary>El ID, con el piso actual adelante.
    ///
    /// Devuelve el original sin tocar si viene vacío: un ID vacío significa
    /// "todavía no se resolvió", y prefijarlo lo convertiría en uno válido
    /// compartido por todos los que estén en esa situación.</summary>
    public static string For(string rawId)
    {
        if (string.IsNullOrEmpty(rawId)) return rawId;

        string prefix = CurrentPrefix;

        // Idempotente a propósito. Hay objetos cuyo ID se fija dos veces —el
        // cofre lo deriva en `Awake` y el generador se lo vuelve a poner con
        // `SetChestId` en la línea siguiente— y prefijar dos veces daría
        // "p1_p1_Chest", un cajón que nadie más usa: el objeto no se
        // reconocería a sí mismo al recargar.
        if (rawId.StartsWith(prefix)) return rawId;

        return prefix + rawId;
    }

    /// <summary>Con qué empiezan los ID de ESTE piso.
    ///
    /// Sirve para preguntar "¿esta anotación es del piso en el que estoy?" sin
    /// tener que reconstruir el ID del objeto. Lo usa `BossTierAssignment` para
    /// repartir los jefes entre las Grietas del piso actual y no entre las de
    /// todos los pisos que se jugaron.</summary>
    public static string CurrentPrefix
    {
        get { return "p" + ChakraProgress.FurthestLevelCleared + "_"; }
    }
}
