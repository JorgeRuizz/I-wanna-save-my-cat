using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La magia morada que emana de algo: chispas que salen del contorno y suben
/// apagándose, como electricidad escapándose.
///
/// ====================== DOS DUENIOS, UN SOLO EFECTO ======================
///
/// Lo piden dos cosas que no tienen nada que ver entre sí: la mesa de
/// apuestas (`LuckyDicePanel`, que es interfaz) y la Calavera lanzahuesos
/// (que es un bicho del mundo). Se pidió explícitamente que fuera "el mismo
/// efecto", así que está escrito una vez y sirve a los dos.
///
/// POR ESO HAY DOS MODOS. En interfaz las partículas son `Image` colgadas de
/// un `RectTransform` y se miden en píxeles de Canvas; en el mundo son
/// `SpriteRenderer` y se miden en unidades. La forma de la animación —de
/// dónde salen, cómo suben, cómo se apagan— es la misma en los dos, que es
/// lo que importaba.
///
/// ====================== SALEN DEL BORDE, NO DEL CENTRO ======================
///
/// Y ese es todo el truco. Partículas naciendo en el medio y abriéndose se
/// leen como una explosión; naciendo EN EL CONTORNO y subiendo se leen como
/// algo que rezuma del objeto. Es la diferencia entre "esto estalló" y "esto
/// está cargado".
/// </summary>
public class ArcaneAura : MonoBehaviour
{
    /// <summary>Los tres morados: el del borde, el del medio y el destello.
    /// Públicos porque quien los usa también tiñe su propio marco con ellos,
    /// y dos moradas parecidos pero distintos se ven como un error.</summary>
    public static readonly Color Deep = new Color(0.28f, 0.10f, 0.42f);
    public static readonly Color Glow = new Color(0.62f, 0.28f, 0.92f);
    public static readonly Color Spark = new Color(0.85f, 0.62f, 1f);

    private const float SpawnInterval = 0.045f;
    private const float Lifetime = 0.9f;
    private const int MaxAlive = 48;

    private class Mote
    {
        public Transform Node;
        public Graphic UiGraphic;
        public SpriteRenderer WorldArt;
        public Vector2 Velocity;
        public float Age;
        public float Size;
    }

    private readonly List<Mote> motes = new List<Mote>();

    private RectTransform uiFrame;
    private float spawnTimer;
    private float worldRadius;
    private int sortingOrder;

    private static Sprite dot;

