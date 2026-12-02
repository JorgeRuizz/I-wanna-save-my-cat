using UnityEngine;

/// <summary>
/// Lo que sigue existiendo después de agarrar la llave del piso (ver
/// `LockKeyPickup.Collect`, que en vez de desbloquear el candado de una
/// crea uno de estos) — vuela detrás del jugador como si lo persiguiera en
/// el aire, y en cuanto el jugador se acerca lo suficiente al candado que
/// le corresponde (mismo color, en `LevelExitDoor`), sale disparada derecho
/// hacia él y lo "golpea" con un chispazo de partículas. La llave queda
/// insertada; el candado solo se abre si el minijuego asociado ya está vencido
/// (`AbilityBookProgress.Completed`).
/// Todo el vuelo final es rápido y sin animación de por medio, a propósito.
/// </summary>
public class FlyingKeyEffect : MonoBehaviour
{
    [Header("Siguiendo al jugador (mismo patrón que el Vampiro Acompañante)")]
    [SerializeField] private Vector2 followOffset = new Vector2(0.5f, 0.5f);
    [SerializeField] private float followLerpSpeed = 6f;
    [SerializeField] private float bobHeight = 0.1f;
    [SerializeField] private float bobSpeed = 4f;

    [Header("A qué distancia del candado que le corresponde larga a volar directo hacia él")]
    [SerializeField] private float triggerRange = 2.5f;

    [Header("Vuelo final hacia el candado — rápido, sin animación de por medio")]
    [SerializeField] private float flySpeed = 14f;
    [SerializeField] private float arriveDistance = 0.15f;
    [SerializeField] private float spinDegreesPerSecondWhileFlying = 720f;

    [Header("Chispazo al chocar con el candado")]
    [SerializeField] private int impactParticleCount = 18;
    [SerializeField] private float impactParticleSize = 0.14f;
    [SerializeField] private float impactParticleLifetime = 0.3f;

    private Transform player;
    private LevelExitDoor door;
    private SpawnPointObjective rift;
    private SpriteRenderer spriteRenderer;

    private bool flying;
    private bool transferring;
    private float bobPhase;
    private Vector3 originalScale;

    public SpawnPointObjective TargetRift => rift;
    public Color KeyColor => spriteRenderer != null ? spriteRenderer.color : Color.white;

    public void Setup(SpawnPointObjective forRift, Sprite keySprite, Color tint)
    {
        rift = forRift;
        bobPhase = Random.Range(0f, Mathf.PI * 2f);

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        door = FindObjectOfType<LevelExitDoor>();

        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sprite = keySprite;
        spriteRenderer.color = tint;
        spriteRenderer.sortingOrder = 12;
        originalScale = transform.localScale;
    }

    private void Update()
    {
        // Si la Grieta desapareciera de la escena por algún motivo raro
        // (no debería, se queda como cicatriz permanente, ver
        // SpawnPointObjective.OnBroken), no queda una llave volando sin
        // rumbo para siempre.
        if (rift == null)
        {
            Destroy(gameObject);
            return;
        }

        if (transferring) return;

        if (!flying)
        {
            UpdateFollowPlayer();
            CheckTriggerRange();
        }
        else
        {
            UpdateFlyToLock();
        }
    }

    /// <summary>Todas las llaves que ahora mismo siguen al jugador, EN ORDEN.
    ///
    /// Es lo que les permite repartirse: una llave sola no puede saber dónde
    /// ponerse sin saber cuántas hermanas tiene y cuál es ella. Con la lista,
    /// cada una pregunta su puesto y de ahí sale su lugar en el aire.
    ///
    /// Se mantiene sola: entra al empezar a seguir y sale al salir volando o al
    /// destruirse, así que cuando una se va las demás SE REACOMODAN — que es lo
    /// que evita el hueco raro en el medio de la fila.</summary>
    private static readonly System.Collections.Generic.List<FlyingKeyEffect> following =
        new System.Collections.Generic.List<FlyingKeyEffect>();

    /// <summary>Cuánto se abren en abanico, en grados, y a qué distancia.
    ///
    /// EN ABANICO Y NO EN FILA. Puestas una detrás de otra, las de atrás quedan
    /// tapadas por las de adelante en cuanto el jugador camina hacia la cámara,
    /// que es la mitad del tiempo. Repartidas en arco alrededor de él se ven
    /// las tres siempre, y el grupo se lee como un séquito en vez de como un
    /// error de dibujo.</summary>
    private const float FanSpreadDegrees = 52f;
    private const float FanRadius = 0.78f;

