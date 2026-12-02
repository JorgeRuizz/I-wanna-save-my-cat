using UnityEngine;

/// <summary>
/// A quién alcanza el Látigo, y a quién le pasa por encima.
///
/// ====================== ES UN LATIGAZO HORIZONTAL, NO UNA EXPLOSION ======================
///
/// El Látigo suelta tiras rectas a la altura de la cintura del mago. Que no
/// le pegue a un escarabajo no es un bug — es lo que pasaría de verdad: el
/// bicho va rozando el piso y la cuerda le pasa por arriba.
///
/// La regla, entonces, es la ALTURA:
///
/// - **De estatura mediana para arriba** (goblins, slimes, esqueletos,
///   tortugas, vampiros a pie, jefes): están en el camino de la cuerda. Les
///   pega.
/// - **Chicos pero volando** (los murciélagos de Grieta): vuelan justo a esa
///   altura. También les pega.
/// - **Chicos y pegados al piso** (ratas, escarabajos, serpientes): la
///   cuerda les pasa por encima. No les pega.
///
/// ====================== POR QUE UNA TABLA Y NO MEDIR EL SPRITE ======================
///
/// Medir el alto del `SpriteRenderer` y comparar contra un umbral suena más
/// general y es peor: el alto del dibujo incluye el aura, la barra de vida y
/// cualquier efecto colgado, cambia con la escala por ronda, y un slime
/// grande y uno chico tendrían distinta respuesta a la misma habilidad sin
/// que el jugador entienda por qué.
///
/// Con una tabla, la regla es la misma todas las veces y se lee de un
/// vistazo. Agregar un enemigo nuevo es una línea.
///
/// ====================== LA SERPIENTE LA CLASIFIQUE YO ======================
///
/// El pedido nombró explícitamente escarabajos (no les pega), ratas (no les
/// pega) y murciélagos (sí). La serpiente no se nombró: la puse con las
/// ratas porque se arrastra, que es el mismo motivo. Si tiene que recibir
/// latigazos, es sacarla de `SkimsTheFloor`.
/// </summary>
public static class WhipReach
{
    /// <summary>Los que van tan pegados al piso que la cuerda los pasa de
    /// largo. Ver el comentario de la clase.</summary>
    private static bool SkimsTheFloor(ProceduralEnemyKind kind)
    {
        return kind == ProceduralEnemyKind.Rat
            || kind == ProceduralEnemyKind.Scarab
            || kind == ProceduralEnemyKind.Snake;
    }

    /// <summary>Si el latigazo lo alcanza.</summary>
    public static bool CanBeWhipped(Health target)
    {
        if (target == null) return false;

        // ---- los que vuelan a la altura del latigazo ----
        //
        // Chicos, pero justo en el camino. Van primero porque es la
        // excepción a "chico no cuenta", y leerla antes que la regla evita
        // tener que pensar en el orden.
        if (target.GetComponent<RiftVampire>() != null) return true;

        // ---- el escarabajo de Grieta, que roza el suelo ----
        //
        // Se pregunta por el componente y no por el `Kind` porque mientras
        // va en la fila todavía no es una Rata: `BecomeRat` recién lo
        // convierte cuando deserta.
        if (target.GetComponent<RiftScarab>() != null) return false;

        // ---- y el resto, por su dibujo ----
        ProceduralSpriteAnimator animator =
            target.GetComponent<ProceduralSpriteAnimator>();

        if (animator != null && SkimsTheFloor(animator.Kind)) return false;

        return true;
    }
}
