using UnityEngine;

/// <summary>
/// Cualquier cosa que el Vórtice pueda tragarse — hoy la implementan
/// `GoblinAI` y `RiftScarab`.
///
/// ====================== POR QUE HIZO FALTA ======================
///
/// Reporte: "flecha vórtice debería succionar también a los escarabajos y no
/// lo hace".
///
/// Y la causa es la misma que ya tuvo el hielo, con el mismo bicho. El
/// Vórtice preguntaba literalmente `hit.GetComponent&lt;GoblinAI&gt;()`, así
/// que tragar no era "esto se traga", era "esto es un goblin" — y el
/// escarabajo de la Grieta no lo es. Quedaba inmune sin que nadie lo hubiera
/// decidido, igual que atravesaba una Ventisca entera antes de que existiera
/// `IFreezable`.
///
/// Con la interfaz, sumar un tragable mañana es declararla. Es el mismo
/// motivo por el que existen `IFreezable` y `IKnockbackable`.
///
/// LA ESPIRAL NO VIVE ACA. Cuánto tarda, cuántas vueltas da y cuánto se
/// encoge lo sigue decidiendo `VortexEffect`; lo único que define esta
/// interfaz es que el bicho sabe dejarse llevar.
/// </summary>
public interface IVortexSuckable
{
    /// <summary>Si YA lo tiene otro vórtice. Sin esto, dos remolinos
    /// encimados se lo roban y el segundo guarda como "tamaño original" uno
    /// que ya viene encogido por el primero.</summary>
    bool IsVortexCaught { get; }

    /// <summary>Lo agarra: a partir de acá el vórtice es dueño absoluto de su
    /// posición, y nada más puede matarlo ni empujarlo.</summary>
    void EnterVortex();

    /// <summary>Le ESCRIBE la posición, en vez de pasarle una velocidad: la
    /// espiral es una trayectoria exacta y la física no la puede integrar sin
    /// deformarla.</summary>
    void MoveWhileVortexCaught(Vector2 position);

    /// <summary>El vórtice se apagó con el bicho a medio tragar: vuelve a ser
    /// vulnerable y a responder empujones.</summary>
    void ReleaseFromVortex();

    /// <summary>Llegó al centro. `lootChanceMultiplier` deja que el vórtice
    /// baje el botín de ESA muerte, y `violentLootBurst` es lo que hace que
    /// lo que suelte salga volando.</summary>
    void KillWithReducedLoot(float lootChanceMultiplier, string sourceName,
        bool silent, bool violentLootBurst);
}
