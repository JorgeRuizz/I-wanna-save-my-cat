using UnityEngine;

/// <summary>
/// Con el espejo roto, las Grietas se ensañan.
///
/// ====================== POR QUÉ SE ENSAÑAN ======================
///
/// El cristal roto es una herida abierta del otro lado, y del otro lado se
/// nota. Mientras no lo repares, las Grietas te maldicen tres veces más
/// seguido y te tiran meteoritos sin parar (ver `PredictiveMeteorBarrage`).
///
/// Mecánicamente, es lo que le da urgencia a la reparación. Hasta ahora el
/// cristal roto era una molestia visual con un peaje: podías convivir con él
/// toda la partida si no te importaba ver medio borroso. Con las Grietas
/// encima, convivir cuesta, y el jugador tiene un motivo para gastar monedas
/// en algo que no le da ni vida ni daño.
///
/// ====================== EL TRES NO SALE DE DIVIDIR POR TRES ======================
///
/// Y esto hubo que medirlo para verlo (ver `Tools/sim_meteoro_predictivo.py`).
/// El primer intento dividía por tres todas las esperas: el reloj de la
/// Grieta, la espera de la marca y el descanso. Resultado medido: **1.9 veces
/// más maldiciones**, no tres.
///
/// El motivo es que el ciclo de una maldición no es espera: son unos 25
/// segundos de maldición PUESTA más las esperas. Dividir las esperas por tres
/// no toca esos 25 segundos, y el ciclo nunca baja de ahí por mucho que se
/// acorte todo lo demás. Acortar también la maldición en sí habría sido peor:
/// tres maldiciones más cortas no se sienten como más castigo, se sienten
/// como el mismo castigo repartido.
///
/// Así que lo que se acorta es TODO LO QUE NO ES LA MALDICIÓN, hasta casi
/// cero:
///
/// - **No te marca.** Desaparece la espera de 10 a 25 segundos entre que la
///   Grieta te señala y la maldición se cobra. Y es mejor ficcionalmente que
///   como estaba: con el cristal roto la Grieta deja de jugar con vos y te
///   cobra en el momento.
/// - **Casi no descansa.** Los 30 segundos obligatorios entre maldición y
///   maldición pasan a un par.
/// - **Y dispara más seguido**, que por sí solo no hacía nada: `RiftCurse.Arm`
///   rechaza cualquier tiro que llegue durante el descanso, así que acelerar
///   los disparos sin tocar el descanso daba 1.1 veces más. Hace falta igual,
///   para que no se pierda tiempo esperando el próximo tiro.
///
/// Medido así da **2.9 veces más**, que es el tres pedido.
/// </summary>
public static class ShatteredMirrorRage
{
    /// <summary>Cuántas veces más seguido disparan las Grietas su marca.
    ///
    /// SEIS Y NO TRES, aunque el pedido sea "tres veces más maldiciones". No
    /// es lo mismo: los disparos que caen mientras hay una maldición en curso
    /// los rechaza `RiftCurse.Arm` y se pierden. Disparar el doble de seguido
    /// es lo que hace que, apenas la anterior se va, el próximo tiro ya esté
    /// ahí en vez de hacerse esperar diez segundos más. Medido, es lo que
    /// lleva el resultado de 2.5 a 2.9.</summary>
    public const float ShotRateMultiplier = 6f;

    /// <summary>Lo que espera una maldición entre que te marca y que se
    /// cobra. Prácticamente nada: la Grieta ya no te marca, te cobra.</summary>
    public static readonly Vector2 ArmedSeconds = new Vector2(0f, 0.5f);

    /// <summary>El descanso obligatorio entre una maldición y la siguiente.
    ///
    /// CASI CERO. Los 30 segundos normales existen para que "dos Grietas
    /// vivas no encadenen maldiciones sin aire en el medio" — y encadenarlas
    /// es exactamente lo que corresponde cuando hay una herida abierta de la
    /// que alimentarse. No puede ser cero del todo: `RiftCurse` solo sostiene
    /// una por vez y los efectos de la que se va necesitan un cuadro para
    /// deshacerse.</summary>
    public const float CooldownSeconds = 0.5f;

    public static bool Active => MirrorShatterEffect.Active;

    /// <summary>Lo que tiene que esperar la marca, según esté el cristal roto
    /// o no.</summary>
    public static float ArmedWait(float normalMin, float normalMax)
    {
        return Active
            ? Random.Range(ArmedSeconds.x, ArmedSeconds.y)
            : Random.Range(normalMin, normalMax);
    }

    /// <summary>El descanso, según esté el cristal roto o no.</summary>
    public static float Cooldown(float normal)
    {
        return Active ? CooldownSeconds : normal;
    }

    /// <summary>Acelera el reloj de disparo de la Grieta.</summary>
    public static float Hasten(float seconds)
    {
        return Active ? seconds / ShotRateMultiplier : seconds;
    }
}
