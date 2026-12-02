using UnityEngine;

/// <summary>
/// El jugador electrocutado: quieto, chisporroteando y sin poder hacer nada.
///
/// NO SE INVENTÓ UN BLOQUEO NUEVO. Lo que impide moverse y usar habilidades es
/// `PlayerInputLock`, el mismo interruptor que ya existía para el libro de los
/// minijuegos — y existe exactamente por esto: es un estado en el que el
/// jugador sigue vivo, sigue recibiendo daño y sigue siendo un blanco, pero no
/// maneja a su mago. Todas las lecturas de tecla del juego ya lo consultan
/// (ver su comentario), así que bloquear "movimiento Y poderes Y habilidades"
/// son dos líneas, no doce.
///
/// SE ACUMULA EXTENDIENDO, NO APILANDO. Si llega un segundo rayo mientras el
/// jugador todavía está tieso, no se toma un segundo bloqueo: se estira el que
/// ya hay, y solo si el nuevo dura más. Apilando, dos rayos dejarían el
/// contador de `PlayerInputLock` en dos y una sola liberación no alcanzaría —
/// el jugador quedaría paralizado para siempre, que es el peor bug posible de
/// este componente.
///
/// POR ESO HAY UN SOLO COMPONENTE Y NO UNO POR RAYO. `Apply` busca el que ya
/// está puesto antes de agregar otro.
///
/// SE SUELTA PASE LO QUE PASE. `OnDisable` devuelve el bloqueo, así que morir
/// electrocutado, cambiar de piso o reiniciar la escena no pueden dejar al
/// mago sin controles. Es la misma red de seguridad que usa la ventana del
/// libro.
/// </summary>
public class ShockStun : MonoBehaviour
{
    /// <summary>El morado de la Grieta. Es el mismo de sus maldiciones (ver
    /// `RiftCurseProjectile`), así que el jugador reconoce de quién es el
    /// ataque sin que nadie se lo diga.</summary>
    private static readonly Color Violet = new Color(0.68f, 0.38f, 1f);
    private static readonly Color VioletPale = new Color(0.86f, 0.72f, 1f);

    /// <summary>Cada cuánto salta una chispa. Corto: lo que se pidió son
    /// "numerosas chispas", y a 0.05 salen unas veinte por segundo.</summary>
    private const float SparkInterval = 0.05f;

    private float remaining;
    private float sparkTimer;
    private bool holdingLock;

    private SpriteRenderer body;
    private Color originalColor;
    private bool savedColor;

    /// <summary>Electrocuta al jugador por esos segundos. Si ya estaba
    /// electrocutado, estira el efecto en vez de empezar otro.</summary>
    public static void Apply(GameObject player, float seconds)
    {
        if (player == null || seconds <= 0f) return;

        ShockStun stun = player.GetComponent<ShockStun>();
        if (stun == null) stun = player.AddComponent<ShockStun>();

        stun.Extend(seconds);
    }

    private void Extend(float seconds)
    {
        // Solo si el nuevo dura más: un rayo rebotado que llega al final de
        // una electrocución larga no tiene por qué acortarla.
        remaining = Mathf.Max(remaining, seconds);

        if (holdingLock) return;

        PlayerInputLock.Acquire();
        holdingLock = true;

        CaptureBody();
    }

    private void CaptureBody()
    {
        if (savedColor) return;

        body = GetComponent<SpriteRenderer>();
        if (body == null) return;

        originalColor = body.color;
        savedColor = true;
    }

    private void Update()
    {
        remaining -= Time.deltaTime;

        if (remaining <= 0f)
        {
            Release();
            Destroy(this);
            return;
        }

        Flicker();
        Sparks();
    }

    /// <summary>El cuerpo parpadea entre su color y el morado.
    ///
    /// RÁPIDO Y SIN PASAR POR EL MEDIO: la onda se redondea a dos valores, así
    /// que el mago salta entre normal y morado en vez de desteñirse. Una
    /// transición suave se lee como "está cambiando de color"; un salto duro
    /// se lee como corriente.</summary>
    private void Flicker()
    {
        if (body == null) return;

        bool lit = Mathf.Sin(Time.time * 38f) > 0f;

        body.color = lit ? Violet : originalColor;
    }

    private void Sparks()
    {
        sparkTimer -= Time.deltaTime;
        if (sparkTimer > 0f) return;

        sparkTimer = SparkInterval;

        // Se reusa el reventón de partículas de siempre (`ArrowFx`): pocas por
        // vez y muy seguido, que es lo que se ve como chisporroteo. Un estallido
        // grande de una sola vez se vería como una explosión.
        ArrowFx.Burst((Vector2)transform.position + Random.insideUnitCircle * 0.35f,
            3, Random.value < 0.5f ? Violet : VioletPale, 0.1f, 0.25f, 0.45f);
    }

    private void Release()
    {
        if (!holdingLock) return;

        holdingLock = false;
        PlayerInputLock.Release();

        if (body != null && savedColor) body.color = originalColor;
    }

    /// <summary>Red de seguridad: un bloqueo que sobrevive a una muerte o a
    /// una recarga dejaría al mago sin controles para siempre.</summary>
    private void OnDisable()
    {
        Release();
    }
}
