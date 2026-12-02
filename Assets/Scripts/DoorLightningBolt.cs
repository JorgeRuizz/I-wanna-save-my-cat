using UnityEngine;

/// <summary>
/// Un rayo PERSISTENTE entre dos puntos que se redibuja quebrado (zigzag al
/// azar) cada `refreshInterval` segundos — a diferencia de `LightningBoltFx`
/// (que aparece, se revela salto a salto, y se destruye solo), este se
/// queda vivo todo el tiempo que algo lo mantenga visible, retirando el
/// zigzag una y otra vez para que se sienta como electricidad de verdad
/// crepitando en vez de una línea quieta. Usado por `EnergyCenterEffects`
/// para los rayos hacia los candados ya abiertos de la puerta de salida.
///
/// Mismo par glow+core (halo ancho/tenue por fuera, núcleo brillante
/// adentro) que `LightningBoltFx`, para que se sienta de la misma familia
/// visual que los rayos de las habilidades — pero es una clase separada
/// porque el ciclo de vida es distinto (vive y muere según "visible", no
/// según una cadena de saltos que se cumple una vez).
/// </summary>
public class DoorLightningBolt : MonoBehaviour
{
    private const float FadeSpeed = 6f;

    private LineRenderer glow;
    private LineRenderer core;
    private Color glowColor;
    private Color coreColor;
    private float jitter;
    private int segments;
    private float refreshInterval;
    private float refreshTimer;
    private float currentAlpha;
    private Vector3[] path;
    private bool hasPath;

    public void Setup(Color glowCol, Color coreCol, float jitterAmount, int segmentCount, float refresh)
    {
        glowColor = glowCol;
        coreColor = coreCol;
        jitter = jitterAmount;
        segments = Mathf.Max(2, segmentCount);
        refreshInterval = Mathf.Max(0.02f, refresh);
        path = new Vector3[segments + 1];

        glow = gameObject.AddComponent<LineRenderer>();
        ConfigureLine(glow, 0.18f, 8);

        GameObject coreGo = new GameObject("Core");
        coreGo.transform.SetParent(transform, false);
        core = coreGo.AddComponent<LineRenderer>();
        ConfigureLine(core, 0.055f, 9);

        glow.enabled = false;
        core.enabled = false;
        ApplyAlpha(0f);
    }

    /// <summary>Llamado todos los frames por EnergyCenterEffects — "visible"
    /// prende/apaga con un fundido corto (FadeSpeed) en vez de un golpe
    /// seco, para que no titile al cruzar justo el borde del rango.</summary>
    public void UpdateBolt(Vector2 origin, Vector2 target, bool visible)
    {
        float targetAlpha = visible ? 1f : 0f;
        currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, FadeSpeed * Time.deltaTime);

        bool shouldRender = currentAlpha > 0.01f;
        if (glow.enabled != shouldRender) glow.enabled = shouldRender;
        if (core.enabled != shouldRender) core.enabled = shouldRender;
        if (!shouldRender) return;

        refreshTimer -= Time.deltaTime;
        if (refreshTimer <= 0f || !hasPath)
        {
            refreshTimer = refreshInterval;
            RebuildPath(origin, target);
            hasPath = true;
        }
        else
        {
            // Entre un refresh completo y el siguiente, al menos las dos
            // puntas siguen en vivo al Centro (que flota) y al candado sin
            // esperar al próximo zigzag.
            path[0] = origin;
            path[path.Length - 1] = target;
            glow.SetPositions(path);
            core.SetPositions(path);
        }

        ApplyAlpha(currentAlpha);
    }

    private void RebuildPath(Vector2 origin, Vector2 target)
    {
        Vector2 dir = target - origin;
        Vector2 perpendicular = dir.sqrMagnitude > 0.0001f ? new Vector2(-dir.y, dir.x).normalized : Vector2.zero;

        path[0] = origin;
        for (int s = 1; s < segments; s++)
        {
            float t = s / (float)segments;
            path[s] = Vector2.Lerp(origin, target, t) + perpendicular * Random.Range(-jitter, jitter);
        }
        path[segments] = target;

        glow.positionCount = path.Length;
        glow.SetPositions(path);
        core.positionCount = path.Length;
        core.SetPositions(path);
    }

    private void ApplyAlpha(float alpha)
    {
        Color g = glowColor;
        g.a = glowColor.a * alpha;
        glow.startColor = g;
        glow.endColor = g;

        Color c = coreColor;
        c.a = coreColor.a * alpha;
        core.startColor = c;
        core.endColor = c;
    }

    private void ConfigureLine(LineRenderer lr, float width, int sortingOrder)
    {
        lr.positionCount = 0;
        lr.startWidth = width;
        lr.endWidth = width;
        lr.useWorldSpace = true;
        lr.numCapVertices = 4;
        lr.numCornerVertices = 2;
        lr.material = GetMaterial();
        lr.sortingLayerName = "Default";
        lr.sortingOrder = sortingOrder;
    }

    private static Material sharedMaterial;

    private static Material GetMaterial()
    {
        if (sharedMaterial != null) return sharedMaterial;

        Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        sharedMaterial = shader != null ? new Material(shader) : null;
        return sharedMaterial;
    }
}
