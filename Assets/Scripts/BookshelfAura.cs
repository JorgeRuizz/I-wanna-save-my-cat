using UnityEngine;

/// <summary>
/// La magia que sale del librero: un halo que respira, los lomos que laten y
/// motas de color que suben y se apagan.
///
/// PARA QUÉ ESTÁ. El dibujo solo dice "esto es de hierro"; esto dice "esto
/// está vivo". Es lo que se pidió — que el objeto llame la atención e invite a
/// acercarse— y es también lo que lo distingue a un vistazo de los props del
/// mapa, que están todos quietos.
///
/// ====================== TRES CAPAS, TRES RITMOS ======================
///
/// Las tres cosas laten a velocidades DISTINTAS y con fases distintas, y esa
/// es la única razón por la que el conjunto se ve orgánico. Con un solo ritmo
/// compartido, el librero entero parpadearía como una lamparita floja: se
/// leería como un error de dibujo, no como energía.
///
///   1. **El halo**, lento y detrás de todo. Es el que se ve de lejos.
///   2. **Los lomos**, un poco más rápido. Es el que se ve de cerca y el que
///      dice que lo que brilla son los LIBROS, no el mueble.
///   3. **Las motas**, sueltas: cada una nace cuando le toca, sube y se apaga
///      por su cuenta.
///
/// SIN TAPAR EL HIERRO. El halo va detrás (orden más bajo que el mueble) y
/// nunca pasa de un alfa bajo; las motas son chicas y se apagan subiendo. La
/// idea es que el librero se vea MEJOR, no que se vea borroso — si el efecto
/// compite con el dibujo, el dibujo pierde y el objeto deja de leerse.
///
/// NO TOCA NADA MÁS. No tiene collider, no recibe daño, no habla con la
/// interacción ni con el libro: son sprites decorativos colgados del librero.
/// Se puede borrar este archivo y el librero sigue funcionando igual, solo que
/// apagado.
///
/// SIN BASURA PARA EL RECOLECTOR: las motas son un conjunto fijo que se
/// recicla, igual que el rastro del minijuego (ver `AbilityBookSparkTrail`).
/// </summary>
public class BookshelfAura : MonoBehaviour
{
    /// <summary>Cuántas motas pueden estar en el aire a la vez. Pocas a
    /// propósito: un enjambre se lee como humo, y lo que se quiere es que se
    /// puedan seguir con la vista de a una.</summary>
    private const int Motes = 7;

    private const float MoteLife = 2.6f;
    private const float MoteRise = 0.55f;

    /// <summary>Los mismos colores que los lomos (ver
    /// `BookshelfSpriteFactory`): lo que flota es lo que los libros sueltan,
    /// así que tiene que ser del mismo color que ellos.</summary>
    private static readonly Color[] Palette =
    {
        new Color(0.92f, 0.28f, 0.52f),
        new Color(0.35f, 0.80f, 1f),
        new Color(0.98f, 0.76f, 0.30f),
        new Color(0.66f, 0.46f, 1f),
        new Color(0.36f, 0.90f, 0.62f),
    };

    private SpriteRenderer halo;
    private SpriteRenderer books;

    private SpriteRenderer[] motes;
    private float[] moteBorn;
    private Vector2[] moteOrigin;
    private Color[] moteColor;

    private float spawnTimer;

    /// <summary>La engancha al librero. Idempotente, igual que
    /// `SpiderFlames.Ensure`.</summary>
    public static BookshelfAura Ensure(GameObject owner, SpriteRenderer bookRenderer)
    {
        if (owner == null) return null;

        BookshelfAura aura = owner.GetComponent<BookshelfAura>();
        if (aura == null) aura = owner.AddComponent<BookshelfAura>();

        aura.books = bookRenderer;
        aura.Build(owner.GetComponent<SpriteRenderer>());

        return aura;
    }

