using UnityEngine;

/// <summary>
/// El cartel de "¡Falló!" que sale cuando un golpe no llega, y el límite de
/// cuántos caben en pantalla.
///
/// ====================== POR QUE SE SACO DEL GATO ======================
///
/// Esto vivía adentro de `LuckyCatDodge`, que era el único que esquivaba. Con
/// el Escudo hay dos, y de las dos cosas que había que compartir, la que
/// importa es la segunda:
///
///   EL DIBUJO, para que las dos esquivas se lean igual. Un golpe que no
///   llegó es un golpe que no llegó: si el gato lo dice en dorado y el escudo
///   en otro color, el jugador tiene que aprender dos idiomas para la misma
///   noticia. Es el mismo argumento que `HitFeedback.ShowHealPopup`, que usa
///   el mismo cartel para la Flecha de Rayo y para los Orbes.
///
///   EL LIMITE, que ES compartido o no es límite. Tres carteles por segundo
///   era la cuenta del gato solo; con dos sistemas contando por separado
///   salen seis, que es exactamente el amontonamiento que el límite vino a
///   sacar. La pantalla es una, y el presupuesto de carteles también.
///
/// ====================== Y EL CARTEL NO ES NUEVO ======================
///
/// Es el mismo `DamageNumber` que dibuja los "-5", con su sobrecarga de texto
/// libre. Nada de una fuente nueva ni de un prefab nuevo: el jugador tiene
/// que leer el fallo en el mismo lugar y con la misma letra donde lee el
/// daño.
/// </summary>
public static class MissPopup
{
    /// <summary>El dorado del gato, que fue el primero que esquivó. Lo usan
    /// las dos esquivas: ver el comentario de arriba.</summary>
    private static readonly Color MissColor = new Color(1f, 0.85f, 0.38f);

    /// <summary>Lo que se lee cuando el golpe falla. Corto, porque el cartel
    /// dura lo que dura un "-5" y compite con la pelea.</summary>
    private const string MissText = "¡Falló!";

    // ====================== CUANTOS "¡FALLO!" CABEN ======================
    //
    // El gato esquiva el 77% de los golpes, y en una pelea cargada le pegan
    // muchas veces por segundo: la pantalla se llenaba de carteles dorados
    // tapando el combate. Tres por segundo alcanzan para que se entienda que
    // está esquivando y no borran lo que pasa detrás.
    //
    // LO QUE SE LIMITA ES EL CARTEL, NO LA ESQUIVA. Quien pregunta sigue
    // esquivando y el golpe se sigue perdiendo: pasar de los tres solo
    // significa que ese no se anuncia. Atar la mecánica al dibujo sería
    // convertir un límite visual en una pérdida de vida.
    private const int MaxPerSecond = 3;

    /// <summary>Cuándo salió cada uno de los últimos tres carteles.
    ///
    /// Ventana DESLIZANTE y no un contador que se reinicia cada segundo: con
    /// el contador se podían ver tres al final de un segundo y tres al
    /// principio del siguiente —seis casi juntos— que es justo el
    /// amontonamiento que esto viene a sacar. Guardando los tres últimos, el
    /// cuarto espera a que el más viejo cumpla el segundo.</summary>
    private static readonly float[] lastShown = { -99f, -99f, -99f };
    private static int nextSlot;

    private static bool CanShow()
    {
        float now = Time.time;
        if (now - lastShown[nextSlot] < 1f) return false;

        lastShown[nextSlot] = now;
        nextSlot = (nextSlot + 1) % MaxPerSecond;

        return true;
    }

    /// <summary>Anuncia que ese golpe no llegó, si queda lugar en pantalla.</summary>
    public static void Show(Vector2 at)
    {
        if (!CanShow()) return;

        DamageNumber prefab = HitFeedback.FindSharedDamageNumberPrefab();
        if (prefab == null) return;

        DamageNumber popup = Object.Instantiate(prefab,
            new Vector3(at.x, at.y + 0.6f, 0f), Quaternion.identity);

        // La misma escala que un número de daño (1), no la chica de las
        // frases largas: "¡Falló!" es corto y tiene que pesar lo mismo que
        // el "-5" que reemplaza.
        popup.Setup(MissText, MissColor, -1f, 1f);
    }
}
