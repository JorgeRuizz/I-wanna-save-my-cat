using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo que se ve moverse ADENTRO de una Grieta: motas de luz dando vueltas, y
/// cada tanto un par de ojos que te mira desde el fondo.
///
/// ====================== POR QUE TODO ES HIJO Y NADA MAS ======================
///
/// Son `SpriteRenderer` colgados de la Grieta y se acabo: sin collider, sin
/// rigidbody, sin `Health`, sin `Targetable`. Eso no es pereza, es el
/// requisito — estos efectos no pueden interferir con los ataques, con el
/// spawn de enemigos ni con las colisiones, y la unica forma de garantizarlo
/// es que no participen de ninguno de esos sistemas. Una flecha busca algo con
/// `Health` sobre los colliders que toca; aca no hay ni lo uno ni lo otro, asi
/// que le pasa de largo a todo esto sin enterarse.
///
/// Y COLGADOS DE LA GRIETA, no sueltos en el mundo: asi el sube y baja del
/// portal (ver `SpawnPointObjective`, el `floatAmplitude`) los lleva puestos
/// sin que nadie tenga que seguirlo, y cuando la Grieta se rompe se van con
/// ella.
///
/// ====================== NADA SE SALE DEL DIBUJO ======================
///
/// El radio no esta escrito a mano: sale de `spriteRenderer.bounds`, o sea del
/// dibujo de verdad del portal, convertido a coordenadas locales. Escribir un
/// numero habria significado que el dia que la Grieta cambie de tamanio los
/// efectos le quedan asomando — y "que no aparezcan fuera del area permitida"
/// es justamente lo que se pidio.
///
/// Encima se deja un margen (`InnerMargin`): el borde del sprite es el filo
/// del portal, y una mota pegada al filo se lee como que se escapa.
///
/// ====================== LA SOMBRA YA REACCIONABA ======================
///
/// No se toco, y vale la pena decir por que: `SpawnPointObjective` ya le
/// descuenta a la sombra el sube y baja del portal, y ademas la achica y la
/// aclara cuando sube (su `shadowFloatResponse` esta en 0, o sea que la sombra
/// se queda clavada en el piso mientras el portal flota). Esa es exactamente
/// la ilusion de flotabilidad pedida, y ya estaba andando. Lo que se agrega
/// aca se mueve DENTRO del portal, asi que no cambia a que altura esta el
/// portal y la sombra sigue estando bien sin tocar una linea.
/// </summary>
[DisallowMultipleComponent]
public class RiftInterior : MonoBehaviour
{
    // ===================================================== las motas

    /// <summary>Cuantas motas giran adentro.</summary>
    private static readonly Vector2Int MoteCount = new Vector2Int(5, 9);

    /// <summary>Que fraccion del radio puede ocupar una mota. Nunca 1: hay que
    /// dejar el filo libre.</summary>
    private const float InnerMargin = 0.78f;

    /// <summary>Vueltas por segundo de cada mota, en radianes. Con signo: la
    /// mitad gira para el otro lado, y eso es lo que evita que el conjunto se
    /// lea como un engranaje.</summary>
    private static readonly Vector2 MoteAngularSpeed = new Vector2(0.4f, 1.6f);

    /// <summary>Cada mota respira: se acerca y se aleja del centro. Sin esto
    /// las orbitas son circunferencias perfectas y se nota.</summary>
    private static readonly Vector2 MoteBreathSpeed = new Vector2(0.3f, 1.1f);
    private const float MoteBreathAmount = 0.3f;

    /// <summary>MAS CHICAS QUE LOS OJOS, y eso se corrigio despues de
    /// dibujarlo: con el rango viejo (0.05 a 0.13) una mota era casi siempre
    /// MAS grande que un ojo, asi que el interior se leia como una bolsa de
    /// luces y no se distinguia ningun par mirando. Las motas son el ambiente
    /// —polvo del portal— y lo que tiene que saltar a la vista son los
    /// ojos.</summary>
    private static readonly Vector2 MoteScale = new Vector2(0.03f, 0.07f);

