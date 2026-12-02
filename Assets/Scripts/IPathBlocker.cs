using UnityEngine;

/// <summary>
/// Algo que el jugador pone en medio del camino y que los enemigos pueden
/// ROMPER o RODEAR.
///
/// POR QUÉ EXISTE. La Barricada ya traía toda la decisión interesante —
/// comparar lo que cuesta dar la vuelta contra lo que cuesta romper, y romper
/// solo cuando el rodeo sale caro o no hay rodeo (ver
/// `GoblinAI.RecomputePathTowards`)—. La Reja de Hierro necesita exactamente
/// esa misma decisión, y las tres reglas que se pidieron para ella salen de ahí
/// sin escribir una línea de IA nueva:
///
/// - *Sala sellada → atacan las barras*: sin rodeo posible, romper siempre gana.
/// - *Dos objetivos cerca → prefieren el que tiene el camino libre*: el camino
///   al jugador no cruza la reja, así que es más barato y gana solo.
/// - *Rodeo corto → le sacan la vuelta; rodeo largo → rompen*: es literalmente
///   la comparación de costo.
///
/// Así que en vez de duplicar esa lógica para la reja, lo que se generalizó fue
/// el registro: `BarricadeGrid` pasa a guardar cualquier cosa que implemente
/// esto. Duplicar la decisión habría significado dos versiones de la parte más
/// delicada del pathfinding, condenadas a separarse con el tiempo.
/// </summary>
public interface IPathBlocker
{
    /// <summary>Ya lo rompieron: deja de bloquear.</summary>
    bool IsBroken { get; }

    /// <summary>Está puesto de verdad (no es una vista previa ni un fantasma).</summary>
    bool IsPlaced { get; }

    /// <summary>Su vida, para que quien lo ataque sepa a qué pegarle. Puede ser
    /// null: un bloqueador sin vida es indestructible y los enemigos solo
    /// podrán rodearlo.</summary>
    Health BlockerHealth { get; }

    /// <summary>El punto del bloqueador MAS CERCANO a quien lo quiere golpear.
    ///
    /// Existe por un bug concreto. Quien ataca una barrera mide si ya llego
    /// comparando su distancia contra la posicion del bloqueador, y para la
    /// Barricada eso alcanzaba: ocupa una sola celda, asi que su transform ES
    /// el lugar donde esta. La Reja de Hierro ocupa hasta ocho celdas con UN
    /// solo componente cuyo transform queda en una punta — un enemigo paradito
    /// frente al medio del tramo estaba a siete celdas de ese transform, nunca
    /// se daba por llegado, y se quedaba ahi sin pegarle a una reja que tenia
    /// pegada a la cara.
    ///
    /// Con esto, cada bloqueador contesta por su propia forma.</summary>
    Vector2 ClosestPoint(Vector2 from);

    /// <summary>Lo da `Component` sin que nadie tenga que escribirlo: todo lo
    /// que implementa esto es un MonoBehaviour.</summary>
    Transform transform { get; }
}
