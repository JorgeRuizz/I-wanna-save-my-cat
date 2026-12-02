using UnityEngine;

/// <summary>
/// La suelta el "último intento de defensa" de UNA Grieta en particular al
/// morir (ver SpawnPointObjective.HandleDefenderDied) — se recoge caminando
/// encima como cualquier otro pickup (mismo imán de siempre, ver
/// PickupBase). A diferencia del viejo sistema de una sola llave global,
/// esta llave sabe A QUÉ Grieta pertenece (Setup, llamado por quien la
/// instancia); al llegar al icono de su candado queda insertada. El candado
/// abre solo cuando también se venció el minijuego asociado.
/// </summary>
public class LockKeyPickup : PickupBase
{
    [Header("Mensaje al recogerla — reusa el mismo prefab de los números de daño, igual que ArrowPickup")]
    [SerializeField] private DamageNumber unlockMessagePrefab;
    [SerializeField] private string unlockMessageText = "¡Llave!";
    [SerializeField] private float unlockMessageLifetime = 2f;
    [SerializeField] private float unlockMessageScale = 0.5f;

    [Header("Sprite — vacío = generado por código (llave simple, teñida del mismo color que su candado)")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    private SpawnPointObjective targetRift;

    /// <summary>De qué Grieta es esta llave. Lo pregunta la propia Grieta al
    /// cargar el nivel, para no reponer una llave que ya está tirada ahí (ver
    /// `SpawnPointObjective.RestorePendingKey`).</summary>
    public bool BelongsTo(SpawnPointObjective rift)
    {
        return targetRift == rift;
    }

    /// <summary>Llamado por SpawnPointObjective justo después de Instantiate
    /// — a qué Grieta pertenece esta llave (decide qué candado abre y de qué
    /// color se pinta).</summary>
    public void Setup(SpawnPointObjective rift)
    {
        targetRift = rift;

        if (spriteRenderer != null && rift != null)
        {
            spriteRenderer.color = rift.LockColor;
        }
    }

    protected override void Awake()
    {
        base.Awake();

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && spriteRenderer.sprite == null) spriteRenderer.sprite = GetFallbackSprite();
    }

    private static Sprite fallbackKeySprite;

    private static Sprite GetFallbackSprite()
    {
        if (fallbackKeySprite != null) return fallbackKeySprite;

        const int size = 16;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        // Silueta simple de llave en blanco — el tinte real (m_Color, ver
        // Setup) es lo que la pinta del color de su Grieta, así un único
        // sprite base sirve para cualquier color sin generar uno por Grieta.
        Color white = Color.white;
        Color shade = new Color(0.75f, 0.75f, 0.75f);

        ProceduralSpriteUtils.DrawSquare(tex, size, 5, 11, 2, white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 5, 8, white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 5, 7, white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 5, 6, white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 5, 5, white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 5, 4, white);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 6, 4, shade);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 6, 6, shade);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 7, 4, white);

        ProceduralSpriteUtils.ApplyOutline(tex, size, new Color(0f, 0f, 0f, 1f));
        tex.Apply();

        fallbackKeySprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackKeySprite;
    }

    /// <summary>Agarrar la llave del piso YA NO abre el candado de una —
    /// en vez de eso, nace un `FlyingKeyEffect` que se queda volando detrás
    /// del jugador hasta que se acerca al candado que le corresponde, y
    /// recién ahí lo abre de verdad (ver esa clase). Este objeto (el
    /// pickup del piso) se destruye normal, como cualquier otro — lo que
    /// sigue existiendo es el nuevo.</summary>
    protected override void Collect()
    {
        if (targetRift != null)
        {
            GameObject flyingKeyObj = new GameObject("LlaveVolando");
            flyingKeyObj.transform.position = transform.position;
            FlyingKeyEffect flyingKey = flyingKeyObj.AddComponent<FlyingKeyEffect>();
            flyingKey.Setup(targetRift, spriteRenderer != null ? spriteRenderer.sprite : null,
                spriteRenderer != null ? spriteRenderer.color : Color.white);
        }

        if (unlockMessagePrefab == null) return;

        DamageNumber popup = Instantiate(unlockMessagePrefab, transform.position + Vector3.up * 0.3f, Quaternion.identity);
        popup.Setup(unlockMessageText, spriteRenderer != null ? spriteRenderer.color : Color.white, unlockMessageLifetime, unlockMessageScale);
    }
}