    /// <summary>Los dos violetas del interior. El mismo color de la Grieta,
    /// para que se lea como que la luz sale de ella y no como que le cayeron
    /// luciernagas adentro.</summary>
    private static readonly Color MoteColorA = new Color(0.72f, 0.38f, 0.95f, 0.5f);
    private static readonly Color MoteColorB = new Color(0.45f, 0.72f, 1f, 0.42f);

    /// <summary>Por encima del portal (su cuerpo va en 4) y por debajo de los
    /// proyectiles.</summary>
    private const int MoteSortingOrder = 5;

    // ===================================================== los ojos

    /// <summary>Cada cuanto se asoma un par nuevo.</summary>
    private static readonly Vector2 EyeSpawnInterval = new Vector2(1.1f, 3.4f);

    /// <summary>Cuantos pares pueden estar mirando a la vez. Mas de tres y el
    /// interior se vuelve una multitud; el efecto de pelicula oscura necesita
    /// que se puedan contar.</summary>
    private const int MaxEyePairs = 3;

    private readonly List<Mote> motes = new List<Mote>();
    private readonly List<RiftEyes> eyes = new List<RiftEyes>();

    private SpriteRenderer body;
    private float radius;
    private float eyeTimer;
    private bool effectsBuilt;
    private bool stopped;

    private struct Mote
    {
        public Transform node;
        public float angle;
        public float angularSpeed;
        public float baseRadius;
        public float breathPhase;
        public float breathSpeed;
    }

    /// <summary>Lo agrega `SpawnPointObjective` cuando la Grieta nace entera.
    /// Idempotente.</summary>
    public static void Ensure(GameObject rift)
    {
        if (rift == null) return;

        RiftInterior interior = rift.GetComponent<RiftInterior>();
        if (interior == null) interior = rift.AddComponent<RiftInterior>();
        else interior.Restart();
    }

    private void Start()
    {
        if (!effectsBuilt) BuildInterior();
    }

    private void BuildInterior()
    {
        stopped = false;
        enabled = true;
        body = GetComponent<SpriteRenderer>();

        // EL RADIO SALE DEL DIBUJO. `bounds` esta en unidades de mundo y las
        // motas van en coordenadas locales, asi que hay que dividir por la
        // escala — si no, una Grieta escalada tendria los efectos al tamanio
        // equivocado.
        float scale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
        radius = body != null ? (body.bounds.extents.x / scale) * InnerMargin : 0.4f;

        BuildMotes();

        eyeTimer = Random.Range(EyeSpawnInterval.x, EyeSpawnInterval.y);
        effectsBuilt = true;
    }

    private void Restart()
    {
        if (stopped || !effectsBuilt)
        {
            StopAndClear();
            BuildInterior();
        }
        else
        {
            enabled = true;
        }
    }

    /// <summary>Detiene la creación y animación de los efectos, y los apaga
    /// inmediatamente antes de destruir sus GameObjects. Se conserva el
    /// componente para que ResetForPunishment pueda reconstruir el interior
    /// si una Grieta revive.</summary>
    public void StopAndClear()
    {
        if (stopped && motes.Count == 0 && eyes.Count == 0) return;

        stopped = true;
        enabled = false;

        for (int i = 0; i < motes.Count; i++)
        {
            Transform node = motes[i].node;
            if (node == null) continue;
            node.gameObject.SetActive(false);
            Destroy(node.gameObject);
        }
        motes.Clear();

        // Busca en la jerarquía además de usar la lista: así también limpia
        // ojos que hayan quedado bajo un hijo visual separado del portal.
        RiftEyes[] childEyes = GetComponentsInChildren<RiftEyes>(true);
        for (int i = 0; i < childEyes.Length; i++)
        {
            if (childEyes[i] != null) childEyes[i].RemoveImmediately();
        }
        eyes.Clear();
    }

    private void OnDestroy()
    {
        StopAndClear();
    }

