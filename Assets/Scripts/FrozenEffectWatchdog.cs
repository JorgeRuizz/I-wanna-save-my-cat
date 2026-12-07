using UnityEngine;

/// <summary>
/// El límite de vida de un efecto que se quedó congelado.
///
/// ====================== EL DEFECTO QUE CIERRA ======================
///
/// Reporte: "hay nubes de nieve que se buguean: a veces se quedan pequeñas
/// como trabadas en la animación pero aun con partículas de nieve saliendo
/// de ellas".
///
/// Los tres ataques de nube —Avalancha, Tornados y las nubes de tormenta—
/// tienen cada uno su reloj y se destruyen solos al terminar. Pero TODOS
/// esos relojes viven detrás de la misma guarda:
///
///     if (Time.deltaTime &lt;= 0f) return;
///
/// Esa guarda está bien y existe por un defecto anterior (una nube temblando
/// y soltando partículas con el juego detenido). Lo que no estaba es el otro
/// lado: mientras el tiempo de juego no avance, el efecto NO TIENE NINGÚN
/// LÍMITE DE VIDA. Se queda con la escala, la posición y las partículas del
/// cuadro en que se detuvo — pequeña y a medio inflar, si justo lo agarró
/// durante su animación de entrada— y ahí se queda.
///
/// ====================== POR QUE UN RELOJ DE PARED Y NO OTRA GUARDA ======================
///
/// Porque desde adentro del efecto no se puede distinguir "el juego está
/// pausado" de "algo dejó de avanzar el tiempo y no lo va a soltar": las dos
/// se ven igual, un `deltaTime` en cero. Lo único que las separa es CUÁNTO
/// DURA, y eso solo lo puede medir un reloj que la pausa no toque.
///
/// EL PRECIO, QUE NO ES GRATIS: un jugador que deje el libro abierto más de
/// `StuckSeconds` pierde la nube que estaba cayendo. Se banca sin dudar —
/// perder un ataque es un cuadro de gameplay; una nube clavada en la
/// pantalla el resto de la partida es un bug que se ve siempre.
///
/// Y AVISA AL LIMPIAR, con el nombre del efecto y cuánto estuvo detenido: la
/// causa de fondo —quién dejó el tiempo en cero— no se puede averiguar desde
/// acá, y una línea en la consola la nombra la próxima vez en vez de
/// obligar a buscarla a ciegas.
/// </summary>
public static class FrozenEffectWatchdog
{
    /// <summary>Cuánto tiempo REAL puede estar detenido un efecto antes de
    /// que se lo considere colgado.
    ///
    /// Generoso a propósito: estos ataques duran segundos, así que cuarenta
    /// y cinco no se rozan jugando ni leyendo un cartel. Lo único que cae
    /// acá es una pausa larga de verdad o un tiempo que no vuelve.</summary>
    public const float StuckSeconds = 45f;

    /// <summary>Si este efecto lleva demasiado tiempo real sin que el juego
    /// avance.
    ///
    /// `lastAdvance` lo guarda el propio efecto: se le pasa por referencia
    /// para no tener que inventarle un componente ni un diccionario a cada
    /// nube. Se llama ANTES de la guarda de `deltaTime`, que es justo la que
    /// impide que el efecto se entere de nada.</summary>
    public static bool IsStuck(ref float lastAdvance, string nombre)
    {
        if (Time.deltaTime > 0f)
        {
            lastAdvance = Time.unscaledTime;
            return false;
        }

        // Primer cuadro con el tiempo ya detenido: todavía no hay desde
        // cuándo medir. Se anota ahora y se empieza a contar desde acá.
        if (lastAdvance <= 0f)
        {
            lastAdvance = Time.unscaledTime;
            return false;
        }

        float detenido = Time.unscaledTime - lastAdvance;
        if (detenido <= StuckSeconds) return false;

        Debug.LogWarning(nombre + ": se limpió por llevar " + detenido.ToString("0")
            + " s reales sin que el tiempo de juego avanzara. Si esto sale "
            + "sin que hubiera una pausa abierta, alguien dejó "
            + "`Time.timeScale` en cero.");

        return true;
    }
}
