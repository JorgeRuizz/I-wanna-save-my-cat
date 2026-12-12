using UnityEngine;

/// <summary>
/// Escudo: los enemigos le hacen un porcentaje menos de daño al mago, y
/// además hay una probabilidad de que el golpe no llegue para nada.
///
/// ====================== EL PEDIDO ======================
///
/// "Agregar habilidad especial desbloqueable y mejorable: escudo donde
/// permite que los enemigos hagan un % menos de daño y con un % default
/// también para ir esquivando golpes con la leyenda de 'Falló' cada que
/// esquiva uno, dichos porcentajes mejoran con los 5 niveles de mejora de
/// habilidad."
///
/// ====================== DOS COSAS DISTINTAS A PROPOSITO ======================
///
/// La REBAJA se nota todo el tiempo y no se nota nunca: cada golpe pega un
/// poco menos y el jugador lo siente como que aguanta más, sin un momento
/// concreto al que señalar. La ESQUIVA es lo contrario: no hace nada la mayor
/// parte del tiempo y cuando pasa es un evento con cartel.
///
/// Juntas, una habilidad defensiva que se siente en los dos tiempos: en el
/// minuto a minuto y en el golpe suelto.
///
/// ====================== DONDE SE PREGUNTA ======================
///
/// En `Health.TakeDamage`, que es por donde entra TODO el daño del juego —
/// el fuego, el veneno, el contacto, los proyectiles y las trampas quedan
/// cubiertos sin tocar ninguno, y sin que ninguno pueda olvidarse. Es el
/// mismo sitio donde pregunta la esquiva del gato (`LuckyCatDodge`), y el
/// orden entre las dos no importa: las dos son "este golpe no llegó".
///
/// ====================== DE DONDE SALEN LOS PORCENTAJES ======================
///
/// De medirlos contra lo que el juego ya acepta, no de elegirlos:
///
///   LA ESQUIVA llega a 22% en el nivel 5, que es exactamente el techo que el
///   juego ya le da a una probabilidad por golpe de una pasiva permanente de
///   cinco niveles: `FreezeOnHitSystem.ChanceByLevel` termina en 0.22. Lo que
///   el gato hace con 77% no sirve de referencia — eso dura lo que dura su
///   efecto, esto es para siempre.
///
///   LA REBAJA llega a 30%, y el que la limita es el jefe: un golpe suyo saca
///   entre el 8% y el 15% de la barra (ver `SpawnPointObjective`), o sea entre
///   7 y 12 golpes para matarte. Con el escudo al máximo, el jefe sigue
///   necesitando menos de 25 golpes, que es donde deja de ser una amenaza y
///   se vuelve una tarea.
///
/// Ver `Tools/sim_escudo.py`, que es quien decide si estos números siguen
/// cumpliendo.
/// </summary>
public static class ShieldAbility
{
    /// <summary>Cuánto daño se come el escudo en cada nivel, del 0 (recién
    /// desbloqueado) al 5.
    ///
    /// Tabla explícita y no una cuenta, igual que `FreezeOnHitSystem`: con
    /// seis valores a la vista se puede leer la progresión de un golpe de
    /// ojo, y cambiar un nivel suelto no mueve los otros cinco.</summary>
    private static readonly float[] ReductionByLevel = { 0.10f, 0.14f, 0.18f, 0.22f, 0.26f, 0.30f };

    /// <summary>Y la probabilidad de que el golpe no llegue para nada.</summary>
    private static readonly float[] DodgeByLevel = { 0.08f, 0.11f, 0.14f, 0.17f, 0.19f, 0.22f };

    public static bool Unlocked => AbilityPickup.IsUnlocked(SpecialAbilityType.Escudo);

    private static int Level =>
        Mathf.Clamp(AbilityUpgradeRegistry.GetLevel(SpecialAbilityType.Escudo), 0, ReductionByLevel.Length - 1);

    /// <summary>La rebaja de daño de ahora, como fracción. Pública para que la
    /// pueda mostrar la tienda y el códice sin repetir la tabla.</summary>
    public static float Reduction => Unlocked ? ReductionByLevel[Level] : 0f;

    /// <summary>Y la probabilidad de esquivar de ahora.</summary>
    public static float DodgeChance => Unlocked ? DodgeByLevel[Level] : 0f;

    /// <summary>Los porcentajes del nivel que se pide, desbloqueado o no —
    /// para que la tienda pueda mostrar a qué se sube ANTES de comprar.</summary>
    public static float ReductionAtLevel(int level)
    {
        return ReductionByLevel[Mathf.Clamp(level, 0, ReductionByLevel.Length - 1)];
    }

    public static float DodgeChanceAtLevel(int level)
    {
        return DodgeByLevel[Mathf.Clamp(level, 0, DodgeByLevel.Length - 1)];
    }

    /// <summary>True si el escudo se comió este golpe entero — y entonces no
    /// pasa nada más: ni daño, ni empujón, ni sonido, ni animación de golpe.
    ///
    /// SOLO AL MAGO. Es su habilidad: el Centro tiene sus propias defensas
    /// comprables, y los aliados convertidos no heredan lo que compró el
    /// jugador.</summary>
    public static bool Dodges(Health health, Vector2 sourcePosition)
    {
        if (health == null || !Unlocked || !health.CompareTag("Player")) return false;

        if (Random.value > DodgeChance) return false;

        MissPopup.Show(health.transform.position);
        return true;
    }

    /// <summary>El daño que queda después de la rebaja.
    ///
    /// ====================== NUNCA LLEGA A CERO ======================
    ///
    /// `Mathf.Max(1, ...)` y no un redondeo a secas, y no es un detalle: un
    /// golpe que se rebaja a 0 no es un golpe rebajado, es un golpe
    /// esquivado — y encima uno silencioso, sin cartel y sin tirada, o sea
    /// invulnerabilidad contra todo lo que pegue poquito. El veneno y el
    /// fuego pegan de 1 y de 2.
    ///
    /// Y REDONDEO, no truncado: truncando, un golpe de 3 con el 10% de rebaja
    /// pasa a 2, que es un 33% — tres veces lo que dice la habilidad. La
    /// rebaja tiene que valer lo que promete también contra los golpes
    /// chicos, que en esta torre son la mayoría.</summary>
    public static int Reduce(Health health, int amount)
    {
        if (health == null || amount <= 0 || !Unlocked || !health.CompareTag("Player")) return amount;

        float reduction = Reduction;
        if (reduction <= 0f) return amount;

        return Mathf.Max(1, Mathf.RoundToInt(amount * (1f - reduction)));
    }
}
