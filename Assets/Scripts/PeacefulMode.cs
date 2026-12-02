using UnityEngine;

/// <summary>
/// El piso está limpio: no queda nada contra qué pelear, así que nada pelea.
///
/// EL PROBLEMA QUE RESUELVE. Cuando caen las tres Grietas, el piso se vacía —
/// pero el jugador sigue teniendo encima una docena de habilidades que se
/// disparan solas cada pocos segundos, y los Centros siguen tirando dagas,
/// rayos y púas contra nadie. El resultado es una sala vacía en la que no para
/// de pasar algo: ruido constante, pantalla llena de efectos, y ninguno
/// significa nada. Es exactamente el momento en que el jugador tendría que
/// poder respirar y acomodar sus cosas antes de bajar, y es el más agitado de
/// todo el nivel.
///
/// SE APAGA LO AUTOMATICO, NO LO QUE EL JUGADOR PIDE. Disparar, la daga, las
/// habilidades que se activan a mano: todo sigue igual. Lo que se calla es
/// únicamente lo que salía solo — que es lo único que no tiene a quién
/// apuntarle.
///
/// LA EXCEPCION DEL GATITO, Y POR QUE NO ES UNA EXCEPCION DE VERDAD. Un gatito
/// enjaulado SI es algo contra lo que pelear: su jaula hay que romperla. Así
/// que acercarse a uno vuelve a encender todo. Visto así, la regla no tiene
/// excepciones: el modo pacífico es "no hay blancos", y una jaula es un blanco.
///
/// POR QUE SE EVALUA CADA TANTO Y NO CADA CUADRO. Contestar esto cuesta
/// recorrer la escena buscando enemigos y gatos, y lo preguntan doce
/// habilidades por cuadro. El estado cambia como mucho una vez cada varios
/// segundos, así que se calcula a intervalos y se reparte la respuesta
/// cacheada.
/// </summary>
public static class PeacefulMode
{
    /// <summary>Cada cuánto se vuelve a preguntar. Corto como para que entrar
    /// y salir del radio de un gatito se sienta inmediato, largo como para no
    /// barrer la escena sesenta veces por segundo.</summary>
    private const float EvaluateInterval = 0.4f;

    /// <summary>Qué tan cerca hay que estar de una jaula para que el jugador
    /// vuelva a armarse.
    ///
    /// Generoso a propósito: tiene que encenderse ANTES de que el jugador
    /// llegue, o las primeras habilidades saldrían recién cuando ya está
    /// pegado a la jaula y se leería como que tardan en reaccionar.</summary>
    private const float CatWakeRadius = 7f;

    private static float timer;
    private static bool active;

    /// <summary>True cuando no queda nada que pelear en el piso.</summary>
    public static bool Active
    {
        get
        {
            Evaluate();
            return active;
        }
    }

    private static void Evaluate()
    {
        // `unscaledTime` y no `time`: con el juego pausado el reloj normal no
        // avanza, y entonces la primera consulta después de cerrar un menú
        // seguiría devolviendo lo que se calculó antes de abrirlo.
        if (Time.unscaledTime < timer) return;

        timer = Time.unscaledTime + EvaluateInterval;

        active = ComputeActive();
    }

    private static bool ComputeActive()
    {
        // CUALQUIER ENEMIGO VIVO ALCANZA. No se mira si las Grietas cayeron
        // sino si queda alguien: son casi lo mismo, pero no exactamente —
        // pueden quedar rezagados de la última tanda caminando por el mapa, y
        // apagar las habilidades con esos todavía sueltos sería dejar al
        // jugador desarmado justo contra los que sí importan.
        GoblinAI[] enemies = Object.FindObjectsOfType<GoblinAI>();

        for (int i = 0; i < enemies.Length; i++)
        {
            if (enemies[i] == null || !enemies[i].enabled) continue;

            Health health = enemies[i].GetComponent<Health>();
            if (health != null && health.CurrentHealth <= 0) continue;

            return false;
        }

        // Y una jaula cerca vuelve a contar como blanco (ver el comentario de
        // la clase).
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject == null) return true;

        Vector2 playerPosition = playerObject.transform.position;

        TrappedCat[] cats = Object.FindObjectsOfType<TrappedCat>();

        for (int i = 0; i < cats.Length; i++)
        {
            if (cats[i] == null || !cats[i].IsCaged) continue;

            if (Vector2.Distance(playerPosition, cats[i].transform.position) <= CatWakeRadius) return false;
        }

        return true;
    }
}