    private void BuildMotes()
    {
        int count = Random.Range(MoteCount.x, MoteCount.y + 1);

        for (int i = 0; i < count; i++)
        {
            GameObject obj = new GameObject("Mota");
            obj.transform.SetParent(transform, false);

            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = GlowSpriteFactory.Spark;
            renderer.color = Random.value < 0.5f ? MoteColorA : MoteColorB;
            renderer.sortingOrder = MoteSortingOrder;

            float size = Random.Range(MoteScale.x, MoteScale.y);
            obj.transform.localScale = Vector3.one * size;

            float speed = Random.Range(MoteAngularSpeed.x, MoteAngularSpeed.y);
            if (Random.value < 0.5f) speed = -speed;

            motes.Add(new Mote
            {
                node = obj.transform,
                angle = Random.Range(0f, Mathf.PI * 2f),
                angularSpeed = speed,

                // Repartidas en el area y no todas en el borde: un anillo de
                // motas se lee como una rueda, no como un interior lleno.
                // La raiz reparte parejo por AREA en vez de por radio.
                baseRadius = radius * Mathf.Sqrt(Random.value) * 0.9f,

                breathPhase = Random.Range(0f, Mathf.PI * 2f),
                breathSpeed = Random.Range(MoteBreathSpeed.x, MoteBreathSpeed.y),
            });
        }
    }

    private void Update()
    {
        if (stopped) return;
        UpdateMotes();
        UpdateEyes();
    }

    private void UpdateMotes()
    {
        for (int i = 0; i < motes.Count; i++)
        {
            Mote mote = motes[i];
            if (mote.node == null) continue;

            mote.angle += mote.angularSpeed * Time.deltaTime;
            mote.breathPhase += mote.breathSpeed * Time.deltaTime;

            float breath = 1f + Mathf.Sin(mote.breathPhase) * MoteBreathAmount;

            // EL CLAMP ES LA GARANTIA, no una precaucion. El respiro puede
            // empujar a una mota mas alla de su orbita, y sin este tope la de
            // orbita mas grande terminaria asomando por fuera del dibujo del
            // portal justo en el pico de su respiracion.
            float r = Mathf.Min(mote.baseRadius * breath, radius);

            mote.node.localPosition = new Vector3(
                Mathf.Cos(mote.angle) * r,
                Mathf.Sin(mote.angle) * r,
                0f);

            motes[i] = mote;
        }
    }

    private void UpdateEyes()
    {
        for (int i = eyes.Count - 1; i >= 0; i--)
        {
            if (eyes[i] == null) eyes.RemoveAt(i);
        }

        if (eyes.Count >= MaxEyePairs) return;

        eyeTimer -= Time.deltaTime;
        if (eyeTimer > 0f) return;

        eyeTimer = Random.Range(EyeSpawnInterval.x, EyeSpawnInterval.y);

        // Repartido por area otra vez, y con margen de sobra para que el par
        // entero —que es ancho— entre adentro del dibujo.
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = radius * Mathf.Sqrt(Random.value) * 0.62f;

        Vector2 at = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;

        eyes.Add(RiftEyes.Create(transform, at));
    }
}

/// <summary>
/// Un par de ojos que se asoma desde adentro del portal, mira un rato y se
/// apaga.
///
/// LA REFERENCIA ES LA CUEVA OSCURA DE LAS CARICATURAS: en el negro total no
/// se ve ninguna criatura, solo dos puntos brillantes que parpadean. Por eso
/// los ojos NO tienen cuerpo, ni contorno, ni cabeza insinuada — dibujar algo
/// alrededor rompe el efecto, porque lo que da miedo es justamente no saber
/// que hay detras.
///
/// ====================== NINGUNO IGUAL A OTRO ======================
///
/// Se sortea todo lo que se puede sortear sin que dejen de ser ojos: cuanto
/// tardan en abrirse, cuanto miran, cuanto tardan en irse, que tan separados
/// estan, que tan grandes, cuanto se inclinan y de que color. Y los parpadeos
/// no estan en un reloj fijo — cada uno espera su propio rato.
///
/// Sin eso, tres pares abiertos a la vez parpadean al unisono y se leen como
/// una luz intermitente, que es exactamente lo contrario de "criaturas
/// distintas mirando".
/// </summary>
public class RiftEyes : MonoBehaviour
{
    private static readonly Vector2 FadeInRange = new Vector2(0.25f, 0.7f);
    private static readonly Vector2 StareRange = new Vector2(0.8f, 2.6f);
    private static readonly Vector2 FadeOutRange = new Vector2(0.3f, 0.9f);

