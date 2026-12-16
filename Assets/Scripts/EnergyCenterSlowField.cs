using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Habilidad de defensa comprable en `EnergyCenterShop` — "Campo de
/// Ralentización": mientras esté desbloqueada, cualquier goblin dentro de
/// `Radius` camina y ataca más lento (cuerpo a cuerpo Y a distancia,
/// incluida la velocidad de vuelo de los proyectiles que disparen mientras
/// estén adentro — ver `GoblinAI.SetSlowFactor`/`ExternalSlowFactor`), sin
/// recibir ningún daño por esto.
///
/// A diferencia de las otras 5 habilidades del Centro, esta NO reacciona a
/// un golpe recibido — está siempre activa, revisando todos los frames
/// quién hay adentro del radio (entran y salen del campo libremente, no es
/// un golpe de una vez).
/// </summary>
public class EnergyCenterSlowField : MonoBehaviour
{
    /// <summary>Las defensas de ESTE Centro. Se busca una vez y se guarda:
    /// esto se consulta por cuadro.
    ///
    /// Antes se preguntaba a `EnergyCenterProgress`, que era global — y con
    /// dos Centros en el piso, comprarle esta defensa a uno se la regalaba al
    /// otro. Ver `EnergyCenterUpgrades`.</summary>
    private EnergyCenterUpgrades upgrades;

    private EnergyCenterUpgrades Upgrades =>
        upgrades != null ? upgrades : (upgrades = GetComponent<EnergyCenterUpgrades>());

    [Header("Área y fuerza")]
    [SerializeField] private float radius = 3f;
    [Tooltip("1 = velocidad normal, 0.45 = menos de la mitad. Afecta movimiento, cadencia de ataque y velocidad de los proyectiles que disparen mientras estén adentro.")]
    [SerializeField] [Range(0.1f, 0.9f)] private float slowFactor = 0.45f;

    [Header("Visual — aura tenue y constante mientras esté desbloqueada")]
    [SerializeField] private Color auraColor = new Color(0.5f, 0.6f, 0.95f, 0.12f);
    [SerializeField] private int auraSortingOrder = 2;

    // Mismo criterio que el resto de las habilidades del Centro con
    // Update() propio (ver pedido de optimización reciente): buffer
    // estático para no reservar un array nuevo todos los frames.
    private static readonly Collider2D[] overlapBuffer = new Collider2D[32];

    private readonly HashSet<GoblinAI> currentlyInside = new HashSet<GoblinAI>();
    private readonly HashSet<GoblinAI> stillInsideThisTick = new HashSet<GoblinAI>();
    private readonly List<GoblinAI> toRelease = new List<GoblinAI>();

    private GameObject auraVisual;
    private EnergyCenterEffects center;

    private void Start()
    {
        center = GetComponent<EnergyCenterEffects>();
        if (auraColor.a > 0f) BuildAuraVisual();
    }

    private void Update()
    {
        bool active = !PeacefulMode.Active && center != null && center.IsAlive
            && !center.IsBookReadingAbsorbed && Upgrades != null && Upgrades.SlowField;
        if (auraVisual != null) auraVisual.SetActive(active);

        if (!active)
        {
            ReleaseAll();
            return;
        }

        stillInsideThisTick.Clear();

        int hitCount = Physics2D.OverlapCircleNonAlloc(transform.position, radius, overlapBuffer);
        for (int i = 0; i < hitCount; i++)
        {
            GoblinAI goblin = overlapBuffer[i].GetComponent<GoblinAI>();
            if (goblin == null) continue;

            goblin.SetSlowFactor(this, slowFactor);
            currentlyInside.Add(goblin);
            stillInsideThisTick.Add(goblin);
        }

        // A los que ya no estén adentro (se fueron, o se destruyeron) hay
        // que devolverles la velocidad normal — si no, quedarían lentos
        // para siempre apenas salieran una vez del radio.
        toRelease.Clear();
        foreach (GoblinAI goblin in currentlyInside)
        {
            if (!stillInsideThisTick.Contains(goblin)) toRelease.Add(goblin);
        }

        foreach (GoblinAI goblin in toRelease)
        {
            if (goblin != null) goblin.ClearSlowFactor(this);
            currentlyInside.Remove(goblin);
        }
    }

    private void OnDisable()
    {
        if (auraVisual != null) auraVisual.SetActive(false);
        ReleaseAll();
    }

    private void ReleaseAll()
    {
        if (currentlyInside.Count == 0) return;

        foreach (GoblinAI goblin in currentlyInside)
        {
            if (goblin != null) goblin.ClearSlowFactor(this);
        }

        currentlyInside.Clear();
    }

    private void BuildAuraVisual()
    {
        Transform existing = transform.Find("SlowFieldAura");
        if (existing != null)
        {
            auraVisual = existing.gameObject;
            auraVisual.SetActive(false);
            return;
        }

        auraVisual = new GameObject("SlowFieldAura");
        auraVisual.transform.SetParent(transform, false);
        auraVisual.transform.localPosition = Vector3.zero;
        auraVisual.transform.localScale = Vector3.one * (radius * 2f);

        SpriteRenderer sr = auraVisual.AddComponent<SpriteRenderer>();
        sr.sprite = GetFilledCircleSprite();
        sr.color = auraColor;
        sr.sortingOrder = auraSortingOrder;

        auraVisual.SetActive(false);
    }

    private static Sprite filledCircleSprite;

    /// <summary>Círculo relleno, difuso hacia el borde — mismo truco que la
    /// neblina de la Ventisca Helada (`IceBlizzardAbility`), para no tener
    /// que depender de un sprite propio.</summary>
    private static Sprite GetFilledCircleSprite()
    {
        if (filledCircleSprite != null) return filledCircleSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float maxRadius = size / 2f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                float alpha = Mathf.Clamp01(1f - dist / maxRadius);
                alpha *= alpha;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        filledCircleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return filledCircleSprite;
    }
}
