using UnityEngine;

/// <summary>
/// Cualquier cosa que el hielo pueda congelar — hoy la implementan
/// `GoblinAI` y `RiftScarab`.
///
/// ====================== POR QUE HIZO FALTA ======================
///
/// Todo el hielo del juego —la Flecha de Hielo (`Arrow.ApplyIceSpread`), la
/// Ventisca y el Golpe Congelante (`FreezeOnHitSystem`)— preguntaba
/// literalmente por `GoblinAI`. O sea que congelar no era "esto se congela",
/// era "esto es un goblin", y cualquier bicho que no lo fuera quedaba
/// inmune sin que nadie lo hubiera decidido: los escarabajos de la Grieta
/// atravesaban una Ventisca entera sin despeinarse.
///
/// Con la interfaz, sumar un congelable mañana es declararla, sin tocar
/// ninguno de los cuatro lugares que aplican hielo. Es el mismo motivo por
/// el que existe `IKnockbackable`.
///
/// LA POLITICA NO VIVE ACA. Cuánto dura, con qué probabilidad y cada cuánto
/// se puede volver a congelar lo siguen decidiendo quienes aplican el hielo;
/// lo único que define esta interfaz es que el bicho sabe quedarse quieto.
/// </summary>
public interface IFreezable
{
    /// <summary>Se congela: `ramp` es lo que tarda en terminar de frenarse y
    /// `hold` cuánto se queda duro una vez quieto.</summary>
    void ApplyFreeze(float rampDuration, float holdDuration);

    /// <summary>Si ya pasó su espera anti-congelamiento-permanente. Sin esto,
    /// una habilidad que pega muchas veces por segundo lo dejaría tieso para
    /// siempre.</summary>
    bool CanReceiveFreezeOnHitProc();

    void StartFreezeOnHitCooldown(float duration);
}