    private void OnEnable()
    {
        if (!following.Contains(this)) following.Add(this);
    }

    private void OnDisable()
    {
        following.Remove(this);
    }

    /// <summary>El lugar que le toca en el abanico.
    ///
    /// Con una sola llave devuelve el `followOffset` de siempre, así que el
    /// caso de una no cambia en nada respecto de como se veía.</summary>
    private Vector2 FanOffset()
    {
        int count = following.Count;
        if (count <= 1) return followOffset;

        int index = following.IndexOf(this);
        if (index < 0) return followOffset;

        // El abanico se centra en la dirección del `followOffset` original, así
        // que el grupo sigue colgando del mismo lado del jugador que antes.
        float baseAngle = Mathf.Atan2(followOffset.y, followOffset.x) * Mathf.Rad2Deg;

        // Repartidas parejo entre -spread/2 y +spread/2: con dos llaves sale
        // una a cada lado; con tres, una al medio y una a cada lado.
        float t = index / (float)(count - 1);
        float angle = baseAngle + Mathf.Lerp(-FanSpreadDegrees * 0.5f, FanSpreadDegrees * 0.5f, t);

        float rad = angle * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * FanRadius;
    }

    private void UpdateFollowPlayer()
    {
        if (player == null) return;

        Vector2 desired = (Vector2)player.position + FanOffset();
        desired.y += Mathf.Sin(Time.time * bobSpeed + bobPhase) * bobHeight;

        transform.position = Vector2.Lerp(transform.position, desired, followLerpSpeed * Time.deltaTime);
    }

    private void CheckTriggerRange()
    {
        if (door == null || player == null) return;

        // Con un bookshelf en el piso, la llave debe entrar primero al
        // circuito. No permitimos que el acercamiento directo al candado se
        // salte el libro-fusible ni el recorrido visual del infinito.
        if (Bookshelf.Active.Count > 0)
        {
            for (int i = 0; i < Bookshelf.Active.Count; i++)
            {
                Bookshelf shelf = Bookshelf.Active[i];
                if (shelf == null || Vector2.Distance(player.position, shelf.transform.position) > triggerRange)
                    continue;

                BookshelfInfinity infinity = shelf.GetComponent<BookshelfInfinity>();
                if (infinity != null && infinity.TryBeginKeyTransfer(this)) return;
            }

            return;
        }

        Vector2 lockPos = door.GetLockIconWorldPosition(rift);
        if (Vector2.Distance(player.position, lockPos) <= triggerRange) flying = true;
    }

    public bool BeginBookshelfTransfer()
    {
        if (transferring || flying || rift == null || spriteRenderer == null) return false;
        transferring = true;
        originalScale = transform.localScale;
        return true;
    }

    public void SetBookshelfTransferPosition(Vector2 position, float scale)
    {
        if (!transferring) return;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
        transform.localScale = originalScale * Mathf.Max(0.1f, scale);
    }

    public void CompleteBookshelfTransfer(Vector2 lockPosition)
    {
        if (!transferring) return;
        transferring = false;
        transform.localScale = originalScale;
        Arrive(lockPosition);
    }

    public void CancelBookshelfTransfer()
    {
        if (!transferring) return;
        transferring = false;
        transform.localScale = originalScale;
    }

    private void UpdateFlyToLock()
    {
        Vector2 targetPos = door != null ? door.GetLockIconWorldPosition(rift) : (Vector2)transform.position;
        Vector2 toTarget = targetPos - (Vector2)transform.position;

        transform.Rotate(0f, 0f, spinDegreesPerSecondWhileFlying * Time.deltaTime);

        if (toTarget.magnitude <= arriveDistance)
        {
            Arrive(targetPos);
            return;
        }

        transform.position += (Vector3)(toTarget.normalized * flySpeed * Time.deltaTime);
    }

    private void Arrive(Vector2 position)
    {
        Color particleColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
        ArrowFx.Burst(position, impactParticleCount, particleColor, impactParticleSize, impactParticleLifetime, 0.2f);

        if (rift != null)
        {
            if (door != null)
            {
                door.RegisterInsertedKey(rift);
            }
            else if (LockProgress.SetKeyInserted(rift.LockProgressId))
            {
                // No debería ocurrir en un nivel normal, pero conservar la
                // inserción permite resolverla si la puerta aparece después.
                SaveSlots.AutoSave();
            }
        }

        Destroy(gameObject);
    }
}
