using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que sale del espejo cuando te parás enfrente con la Sombra encendida.
///
/// ====================== EL ESPEJO NO SABE COPIAR UNA COPIA ======================
///
/// La Sombra ya es un duplicado tuyo. Un espejo que la refleja tiene que
/// duplicar un duplicado, y eso es lo que no le sale: el reflejo vuelve mal
/// escrito —lleno de estática y cuadraditos, la misma falla que le provoca el
/// librero (ver `BookshelfJammer`)— y además vuelve HOSTIL.
///
/// Es la misma idea que el espejo roto, al revés. Romper el espejo te suelta
/// un reflejo que no se va hasta que pagues; pasar enfrente con la Sombra te
/// suelta uno que se va solo. Uno castiga un error, el otro cobra peaje por
/// caminar distraído con la habilidad prendida.
///
/// ====================== POR QUÉ HAY TOPE Y ESPERA ======================
///
/// Sin las dos cosas, esto se rompe solo: el jugador que repara un espejo
/// tiene que pararse justo enfrente, así que sin espera saldría un reflejo
/// por cuadro y sin tope la sala se llenaría de perseguidores inmortales. No
/// es dificultad, es que la mecánica dejaría de poder jugarse.
///
/// El tope y la espera son GLOBALES, no por espejo: lo que se limita es
/// cuántos reflejos tuyos puede haber sueltos a la vez, y eso no depende de
/// cuántos cristales haya colgados. Con un contador por espejo, una sala con
/// cuatro espejos daría doce reflejos.
///
/// ====================== Y DURAN SEGÚN LA DIFICULTAD ======================
///
/// En rangos sorteados, no en números fijos — la misma decisión y por el
/// mismo motivo que `GameDifficulty.GetHitsBeforeLeavingEnergyCenter`: con un
/// número exacto el jugador aprende a contar segundos y huir se vuelve
/// aritmética. Con un rango tiene que mirar lo que pasa.
/// </summary>
public static class MirrorReflectionShades
{
    /// <summary>Cuántos reflejos puede haber sueltos a la vez.
    ///
    /// SUBIO DE 3 A 6 cuando el cooldown paso a ser de cada espejo. Antes el
    /// tope casi nunca se notaba porque el cooldown compartido ya dejaba
    /// salir uno solo cada cinco segundos; ahora tres espejos seguidos sacan
    /// tres reflejos de una, y con el tope en 3 el cuarto espejo de un pasillo
    /// volveria a no hacer nada — el mismo sintoma, por otro motivo.
    ///
    /// Sigue habiendo tope porque el generador pone entre 4 y 8 espejos por
    /// nivel (y los duplica en los niveles altos, ver
    /// `ProceduralLevelGenerator.MirrorCountRange`): sin ningun limite, un
    /// cuarto lleno de espejos seria una pared de sombras.</summary>
    public const int MaxAlive = 6;

    /// <summary>Lo que ESE espejo tiene que esperar para volver a sacar uno.
    ///
    /// ====================== ES DE CADA ESPEJO ======================
    ///
    /// Era uno solo para todos, y por eso en un pasillo con tres espejos
    /// salia una sola sombra: el primero que se disparaba dejaba a los otros
    /// dos en espera cinco segundos, y para cuando se liberaba el jugador ya
    /// habia pasado de largo.
    ///
    /// Cada espejo lleva el suyo. Pasar enfrente de tres espejos saca tres
    /// sombras, que es lo que el dibujo promete: si el cristal te copia mal,
    /// te copian mal los tres.</summary>
    public const float Cooldown = 5f;

    /// <summary>A qué distancia de cualquiera de las dos losetas de enfrente
    /// se dispara. Se deja un margen pequeño porque el jugador nunca queda
    /// clavado en el centro exacto de una casilla.</summary>
    public const float TriggerRange = 1.15f;

    private static readonly List<MirrorShade> alive = new List<MirrorShade>();

    /// <summary>Cuando vuelve a estar listo CADA espejo. Ver `Cooldown`.
    ///
    /// La regla sigue viviendo acá y no en el espejo —todos los espejos de la
    /// sala tienen que seguir la misma— pero la CUENTA es de cada uno.</summary>
    private static readonly Dictionary<Component, float> readyAtPerMirror =
        new Dictionary<Component, float>();

    private static Health cachedPlayerHealth;

    /// <summary>Cuántos hay sueltos ahora. Poda de paso los que ya se
    /// fueron: su `Destroy` no avisa, y sin esto el tope se llenaría de
    /// fantasmas y no saldría nunca más ninguno.</summary>
    public static int Alive
    {
        get
        {
            for (int i = alive.Count - 1; i >= 0; i--)
            {
                if (alive[i] == null) alive.RemoveAt(i);
            }

            return alive.Count;
        }
    }

    /// <summary>Lo que le falta a ESE espejo. Sin espejo, cero.</summary>
    public static float CooldownRemaining(Component mirror)
    {
        float ready;
        if (mirror == null || !readyAtPerMirror.TryGetValue(mirror, out ready)) return 0f;

        return Mathf.Max(0f, ready - Time.time);
    }

    /// <summary>Un nivel nuevo empieza limpio.
    ///
    /// LOS BORRA DE VERDAD, no solo vacía la lista. Los reflejos son objetos
    /// sueltos: no cuelgan del contenedor de espejos que el generador
    /// destruye, así que sobrevivirían al cambio de nivel y seguirían
    /// persiguiendo al jugador en un cuarto donde ya no hay ningún espejo del
    /// que hayan salido. Vaciar la lista sin destruirlos era peor todavía:
    /// quedaban sueltos Y sin contar para el tope.</summary>
    public static void Reset()
    {
        for (int i = 0; i < alive.Count; i++)
        {
            if (alive[i] != null) Object.Destroy(alive[i].gameObject);
        }

        alive.Clear();
        readyAtPerMirror.Clear();
        cachedPlayerHealth = null;
    }