    /// <summary>Cuanto se separan los dos ojos, COMO MULTIPLO DE SU TAMANIO
    /// y no en unidades fijas.
    ///
    /// Era fijo (0.08 a 0.16) y al dibujarlo se vio el problema: un par
    /// grande (0.17) con la separacion chica (0.08) quedaba con los dos ojos
    /// encimados, o sea un solo bulto en vez de una mirada. El hueco entre
    /// los ojos solo significa algo en relacion a lo que miden, asi que tiene
    /// que medirse en eso.
    ///
    /// Siempre mayor que 1: por debajo, los ojos se tocan.</summary>
    private static readonly Vector2 SpacingFactorRange = new Vector2(1.25f, 1.9f);

    /// <summary>Mas grandes que las motas a proposito: son lo que el jugador
    /// tiene que ver. Ver `RiftInterior.MoteScale`.</summary>
    private static readonly Vector2 SizeRange = new Vector2(0.15f, 0.22f);
    private static readonly Vector2 TiltRange = new Vector2(-18f, 18f);

    /// <summary>Cada cuanto parpadea mientras mira, y cuanto dura el
    /// parpadeo.</summary>
    private static readonly Vector2 BlinkEveryRange = new Vector2(0.4f, 1.5f);
    private const float BlinkSeconds = 0.09f;

    /// <summary>De que colores son. Casi blancos con un tinte: un ojo de color
    /// saturado se lee como una gema, uno casi blanco se lee como un ojo.
    /// </summary>
    private static readonly Color[] Tints =
    {
        new Color(1f, 0.95f, 0.8f),
        new Color(0.85f, 0.95f, 1f),
        new Color(1f, 0.82f, 0.86f),
        new Color(0.88f, 1f, 0.88f),
    };

    private const int EyeSortingOrder = 6;

    private SpriteRenderer left;
    private SpriteRenderer right;

    private float fadeIn;
    private float stare;
    private float fadeOut;

    private float elapsed;
    private float peakAlpha;

    private float blinkTimer;
    private float blinkRemaining;

    /// <summary>La almendra del ojo: nucleo duro y un halo corto alrededor.
    ///
    /// Se dibuja una sola vez y queda cacheada, igual que el resto de las
    /// fabricas del proyecto.</summary>
    private static Sprite eyeSprite;

    private static Sprite EyeSprite
    {
        get { return eyeSprite != null ? eyeSprite : (eyeSprite = BuildEyeSprite()); }
    }

    private static Sprite BuildEyeSprite()
    {
        const int size = 32;
        const float half = (size - 1) * 0.5f;

        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Una elipse acostada, medida como distancia normalizada.
                float dx = (x - half) / half;
                float dy = (y - half) / half;

                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > 1f) continue;