    /// <summary>Pone el aura en un panel de interfaz. `frame` es el recuadro
    /// cuyo contorno emite.</summary>
    public static ArcaneAura AttachToUi(RectTransform frame, int order = 0)
    {
        if (frame == null) return null;

        GameObject obj = new GameObject("AuraArcana", typeof(RectTransform));
        obj.transform.SetParent(frame, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        ArcaneAura aura = obj.AddComponent<ArcaneAura>();
        aura.uiFrame = frame;
        aura.sortingOrder = order;

        return aura;
    }

    /// <summary>Y en algo del mundo. `radius` es de dónde salen, en unidades.</summary>
    public static ArcaneAura AttachToWorld(Transform owner, float radius, int order)
    {
        if (owner == null) return null;

        GameObject obj = new GameObject("AuraArcana");
        obj.transform.SetParent(owner, false);
        obj.transform.localPosition = Vector3.zero;

        ArcaneAura aura = obj.AddComponent<ArcaneAura>();
        aura.worldRadius = Mathf.Max(0.1f, radius);
        aura.sortingOrder = order;

        return aura;
    }

    // ====================== Y TAMBIEN SABE ESTALLAR ======================
    //
    // El aura normal gotea desde el contorno sin parar. La campana de las
    // rondas necesita lo contrario: UN estallido, de golpe, saliendo del
    // centro hacia afuera — las ondas del ruido que acaba de hacer.
    //
    // Es el mismo bicho con otro patron de nacimiento, no un sistema nuevo:
    // los motes, el dibujo del punto y el bucle que los apaga ya estaban
    // escritos. Un segundo emisor de particulas de interfaz solo para esto
    // seria mantener dos cosas que se apagan igual.
    private bool oneShot;

    /// <summary>Un anillo de chispas que sale del centro de `frame` y se
    /// abre. No se repite: el objeto se destruye solo al apagarse la
    /// ultima.</summary>
    public static ArcaneAura RingBurstUi(RectTransform frame, int count,
        Color tint, float speed)
    {
        if (frame == null) return null;

        ArcaneAura aura = AttachToUi(frame);
        if (aura == null) return null;

        aura.oneShot = true;

        for (int i = 0; i < count; i++)
        {
            // Repartidas parejo alrededor, con un desvio chico: perfectamente
            // regulares se leen como un engranaje, no como un ruido.
            float angle = (i / (float)count) * Mathf.PI * 2f
                + Random.Range(-0.18f, 0.18f);

            float push = speed * Random.Range(0.75f, 1.25f);

            aura.SpawnRadial(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * push,
                tint);
        }

        return aura;
    }

    private void SpawnRadial(Vector2 velocity, Color tint)
    {
        Mote mote = new Mote
        {
            Age = 0f,
            Size = Random.Range(3f, 6f),
            Velocity = velocity,
        };

        GameObject obj = new GameObject("Chispa", typeof(RectTransform));
        obj.transform.SetParent(transform, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(mote.Size, mote.Size);
        rect.anchoredPosition = Vector2.zero;

        Image image = obj.AddComponent<Image>();
        image.sprite = Dot;
        image.color = tint;
        image.raycastTarget = false;

        mote.Node = rect;
        mote.UiGraphic = image;

        motes.Add(mote);
    }

    private void Update()
    {
        // SIN ESCALAR EL TIEMPO: la mesa de apuestas corre con el juego
        // frenado, y un aura congelada sobre un panel vivo se ve rota.
        float dt = Time.unscaledDeltaTime;

        if (!oneShot)
        {
            spawnTimer -= dt;
            if (spawnTimer <= 0f && motes.Count < MaxAlive)
            {
                spawnTimer = SpawnInterval;
                Spawn();
            }
        }
        else if (motes.Count == 0)
        {
            // Se apago la ultima: el estallido termino y el objeto sobra.
            Destroy(gameObject);
            return;
        }

        for (int i = motes.Count - 1; i >= 0; i--)
        {
            Mote mote = motes[i];
            mote.Age += dt;

            if (mote.Age >= Lifetime || mote.Node == null)
            {
                if (mote.Node != null) Destroy(mote.Node.gameObject);
                motes.RemoveAt(i);
                continue;
            }

            float t = mote.Age / Lifetime;

            mote.Node.localPosition += (Vector3)(mote.Velocity * dt);

            // Se apaga y se achica a la vez. Solo apagándose quedaría un
            // punto que desaparece; achicándose además, se lee como que se
            // consume.
            float fade = 1f - t * t;
            float size = mote.Size * Mathf.Lerp(1f, 0.35f, t);

            Color tint = Color.Lerp(Spark, Glow, t);
            tint.a = fade;

            if (mote.UiGraphic != null)
            {
                mote.UiGraphic.color = tint;
                ((RectTransform)mote.Node).sizeDelta = new Vector2(size, size);
            }
            else if (mote.WorldArt != null)
            {
                mote.WorldArt.color = tint;
                mote.Node.localScale = Vector3.one * size;
            }
        }
    }

    private void Spawn()
    {
        Mote mote = new Mote
        {
            Age = 0f,
            Size = uiFrame != null ? Random.Range(3f, 6f) : Random.Range(0.05f, 0.11f),
        };

        // Sube siempre, y se abre un poco a los costados: la vertical es lo
        // que lo hace leer como algo que rezuma y no como chispas de choque.
        float rise = uiFrame != null ? Random.Range(26f, 58f) : Random.Range(0.5f, 1.1f);
        float drift = uiFrame != null ? Random.Range(-14f, 14f) : Random.Range(-0.25f, 0.25f);
        mote.Velocity = new Vector2(drift, rise);

        if (uiFrame != null) SpawnUi(mote);
        else SpawnWorld(mote);

        motes.Add(mote);
    }

    private void SpawnUi(Mote mote)
    {
        GameObject obj = new GameObject("Chispa", typeof(RectTransform));
        obj.transform.SetParent(transform, false);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = new Vector2(mote.Size, mote.Size);
        rect.anchoredPosition = PointOnUiEdge();

        Image image = obj.AddComponent<Image>();
        image.sprite = Dot;
        image.color = Spark;
        image.raycastTarget = false;

        mote.Node = rect;
        mote.UiGraphic = image;
    }

    private void SpawnWorld(Mote mote)
    {
        GameObject obj = new GameObject("Chispa");
        obj.transform.SetParent(transform, false);

        float angle = Random.value * Mathf.PI * 2f;
        obj.transform.localPosition = new Vector3(
            Mathf.Cos(angle) * worldRadius, Mathf.Sin(angle) * worldRadius, 0f);
        obj.transform.localScale = Vector3.one * mote.Size;

        SpriteRenderer art = obj.AddComponent<SpriteRenderer>();
        art.sprite = Dot;
        art.color = Spark;
        art.sortingOrder = sortingOrder;

        mote.Node = obj.transform;
        mote.WorldArt = art;
    }

    /// <summary>Un punto al azar SOBRE el contorno del recuadro, no adentro.</summary>
    private Vector2 PointOnUiEdge()
    {
        float halfW = uiFrame.rect.width * 0.5f;
        float halfH = uiFrame.rect.height * 0.5f;

        // Se elige lado primero y después dónde en ese lado: sorteando un
        // punto del rectángulo y empujándolo al borde, las esquinas saldrían
        // mucho más seguido que los lados.
        bool vertical = Random.value < 0.5f;

        if (vertical)
        {
            return new Vector2(
                Random.value < 0.5f ? -halfW : halfW,
                Random.Range(-halfH, halfH));
        }

        return new Vector2(
            Random.Range(-halfW, halfW),
            Random.value < 0.5f ? -halfH : halfH);
    }

    private static Sprite Dot
    {
        get
        {
            if (dot != null) return dot;

            const int size = 8;
            Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

            float center = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y),
                        new Vector2(center, center));
                    if (distance > center) continue;

                    // Más blanco al centro: una chispa pareja se ve como un
                    // sticker redondo.
                    float core = 1f - distance / center;
                    Color tint = Color.Lerp(Glow, Color.white, core * core);
                    tint.a = 1f;

                    ProceduralSpriteUtils.SetPixelSafe(tex, size, x, y, tint);
                }
            }

            tex.Apply();
            dot = Sprite.Create(tex, new Rect(0f, 0f, size, size),
                new Vector2(0.5f, 0.5f), size);

            return dot;
        }
    }
}
