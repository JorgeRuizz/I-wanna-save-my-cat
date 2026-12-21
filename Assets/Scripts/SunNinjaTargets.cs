using UnityEngine;

/// <summary>
/// A quién le apunta el Ninja del Sol y qué le corta el paso.
///
/// ====================== POR QUÉ FILTRA A `EnemyTargeting` ======================
///
/// `EnemyTargeting.GetHealth` es el embudo de "esto es un enemigo válido" de
/// TODO el juego, y por eso contesta que sí también a las Grietas, a la jaula
/// del gato y a los escarabajos: son enemigos, y una explosión o un rayo
/// tienen que alcanzarlos.
///
/// Esta habilidad no. El pedido es explícito: "busca enemigos vivos que se
/// MUEVEN por el mapa. Filtra explícitamente los demás resultados de ese
/// helper". Y el motivo se entiende solo mirando para qué sirve la
/// habilidad — las cinco estrellas existen para sacarse enemigos de encima:
/// interrumpir un ataque, mandar a alguien al lugar equivocado, empujarlo una
/// loseta. Nada de eso significa nada contra un portal clavado en el piso o
/// contra una jaula. Gastar una ráfaga de cinco en la Grieta mientras el
/// goblin te muerde sería exactamente lo contrario de lo que la habilidad
/// promete.
///
/// SE FILTRA ACÁ Y NO EN `EnemyTargeting`: sacar la Grieta de allá dejaría
/// ciegas a las explosiones, al rayo y a la daga del Centro. El embudo está
/// bien como está; la que tiene un criterio más angosto es esta habilidad, y
/// el criterio angosto vive con ella.
/// </summary>
public static class SunNinjaTargets
{
    /// <summary>El Health de este collider si es blanco del Ninja del Sol, y
    /// null si no.</summary>
    public static Health Resolve(Component hit)
    {
        if (hit == null) return null;

        Health health = EnemyTargeting.GetHealth(hit);
        if (health == null) return null;

        // Los tres que el embudo acepta y esta habilidad no: el portal, la
        // jaula y cualquier otro blanco quieto que se sume mañana. Se
        // pregunta por lo que SE MUEVE y se descarta el resto, no al revés:
        // una lista de exclusiones se queda vieja al siguiente enemigo nuevo.
        if (health.GetComponent<GoblinAI>() != null) return health;
        if (health.GetComponent<RiftScarab>() != null) return health;

        return null;
    }

    public static Health Resolve(Collider2D hit)
    {
        return Resolve((Component)hit);
    }

    /// <summary>Si esto le corta el paso a una estrella.
    ///
    /// ====================== LA CAPA 8 Y, ADEMÁS, LO QUE NO ES TRIGGER ======================
    ///
    /// La capa 8 ("Obstacles") es el criterio que ya usa el juego para
    /// "¿puede pasar un proyectil?" — es contra lo que traza su línea el
    /// goblin arquero antes de disparar (`GoblinAI.projectileObstacleLayerMask`).
    ///
    /// Pero el pedido nombra cajas, espejos y puertas, y ésos no viven todos
    /// en esa capa: son objetos con su propio collider sólido. Así que vale
    /// también cualquier collider que no sea trigger — un trigger es, por
    /// definición, algo por lo que se pasa.
    ///
    /// LAS EXCEPCIONES SON TODAS "ESTO NO DEBERÍA FRENAR UN TIRO MÍO":
    ///
    /// - El jugador, que es de donde sale la estrella.
    /// - Un enemigo convertido en aliado. Ya dejó de ser blanco; si además
    ///   tapara el tiro, el premio por convertirlo sería un escudo para el
    ///   bando contrario.
    /// - El Centro de Energía, por lo mismo que las flechas le pasan por
    ///   encima de cerca (ver `Arrow.OnTriggerEnter2D`).
    /// - Los huecos, que son trigger pero se nombran igual porque es el
    ///   mismo criterio que usa todo el resto del juego para ignorarlos.
    /// - El loot, que es trigger y además es del jugador.</summary>
    public static bool IsSolid(Collider2D hit)
    {
        if (hit == null) return false;
        if (hit.CompareTag("Player") || hit.CompareTag("Hole")) return false;
        if (hit.GetComponentInParent<EnergyCenterEffects>() != null) return false;
        if (hit.GetComponentInParent<PickupBase>() != null) return false;

        GoblinAI goblin = hit.GetComponentInParent<GoblinAI>();
        if (goblin != null) return false;

        RiftScarab scarab = hit.GetComponentInParent<RiftScarab>();
        if (scarab != null) return false;

        return hit.gameObject.layer == ObstacleLayer || !hit.isTrigger;
    }

    /// <summary>La capa "Obstacles" de este proyecto. Es la misma que ya
    /// tienen escritas el Aura de Espinas, el Vampiro Acompañante, el Hueso
    /// Rebotante y la línea de tiro del goblin arquero.</summary>
    public const int ObstacleLayer = 8;

    /// <summary>La máscara, para los trazados de línea.</summary>
    public const int ObstacleMask = 1 << ObstacleLayer;

    /// <summary>Si desde `from` se puede tirar a `to` sin pared en el medio.
    ///
    /// SE MIDE DESDE EL PUNTO REAL DE LANZAMIENTO (pedido): si se midiera
    /// desde el centro del jugador, una estrella que sale de su mano podría
    /// nacer del otro lado de una esquina.</summary>
    public static bool HasLineOfFire(Vector2 from, Vector2 to)
    {
        return Physics2D.Linecast(from, to, ObstacleMask).collider == null;
    }
}
