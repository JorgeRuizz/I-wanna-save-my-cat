using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Un salto de la cadena de rayo: a quién le toca, cuánto daño, y una
/// posición de resguardo por si el objetivo deja de existir antes de que el
/// rayo lo alcance (poco probable, pero por las dudas).</summary>
public struct LightningHop
{
    public readonly Health Target;
    public readonly Vector2 FallbackPosition;
    public readonly int Damage;

    public LightningHop(Health target, Vector2 fallbackPosition, int damage)
    {
        Target = target;
        FallbackPosition = fallbackPosition;
        Damage = damage;
    }
}

/// <summary>
/// Dibuja el rayo de verdad — una línea quebrada (zigzag) que va saltando,
/// EN VIVO, de un goblin al siguiente (no aparece completa de golpe), con un
/// halo exterior más ancho/tenue y un núcleo brillante adentro. El daño de
/// cada salto se aplica justo cuando el rayo "llega" a ese goblin, no todo de
/// una — así se puede seguir con la vista cómo se propaga.
/// </summary>
public static class LightningBoltFx
{
    /// <summary>`healsEnergyCenters` hace que el rayo CURE al Centro de
    /// Energía en vez de dañarlo.
    ///
    /// VA COMO PERMISO EXPLICITO Y NO COMO REGLA GENERAL. Es la Flecha de Rayo
    /// la que tiene esa propiedad; la Tormenta Eléctrica usa esta misma cadena
    /// y no la tiene. Decidirlo por el nombre de la fuente habría funcionado
    /// igual hoy, pero es la clase de cosa que se rompe sola el día que alguien
    /// cambia un texto.</summary>
    public static void PlayChain(List<LightningHop> hops, Color coreColor, Color glowColor, float jitter, int segmentsPerHop, float hopDelay, Color particleColor, string sourceName = "Flecha de Rayo", float critBonus = 0f, bool healsEnergyCenters = false, bool playHitSound = true)
    {
        if (hops == null || hops.Count == 0) return;

        GameObject root = new GameObject("LightningBolt");

        LineRenderer glow = root.AddComponent<LineRenderer>();
        ConfigureLine(glow, glowColor, 0.16f, 9);

        GameObject coreGo = new GameObject("LightningBoltCore");
        coreGo.transform.SetParent(root.transform, false);
        LineRenderer core = coreGo.AddComponent<LineRenderer>();
        ConfigureLine(core, coreColor, 0.05f, 10);

        root.AddComponent<LightningChainRunner>().Begin(hops, glow, core, jitter, segmentsPerHop, hopDelay, particleColor, sourceName, critBonus, healsEnergyCenters, playHitSound);
    }

    private static Material sharedMaterial;

    private static void ConfigureLine(LineRenderer lr, Color color, float width, int sortingOrder)
    {
        lr.positionCount = 0;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.useWorldSpace = true;
        lr.numCapVertices = 4;
        lr.numCornerVertices = 2;
        lr.material = GetMaterial();
        lr.startColor = color;
        lr.endColor = color;
        lr.sortingLayerName = "Default";
        lr.sortingOrder = sortingOrder;
    }

    private static Material GetMaterial()
    {
        if (sharedMaterial != null) return sharedMaterial;

        // "Sprites/Default" (plural) es el nombre real del shader integrado de
        // Unity. Respaldo por si algún día tampoco estuviera disponible (por
        // ejemplo si se lo saca de los shaders incluidos en un build).
        Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        sharedMaterial = shader != null ? new Material(shader) : null;
        return sharedMaterial;
    }
}

public class LightningChainRunner : MonoBehaviour
{
    private LineRenderer glow;
    private LineRenderer core;
    private List<LightningHop> hops;
    private float jitter;
    private int segmentsPerHop;
    private float hopDelay;
    private Color particleColor;
    private string sourceName;
    private float critBonus;

    /// <summary>Ver `LightningBoltFx.PlayChain`: solo la Flecha de Rayo carga
    /// al Centro de Energía en vez de dañarlo.</summary>
    private bool healsEnergyCenters;
    private bool playHitSound = true;
    private readonly List<Vector3> revealedPath = new List<Vector3>();

    public void Begin(List<LightningHop> chainHops, LineRenderer glowLine, LineRenderer coreLine, float jitterAmount, int segments, float delayPerHop, Color particlesColor, string hopSourceName = "Flecha de Rayo", float bonusCritChance = 0f, bool chargesEnergyCenters = false, bool shouldPlayHitSound = true)
    {
        hops = chainHops;
        glow = glowLine;
        core = coreLine;
        jitter = jitterAmount;
        segmentsPerHop = Mathf.Max(1, segments);
        hopDelay = Mathf.Max(0.02f, delayPerHop);
        particleColor = particlesColor;
        sourceName = hopSourceName;
        critBonus = bonusCritChance;
        healsEnergyCenters = chargesEnergyCenters;
        playHitSound = shouldPlayHitSound;

        StartCoroutine(RunChain());
    }

