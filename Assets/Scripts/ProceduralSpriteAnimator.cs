using UnityEngine;

/// <summary>Qué familia de cuadros usar — uno por cada *SpriteFactory que
/// exista (ver `Kind`, abajo). Agregar un enemigo procedural nuevo es sumar
/// un valor acá + un caso en `GetFramesForState`, nada más.</summary>
public enum ProceduralEnemyKind
{
    Snake,
    Rat,
    Vampire,
    Turtle,
    Spider,
    Slime,
    Skeleton,

    /// <summary>El escarabajo de Grieta cuando deja la fila y pasa a pelear
    /// (ver `RiftScarab.BecomeRat`). Se dibuja con su propia fábrica pero por
    /// dentro es una Rata, así que acá solo cambia de dónde saca los
    /// fotogramas.</summary>
    Scarab,
}

/// <summary>
/// Reemplazo liviano de Animator para GoblinAI cuando el enemigo no tiene
/// ninguno asignado (ver `GoblinAI.PlayAnim`/`SetAnimSpeed`, que usan esto
/// en vez del Animator real si `animator` quedó en None) — implementa
/// `IEnemyAnimator` ciclando sprites generados por código (`Kind` elige de
/// cuál *SpriteFactory, ej. `SnakeSpriteFactory`/`RatSpriteFactory`) en vez
/// de reproducir clips de un Animator Controller armado a mano. Pensado para
/// enemigos con "animación simple" sin arte propio — no hace falta crear ni
/// cablear ningún Animator Controller en el Editor para este tipo de
/// enemigo, solo elegir el Kind correcto en el Prefab.
/// </summary>
public class ProceduralSpriteAnimator : MonoBehaviour, IEnemyAnimator
{
    [SerializeField] private ProceduralEnemyKind kind = ProceduralEnemyKind.Snake;

    /// <summary>Qué bicho es. Lo lee `GoblinAI` para decidir a qué altura se
    /// dibuja: los que se arrastran por el piso van por debajo de los que
    /// caminan.</summary>
    public ProceduralEnemyKind Kind => kind;

    /// <summary>Cambia de que fabrica saca sus dibujos, despues de nacer.
    ///
    /// Hace falta porque la Arania no tiene Prefab propio: se clona del Goblin
    /// Espada para heredarle el golpe ya ajustado, y recien entonces se la
    /// convierte (ver `SpiderSpawner.Dress`). Sin esto habria que mantener un
    /// Prefab de Arania en paralelo, y cada ajuste al golpe del Goblin Espada
    /// habria que copiarlo a mano al otro — que es como las dos cosas terminan
    /// distintas sin que nadie se de cuenta.</summary>
    public void ForceKind(ProceduralEnemyKind newKind)
    {
        kind = newKind;
        if (snakeVisual != null) snakeVisual.Suspend();

        // Y SE OLVIDA DEL ESTADO QUE TENIA. `Play` corta en seco si le piden el
        // mismo estado que ya estaba mostrando, asi que sin esto el enemigo se
        // quedaria con los fotogramas de la fabrica VIEJA hasta que cambie de
        // animacion por su cuenta — o sea, una arania con cuerpo de otra cosa
        // hasta que le toque morirse.
        currentState = "";
        currentFrames = null;
    }
    [SerializeField] private SpriteRenderer spriteRenderer;
    [SerializeField] private float frameDuration = 0.18f;

    private string currentState = "";
    private Sprite[] currentFrames;
    private int frameIndex;
    private float timer;
    private float speed = 1f;
    private SnakeBodyVisual snakeVisual;

    public float Speed { set => speed = value; }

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

        if (kind == ProceduralEnemyKind.Snake && spriteRenderer != null)
        {
            if (snakeVisual == null) snakeVisual = GetComponent<SnakeBodyVisual>();
            if (snakeVisual == null) snakeVisual = gameObject.AddComponent<SnakeBodyVisual>();
            snakeVisual.SetPose(spriteRenderer, state);
            currentFrames = null;
            return;
        }

        if (snakeVisual != null) snakeVisual.Suspend();
        currentFrames = GetFramesForState(kind, state);