    /// <summary>Los reflejos temporales se disipan cuando muere el jugador.
    /// La sombra ligada al espejo roto no está en esta lista y permanece
    /// hasta reparar su espejo.</summary>
    public static void ClearOnPlayerDeath()
    {
        for (int i = alive.Count - 1; i >= 0; i--)
        {
            MirrorShade shade = alive[i];
            if (shade != null) shade.Dismiss();
        }

        alive.Clear();
    }

    /// <summary>Cuánto vive un reflejo, en segundos. Sorteado, y más largo
    /// cuanto más difícil.
    ///
    /// LOS RANGOS SE SOLAPAN A PROPÓSITO: un tiro afortunado en Fácil puede
    /// durar lo que uno corto en Normal. Si no se solaparan, el jugador
    /// aprendería el número de su dificultad y dejaría de mirar.
    ///
    /// Y ninguno es eterno: el reflejo del espejo roto ya ocupa ese lugar
    /// —ese se va pagando— y dos castigos sin salida en el mismo objeto se
    /// leerían como lo mismo.</summary>
    public static float RollLifetime()
    {
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil:
                return Random.Range(4f, 7f);

            case DifficultyLevel.Dificil:
                return Random.Range(9f, 17f);

            default:
                return Random.Range(6f, 11f);
        }
    }

    /// <summary>¿Se puede soltar otro ahora mismo?</summary>
    /// <summary>Si ESE espejo puede sacar un reflejo ahora.
    ///
    /// Dos preguntas distintas: su propio descanso, que es de el, y el tope
    /// de reflejos sueltos, que es de toda la sala.</summary>
    public static bool ReadyFor(Component mirror)
    {
        if (Alive >= MaxAlive) return false;

        return CooldownRemaining(mirror) <= 0f;
    }

    /// <summary>El espejo avisa que el jugador está parado enfrente. Devuelve
    /// true si de verdad salió uno.
    ///
    /// La condición de la Sombra se pregunta acá y no en el espejo para que
    /// todos los espejos de la sala sigan la misma regla sin repetirla.</summary>
    public static bool TryTrigger(Vector2 frontPoint, Vector2 playerAt)
    {
        return TryTrigger(frontPoint, frontPoint, playerAt);
    }

    public static bool TryTrigger(Vector2 firstFrontPoint, Vector2 secondFrontPoint,
        Vector2 playerAt)
    {
        return TryTrigger(firstFrontPoint, secondFrontPoint, playerAt, null);
    }

    public static bool TryTrigger(Vector2 firstFrontPoint, Vector2 secondFrontPoint,
        Vector2 playerAt, Health playerHealth)
    {
        return TryTrigger(firstFrontPoint, secondFrontPoint, playerAt, playerHealth, null);
    }

    /// <summary>Lo mismo, pero sabiendo QUE espejo pregunta.
    ///
    /// Sin el espejo el descanso no se puede separar, y los que no lo pasen
    /// comparten uno solo como antes. Las sobrecargas de arriba existen para
    /// no romper a nadie; el camino bueno es este.</summary>
    public static bool TryTrigger(Vector2 firstFrontPoint, Vector2 secondFrontPoint,
        Vector2 playerAt, Health playerHealth, Component mirror)
    {
        if (playerHealth == null) playerHealth = ResolvePlayerHealth();
        else cachedPlayerHealth = playerHealth;

        // No generar copias durante la cinemática ni mientras dure cualquier
        // inmunidad del jugador, incluida la gracia de reaparición.
        if (RespawnCatCinematic.IsPlaying) return false;
        if (playerHealth != null && (playerHealth.CurrentHealth <= 0
            || playerHealth.IsInvulnerable || RespawnImmunity.IsActiveFor(playerHealth)))
            return false;

        if (!PlayerProgress.ShadowCloneUnlocked) return false;
        if (!ShadowCloneAbility.IsSwitchedOn) return false;
        if (!ReadyFor(mirror)) return false;

        float firstDistance = Vector2.Distance(playerAt, firstFrontPoint);
        float secondDistance = Vector2.Distance(playerAt, secondFrontPoint);
        if (Mathf.Min(firstDistance, secondDistance) > TriggerRange) return false;

        // NACE DONDE ESTÁ TU SOMBRA, no en el espejo: es ELLA la que el
        // cristal copió mal. Que aparezca encima de tu propia Sombra y recién
        // se despegue cuando caminás —porque va más lento— es justamente lo
        // que cuenta de dónde salió. Si naciera en el espejo, se leería como
        // otro bicho más que apareció por ahí.
        Vector2 at = ShadowClone.Position;

        MirrorShade shade = MirrorShade.SpawnGlitched(at, RollLifetime());
        if (shade == null) return false;

        alive.Add(shade);

        // El descanso es de ESTE espejo. Los de al lado siguen listos, que es
        // todo el arreglo: un pasillo de tres espejos saca tres sombras.
        if (mirror != null) readyAtPerMirror[mirror] = Time.time + Cooldown;

        return true;
    }

    private static Health ResolvePlayerHealth()
    {
        if (cachedPlayerHealth != null) return cachedPlayerHealth;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) cachedPlayerHealth = player.GetComponent<Health>();

        return cachedPlayerHealth;
    }
}
