using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Puerta que bloquea la única salida de una room encerrada del mapa
/// procedural (ver `ProceduralLevelGenerator.BuildLockedRoom`) hasta que el
/// jugador la paga parado cerca y apretando la tecla de interactuar — mismo
/// patrón de "acercarse + tecla E + texto flotante con el precio" que ya
/// usan Chest/EnergyCenterShop/LevelExitDoor. El precio lo define quien arma
/// el generador (campo "Room Door Cost" en `ProceduralLevelGenerator`,
/// pasado acá vía `SetCost`) — nunca al azar, a pedido explícito del usuario
/// ("solo podré definir precio yo").
///
/// Se crea 100% por código (`gameObject.AddComponent`, sin Prefab) así que
/// no hace falta ningún paso en el Editor — ni para esto ni para cablear el
/// generador, porque instanciar por tipo (no por referencia a un Asset) no
/// depende de ningún GUID.
///
/// Mientras está cerrada: un `BoxCollider2D` sólido la bloquea físicamente
/// (al jugador Y a los goblins, que chocan contra cualquier collider de
/// verdad), y además se registra en `DynamicObstacles` — el mismo registro
/// que ya usan Cofre/Caja/Estante — para que `GridPathfinder` trate esa
/// celda como no caminable también a la hora de trazar camino, no solo al
/// chocar.
///
/// Paga una sola vez por partida — el estado "ya pagada" vive en
/// `DoorProgress`, con un ID derivado de su propia celda de grilla: como el
/// mapa se regenera con una semilla fija por intento (`ProceduralLevelSeed`),
/// la MISMA puerta cae siempre en la MISMA celda mientras no mueras del todo
/// y reinicies con "Empezar de Nuevo", así que ese ID es estable entre
/// reintentos (tecla R).
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class PaidRoomDoor : MonoBehaviour
{
    [SerializeField] private int cost = 40;
    [SerializeField] private float interactRange = 1.4f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;

    [Header("Visual — se genera uno simple por código si no le asignás sprites propios")]
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Sprite lockedSpriteOverride;
    [SerializeField] private Sprite openSpriteOverride;
    [SerializeField] private Color lockedColor = new Color(0.45f, 0.32f, 0.18f);
    [SerializeField] private Color openColor = new Color(0.75f, 0.65f, 0.35f, 0.35f);

    [Header("Texto flotante (se arma solo, no hace falta asignar nada)")]
    [SerializeField] private Vector3 promptOffset = new Vector3(0f, 0.6f, 0f);
    [SerializeField] private Color promptColor = Color.white;
    [SerializeField] private int promptFontSize = 24;
    [SerializeField] private float promptScale = 0.08f;

    [Header("Referencias (se autocompletan solas si las dejás en None)")]
    [SerializeField] private CameraFollow cameraFollow;
    [SerializeField] private float notEnoughShakeMagnitude = 0.12f;
    [Tooltip("Tilemap de referencia para convertir esta posición a una celda de grilla — mismo criterio que GridPathfinder/HazardGrid. Se autocompleta buscando \"Tilemap\".")]
    [SerializeField] private Tilemap referenceGrid;

    private Transform player;
    private TextMesh promptLabel;
    private BoxCollider2D col;
    private string doorId;
    private bool isPaid;

    /// <summary>Llamado por `ProceduralLevelGenerator` justo después de
    /// crear esta puerta — pisa el costo por default antes de que se
    /// muestre cualquier texto (Update recién corre al otro frame, nunca
    /// sincrónico con AddComponent, así que siempre llega a tiempo).</summary>
    public void SetCost(int newCost)
    {
        cost = Mathf.Max(0, newCost);
    }

    private void Awake()
    {
        col = GetComponent<BoxCollider2D>();

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer == null) spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = 2;

        if (cameraFollow == null && Camera.main != null) cameraFollow = Camera.main.GetComponent<CameraFollow>();

        if (referenceGrid == null)
        {
            GameObject wallsObj = GameObject.Find("Tilemap");
            if (wallsObj != null) referenceGrid = wallsObj.GetComponent<Tilemap>();
        }

        doorId = BuildDoorId();
        isPaid = DoorProgress.IsPaid(doorId);

        BuildPromptLabel();
        RefreshVisual();
        RefreshBlocking();
    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }

    private void OnDestroy()
    {
        if (!isPaid) DynamicObstacles.Unregister(transform.position, referenceGrid);
    }

    private string BuildDoorId()
    {
        // Con el piso adelante. La semilla del mapa se sortea una sola vez por
        // partida (ver `ProceduralLevelSeed`), así que la puerta del piso 2 cae
        // en la misma celda que la del piso 1 y, sin el piso en el ID, sacaba
        // la misma: pagar una dejaba la otra abierta gratis. Ver
        // `LevelScopedId`.
        if (referenceGrid == null) return LevelScopedId.For($"ProceduralDoor_{transform.position.x:0.##}_{transform.position.y:0.##}");

        Vector3Int cell = referenceGrid.WorldToCell(transform.position);
        return LevelScopedId.For($"ProceduralDoor_{cell.x}_{cell.y}");
    }

    private void Update()
    {
        if (isPaid || player == null) return;

        bool inRange = Vector2.Distance(transform.position, player.position) <= interactRange;

        if (promptLabel != null)
        {
            // El precio y el "abrir" se fueron al boton (ver `InteractPrompt`),
            // que los dibuja con un candado y el numero al pie.
            promptLabel.text = "";
        }

        if (inRange)
        {
            InteractPrompt.Offer(transform, QuickShopIconFactory.Padlock(28, Color.white),
                Vector2.Distance(transform.position, player.position),
                TryPay, cost, new Vector2(0f, 40f));
        }

        if (!SaveSlotPanel.IsNamingRun && inRange && Input.GetKeyDown(interactKey)
            && !BookshelfArchive.BlocksOtherInteractKeyActions && !EnergyCenterShop.AnyOpen)
        {
            BookshelfArchive.ConsumeInteractKey();
            TryPay();
        }
    }

    private void TryPay()
    {
        if (cost > 0 && !Currency.TrySpend(cost))
        {
            if (cameraFollow != null) cameraFollow.Shake(notEnoughShakeMagnitude);
            return;
        }

        isPaid = true;
        DoorProgress.SetPaid(doorId);

        RefreshVisual();
        RefreshBlocking();

        if (promptLabel != null) promptLabel.text = "";
    }

    private void RefreshBlocking()
    {
        if (col != null) col.enabled = !isPaid;

        if (isPaid) DynamicObstacles.Unregister(transform.position, referenceGrid);
        else DynamicObstacles.Register(transform.position, referenceGrid);
    }

    private void RefreshVisual()
    {
        if (spriteRenderer == null) return;

        bool usingOverride = isPaid ? openSpriteOverride != null : lockedSpriteOverride != null;

        spriteRenderer.sprite = isPaid
            ? (openSpriteOverride != null ? openSpriteOverride : GetFlatSprite())
            : (lockedSpriteOverride != null ? lockedSpriteOverride : GetFlatSprite());

        spriteRenderer.color = usingOverride ? Color.white : (isPaid ? openColor : lockedColor);
    }

    private void BuildPromptLabel()
    {
        GameObject labelObj = new GameObject("PaidRoomDoorPrompt");
        labelObj.transform.SetParent(transform, false);
        labelObj.transform.localPosition = promptOffset;
        labelObj.transform.localScale = Vector3.one * promptScale;

        promptLabel = labelObj.AddComponent<TextMesh>();
        promptLabel.text = "";
        promptLabel.color = promptColor;
        promptLabel.fontSize = promptFontSize;
        promptLabel.anchor = TextAnchor.LowerCenter;
        promptLabel.alignment = TextAlignment.Center;

        MeshRenderer promptRenderer = labelObj.GetComponent<MeshRenderer>();
        if (promptRenderer != null) promptRenderer.sortingOrder = 10;
    }

    private static Sprite flatSprite;

    private static Sprite GetFlatSprite()
    {
        if (flatSprite != null) return flatSprite;

        const int size = 16;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[size * size];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
        tex.SetPixels(pixels);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        flatSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return flatSprite;
    }
}
