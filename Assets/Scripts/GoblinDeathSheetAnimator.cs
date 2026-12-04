using UnityEngine;

/// <summary>
/// Plays the normal Goblin death atlas directly from its source texture.
/// Runtime slicing avoids depending on Unity's serialized sprite sub-asset IDs
/// for this externally supplied 2x2 sheet.
/// </summary>
[DisallowMultipleComponent]
public sealed class GoblinDeathSheetAnimator : MonoBehaviour
{
    private static readonly Rect[] DeathFrameRects =
    {
        new Rect(0f, 66f, 37f, 66f), // green pose (top-left)
        new Rect(37f, 66f, 37f, 66f), // white flash (top-right)
        new Rect(0f, 0f, 37f, 66f), // fading body (bottom-left)
        new Rect(37f, 0f, 37f, 66f) // final particles (bottom-right)
    };

    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private Texture2D deathSheet;
    [SerializeField, Min(0.01f)] private float frameDuration = 0.18f;
    [SerializeField, Min(1f)] private float pixelsPerUnit = 126f;

    private Sprite[] frames;
    private int frameIndex;
    private float frameTimer;
    private bool isPlaying;

    public bool PlayDeath()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();

        if (spriteRenderer == null || deathSheet == null)
            return false;

        if (deathSheet.width != 74 || deathSheet.height != 132)
        {
            Debug.LogError($"Goblin death sheet must be 74x132 pixels; got {deathSheet.width}x{deathSheet.height}.", this);
            return false;
        }

        if (!deathSheet.isReadable)
        {
            Debug.LogError("Goblin death sheet must have Read/Write Enabled so its frames can be created.", this);
            return false;
        }

        if (!CreateFrames())
            return false;

        frameIndex = 0;
        frameTimer = 0f;
        isPlaying = true;
        spriteRenderer.enabled = true;
        spriteRenderer.sprite = frames[frameIndex];
        return true;
    }

    private bool CreateFrames()
    {
        if (frames != null)
            return true;

        frames = new Sprite[DeathFrameRects.Length];
        for (int i = 0; i < DeathFrameRects.Length; i++)
        {
            frames[i] = Sprite.Create(
                deathSheet,
                DeathFrameRects[i],
                new Vector2(0.5f, 0.5f),
                pixelsPerUnit,
                0,
                SpriteMeshType.FullRect);

            if (frames[i] == null)
            {
                DestroyFrames();
                return false;
            }

            frames[i].name = $"GoblinDeath_{i}";
        }

        return true;
    }

    private void Update()
    {
        if (!isPlaying || frames == null || frames.Length == 0)
            return;

        frameTimer += Time.deltaTime;
        while (isPlaying && frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex++;

            if (frameIndex >= frames.Length)
            {
                frameIndex = frames.Length - 1;
                isPlaying = false;
                frameTimer = 0f;
            }

            spriteRenderer.sprite = frames[frameIndex];
        }
    }

    private void OnDestroy()
    {
        DestroyFrames();
    }

    private void DestroyFrames()
    {
        if (frames == null)
            return;

        for (int i = 0; i < frames.Length; i++)
        {
            if (frames[i] != null)
                Destroy(frames[i]);
        }

        frames = null;
    }
}