    private void Build(SpriteRenderer body)
    {
        if (halo != null) return;

        int bodyOrder = body != null ? body.sortingOrder : 0;
        string layer = body != null ? body.sortingLayerName : "Default";

        // ---- el halo, detrás del mueble ----
        GameObject haloObj = new GameObject("AuraDelLibrero");
        haloObj.transform.SetParent(transform, false);
        haloObj.transform.localPosition = new Vector3(0f, 0.1f, 0f);
        haloObj.transform.localScale = Vector3.one * 2.6f;

        halo = haloObj.AddComponent<SpriteRenderer>();
        halo.sprite = GlowSpriteFactory.Halo;
        halo.sortingLayerName = layer;

        // UN ORDEN POR DEBAJO DEL MUEBLE. Encima lo lavaría de azul; debajo,
        // el hierro se recorta contra la luz, que es lo que se quiere.
        halo.sortingOrder = bodyOrder - 1;

        // ---- las motas, por delante ----
        motes = new SpriteRenderer[Motes];
        moteBorn = new float[Motes];
        moteOrigin = new Vector2[Motes];
        moteColor = new Color[Motes];

        for (int i = 0; i < Motes; i++)
        {
            GameObject obj = new GameObject("Mota");
            obj.transform.SetParent(transform, false);

            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
            renderer.sprite = GlowSpriteFactory.Spark;
            renderer.sortingLayerName = layer;
            renderer.sortingOrder = bodyOrder + 2;
            renderer.enabled = false;

            motes[i] = renderer;
            moteBorn[i] = -999f;
        }
    }

    private void Update()
    {
        float now = Time.time;

        PulseHalo(now);
        PulseBooks(now);
        DriftMotes(now);
    }

    /// <summary>El halo respira: lento, y nunca del todo apagado.</summary>
    private void PulseHalo(float now)
    {
        if (halo == null) return;

        float wave = Mathf.Sin(now * 1.1f) * 0.5f + 0.5f;

        halo.color = new Color(0.45f, 0.72f, 1f, 0.12f + wave * 0.1f);
        halo.transform.localScale = Vector3.one * (2.5f + wave * 0.25f);
    }

    /// <summary>Los lomos laten.
    ///
    /// SE LES SUBE EL BRILLO, NO EL ALFA. Bajando el alfa los libros se
    /// volverían transparentes y se vería el hueco negro del mueble a través
    /// de ellos; subiendo el color hacia el blanco, parecen encenderse. Es la
    /// diferencia entre un fantasma y una brasa.</summary>
    private void PulseBooks(float now)
    {
        if (books == null) return;

        // Más rápido que el halo y con la fase corrida: ver el comentario de
        // la clase.
        float wave = Mathf.Sin(now * 1.9f + 1.3f) * 0.5f + 0.5f;
        float lift = 0.08f + wave * 0.14f;

        books.color = new Color(1f + lift, 1f + lift, 1f + lift, 1f);
    }

    /// <summary>Las motas: nacen abajo, suben y se apagan.</summary>
    private void DriftMotes(float now)
    {
        spawnTimer -= Time.deltaTime;

        if (spawnTimer <= 0f)
        {
            spawnTimer = Random.Range(0.28f, 0.6f);
            Spawn(now);
        }

        for (int i = 0; i < motes.Length; i++)
        {
            SpriteRenderer mote = motes[i];
            if (mote == null || !mote.enabled) continue;

            float age = (now - moteBorn[i]) / MoteLife;

            if (age >= 1f)
            {
                mote.enabled = false;
                continue;
            }

            // Sube y se va de costado con un vaivén suave: una mota que sube
            // derecho se ve como una burbuja de agua, no como magia.
            float sway = Mathf.Sin(age * 6.2f + i) * 0.09f;

            mote.transform.localPosition = new Vector3(
                moteOrigin[i].x + sway, moteOrigin[i].y + age * MoteRise, 0f);

            // Aparece, brilla y se apaga: el pico está al principio del
            // recorrido, no al final.
            float alpha = Mathf.Sin(age * Mathf.PI) * 0.75f;

            mote.color = new Color(moteColor[i].r, moteColor[i].g, moteColor[i].b, alpha);
            mote.transform.localScale = Vector3.one * (0.1f + (1f - age) * 0.06f);
        }
    }

    private void Spawn(float now)
    {
        for (int i = 0; i < motes.Length; i++)
        {
            if (motes[i] == null || motes[i].enabled) continue;

            // Nacen repartidas a lo ancho del mueble y a la altura de los
            // estantes: de los libros, no del piso.
            moteOrigin[i] = new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(-0.35f, 0.35f));
            moteColor[i] = Palette[Random.Range(0, Palette.Length)];
            moteBorn[i] = now;

            motes[i].transform.localPosition = moteOrigin[i];
            motes[i].enabled = true;

            return;
        }
    }
}
