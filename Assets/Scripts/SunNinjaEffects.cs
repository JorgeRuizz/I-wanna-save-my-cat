using UnityEngine;

/// <summary>
/// Qué le hace cada una de las cinco estrellas al que la recibe.
///
/// ====================== VIVE ACÁ Y NO EN LA ESTRELLA ======================
///
/// La estrella sabe volar y pegar; el catálogo de efectos es otra cosa, y es
/// la parte que va a cambiar más seguido (son cinco duraciones y cinco
/// criterios de "a dónde lo mando"). Separado, retocar el balance de un efecto
/// no obliga a releer el vuelo.
///
/// ====================== LO QUE DECIDE ACÁ Y LO QUE DECIDE LA IA ======================
///
/// Acá se decide el QUÉ: a qué punto mandarlo, para qué lado empujarlo, cuánto
/// dura. El CÓMO —caminar, chocarse, dejar de atacar— es de `GoblinAI`, que ya
/// tiene su navegación, su ataque y su empujón. Esto no mueve a nadie por su
/// cuenta: le pide a la IA que lo haga con lo que ya usa.
///
/// ====================== Y NO SE APILAN ======================
///
/// Cada efecto se aplica UNA vez por impacto, y si la misma variante vuelve a
/// caer sobre el mismo enemigo lo único que pasa es que se le refresca la
/// duración (pedido: "sin sumar desplazamientos, interrupciones ni ataques
/// pendientes"). Eso se cumple solo por cómo están guardados: cada efecto es
/// UN temporizador y UN dato en la IA, no una lista. Cinco Rastros Falsos
/// seguidos son un solo punto al que ir, el último.
/// </summary>
public static class SunNinjaEffects
{
    // ====================== LAS DURACIONES ======================
    //
    // Las del plan. Todas cortas: lo que la habilidad compra es un respiro
    // para reposicionarse, no un bloqueo.

    private const float DazeSeconds = 0.5f;
    private const float FalseTrailSeconds = 1.1f;
    private const float SideStepSeconds = 0.7f;
    private const float PushbackSeconds = 0.45f;
    private const float CrossedSignalSeconds = 1.5f;

    /// <summary>Cuánto lo corre la Corona Solar, en losetas.</summary>
    private const float PushbackDistance = 1f;

    /// <summary>Hasta dónde busca la Señal Cruzada al otro hostil. Es el
    /// alcance de un ataque cuerpo a cuerpo con margen: el desvío tiene que
    /// terminar en un golpe que de verdad pueda darse, no en una carrera.</summary>
    private const float CrossedSignalRadius = 2.6f;

    private static readonly Collider2D[] NearbyBuffer = new Collider2D[24];

    /// <summary>Aplica el efecto de esta variante. `point` es dónde pegó la
    /// estrella.
    ///
    /// NO HACE NADA si la víctima no es un goblin: un escarabajo de Grieta
    /// recibe el daño igual (ya se lo cobró la estrella) pero no tiene las
    /// fases de ataque y navegación que estos efectos tocan. Es lo que pide el
    /// plan — "las IA que carecen de la fase requerida reciben el daño aunque
    /// el efecto no aplique"— y es también lo único sensato: inventarle un
    /// "paso lateral" a una IA que no camina en celdas sería inventarle media
    /// IA.</summary>
    public static void Apply(SunNinjaStarType type, Health victim, Vector2 point)
    {
        if (victim == null) return;

        GoblinAI goblin = victim.GetComponent<GoblinAI>();
        if (goblin == null) return;

        switch (type)
        {
            case SunNinjaStarType.DestelloSolar:
                goblin.ApplySunNinjaDaze(DazeSeconds);
                break;

            case SunNinjaStarType.RastroFalso:
                goblin.ApplySunNinjaFalseTrail(PlayerSpot(goblin.transform.position),
                    FalseTrailSeconds);
                break;

            case SunNinjaStarType.BrujulaRota:
                goblin.ApplySunNinjaSideStep(SideStepSeconds);
                break;

            case SunNinjaStarType.CoronaSolar:
                goblin.ApplySunNinjaPushback(AwayFromPlayer(goblin.transform.position),
                    PushbackDistance, PushbackSeconds);
                break;

            case SunNinjaStarType.SenalCruzada:
                goblin.ApplySunNinjaCrossedSignal(
                    FindOtherHostile(goblin, victim), CrossedSignalSeconds);
                break;
        }
    }

    /// <summary>Dónde está el jugador AHORA, que es "la última posición
    /// registrada al recibir el impacto" del pedido: el punto se congela en
    /// este instante y no se vuelve a mirar, que es justamente lo que le da al
    /// jugador el tiempo de doblar la esquina.</summary>
    private static Vector2 PlayerSpot(Vector2 fallback)
    {
        GameObject player = GameObject.FindWithTag("Player");

        return player != null ? (Vector2)player.transform.position : fallback;
    }

    private static Vector2 AwayFromPlayer(Vector2 from)
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null) return Vector2.zero;

        Vector2 away = from - (Vector2)player.transform.position;

        return away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.zero;
    }

    /// <summary>Otro hostil cerca al que mandarle el próximo golpe, o null si
    /// está solo.
    ///
    /// ====================== POR QUÉ NO PUEDE SER CUALQUIERA ======================
    ///
    /// El pedido lo marca y vale la pena escribir por qué: "evita un objetivo
    /// que pueda hacerle daño al jugador por redirección implícita". Si el
    /// desvío pudiera apuntar al Centro de Energía, a un aliado convertido o a
    /// la jaula del gato, la Señal Cruzada dejaría de ser una herramienta del
    /// jugador y pasaría a ser una forma de que el jugador se pegue a sí mismo
    /// con el brazo de un enemigo.
    ///
    /// Por eso el candidato se busca con el MISMO filtro con el que la
    /// habilidad elige a quién tirarle (`SunNinjaTargets`), que ya contesta
    /// "esto es un enemigo que se mueve y sigue siendo hostil". Un aliado
    /// convertido no pasa ese filtro, y el Centro tampoco.</summary>
    private static Targetable FindOtherHostile(GoblinAI goblin, Health self)
    {
        Vector2 center = goblin.transform.position;
        int count = Physics2D.OverlapCircleNonAlloc(center, CrossedSignalRadius, NearbyBuffer);

        Targetable best = null;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Health other = SunNinjaTargets.Resolve(NearbyBuffer[i]);
            if (other == null || other == self) continue;

            Targetable targetable = other.GetComponent<Targetable>();
            if (targetable == null || !targetable.isActiveAndEnabled) continue;

            float distance = ((Vector2)other.transform.position - center).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            best = targetable;
        }

        return best;
    }
}