                // NUCLEO DURO Y CAIDA CORTA. Hasta 0.55 es blanco pleno; de
                // ahi al borde se apaga rapido. Un degradado largo vuelve a
                // dar la mancha difusa que habia que evitar.
                float alpha = d <= 0.55f ? 1f : Mathf.InverseLerp(1f, 0.55f, d);

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha * alpha));
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    public static RiftEyes Create(Transform rift, Vector2 localPosition)
    {
        GameObject obj = new GameObject("Ojos");
        obj.transform.SetParent(rift, false);
        obj.transform.localPosition = new Vector3(localPosition.x, localPosition.y, 0f);
        obj.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(TiltRange.x, TiltRange.y));

        RiftEyes eyes = obj.AddComponent<RiftEyes>();
        eyes.Build();

        return eyes;
    }

    private void Build()
    {
        float size = Random.Range(SizeRange.x, SizeRange.y);
        float spacing = size * Random.Range(SpacingFactorRange.x, SpacingFactorRange.y);
        Color tint = Tints[Random.Range(0, Tints.Length)];

        left = BuildEye(new Vector3(-spacing * 0.5f, 0f, 0f), size, tint);
        right = BuildEye(new Vector3(spacing * 0.5f, 0f, 0f), size, tint);

        fadeIn = Random.Range(FadeInRange.x, FadeInRange.y);
        stare = Random.Range(StareRange.x, StareRange.y);
        fadeOut = Random.Range(FadeOutRange.x, FadeOutRange.y);

        // No todos brillan igual: los mas tenues se leen como que estan mas
        // al fondo.
        peakAlpha = Random.Range(0.65f, 1f);

        blinkTimer = Random.Range(BlinkEveryRange.x, BlinkEveryRange.y);
    }

    private SpriteRenderer BuildEye(Vector3 localPosition, float size, Color tint)
    {
        GameObject obj = new GameObject("Ojo");
        obj.transform.SetParent(transform, false);
        obj.transform.localPosition = localPosition;

        // Mas ancho que alto: un circulo se lee como una chispa, una
        // almendra acostada se lee como un ojo entrecerrado.
        obj.transform.localScale = new Vector3(size, size * 0.52f, 1f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();

        // DIBUJO PROPIO Y NO `GlowSpriteFactory.Spark`. La chispa es una
        // mancha difusa — la misma que usan las motas— y al dibujarlo se vio
        // el problema: ojos y motas quedaban indistinguibles. Una almendra con
        // el centro duro tiene BORDE, y el borde es lo que convierte una luz
        // en una mirada.
        renderer.sprite = EyeSprite;
        renderer.color = new Color(tint.r, tint.g, tint.b, 0f);
        renderer.sortingOrder = EyeSortingOrder;

        return renderer;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;

        float alpha = EnvelopeAlpha();

        // El parpadeo va POR ENCIMA de la envolvente y no la reemplaza: si
        // apagara el alfa directo, un parpadeo justo al final cortaria el
        // desvanecido y los ojos desaparecerian de golpe.
        if (blinkRemaining > 0f)
        {
            blinkRemaining -= Time.deltaTime;
            alpha = 0f;
        }
        else
        {
            blinkTimer -= Time.deltaTime;
            if (blinkTimer <= 0f)
            {
                blinkTimer = Random.Range(BlinkEveryRange.x, BlinkEveryRange.y);
                blinkRemaining = BlinkSeconds;
            }
        }

        Apply(alpha);

        if (elapsed >= fadeIn + stare + fadeOut) Destroy(gameObject);
    }

    /// <summary>Abrir, mirar, cerrar.</summary>
    private float EnvelopeAlpha()
    {
        if (elapsed < fadeIn) return Mathf.Lerp(0f, peakAlpha, elapsed / fadeIn);

        if (elapsed < fadeIn + stare) return peakAlpha;

        float t = (elapsed - fadeIn - stare) / fadeOut;
        return Mathf.Lerp(peakAlpha, 0f, Mathf.Clamp01(t));
    }

    private void Apply(float alpha)
    {
        if (left != null)
        {
            Color c = left.color;
            left.color = new Color(c.r, c.g, c.b, alpha);
        }

        if (right != null)
        {
            Color c = right.color;
            right.color = new Color(c.r, c.g, c.b, alpha);
        }
    }

    /// <summary>Apaga los sprites este mismo frame y retira el GameObject;
    /// Destroy por sí solo espera al final del frame y dejaría un último
    /// parpadeo visible tras romperse el portal.</summary>
    public void RemoveImmediately()
    {
        enabled = false;
        if (left != null) left.enabled = false;
        if (right != null) right.enabled = false;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
