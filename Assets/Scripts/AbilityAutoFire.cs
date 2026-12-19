/// <summary>
/// Si las habilidades que se disparan solas tienen que quedarse quietas.
///
/// POR QUÉ EXISTE. Casi todas las habilidades del jugador son pasivas: se
/// desbloquean una vez y a partir de ahí salen solas cada tantos segundos, sin
/// que él apriete nada. Eso está bien mientras el jugador esté jugando — y al
/// empezar un nivel NO lo está: la cámara pasea por las Grietas y la puerta
/// antes de darle el control, y durante esos segundos él no puede hacer
/// absolutamente nada.
///
/// Con el cronómetro corriendo igual, al abrir una partida ya avanzada el
/// jugador aparecía tirando bumeranes, hachas y meteoritos en medio de la
/// animación de entrada, contra nadie, mientras la cámara todavía estaba del
/// otro lado del mapa. Se leía como si el juego se hubiera empezado a jugar
/// solo.
///
/// EL CRONÓMETRO SE CONGELA, NO SE ADELANTA. Las habilidades no acumulan carga
/// durante la intro: si no, el primer instante de control sería todas saliendo
/// juntas de golpe, que es casi tan raro como el problema original. Así salen
/// escalonadas, cada una cuando le toca, contando desde que la partida empieza
/// de verdad.
///
/// LO QUE NO SE APAGA. Lo que acompaña al jugador en vez de dispararse —los
/// orbes girando, el compañero Vampiro siguiéndolo— se queda andando: son parte
/// de cómo se ve el personaje, no cosas que lance. Lo único que se congela es
/// lo que sale despedido o hace daño.
///
/// Es la misma regla que ya aplica `EnergyCenterGuard` para no perder la
/// partida durante la intro, y por el mismo motivo: lo que pasa mientras el
/// jugador mira no cuenta como jugar.
/// </summary>
public static class AbilityAutoFire
{
    public static bool Paused
    {
        get { return LevelIntroSequence.BlocksGameplay || PeacefulMode.Active; }
    }
}
