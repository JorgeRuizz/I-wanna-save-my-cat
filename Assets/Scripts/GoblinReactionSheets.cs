using UnityEngine;

/// <summary>
/// Las animaciones de una sola pasada del goblin: recibir un golpe y pegar.
///
/// ====================== QUE PROBLEMA RESUELVE ======================
///
/// El goblin espada tenía cuatro animaciones —caminar en tres direcciones y
/// morir— y nada más. Pegaba cuerpo a cuerpo con el ciclo de caminar puesto,
/// y recibir un flechazo era solo un destello de color.
///
/// ====================== POR QUE NO VA POR EL ANIMATOR ======================
///
/// Las caminatas y la muerte viven en `Goblin.controller`, con sus clips
/// `.anim` apuntando a sprites ya recortados en el editor de Unity. Para
/// agregar un estado ahí hace falta abrir Unity: recortar la hoja, crear el
/// clip, enlazarlo. Acá la hoja se recorta EN EJECUCION —igual que las del
/// mago (ver `PlayerController.SliceHorizontalSheet`) y que la de muerte
/// (`GoblinDeathSheetAnimator`)— así que alcanza con arrastrar el PNG.
///
/// Mientras la pasada corre, el Animator se apaga: si no, su clip de caminar
/// le pisaría el sprite cuadro a cuadro. Al terminar se vuelve a prender y el
/// goblin sigue como estaba. Es el mismo trato que ya hace la muerte.
///
/// ====================== SOLO MIRANDO HACIA ABAJO ======================
///
/// Pedido: "el del goblin espada recibiendo daño: pero únicamente aplica si
/// el daño lo recibe mirando hacia abajo, si goblin está walk up no tiene
/// animación de daño aún".
///
/// Las dos hojas están dibujadas de frente. Usarlas mirando hacia arriba o de
/// costado haría que el goblin se dé vuelta de golpe para recibir el golpe y
/// se vuelva a dar vuelta: peor que no tener animación. Así que si no está
/// mirando hacia abajo, esto no hace nada y el goblin se queda con lo de
/// siempre — el destello al recibir, y el ciclo de caminar al pegar.
///
/// EL TAMAÑO SE NORMALIZA. Las hojas nuevas son de 38x38 y las caminatas que
/// el goblin ya tenía son de 42x42: a la misma densidad de píxeles, el goblin
/// encogería un 10% cada vez que lo golpean. `pixelsPerUnit` se calcula del
/// alto del cuadro para que el dibujo mida siempre lo mismo en pantalla, sea
/// cual sea la hoja (ver `WorldHeight`).
/// </summary>
public class GoblinReactionSheets : MonoBehaviour
{
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Hojas — tiras horizontales de cuadros cuadrados, de frente")]
    [SerializeField] private Texture2D hurtDownSheet;
    [SerializeField] private Texture2D attackDownSheet;

    [Header("Ritmo")]
    [SerializeField, Min(0.01f)] private float hurtFrameDuration = 0.055f;
    [SerializeField, Min(0.01f)] private float attackFrameDuration = 0.05f;

    /// <summary>Cuánto mide el goblin de alto, en unidades de mundo.
    ///
    /// Es de lo que sale la densidad de píxeles de cada hoja: una de 38 y una
    /// de 42 tienen que terminar midiendo esto mismo, o el goblin encogería
    /// cada vez que lo golpean.
    ///
    /// EL NUMERO ESTA MEDIDO de las caminatas que ya tenía: sus cuadros son
    /// de 42 píxeles, su `.meta` dice 91 de densidad, y la raíz del prefab
    /// está en escala 2. 42 / 91 × 2 = 0.923.</summary>
    [SerializeField, Min(0.01f)] private float worldHeight = 0.923f;

    private Sprite[] hurtFrames;
    private Sprite[] attackFrames;

    private Sprite[] playing;
    private float frameDuration;
    private int frameIndex;
    private float frameTimer;

    private Animator animator;
    private bool animatorWasEnabled;