        if (spriteRenderer != null)
        {
            // El set vertical de cada *SpriteFactory tiene la cabeza fija
            // abajo y se reusa tal cual para "Walk_Down" — para "Walk_Up" se
            // espeja en vertical acá (la cabeza queda arriba) en vez de
            // generar un segundo set de cuadros; para cualquier otro estado
            // (Side, Death_Down) se deja sin espejar. Va acá y no en
            // GoblinAI.SetFacing porque ESE flip es específico de cómo estas
            // fábricas arman sus cuadros — un enemigo con Animator real (el
            // Goblin) ya tiene un clip propio para cada dirección y no debe
            // tocarse.
            // Skeleton y slime son cuerpos erguidos/simétricos vistos desde
            // arriba. Voltearlos en vertical los ponía de cabeza; los demás
            // sprites verticales conservan su convención original.
            spriteRenderer.flipY = state == "Walk_Up"
                && kind != ProceduralEnemyKind.Skeleton
                && kind != ProceduralEnemyKind.Slime
                && kind != ProceduralEnemyKind.Scarab;

            if (currentFrames != null && currentFrames.Length > 0)
            {
                spriteRenderer.sprite = currentFrames[0];
            }
        }
    }

    private static Sprite[] GetFramesForState(ProceduralEnemyKind kind, string state)
    {
        switch (kind)
        {
            case ProceduralEnemyKind.Scarab:
                // El escarabajo que sigue la ruta de la grieta gira su cuerpo
                // hacia el rumbo. Al convertirse, GoblinAI no rota el
                // Transform; los estados laterales usan estos cuadros
                // horizontales y SetFacing aporta flipX para izquierda/derecha.
                if (state == "Death_Down")
                    return new[] { RiftScarabSpriteFactory.GetFrame(0) };
                if (state == "Walk_Side")
                    return new[] { RiftScarabSpriteFactory.GetHorizontalFrame(0),
                                   RiftScarabSpriteFactory.GetHorizontalFrame(1) };
                return new[] { RiftScarabSpriteFactory.GetFrame(0),
                               RiftScarabSpriteFactory.GetFrame(1) };
            case ProceduralEnemyKind.Rat:
                switch (state)
                {
                    case "Walk_Side": return RatSpriteFactory.HorizontalFrames;
                    case "Death_Down": return new[] { RatSpriteFactory.DeathSprite };
                    // "Walk_Down" y "Walk_Up" reusan el mismo set vertical —
                    // simplificación a propósito para la animación "simple".
                    default: return RatSpriteFactory.VerticalFrames;
                }
            case ProceduralEnemyKind.Spider:
                // Una arania vista desde arriba es simetrica: el mismo bulto
                // sirve mire hacia donde mire. Lo que cuenta la direccion son
                // las patas, y esas no son sprites (ver `SpiderLegs`).
                return state == "Death_Down"
                    ? new[] { SpiderSpriteFactory.DeathSprite }
                    : SpiderSpriteFactory.Frames;
            case ProceduralEnemyKind.Slime:
                // Una gota vista desde arriba es simetrica: el mismo juego de
                // cuadros sirve mire hacia donde mire. Lo que se anima no es
                // una caminata, es el bamboleo (ver `SlimeSpriteFactory`).
                return state == "Death_Down"
                    ? new[] { SlimeSpriteFactory.DeathSprite }
                    : SlimeSpriteFactory.Frames;
            case ProceduralEnemyKind.Vampire:
                // Silueta simétrica (murciélago visto desde arriba) — el
                // mismo set de cuadros sirve para las 3 direcciones, no hace
                // falta separar Horizontal de Vertical como con la
                // Serpiente/Rata (ver VampireSpriteFactory).
                return state == "Death_Down" ? new[] { VampireSpriteFactory.DeathSprite } : VampireSpriteFactory.Frames;
            case ProceduralEnemyKind.Turtle:
                switch (state)
                {
                    case "Walk_Side": return TurtleSpriteFactory.HorizontalFrames;
                    case "Death_Down": return new[] { TurtleSpriteFactory.DeathSprite };
                    default: return TurtleSpriteFactory.VerticalFrames;
                }
            case ProceduralEnemyKind.Skeleton:
                // Bipedo, asi que distingue perfil de frente igual que la
                // Rata y la Tortuga: de costado se le ve UNA cuenca.
                switch (state)
                {
                    case "Walk_Side": return SkeletonSpriteFactory.HorizontalFrames;
                    case "Death_Down": return new[] { SkeletonSpriteFactory.DeathSprite };
                    default: return SkeletonSpriteFactory.VerticalFrames;
                }
            default:
                switch (state)
                {
                    case "Walk_Side": return SnakeSpriteFactory.HorizontalFrames;
                    case "Death_Down": return new[] { SnakeSpriteFactory.DeathSprite };
                    default: return SnakeSpriteFactory.VerticalFrames;
                }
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
