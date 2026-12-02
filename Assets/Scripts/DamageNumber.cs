using UnityEngine;

[RequireComponent(typeof(TextMesh))]
public class DamageNumber : MonoBehaviour
{
    [SerializeField] private float lifetime = 0.9f;
    [SerializeField] private float riseSpeed = 0.6f;
    [SerializeField] private float popInDuration = 0.12f;
    [SerializeField] private float fadeStartFraction = 0.5f;
    [SerializeField] private Vector2 randomOffsetRange = new Vector2(0.15f, 0.1f);

    [Header("Crítico (número rojo, apenas más grande que uno normal)")]
    [SerializeField] private Color critColor = new Color(0.95f, 0.15f, 0.1f);
    [SerializeField] private float critScale = 1.2f;

    private TextMesh textMesh;
    private Color baseColor;
    private float timer;
    private float targetScale = 1f;

    public void Setup(int amount)
    {
        Setup(amount, false);
    }

    /// <summary>El cartel es SOLO el daño: "-12", o "-12!" si fue critico.
    ///
    /// HUBO UN INTENTO DE PONERLE LA VIDA RESTANTE y se saco (2026-10-17, a
    /// pedido). La idea era que contra un enemigo de mucha vida un "-12" solo no
    /// dice si estas avanzando, asi que el cartel pasaba a tener una segunda
    /// linea con lo que le quedaba. Molestaba mas de lo que ayudaba: son dos
    /// numeros por cada golpe de cada enemigo, y el campo de batalla se llena de
    /// texto.
    ///
    /// La necesidad que lo origino era real, pero era de los JEFES, no de todos:
    /// ahi se resolvio como en las Grietas, con el numero de vida flotante sobre
    /// el jefe mientras estas cerca (ver `HealthNumberDisplay` y
    /// `SpawnPointObjective.SpawnLastStandDefender`). Un solo numero, en un solo
    /// lugar, y solo donde hacia falta.</summary>
    public void Setup(int amount, bool isCrit)
    {
        textMesh = GetComponent<TextMesh>();
        textMesh.text = isCrit ? "-" + amount + "!" : "-" + amount;
        baseColor = isCrit ? critColor : textMesh.color;
        textMesh.color = baseColor;
        ApplyVisualSetup(isCrit ? critScale : 1f);
    }

    /// <summary>Mismo popup pero con un mensaje cualquiera (ej. "¡Flecha de Fuego desbloqueada!") y color propio, en vez de un número de daño. "scaleOverride" achica el tamaño final para frases largas (1 = tamaño normal de "-5", el mismo de siempre).</summary>
    public void Setup(string message, Color color, float lifetimeOverride = -1f, float scaleOverride = 0.5f)
    {
        textMesh = GetComponent<TextMesh>();
        textMesh.text = message;
        textMesh.color = color;
        baseColor = color;
        if (lifetimeOverride > 0f) lifetime = lifetimeOverride;
        ApplyVisualSetup(scaleOverride);
    }

    private void ApplyVisualSetup(float finalScale)
    {
        targetScale = finalScale;

        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.sortingLayerName = "Default";
            meshRenderer.sortingOrder = 10;
        }

        Vector3 offset = new Vector3(
            Random.Range(-randomOffsetRange.x, randomOffsetRange.x),
            Random.Range(0f, randomOffsetRange.y),
            0f);
        transform.position += offset;

        transform.localScale = Vector3.one * (targetScale * 0.4f);
    }

    private void Update()
    {
        timer += Time.deltaTime;
        transform.position += Vector3.up * riseSpeed * Time.deltaTime;

        if (timer < popInDuration)
        {
            float popT = timer / popInDuration;
            transform.localScale = Vector3.one * Mathf.Lerp(targetScale * 0.4f, targetScale, popT);
        }

        float t = timer / lifetime;
        if (t > fadeStartFraction)
        {
            float fadeT = (t - fadeStartFraction) / (1f - fadeStartFraction);
            Color c = baseColor;
            c.a = Mathf.Lerp(baseColor.a, 0f, fadeT);
            textMesh.color = c;
        }

        if (timer >= lifetime)
        {
            Destroy(gameObject);
        }
    }
}
