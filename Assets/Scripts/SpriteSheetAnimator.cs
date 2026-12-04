using UnityEngine;

/// <summary>
/// Reemplazo liviano de Animator para GoblinAI (ver `IEnemyAnimator`), pero
/// a diferencia de `ProceduralSpriteAnimator` (que genera los cuadros por
/// código) este cicla sprites de arte YA CORTADO en el Editor — pensado para
/// los goblins nuevos con arte de verdad (`Assets/3 Dungeon Enemies/3` y
/// `/4`, Goblin Espada y Goblin de Fuego).
///
/// Mismo contrato de estados que el resto de esta familia: "Walk_Side"/
/// "Walk_Down"/"Walk_Up" ciclan cada uno su propio array de cuadros,
/// "Death_Down" muestra un único cuadro fijo. A diferencia de la Serpiente/
/// Rata, acá SÍ hay un array separado para "Up" (no se reusa el de "Down"
/// espejado) porque el sheet original ya trae los 3 sets por separado — no
/// hacía falta la simplificación.
/// </summary>
public class SpriteSheetAnimator : MonoBehaviour, IEnemyAnimator
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float frameDuration = 0.12f;

    [Header("Cuadros (arrastrá los sprites ya cortados del sheet correspondiente, en orden)")]
    [SerializeField] private Sprite[] walkDownFrames;
    [SerializeField] private Sprite[] walkUpFrames;
    [SerializeField] private Sprite[] walkSideFrames;
    [SerializeField] private Sprite deathSprite;

    private string currentState = "";
    private Sprite[] currentFrames;
    private int frameIndex;
    private float timer;
    private float speed = 1f;

    public float Speed { set => speed = value; }

    /// <summary>Duración del ciclo de caminata que está reproduciendo GoblinAI.</summary>
    public float CurrentCycleDuration => Mathf.Max(0.01f, frameDuration) * Mathf.Max(1, currentFrames != null ? currentFrames.Length : 1);

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Play(string state)
    {
        if (state == currentState) return;
        currentState = state;
        frameIndex = 0;
        timer = 0f;

        currentFrames = GetFramesForState(state);

        if (spriteRenderer != null && currentFrames != null && currentFrames.Length > 0)
        {
            spriteRenderer.sprite = currentFrames[0];
        }
    }

    private Sprite[] GetFramesForState(string state)
    {
        switch (state)
        {
            case "Walk_Side": return walkSideFrames;
            case "Walk_Up": return walkUpFrames;
            case "Death_Down": return deathSprite != null ? new[] { deathSprite } : null;
            default: return walkDownFrames;
        }
    }

    private void Update()
    {
        if (currentFrames == null || currentFrames.Length <= 1 || speed <= 0f) return;

        timer += Time.deltaTime * speed;
        if (timer < frameDuration) return;

        timer = 0f;
        frameIndex = (frameIndex + 1) % currentFrames.Length;
        if (spriteRenderer != null) spriteRenderer.sprite = currentFrames[frameIndex];
    }
}
