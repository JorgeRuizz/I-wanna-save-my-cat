using UnityEngine;

/// <summary>
/// La telaraña pegajosa de la Flecha de Telaraña: el atrapado camina a un
/// quinto de su velocidad hasta que la telaraña se gasta.
///
/// ====================== ATRAPAR NO ES CONGELAR ======================
///
/// El juego ya tiene un "este enemigo no se mueve" (`ApplyFreeze`) y esto NO
/// es eso: el atrapado sigue vivo, sigue apuntando y sigue caminando — pero
/// nada, pegado. Por eso la telaraña usa el canal de LENTITUD
/// (`GoblinAI.SetSlowFactor`, el mismo del Campo de Ralentización), con su
/// propia fuente, así convive con cualquier otra lentitud sin pisarla y se
/// despega limpio al terminar.
///
/// ====================== LA REGLA PARA SOLTARSE ======================
///
/// Dura `BaseDuration` segundos (el pedido dice 10–15)... salvo que alguien le
/// pegue: el daño que recibe el atrapado QUEMA telaraña, `SecondsPerDamage`
/// segundos por punto. La regla es proporcional y simple de leer en juego —
/// pegarle al envuelto lo libera antes, y pegarle fuerte lo libera mucho
/// antes — y convierte la flecha en una decisión: la telaraña aguanta más si
/// lo dejás quieto de señuelo que si lo usás de saco de boxeo.
///
/// NUNCA QUEDA NADIE PEGADO PARA SIEMPRE: la expiración corre sola, y si el
/// goblin o esta componente mueren por cualquier camino, `OnDestroy` devuelve
/// la velocidad. No atrapa aliados ni al tirador: el único camino de entrada
/// (`Apply`) rechaza a los convertidos, y el jugador no tiene `GoblinAI`.
/// </summary>
public class StickyWeb : MonoBehaviour
{
    /// <summary>Dentro del rango pedido (10–15 s).</summary>
    public const float BaseDuration = 12f;

    /// <summary>Un quinto de velocidad: "reducir de forma notable la
    /// movilidad". No cero — cero ya existe y se llama congelar.</summary>
    public const float SlowFactor = 0.2f;

    /// <summary>Cuántos segundos de telaraña quema cada punto de daño que
    /// recibe el atrapado. Un flechazo normal (~10) quema un octavo de la
    /// telaraña; una habilidad fuerte la rompe casi entera.</summary>
    public const float SecondsPerDamage = 0.15f;

    private GoblinAI goblin;
    private Health health;
    private SpriteRenderer web;

    private float remaining;

    private static Sprite webSprite;

    /// <summary>Envuelve al goblin (o le renueva la telaraña si ya estaba
    /// envuelto). Rechaza a los aliados convertidos: una flecha utilitaria
    /// que inmoviliza a tu propio converso sería fuego amigo.</summary>
    public static void Apply(GoblinAI target)
    {
        if (target == null || target.IsConvertedAlly) return;

        StickyWeb existing = target.GetComponent<StickyWeb>();
        if (existing != null)
        {
            existing.remaining = BaseDuration;
            return;
        }

        StickyWeb sticky = target.gameObject.AddComponent<StickyWeb>();
        sticky.remaining = BaseDuration;
    }

    private void Awake()
    {
        goblin = GetComponent<GoblinAI>();
        health = GetComponent<Health>();

        if (goblin == null)
        {
            Destroy(this);
            return;
        }

        goblin.SetSlowFactor(this, SlowFactor);

        // Pegarle al envuelto quema telaraña: la regla de salida anticipada.
        if (health != null) health.OnDamaged.AddListener(BurnWebOnHit);

        BuildWebVisual();
    }

    private void Update()
    {
        remaining -= Time.deltaTime;

        if (health != null && health.CurrentHealth <= 0) remaining = 0f;

        if (remaining <= 0f)
        {
            Destroy(this);
            return;
        }

        if (web == null) return;

        // La telaraña tiembla apenas — algo vivo forcejea adentro — y se
        // desvanece en su último segundo para que el final se vea venir.
        float wobble = Mathf.Sin(Time.time * 9f) * 4f;
        web.transform.localRotation = Quaternion.Euler(0f, 0f, wobble);

        Color c = web.color;
        c.a = 0.78f * Mathf.Clamp01(remaining / 1.0f < 1f ? remaining : 1f);
        web.color = c;
    }

    private void BurnWebOnHit(int amount, Vector2 from)
    {
        remaining -= amount * SecondsPerDamage;
    }

    private void OnDestroy()
    {
        if (goblin != null) goblin.ClearSlowFactor(this);
        if (health != null) health.OnDamaged.RemoveListener(BurnWebOnHit);
        if (web != null) Destroy(web.gameObject);
    }

    private void BuildWebVisual()
    {
        GameObject obj = new GameObject("Telarana");
        obj.transform.SetParent(transform, false);

        web = obj.AddComponent<SpriteRenderer>();
        web.sprite = WebSprite();
        web.color = new Color(1f, 1f, 1f, 0.78f);

        SpriteRenderer body = GetComponent<SpriteRenderer>();
        web.sortingLayerID = body != null ? body.sortingLayerID : 0;
        web.sortingOrder = body != null ? body.sortingOrder + 1 : 5;
    }

    /// <summary>La telaraña dibujada: seis radios y tres anillos, el dibujo
    /// universal. Translúcida para que el enemigo se siga viendo adentro —
    /// taparlo escondería justo la información que la flecha compra.</summary>
    public static Sprite WebSprite()
    {
        if (webSprite != null) return webSprite;

        const int size = 30;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;

        Color clear = new Color(0f, 0f, 0f, 0f);
        Color silk = new Color(0.94f, 0.95f, 0.9f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++) tex.SetPixel(x, y, clear);
        }

        float c = size / 2f;
        float maxR = size / 2f - 1f;

        // Los radios.
        for (int spoke = 0; spoke < 6; spoke++)
        {
            float angle = spoke * Mathf.PI / 3f + 0.26f;

            for (float r = 0f; r <= maxR; r += 0.5f)
            {
                int x = Mathf.RoundToInt(c + Mathf.Cos(angle) * r);
                int y = Mathf.RoundToInt(c + Mathf.Sin(angle) * r);

                if (x >= 0 && x < size && y >= 0 && y < size) tex.SetPixel(x, y, silk);
            }
        }

        // Los anillos.
        for (int ring = 1; ring <= 3; ring++)
        {
            float r = maxR * ring / 3f;

            for (float a = 0f; a < Mathf.PI * 2f; a += 0.06f)
            {
                int x = Mathf.RoundToInt(c + Mathf.Cos(a) * r);
                int y = Mathf.RoundToInt(c + Mathf.Sin(a) * r);

                if (x >= 0 && x < size && y >= 0 && y < size) tex.SetPixel(x, y, silk);
            }
        }

        tex.Apply();
        webSprite = Sprite.Create(tex, new Rect(0, 0, size, size),
            new Vector2(0.5f, 0.5f), 24f);

        return webSprite;
    }
}
