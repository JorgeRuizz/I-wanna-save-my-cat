using UnityEngine;

/// <summary>
/// Con el gato rescatado encima, casi todos los golpes al jugador fallan; el
/// Centro comparte la misma esquiva mientras permanezca conectado al Lazo.
///
/// ====================== EL PEDIDO ======================
///
/// (L3-08) "Trapped cat rescatado hace que todo hit que sufra player durante
/// el powerup tenga un 77% de probabilidades de ser un 'miss': en vez de
/// quitarle HP y que el texto diga '-xHP', que salga un miss indicando que
/// el enemigo falló el golpe y que no le hizo daño (…) se supone que es un
/// powerup de los más poderosos que debería aumentar la probabilidad de
/// supervivencia del player aun recibiendo golpes."
///
/// ====================== NO ES INVULNERABILIDAD ======================
///
/// Y la diferencia importa. `Health.IsInvulnerable` es un booleano que
/// miran media docena de sistemas —el veneno, el fuego, la gracia de
/// reaparecer, los efectos que preguntan si vale la pena pegarle— y
/// prenderlo el 77% del tiempo sería cambiarle el estado al jugador, no
/// hacerle fallar golpes. Esto es una ESQUIVA: se tira por golpe, y el golpe
/// que falla no existió.
///
/// ====================== Y EL CARTEL NO ES NUEVO ======================
///
/// Es el mismo `DamageNumber` que dibuja los "-5", con su sobrecarga de
/// texto libre, que ya existía para los carteles de habilidad desbloqueada.
/// Nada de una fuente nueva ni de un prefab nuevo: el jugador tiene que leer
/// el fallo en el mismo lugar y con la misma letra donde lee el daño.
///
/// ====================== DONDE SE PREGUNTA ======================
///
/// En `Health.TakeDamage`, que es por donde entra TODO el daño del juego.
/// Ahí cubre el fuego, el veneno, el contacto, los proyectiles y las
/// trampas sin tocar ninguno de ellos — y sin que ninguno pueda olvidarse.
/// </summary>
public static class LuckyCatDodge
{
    /// <summary>La probabilidad pedida, tal cual.</summary>
    private const float DodgeChance = 0.77f;

    /// <summary>El dorado del gato, el mismo del ícono de su códice y del
    /// resplandor de su botón.</summary>
    private static readonly Color MissColor = new Color(1f, 0.85f, 0.38f);

    /// <summary>Lo que se lee cuando el golpe falla. Corto, porque el cartel
    /// dura lo que dura un "-5" y compite con la pelea.</summary>
    private const string MissText = "¡Falló!";

    /// <summary>True si este golpe lo esquivó el gato — y entonces no pasa
    /// nada más: ni daño, ni empujón, ni sonido, ni animación de golpe.</summary>
    public static bool Absorbs(Health health, Vector2 sourcePosition)
    {
        if (health == null || !LuckyCatBuff.Active) return false;

        bool player = health.CompareTag("Player");
        EnergyCenterEffects center = player ? null : health.GetComponent<EnergyCenterEffects>();
        bool bondedCenter = center != null
            && TrappedCat.ActiveEscort != null
            && StaticPullAbility.IsConnectedTo(center);

        // El poder normalmente protege al jugador. Tras liberar al gato,
        // también comparte la esquiva con el Centro mientras el lazo esté
        // realmente conectado; el resto de aliados conserva su comportamiento.
        if (!player && !bondedCenter) return false;

        if (Random.value > DodgeChance) return false;

        ShowMiss(health.transform.position);
        return true;
    }

    // ====================== CUANTOS "¡FALLO!" CABEN ======================
    //
    // El gato esquiva el 77% de los golpes, y en una pelea cargada le pegan
    // muchas veces por segundo: la pantalla se llenaba de carteles dorados
    // tapando el combate. Tres por segundo alcanzan para que se entienda que
    // esta esquivando y no borran lo que pasa detras.
    //
    // LO QUE SE LIMITA ES EL CARTEL, NO LA ESQUIVA. `Absorbs` sigue
    // devolviendo true y el golpe se sigue perdiendo: pasar de los tres solo
    // significa que ese no se anuncia. Atar la mecanica al dibujo seria
    // convertir un limite visual en una perdida de vida.
    private const int MaxMissesPerSecond = 3;

    /// <summary>Cuando salio cada uno de los ultimos tres carteles.
    ///
    /// Ventana DESLIZANTE y no un contador que se reinicia cada segundo: con
    /// el contador se podian ver tres al final de un segundo y tres al
    /// principio del siguiente —seis casi juntos— que es justo el amontonamiento
    /// que esto viene a sacar. Guardando los tres ultimos, el cuarto espera a
    /// que el mas viejo cumpla el segundo.</summary>
    private static readonly float[] lastMisses = { -99f, -99f, -99f };
    private static int nextMissSlot;

    private static bool CanShowMiss()
    {
        float now = Time.time;
        if (now - lastMisses[nextMissSlot] < 1f) return false;

        lastMisses[nextMissSlot] = now;
        nextMissSlot = (nextMissSlot + 1) % MaxMissesPerSecond;

        return true;
    }

    private static void ShowMiss(Vector2 at)
    {
        if (!CanShowMiss()) return;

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
