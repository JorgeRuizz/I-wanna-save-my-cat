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
/// ====================== EL CARTEL ES COMPARTIDO ======================
///
/// El "¡Falló!" y el límite de cuántos caben se fueron a `MissPopup` cuando
/// apareció la segunda esquiva del juego (el Escudo). Las dos tienen que
/// leerse igual y, sobre todo, tienen que compartir el presupuesto de
/// carteles: la pantalla es una sola. Ver el comentario de `MissPopup`.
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

        MissPopup.Show(health.transform.position);
        return true;
    }
}