    /// <summary>El otro que escribe el sprite.
    ///
    /// Hay dos formas de animar un enemigo en este proyecto: el `Animator` con
    /// sus clips (la del goblin mago) y `SpriteSheetAnimator`, que cambia el
    /// sprite desde su propio `Update` (la del goblin espada). Los dos le
    /// ganarían a esta pasada cuadro a cuadro, así que se pausa el que haya.
    /// </summary>
    private SpriteSheetAnimator sheetAnimator;

    private bool sheetAnimatorWasEnabled;

    /// <summary>Si hay una pasada corriendo ahora.</summary>
    public bool IsPlaying => playing != null;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        sheetAnimator = GetComponent<SpriteSheetAnimator>();
    }

    /// <summary>El golpe recibido. Devuelve si se reprodujo algo.</summary>
    public bool PlayHurt(bool facingDown)
    {
        if (!facingDown) return false;

        if (hurtFrames == null) hurtFrames = Slice(hurtDownSheet, nameof(hurtDownSheet));

        return Begin(hurtFrames, hurtFrameDuration);
    }

    /// <summary>El golpe dado. Devuelve si se reprodujo algo.</summary>
    public bool PlayAttack(bool facingDown)
    {
        if (!facingDown) return false;

        if (attackFrames == null) attackFrames = Slice(attackDownSheet, nameof(attackDownSheet));

        return Begin(attackFrames, attackFrameDuration);
    }

    /// <summary>Corta la pasada y devuelve el mando al Animator.
    ///
    /// La muerte la llama: una pasada de "me pegaron" sobrevivéndole al
    /// cadáver dejaría al goblin de pie encima de su propia animación de
    /// morir.</summary>
    public void Stop()
    {
        if (playing == null) return;

        playing = null;

        if (animator != null && animatorWasEnabled) animator.enabled = true;
        if (sheetAnimator != null && sheetAnimatorWasEnabled) sheetAnimator.enabled = true;
    }

    private bool Begin(Sprite[] frames, float duration)
    {
        if (frames == null || frames.Length == 0 || spriteRenderer == null) return false;

        // El Animator se apaga mientras dura: su clip de caminar reescribe el
        // sprite todos los cuadros y le ganaría a esto.
        if (animator != null)
        {
            if (playing == null) animatorWasEnabled = animator.enabled;
            animator.enabled = false;
        }

        if (sheetAnimator != null)
        {
            if (playing == null) sheetAnimatorWasEnabled = sheetAnimator.enabled;
            sheetAnimator.enabled = false;
        }

        playing = frames;
        frameDuration = Mathf.Max(0.01f, duration);
        frameIndex = 0;
        frameTimer = 0f;

        spriteRenderer.sprite = playing[0];

        return true;
    }

    private void Update()
    {
        if (playing == null) return;

        // Con el juego detenido no avanza, igual que todo lo demás.
        frameTimer += Time.deltaTime;

        while (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            frameIndex++;

            if (frameIndex >= playing.Length)
            {
                Stop();
                return;
            }

            if (spriteRenderer != null) spriteRenderer.sprite = playing[frameIndex];
        }
    }

    /// <summary>Corta una tira horizontal de cuadros cuadrados.
    ///
    /// Mismas dos exigencias que la del mago: tira horizontal y el ancho
    /// múltiplo del alto. Si no, no recorta y avisa — mejor que repartir
    /// cuadros cortados al medio.</summary>
    private Sprite[] Slice(Texture2D texture, string sheetName)
    {
        if (texture == null) return null;

        int side = texture.height;
        if (side <= 0 || texture.width % side != 0)
        {
            Debug.LogWarning("GoblinReactionSheets: la hoja '" + sheetName + "' ("
                + texture.name + ") mide " + texture.width + "x" + texture.height
                + ", y el ancho no es multiplo del alto: los cuadros tienen que "
                + "ser cuadrados.", this);
            return null;
        }

        texture.filterMode = FilterMode.Point;

        int count = texture.width / side;
        Sprite[] frames = new Sprite[count];

        // ====================== LA HOJA SE MIDE SOLA ======================
        //
        // No alcanza con normalizar por el alto del CUADRO: el dibujo no
        // llena el cuadro por igual en todas las hojas. Las caminatas que el
        // goblin ya tenía ocupan sus 42 píxeles enteros; las nuevas ocupan 33
        // de 38. Igualando cuadros, el goblin encogería al recibir el golpe y
        // además subiría un píxel, porque sus pies quedan más arriba.
        //
        // Así que se mide el dibujo —el rectángulo que de verdad tiene algo— y
        // de ahí salen las dos cosas:
        //
        //   · la densidad, para que el CUERPO mida siempre `worldHeight`;
        //   · el pivote, para que los PIES caigan siempre donde caían.
        //
        // La fórmula del pivote sale de las caminatas: su dibujo llega hasta
        // el borde de abajo y su pivote está al centro, o sea que sus pies
        // quedan medio cuerpo por debajo del pivote. Para cualquier hoja eso
        // es `piesDesdeAbajo + cuerpo / 2`. Con las caminatas da 0 + 21 de 42,
        // que es exactamente el 0.5 que ya tenían: esto no cambia lo que ya
        // andaba, lo generaliza.
        int bodyTop, bodyBottom;
        MeasureDrawing(texture, side, count, out bodyTop, out bodyBottom);

        int bodyPixels = Mathf.Max(1, bodyBottom - bodyTop + 1);
        int feetFromBottom = Mathf.Max(0, side - 1 - bodyBottom);

        float rootScale = Mathf.Max(0.01f, Mathf.Abs(transform.lossyScale.y));
        float pixelsPerUnit = bodyPixels * rootScale / Mathf.Max(0.01f, worldHeight);
        float pivotY = (feetFromBottom + bodyPixels * 0.5f) / side;

        for (int i = 0; i < count; i++)
        {
            frames[i] = Sprite.Create(texture,
                new Rect(i * side, 0, side, side),
                new Vector2(0.5f, pivotY),
                pixelsPerUnit, 0, SpriteMeshType.FullRect);

            frames[i].name = texture.name + "_" + i;
        }

        return frames;
    }

    /// <summary>El alto que ocupa el dibujo dentro del cuadro, en filas.
    ///
    /// Se mira la hoja ENTERA y no un cuadro: el goblin levanta el brazo en
    /// unos cuadros y no en otros, así que midiendo de a uno el tamaño
    /// cambiaría cuadro a cuadro. La unión de todos da la silueta completa, y
    /// con eso el dibujo no se mueve.
    ///
    /// `bottom` es la última fila con algo, contada desde ARRIBA (como las
    /// coordenadas de la textura al leerla por filas).</summary>
    private static void MeasureDrawing(Texture2D texture, int side, int count,
        out int top, out int bottom)
    {
        top = 0;
        bottom = side - 1;

        Color32[] pixels;
        try
        {
            pixels = texture.GetPixels32();
        }
        catch (UnityException)
        {
            // Sin "Read/Write Enabled" no se puede mirar: se usa el cuadro
            // entero, que es lo que se hacía antes de medir.
            Debug.LogWarning("GoblinReactionSheets: la hoja '" + texture.name
                + "' no es legible (Read/Write Enabled), asi que no se le "
                + "puede medir el dibujo: se usa el cuadro entero y el goblin "
                + "puede cambiar de tamanio al recibir el golpe.");
            return;
        }

        int width = texture.width;
        int primera = -1;
        int ultima = -1;

        // `GetPixels32` devuelve de abajo hacia arriba.
        for (int fila = 0; fila < side; fila++)
        {
            bool algo = false;

            for (int x = 0; x < width && !algo; x++)
            {
                if (pixels[fila * width + x].a > 8) algo = true;
            }

            if (!algo) continue;

            if (primera < 0) primera = fila;
            ultima = fila;
        }

        if (primera < 0) return;

        // De filas desde abajo a filas desde arriba.
        top = side - 1 - ultima;
        bottom = side - 1 - primera;
    }

    private void OnDisable()
    {
        Stop();
    }
}