    /// <summary>Si ese blanco es un Centro de Energía, lo cura y lo dice.
    /// Devuelve false para cualquier otra cosa, que entonces recibe el golpe
    /// normal.</summary>
    /// <summary>True si a eso no se le pega: se le cura.
    ///
    /// ====================== NO SOLO EL CENTRO ======================
    ///
    /// Pedido: "flecha de electricidad no solo debe curar al centro si entra
    /// en contacto con dicha electricidad; tambien debe curar todo aliado, no
    /// dañarlo porque ya es aliado convertido por luz".
    ///
    /// Y tiene razon de fondo: la Flecha de Luz es la unica del juego que no
    /// hace daño, justamente porque lo que hace es cambiar de bando a quien
    /// toca (ver `Arrow.ConvertToAlly`). Que la flecha siguiente lo
    /// electrocute deshace eso en medio segundo.
    ///
    /// `IsConvertedAlly` es la misma pregunta que ya usan la Cobra, las
    /// trampas electricas y la punteria de los enemigos para no pegarle a los
    /// propios.</summary>
    private static bool TryChargeEnergyCenter(Health target, int amount, Vector2 point)
    {
        if (target == null || amount <= 0) return false;
        if (!IsFriend(target)) return false;

        // SE MIDE LO QUE DE VERDAD ENTRA, no lo que el rayo traía. Con el
        // Centro casi lleno, anunciar "+20 HP" cuando solo le faltaban 3 sería
        // mentirle al jugador sobre el valor de su disparo — y es justo el
        // número que va a usar para decidir si vale la pena volver a tirarle.
        int restored = Mathf.Min(amount, target.MaxHealth - target.CurrentHealth);

        if (restored > 0)
        {
            target.Heal(restored);
            HitFeedback.ShowHealPopup(point, restored);
        }

        ArrowFx.Burst(point, 14, new Color(0.5f, 1f, 0.7f), 0.14f, 0.35f, 0.3f);

        // True INCLUSO si no curó nada: lo que esta función decide es "esto no
        // se lastima". Un Centro con la vida llena tampoco tiene que recibir el
        // golpe.
        return true;
    }

    private static bool IsFriend(Health target)
    {
        if (target == null) return false;
        if (target.GetComponentInParent<EnergyCenterEffects>() != null) return true;

        GoblinAI creature = target.GetComponent<GoblinAI>();
        return creature != null && creature.IsConvertedAlly;
    }

    private IEnumerator RunChain()
    {
        Vector2 previousPoint = default;

        for (int i = 0; i < hops.Count; i++)
        {
            LightningHop hop = hops[i];
            Vector2 point = (hop.Target != null) ? (Vector2)hop.Target.transform.position : hop.FallbackPosition;

            if (i == 0)
            {
                revealedPath.Add(new Vector3(point.x, point.y, 0f));
            }
            else
            {
                AppendJaggedSegment(previousPoint, point);
            }

            UpdateLines();

            if (hop.Target != null)
            {
                // AL CENTRO DE ENERGIA LO CARGA, NO LO LASTIMA.
                //
                // Un rayo que golpea una batería la carga: eso es lo que el
                // jugador espera al ver el arco entrar ahí, y hasta ahora el
                // juego hacía lo contrario — castigaba un disparo que parecía
                // la jugada obvia.
                //
                // Se decide acá, en el momento del impacto, y no al armar la
                // cadena: así vale igual para el golpe directo y para cada
                // salto de la propagación, con el mismo código. Y UNA SOLA VEZ
                // por blanco, porque la cadena ya no puede repetir un mismo
                // `Health` (ver el `alreadyHit` de `Arrow.ApplyLightning`).
                if (healsEnergyCenters && TryChargeEnergyCenter(hop.Target, hop.Damage, point))
                {
                    // Curado: ni daño, ni congelamiento, ni nada de lo de abajo.
                }
                else
                {
                    int damage = CritSystem.Roll(hop.Damage, out bool isCrit, critBonus);
                    hop.Target.TakeDamage(damage, point, sourceName, isCrit: isCrit, playHitSound: playHitSound);
                    FreezeOnHitSystem.TryApply(hop.Target);
                }
            }

            ArrowFx.Burst(point, 10, particleColor, 0.12f, 0.25f, 0.2f);

            previousPoint = point;

            if (i < hops.Count - 1) yield return new WaitForSeconds(hopDelay);
        }

        // Se queda visible un instante después del último salto, y recién ahí se apaga.
        yield return new WaitForSeconds(0.15f);
        yield return Fade(0.25f);

        Destroy(gameObject);
    }

    private IEnumerator Fade(float duration)
    {
        float t = 0f;
        Color glowStart = glow.startColor;
        Color coreStart = core.startColor;

        while (t < duration)
        {
            t += Time.deltaTime;
            float alpha = 1f - Mathf.Clamp01(t / duration);
            SetAlpha(glow, glowStart, alpha);
            SetAlpha(core, coreStart, alpha);
            yield return null;
        }
    }

    private void AppendJaggedSegment(Vector2 a, Vector2 b)
    {
        Vector2 dir = b - a;
        Vector2 perpendicular = new Vector2(-dir.y, dir.x).normalized;

        for (int s = 1; s <= segmentsPerHop; s++)
        {
            float t = s / (float)segmentsPerHop;
            Vector2 point = Vector2.Lerp(a, b, t);

            // Sin zigzag justo en la punta final (donde está el goblin), para
            // que pegue prolijo en su centro.
            if (s < segmentsPerHop)
            {
                point += perpendicular * Random.Range(-jitter, jitter);
            }

            revealedPath.Add(new Vector3(point.x, point.y, 0f));
        }
    }

    private void UpdateLines()
    {
        glow.positionCount = revealedPath.Count;
        glow.SetPositions(revealedPath.ToArray());
        core.positionCount = revealedPath.Count;
        core.SetPositions(revealedPath.ToArray());
    }

    private static void SetAlpha(LineRenderer lr, Color baseColor, float alphaMul)
    {
        Color c = baseColor;
        c.a = baseColor.a * alphaMul;
        lr.startColor = c;
        lr.endColor = c;
    }
}
