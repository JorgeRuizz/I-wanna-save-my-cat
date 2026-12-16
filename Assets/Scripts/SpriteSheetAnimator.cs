using System;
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
/// "Death_Down" muestra un único cuadro fijo. El Goblin Mago puede usar además
/// un conjuro de una sola pasada y soltar el proyectil en un cuadro concreto.
/// A diferencia de la Serpiente/Rata, acá SÍ hay un array separado para "Up"
/// porque el sheet original ya trae los 3 sets por separado — no se espeja el
/// de "Down".
/// </summary>
public class SpriteSheetAnimator : MonoBehaviour, IEnemyAnimator
{
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float frameDuration = 0.12f;

    [Header("Cuadros (arrastrá los sprites ya cortados del sheet correspondiente, en orden)")]
    [SerializeField] private Sprite[] walkDownFrames;
    [SerializeField] private Sprite[] walkUpFrames;
    [SerializeField] private Sprite[] walkSideFrames;
    [SerializeField] private Sprite[] castFrames;
    [SerializeField, Min(0)] private int castReleaseFrame = 5;
    [SerializeField] private Sprite deathSprite;

    private string currentState = "";
    private Sprite[] currentFrames;
    private int frameIndex;
    private float timer;
    private float speed = 1f;
    private float speedAfterOneShot = 1f;
    private bool isPlayingOneShot;
    private bool castReleaseSent;
    private Action castReleaseCallback;
    private Action castCompleteCallback;

    public float Speed
    {
        set
        {
            if (isPlayingOneShot)
                speedAfterOneShot = value;
            else
                speed = value;
        }
    }

    public bool IsPlayingOneShot => isPlayingOneShot;
    public string CurrentState => currentState;

    /// <summary>Duración del ciclo de caminata que está reproduciendo GoblinAI.</summary>
    public float CurrentCycleDuration => Mathf.Max(0.01f, frameDuration) * Mathf.Max(1, currentFrames != null ? currentFrames.Length : 1);

    /// <summary>Duración del ciclo de caminata que está reproduciendo GoblinAI.</summary>
    public float CurrentCycleDuration => Mathf.Max(0.01f, frameDuration) * Mathf.Max(1, currentFrames != null ? currentFrames.Length : 1);

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Play(string state)
    {
        // Una muerte interrumpe un conjuro que estaba en curso para que nunca
        // salga una bola de fuego del goblin cuando ya está muerto.
        if (isPlayingOneShot && state != "Death_Down") return;

        if (state == "Death_Down")
        {
            isPlayingOneShot = false;
            castReleaseCallback = null;
            castCompleteCallback = null;
            castReleaseSent = true;
        }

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

    /// <summary>Reproduce el conjuro una sola vez y libera el proyectil al
    /// alcanzar el cuadro de lanzamiento. Devuelve false si el prefab no
    /// tiene un sheet de conjuro configurado.</summary>
    public bool PlayCast(Action onRelease, Action onComplete = null)
    {
        if (spriteRenderer == null || castFrames == null || castFrames.Length == 0)
            return false;

        currentState = "Cast";
        currentFrames = castFrames;
        frameIndex = 0;
        timer = 0f;
        speedAfterOneShot = speed;
        speed = 1f;
        isPlayingOneShot = true;
        castReleaseSent = false;
        castReleaseCallback = onRelease;
        castCompleteCallback = onComplete;

        // El único sheet entregado para conjurar mira hacia cámara. Conserva
        // esa orientación aunque el proyectil se dirija lateralmente o arriba.
        spriteRenderer.flipX = false;
        spriteRenderer.flipY = false;
        spriteRenderer.sprite = currentFrames[0];
        return true;
    }

    private Sprite[] GetFramesForState(string state)
    {
        switch (state)
        {
            case "Walk_Side": return walkSideFrames;
            case "Walk_Up": return walkUpFrames;
            case "Cast": return castFrames;
            case "Death_Down": return deathSprite != null ? new[] { deathSprite } : null;
            default: return walkDownFrames;
        }
    }

    private void Update()
    {
        if (isPlayingOneShot)
        {
            timer += Time.deltaTime;
            while (isPlayingOneShot && frameDuration > 0f && timer >= frameDuration)
            {
                timer -= frameDuration;
                if (frameIndex < currentFrames.Length - 1)
                {
                    frameIndex++;
                    if (spriteRenderer != null) spriteRenderer.sprite = currentFrames[frameIndex];
                }

                if (!castReleaseSent && frameIndex >= Mathf.Clamp(castReleaseFrame, 0, currentFrames.Length - 1))
                {
                    castReleaseSent = true;
                    Action release = castReleaseCallback;
                    castReleaseCallback = null;
                    release?.Invoke();
                }

                if (frameIndex >= currentFrames.Length - 1)
                {
                    isPlayingOneShot = false;
                    speed = speedAfterOneShot;
                    Action complete = castCompleteCallback;
                    castCompleteCallback = null;
                    complete?.Invoke();
                }
            }

            return;
        }

        if (currentFrames == null || currentFrames.Length <= 1 || speed <= 0f) return;

        timer += Time.deltaTime * speed;
        if (timer < frameDuration) return;

        timer = 0f;
        frameIndex = (frameIndex + 1) % currentFrames.Length;
        if (spriteRenderer != null) spriteRenderer.sprite = currentFrames[frameIndex];
    }
}
