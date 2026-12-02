using UnityEngine;

/// <summary>
/// Las 32 frases que dice el gato brillante al dejarte en el piso otra vez
/// (ver `RespawnCatCinematic`).
///
/// LA REGLA QUE LAS ESCRIBE: ANIMAR SIN CULPAR. El jugador acaba de morir, que
/// ya es castigo suficiente y además ya se lo contó el juego. Ninguna frase
/// dice que lo hizo mal, ninguna le pide que se esfuerce más, ninguna le
/// recuerda lo que perdió. Lo que hacen es lo contrario: señalar lo que SIGUE
/// estando — lo aprendido, el camino, el que espera abajo.
///
/// POR ESO SON TAN CORTAS. Un consuelo largo se lee como un sermón, y un
/// sermón después de morir es peor que el silencio. Casi todas caben en un
/// renglón; la más larga tiene diecisiete palabras y es la excepción que
/// confirma el tono.
///
/// Español neutro de México y vocabulario de la torre (PLAN 6.1): se BAJA, hay
/// pisos, hay enemigos, hay alguien esperando en el fondo. Nada de "nivel",
/// "intento" ni "partida" — ese es idioma de menú, no de torre.
///
/// NO SE REPITE LA ÚLTIMA. `Next()` se acuerda de cuál dijo recién, porque
/// escuchar dos veces seguidas la misma frase justo después de morir dos veces
/// seguidas es la forma más rápida de que el gato deje de sonar vivo.
/// </summary>
public static class RespawnCatPhrases
{
    private static readonly string[] All =
    {
        "El fondo también es un suelo. Empuja.",
        "Te vi pelear. Eso no lo borra una caída.",
        "La torre tiene memoria, y ya te conoce.",
        "Abajo nadie te está contando los intentos.",
        "Sigo aquí. Esa parte no cambia.",
        "Te levantas distinto cada vez, aunque no lo notes.",
        "Guarda el enojo: abajo hace falta.",
        "No llegaste tan lejos por suerte.",
        "Un paso más de los que diste ayer.",
        "El camino de vuelta ya te lo sabes.",
        "Estoy orgulloso, y eso no se gasta.",
        "Nadie baja esta torre a la primera.",
        "Cada caída te enseñó un piso.",
        "Lo que aprendiste no se cayó contigo.",
        "Vuelve. Allá abajo te estaban esperando.",
        "La torre no te ganó: te midió.",
        "Otra vez. Y esta vez ya sabes.",
        "Caer rápido también es bajar.",
        "Levántate: abajo hay alguien contando los días.",
        "El miedo pesa menos cuando ya lo cargaste una vez.",
        "No perdiste nada. Tiempo, y tiempo hay.",
        "Un piso menos de misterio.",
        "Lo difícil se va volviendo conocido.",
        "Todavía queda luz en tus flechas.",
        "Respira. La torre sigue ahí, quieta, esperándote.",
        "El que vuelve nunca es el mismo que cayó.",
        "La puerta de abajo no se cerró.",
        "Los valientes también se tropiezan; por eso se sabe que caminaron.",
        "Tu gato sigue esperando allá abajo. Con eso basta.",
        "Nada se rompió que no se arregle caminando.",
        "La próxima vez vas a reconocer el golpe antes de que llegue.",
        "No es volver a empezar: es seguir.",
        "Dos pasos atrás siguen siendo pasos.",
        "La torre es larga. Tú eres terco.",
        "Guarda el aire para el piso que viene.",
        "Cada vuelta te va a costar menos.",
        "Bajaste hasta aquí. Eso no te lo quita nadie.",
        "Te dejo donde nadie mira. Tómate tu momento.",
        "Las torres se bajan despacio.",
        "Desde aquí arriba se ve todo. Vas bien.",
        "Lo que te mató una vez ya no es nuevo.",
        "Vamos. Todavía te queda camino.",

        // ====================== LO DIFICIL VALE LA PENA ======================
        //
        // Pedido: sumar frases sobre la dificultad misma. Las de arriba
        // hablan de ESTA caída; estas hablan de por qué el camino es así.
        //
        // El tono no cambia —el Gato nunca compadece— pero el ángulo sí: en
        // vez de "no pasa nada", dicen "pasa, y por eso vale". Mismo español
        // neutro de México y mismas frases cortas: se leen mientras el
        // jugador está volviendo, no en una pantalla de pausa.
        "Si fuera fácil, cualquiera tendría su gato de vuelta.",
        "Lo que no cuesta no se recuerda. Esto lo vas a recordar.",
        "La torre no se hizo para pasarla de una. Se hizo para esto.",
        "Cada vez tardas menos en llegar hasta aquí. Yo llevo la cuenta.",
        "Lo difícil no es un error del camino. Es el camino.",
        "Empezaste batallando. Sigues batallando. La diferencia es dónde.",
        "Nadie baja una torre sin caerse de ella primero.",
        "El premio está del otro lado de la parte fea. Siempre está ahí.",
        "No es fácil. Nunca dije que lo fuera. Dije que valía.",
        "Esto que ahora te cuesta, en tres pisos lo vas a hacer sin mirar.",
    };

    public static int Count => All.Length;

    private static int lastIndex = -1;

    public static string Next()
    {
        if (All.Length == 0) return string.Empty;
        if (All.Length == 1) return All[0];

        int index;
        do
        {
            index = Random.Range(0, All.Length);
        }
        while (index == lastIndex);

        lastIndex = index;
        return All[index];
    }

    /// <summary>Cuánto tiene que quedarse en pantalla ESA frase.
    ///
    /// DOS SEGUNDOS EL PISO, y de ahí para arriba según lo que haya que leer.
    /// Un tiempo fijo para las 33 sería injusto en los dos sentidos: "Empuja."
    /// se lee en un parpadeo y quedaría colgada, y la de diecisiete palabras se
    /// cortaría a la mitad. Se cuenta por palabras y no por letras porque es lo
    /// que de verdad se lee de un vistazo.</summary>
    public static float ReadSecondsFor(string phrase)
    {
        if (string.IsNullOrEmpty(phrase)) return 2f;

        int words = phrase.Split(new[] { ' ', '\n' }, System.StringSplitOptions.RemoveEmptyEntries).Length;

        return Mathf.Clamp(2f + (words - 4) * 0.28f, 2f, 5f);
    }
}
