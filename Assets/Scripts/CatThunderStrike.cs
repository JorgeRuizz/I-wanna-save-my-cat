using UnityEngine;

/// <summary>
/// El contraataque del gatito rescatado: mientras el powerup está activo, el
/// gato NO deja que las Grietas se defiendan gratis.
///
/// CÓMO SE LEE LA ESCENA, que es lo que decidió todo lo demás. El jugador le
/// pega a la Grieta, la Grieta se defiende y escupe nubes, las nubes suben al
/// borde de la pantalla y tiran su primer ataque — y recién AHÍ el gato
/// reacciona y les contesta. Se espera el primer ataque a propósito: si el
/// gato bajara las nubes al aparecer, el jugador nunca vería de qué se salvó y
/// el contraataque no se sentiría como una defensa, solo como que las nubes no
/// funcionan. Dejando pasar el primer golpe, la secuencia cuenta algo: te
/// atacaron, y el gato se dio vuelta a mirar quién fue.
///
/// POR QUÉ UN RAYO SOSTENIDO Y NO UN GOLPE. El rayo dura un segundo entero
/// (`BoltDuration`) con la nube clavada en el aire sin poder atacar ni
/// moverse. No la parte al medio: la CARGA. Ese segundo es lo que convierte el
/// efecto en "alto voltaje controlado" en lugar de un chispazo — se ve al gato
/// sosteniendo el chorro, a la nube inflándose de estática, y el reventón
/// llega como consecuencia y no como el evento. Un rayo instantáneo sería más
/// barato de hacer y contaría la mitad.
///
/// POR QUÉ VIVE ACÁ Y NO EN `TrappedCat`. `TrappedCat` ya es el archivo más
/// grande de la familia, y esto es el cruce de tres cosas que no se conocen
/// entre sí (el gato, las nubes de tormenta y las monedas). Metido en un lado
/// o en el otro, obligaría al gato a saber de tormentas o a la nube a saber de
/// gatos; acá en el medio, cada uno expone lo mínimo y es este archivo el que
/// los junta.
/// </summary>
public static class CatCounterStrike
{
    /// <summary>Cuánto dura el rayo encima de la nube. Es el mismo número para
    /// las tres cosas que pasan en ese rato — el chorro, el aturdimiento y el
    /// inflado — porque las tres SON el mismo momento: si se separaran, la
    /// nube explotaría antes o después de que el rayo se apague y se perdería
    /// la relación de causa.</summary>
    public const float BoltDuration = 1f;

    /// <summary>La nube pide el contraataque después de su primer disparo. Si
    /// no hay gato suelto no pasa nada y la tormenta sigue su curso normal;
    /// devuelve true solo cuando el rayo salió de verdad, y es ahí donde la
    /// nube se da por aturdida.</summary>
    public static bool TryZap(AngryCloud cloud)
    {
        if (cloud == null) return false;

        TrappedCat cat = TrappedCat.ActiveEscort;
        if (cat == null) return false;

        cat.BraceForThunder(BoltDuration);
        HighVoltageBolt.Fire(cat.transform, cat.BoltAnchor, cloud.transform, BoltDuration, cat.GlowColor);

        return true;
    }
}
