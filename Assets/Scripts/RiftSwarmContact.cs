using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A quién lastima lo que la Grieta escupe en bandada: los escarabajos
/// (`RiftScarab`) y los murciélagos (`RiftVampire`).
///
/// ====================== NO TIENEN OBJETIVO, TIENEN RECORRIDO ======================
///
/// Los dos ataques salen de la Grieta y recorren el piso en línea o en fila.
/// No persiguen a nadie: pasan. Y hasta ahora solo le pegaban al jugador, al
/// Centro y a los aliados, lo que los volvía una cosa rara — una marea de
/// bichos que atraviesa a un goblin sin despeinarlo.
///
/// Lastiman TODO LO QUE TENGA VIDA y esté en el camino, goblins incluidos.
/// Del otro lado no les importa aplastar a los suyos; es el mismo criterio
/// que ya usa el meteorito de las Grietas
/// (`PredictiveMeteorBarrage.Impact`), y el que hace que valga la pena
/// mirar por dónde viene la bandada aunque no venga por vos.
///
/// ====================== POR QUE UN SOLO ARCHIVO ======================
///
/// Porque son dos ataques con la misma regla, y la regla tiene cuatro
/// excepciones fáciles de olvidar en una de las dos copias. Escrita una vez,
/// agregar un tercer enjambre mañana es llamar a esto.
/// </summary>
public static class RiftSwarmContact
{
    /// <summary>Lastima todo lo vivo dentro del radio.
    ///
    /// `self` es la vida del propio bicho, que obviamente no se pega a sí
    /// mismo. `alreadyHit` —opcional— es el registro de a quién ya golpeó
    /// este bicho en su vida: los escarabajos lo usan para pegar una sola
    /// vez por víctima, los murciélagos no lo pasan porque tienen espera.
    ///
    /// Devuelve a cuántos les pegó, que es lo que el simulador mide.</summary>
    public static int HitEverything(Vector2 at, float radius, int damage,
        string sourceName, Sprite icon, Health self,
        HashSet<Health> alreadyHit = null)
    {
        int hits = 0;

        foreach (Collider2D collider in Physics2D.OverlapCircleAll(at, radius))
        {
            if (collider == null) continue;

            Health victim = collider.GetComponentInParent<Health>();
            if (!CanHit(victim, self)) continue;
            if (alreadyHit != null && !alreadyHit.Add(victim)) continue;

            victim.TakeDamage(damage, at, sourceName, icon);
            hits++;
        }

        return hits;
    }

    /// <summary>Las cuatro excepciones, en un solo lugar.</summary>
    public static bool CanHit(Health victim, Health self)
    {
        if (victim == null || victim == self) return false;
        if (victim.CurrentHealth <= 0) return false;

        // 1 y 2. LA PROPIA BANDADA. Una marea que se mata sola se deshace
        // antes de llegar a ningún lado, y además cada escarabajo está
        // literalmente pegado al de al lado.
        if (victim.GetComponent<RiftScarab>() != null) return false;
        if (victim.GetComponent<RiftVampire>() != null) return false;

        // 3. LA GRIETA QUE LOS ESCUPIÓ. Que su propio ataque le baje la vida
        // sería la forma más tonta de ganar el nivel: pararse al lado y
        // esperar.
        if (victim.GetComponent<SpawnPointObjective>() != null) return false;

        return true;
    }
}
