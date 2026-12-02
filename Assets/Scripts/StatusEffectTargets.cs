using UnityEngine;

/// <summary>
/// Quién puede recibir efectos que le pasan a un CUERPO: veneno, fuego
/// prolongado, congelamiento.
///
/// EL PROBLEMA QUE RESUELVE. Esos efectos solo preguntaban si la cosa tenía
/// `Health`, y en este juego tienen `Health` las cajas, los cofres, las
/// estanterías, las jaulas y las Grietas. Así que una flecha de veneno
/// envenenaba un cajón de madera, con sus numeritos verdes saliendo cada
/// segundo. El golpe directo de la flecha está bien que le pegue —una flecha es
/// una flecha— pero el daño en el tiempo es otra cosa: es algo que le pasa a
/// algo vivo.
///
/// POR QUÉ ES UNA LISTA DE LO QUE SÍ Y NO DE LO QUE NO. Con una lista negra,
/// cada objeto rompible nuevo que alguien invente nacería envenenable hasta que
/// se acuerden de venir a agregarlo acá, y el error sería invisible: un cofre
/// envenenándose no rompe nada, solo se ve mal. Con una lista blanca, lo peor
/// que puede pasar al olvidarse es que un enemigo nuevo no se queme — que se
/// nota enseguida porque alguien lo prueba.
///
/// EL CENTRO DE ENERGÍA ENTRA. No está vivo en el sentido literal, pero el
/// juego ya lo trata como un cuerpo: tiene barra de vida, lo cura el reset de
/// ronda, y los enemigos rojos de la Ronda de Asalto lo queman a propósito (ver
/// `AssaultFlames`). Dejarlo afuera contradiría cosas que ya se decidieron.
/// </summary>
public static class StatusEffectTargets
{
    /// <summary>True si a esto se le pueden aplicar efectos en el tiempo.</summary>
    public static bool CanReceiveBodyEffects(Component target)
    {
        if (target == null) return false;

        if (target.CompareTag("Player")) return true;
        if (target.CompareTag("EnergyCenter")) return true;

        // Cualquier cosa que camine usa `GoblinAI`, incluidos los convertidos
        // en aliados por una Flecha de Luz: cambiar de bando no cambia que
        // tengan cuerpo.
        return target.GetComponent<GoblinAI>() != null;
    }
}
