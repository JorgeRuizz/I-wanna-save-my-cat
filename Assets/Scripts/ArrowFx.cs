using UnityEngine;

/// <summary>
/// Partículas cuadradas generadas por código (mismo truco que el navajazo de
/// PlayerMelee) para los impactos de flechas de fuego/explosivas — no
/// dependen de ningún sprite nuevo. Cada partícula se anima sola (Update
/// propio) para no depender de que quien la generó siga con vida el tiempo
/// suficiente para correr una coroutine.
/// </summary>
public static class ArrowFx
{
    private static Sprite squareSprite;

    public static void Burst(Vector2 position, int count, Color color, float size, float lifetime, float spread)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Random.insideUnitCircle * spread;
            SpawnParticle(position + offset, size, lifetime, color);
        }
    }

    /// <summary>Una particula que SUBE en vez de quedarse quieta.
    ///
    /// SE AGREGO ACA Y NO EN UN SISTEMA APARTE. La Varita de Curacion necesita
    /// que las particulas asciendan por toda el area —es lo que separa "esto
    /// esta actuando sobre la zona" de "algo exploto aca"— y `Burst` las deja
    /// quietas. Un segundo sistema de particulas para un movimiento hacia
    /// arriba serian dos cuadraditos que se dibujan distinto por ningun motivo.
    ///
    /// Es un agregado y no un cambio: `Burst` y todo lo que ya la usaba siguen
    /// con la deriva en cero y se comportan exactamente igual que antes.</summary>
    public static void Rise(Vector2 position, Color color, float size,
        float lifetime, float speed)
    {
        SpawnParticle(position, size, lifetime, color, Vector2.up * speed);
    }

    /// <summary>Estela breve con deriva propia y orden de dibujo configurable.
    /// Se usa para partículas que nacen detrás de un proyectil y deben quedar
    /// debajo de su sprite, sin cambiar el orden de los efectos existentes.</summary>
    public static void Trail(Vector2 position, Color color, float size,
        float lifetime, Vector2 drift, int sortingOrder)
    {
        SpawnParticle(position, size, lifetime, color, drift, sortingOrder);
    }

    /// <summary>Un estallido VIOLENTO: las particulas salen disparadas
    /// hacia afuera en vez de quedarse donde nacieron.
    ///
    /// Es un agregado, igual que `Rise` en su momento: `Burst` las deja
    /// quietas apagandose, que se lee como un golpe, y para algo que explota
    /// hace falta que se abran. Todo lo que ya usaba `Burst` sigue igual.
    ///
    /// `ignoreTimeScale` existe por la fusion de los Vortices: los Vortices
    /// ponen el juego en camara lenta, y su propia fusion es justamente lo
    /// que NO tiene que verse lento — es el estallido el que tapa el cambiazo
    /// de dos remolinos por uno mas grande, y si va lento se ve el truco.</summary>
    public static void Blast(Vector2 position, int count, Color color, float size,
        float lifetime, float speed, bool ignoreTimeScale)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 dir = Random.insideUnitCircle;
            dir = dir.sqrMagnitude < 0.0001f ? Vector2.right : dir.normalized;

            SpawnParticle(position, size * Random.Range(0.7f, 1.35f),
                lifetime * Random.Range(0.7f, 1.3f), color,
                dir * speed * Random.Range(0.5f, 1f), 10, ignoreTimeScale);
        }
    }

    private static void SpawnParticle(Vector2 position, float size, float lifetime, Color color)
    {
        SpawnParticle(position, size, lifetime, color, Vector2.zero, 10);
    }

    private static void SpawnParticle(Vector2 position, float size, float lifetime, Color color, Vector2 drift)
    {
        SpawnParticle(position, size, lifetime, color, drift, 10);
    }

    private static void SpawnParticle(Vector2 position, float size, float lifetime,
        Color color, Vector2 drift, int sortingOrder, bool ignoreTimeScale)
    {
        SpawnParticle(position, size, lifetime, color, drift, sortingOrder);
        ultimaParticula.SetIgnoreTimeScale(ignoreTimeScale);
    }

    /// <summary>La ultima particula creada, para poder terminar de
    /// configurarla sin repetir los seis argumentos de `SpawnParticle`.</summary>
    private static ArrowFxParticle ultimaParticula;

    private static void SpawnParticle(Vector2 position, float size, float lifetime,
        Color color, Vector2 drift, int sortingOrder)
    {
        GameObject go = new GameObject("ArrowFxParticle");
        go.transform.position = position;
        go.transform.localScale = Vector3.one * size;

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSquareSprite();
        sr.color = color;
        sr.sortingOrder = sortingOrder;

        ultimaParticula = go.AddComponent<ArrowFxParticle>();
        ultimaParticula.Setup(lifetime, drift);
    }

    /// <summary>El pixel cuadrado con el que se dibuja CADA particula del
    /// juego. Publico para que un efecto con movimiento propio —el vortice,
    /// que atrae las suyas hacia un centro que se mueve— pueda tener las
    /// mismas particulas sin copiar el sprite ni inventar otro.</summary>
    public static Sprite SquareSprite => GetSquareSprite();

    private static Sprite GetSquareSprite()
    {
        if (squareSprite != null) return squareSprite;

        Texture2D tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.filterMode = FilterMode.Point;
        tex.Apply();

        squareSprite = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        return squareSprite;
    }
}

public class ArrowFxParticle : MonoBehaviour
{
    private SpriteRenderer sr;
    private float lifetime;
    private float t;
    private Color startColor;
    private Vector3 startScale;

    public void Setup(float life)
    {
        Setup(life, Vector2.zero);
    }

    /// <summary>Con deriva: la particula se mueve mientras se apaga. Ver
    /// `ArrowFx.Rise`. Con deriva cero es exactamente la de siempre.</summary>
    public void Setup(float life, Vector2 drift)
    {
        sr = GetComponent<SpriteRenderer>();
        lifetime = Mathf.Max(0.01f, life);
        startColor = sr.color;
        startScale = transform.localScale;
        velocity = drift;
    }

    private Vector2 velocity;

    /// <summary>Si corre con el reloj sin escalar. Ver `ArrowFx.Blast`: lo
    /// usa la fusion de los Vortices, que no tiene que verse en camara lenta
    /// aunque el Vortice sea justamente quien la puso.</summary>
    private bool ignoreTimeScale;

    public void SetIgnoreTimeScale(bool ignore)
    {
        ignoreTimeScale = ignore;
    }

    private void Update()
    {
        float dt = ignoreTimeScale ? Time.unscaledDeltaTime : Time.deltaTime;

        t += dt;
        float frac = Mathf.Clamp01(t / lifetime);

        if (velocity.sqrMagnitude > 0.0001f)
        {
            // Va frenando mientras sube: una chispa que asciende a velocidad
            // pareja se lee como un objeto con motor, no como algo que flota.
            transform.position += (Vector3)velocity * dt;
            velocity = Vector2.Lerp(velocity, Vector2.zero, frac * dt * 2f);
        }

        Color c = startColor;
        c.a = Mathf.Lerp(startColor.a, 0f, frac);
        sr.color = c;
        transform.localScale = startScale * Mathf.Lerp(1f, 1.5f, frac);

        if (t >= lifetime) Destroy(gameObject);
    }
}
