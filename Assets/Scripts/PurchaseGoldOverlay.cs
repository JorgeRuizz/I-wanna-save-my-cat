using UnityEngine;

/// <summary>La silueta dorada que tapa al personaje cuando le llega una
/// moneda de la tienda rapida.
///
/// ====================== POR QUE NO ALCANZABA CON TEÑIR ======================
///
/// Se reporto que "la tonalidad del dorado sobre sprite de player morado casi
/// no se nota". Y no es cuestion de elegir mejor el dorado: el color de un
/// `SpriteRenderer` multiplica la textura, y multiplicar NUNCA ACLARA. Sobre
/// un morado oscuro, cualquier dorado da morado sucio — el unico color que se
/// puede conseguir tiñendo es uno mas oscuro que el que ya habia.
///
/// Por eso se dibuja ENCIMA en vez de teñir: un `SpriteRenderer` hijo que
/// copia el sprite del cuadro y lo pinta plano con `Custom/SpriteSolidTint`,
/// unas capas por arriba. Eso es literalmente lo que se pidio —"un dorado que
/// se sobreponga a todo inclusive dejando a sprite de player completamente
/// oculto"— y de paso no hay que devolverle ningun color al renderer
/// original, porque nunca se le toco.
///
/// ====================== COPIA EL CUADRO, NO UNA POSE ======================
///
/// Toma el sprite en `LateUpdate` —despues de que el animador escribio el
/// cuadro— y cuelga del mismo transform que el personaje, asi que hereda su
/// posicion, su escala y su giro sin copiarlos. Lo unico que se copia a mano
/// es el espejado, que es del renderer y no del transform.
///
/// Si el shader no esta —no deberia pasar: va en `m_AlwaysIncludedShaders`—
/// esto se da por no disponible y `HitFeedback` vuelve al teñido de antes.
/// Vale mas un dorado flojo que un personaje rosa.
[DisallowMultipleComponent]
internal sealed class PurchaseGoldOverlay : MonoBehaviour
{
    /// <summary>Cuanto dura cada destello. Sale de `Tools/sim_dorado_de_compra.py`:
    /// con los paquetes llegando cada 0.22 s, 0.12 s encendido deja 0.10 s de
    /// hueco — las dos mitades por encima del umbral de lo que se alcanza a
    /// ver, que es lo que hace que se lea como PARPADEO y no como un dorado
    /// fijo.</summary>
    internal const float PulseSeconds = 0.12f;

    /// <summary>Cuantas capas por encima del personaje. El arco y sus partes
    /// se dibujan a `orden + 1` y `orden + 2` (ver `PlayerBowVisual`), asi que
    /// con 20 el dorado les pasa por arriba a todos de sobra sin llegar a
    /// pelearse con otra cosa del mapa.</summary>
    private const int OrderAbove = 20;

    private static readonly Color Gold = new Color(1f, 0.82f, 0.28f);

    /// <summary>El material es UNO para todas las siluetas doradas: el shader
    /// no guarda nada por personaje —el sprite se lo pasa el renderer— asi
    /// que un material compartido evita una copia por objeto.</summary>
    private static Material sharedMaterial;
    private static bool materialTried;

    private SpriteRenderer host;
    private SpriteRenderer gold;
    private float timer;

    /// <summary>Prende la silueta por un destello. Devuelve false si no se
    /// pudo —sin shader o sin sprite— para que quien llama sepa que tiene que
    /// resolverlo de otra manera.</summary>
    internal static bool Pulse(GameObject target)
    {
        if (target == null) return false;
        if (Material() == null) return false;

        PurchaseGoldOverlay overlay = target.GetComponent<PurchaseGoldOverlay>();
        if (overlay == null) overlay = target.AddComponent<PurchaseGoldOverlay>();

        return overlay.Flash();
    }

    /// <summary>Apaga la silueta ya mismo, sin esperar a que se consuma el
    /// destello. La compra se puede cancelar a mitad de camino (ver
    /// `QuickShopBar.CancelPendingUpgrade`) y el dorado no puede quedar
    /// colgado de algo que no se compro.</summary>
    internal static void Stop(GameObject target)
    {
        if (target == null) return;

        PurchaseGoldOverlay overlay = target.GetComponent<PurchaseGoldOverlay>();
        if (overlay == null) return;

        overlay.timer = 0f;
        overlay.Hide();
    }

    private static Material Material()
    {
        if (materialTried) return sharedMaterial;
        materialTried = true;

        Shader shader = Shader.Find("Custom/SpriteSolidTint");
        if (shader == null) return null;

        sharedMaterial = new Material(shader) { hideFlags = HideFlags.DontSave };

        return sharedMaterial;
    }

    private void Awake()
    {
        host = GetComponent<SpriteRenderer>();
    }

    private bool Flash()
    {
        if (host == null) host = GetComponent<SpriteRenderer>();
        if (host == null) return false;

        timer = PulseSeconds;
        Paint();

        return true;
    }

    private void LateUpdate()
    {
        if (timer <= 0f) return;

        // RELOJ SIN ESCALAR. El destello es adorno, no juego: si el jugador
        // abre el menu a mitad de la compra, con `Time.deltaTime` el timer se
        // congela y el personaje se queda dorado y quieto hasta que vuelva.
        timer -= Time.unscaledDeltaTime;
        if (timer <= 0f)
        {
            Hide();
            return;
        }

        Paint();
    }

    private void Paint()
    {
        if (host == null || host.sprite == null || !host.enabled)
        {
            Hide();
            return;
        }

        if (gold == null && !Build()) return;

        gold.sprite = host.sprite;
        gold.flipX = host.flipX;
        gold.flipY = host.flipY;
        gold.sortingLayerID = host.sortingLayerID;
        gold.sortingOrder = host.sortingOrder + OrderAbove;

        // SE VA APAGANDO SOBRE EL FINAL. Prendido y apagado a secas, el
        // destello corta en seco y se lee como un error de dibujo; el ultimo
        // tercio desvaneciendose lo deja como un brillo.
        float left = timer / PulseSeconds;
        Color tint = Gold;
        tint.a = Mathf.Clamp01(left * 3f);
        gold.color = tint;

        if (!gold.enabled) gold.enabled = true;
    }

    private bool Build()
    {
        Material material = Material();
        if (material == null) return false;

        GameObject child = new GameObject("Dorado de compra");
        child.transform.SetParent(transform, false);

        gold = child.AddComponent<SpriteRenderer>();
        gold.sharedMaterial = material;
        gold.enabled = false;

        return true;
    }

    private void Hide()
    {
        if (gold != null && gold.enabled) gold.enabled = false;
    }
}
