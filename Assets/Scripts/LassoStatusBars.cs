using UnityEngine;

/// <summary>
/// Las dos barras que le salen al jugador cuando tiene el Lazo Eléctrico:
/// el enfriamiento de la curación y la tensión.
///
/// ====================== CUAL SE VE, Y CUANDO ======================
///
/// No se ven las dos siempre, y esa es la mitad de la información:
///
/// - LA ROSA (arriba) se llena hacia el próximo golpe de curación, y solo
///   existe MIENTRAS EL LAZO AGUANTE. Al romperse desaparece, porque la
///   cuenta se reinicia: dejarla en pantalla vacía diría "falta mucho"
///   cuando lo que pasa es que no va a pasar nada.
///
/// - LA MORADA (abajo) es la tensión. Aparece cuando hay algo que mostrar y
///   se queda mientras baje, también con el lazo ya reconectado — es el
///   castigo que todavía se está pagando.
///
/// O sea que roto se ve UNA sola barra, la morada, y es inequívoco: si hay
/// una sola barra y es morada, el vínculo está cortado.
///
/// ====================== Y LLEVAN ICONO ======================
///
/// Dos rectángulos apilados que solo se distinguen por el color no dicen
/// qué miden. Corazón rosa y demonio morado, los mismos de
/// `MoodIconFactory` que usa la Grieta en sus propias dos barras — que un
/// demonio signifique lo mismo en los dos lados es lo que lo vuelve un
/// idioma y no un adorno.
///
/// ====================== SE DIBUJA EN EL MUNDO ======================
///
/// Como las barras de la Grieta y de los goblins: dos sprites de un píxel
/// sólido estirados, colgados del jugador. No es interfaz — tiene que
/// moverse con él y quedar debajo de los paneles.
/// </summary>
public class LassoStatusBars : MonoBehaviour
{
    private static readonly Vector2 BarSize = new Vector2(0.9f, 0.12f);

    /// <summary>Altura de la barra de abajo sobre el jugador, y cuánto se
    /// separan entre sí.</summary>
    private const float BaseHeight = 1.05f;
    private const float Spacing = 0.19f;

    private const int BackOrder = 60;
    private const int FillOrder = 61;
    private const int IconOrder = 62;

    private static readonly Color BackColor = new Color(0.06f, 0.05f, 0.10f, 0.82f);
    private static readonly Color HealColor = new Color(1f, 0.44f, 0.66f);
    private static readonly Color TensionColor = new Color(0.62f, 0.28f, 0.82f);

    private Transform healRoot;
    private Transform healFill;
    private Transform tensionRoot;
    private Transform tensionFill;

    /// <summary>Los renderers de los dos rellenos, para poder REAFIRMAR su
    /// color cada cuadro. Ver `SetBar`.</summary>
    private SpriteRenderer healPaint;
    private SpriteRenderer tensionPaint;

    private Health health;

    // ====================== CON EL CRISTAL ROTO, AL REVES ======================
    //
    // Pedido: "cuando esté el efecto del espejo roto hay que switchear la
    // posición exacta de las bar que acompañan al player cuando el lazo
    // magnético está encendido: tensión arriba y hp abajo, simbolizando que
    // está tensa la cosa. (...) hasta que se repara (...) las bar vuelven a
    // su posición original".
    //
    // Es presentación y nada más: ninguna de las dos barras cambia de
    // significado ni de color, solo de altura. Lo que cambia de verdad con el
    // cristal roto es el PISO de la tensión, y eso vive en
    // `LassoBond.BrokenMirrorFloor`.
    //
    // Las dos alturas se calculan UNA VEZ, en `Awake`, porque llevan dentro
    // la división por la escala del jugador (ver `BuildBar`): recalcularlas
    // cada cuadro sería repetir esa cuenta, y escribir la altura a mano sería
    // tener el mismo número en dos lugares.
    private float lowLocalY;
    private float highLocalY;
    private bool swapped;

    private static Sprite pixel;

    public static void Ensure(GameObject playerObject)
    {
        if (playerObject == null) return;
        if (playerObject.GetComponent<LassoStatusBars>() != null) return;

        playerObject.AddComponent<LassoStatusBars>();
    }

    private void Awake()
    {
        healRoot = BuildBar("BarraCuracionLazo", BaseHeight + Spacing,
            HealColor, MoodIconFactory.Heart, out healFill, out healPaint);

        tensionRoot = BuildBar("BarraTensionLazo", BaseHeight,
            TensionColor, MoodIconFactory.Demon, out tensionFill, out tensionPaint);

        // El orden normal: curación arriba, tensión abajo.
        highLocalY = healRoot != null ? healRoot.localPosition.y : 0f;
        lowLocalY = tensionRoot != null ? tensionRoot.localPosition.y : 0f;
    }

    /// <summary>Pone cada barra en su altura: al revés con el cristal roto.
    ///
    /// Solo escribe cuando CAMBIA el estado, no cuadro a cuadro: son dos
    /// `Transform` que nadie más toca, y escribirlos siempre sería trabajo por
    /// cuadro para un valor que cambia dos veces por partida.</summary>
    private void ApplyBarOrder()
    {
        bool wanted = MirrorShatterEffect.Active;
        if (wanted == swapped) return;

        swapped = wanted;

        float tensionY = wanted ? highLocalY : lowLocalY;
        float healY = wanted ? lowLocalY : highLocalY;

        if (tensionRoot != null)
        {
            Vector3 at = tensionRoot.localPosition;
            tensionRoot.localPosition = new Vector3(at.x, tensionY, at.z);
        }

        if (healRoot != null)
        {
            Vector3 at = healRoot.localPosition;
            healRoot.localPosition = new Vector3(at.x, healY, at.z);
        }
    }

    private Transform BuildBar(string name, float height, Color color,
        Sprite icon, out Transform fill, out SpriteRenderer paint)
    {
        // Se divide por la escala del jugador, igual que
        // `SpawnPointObjective.EnsureHealthBar`: así `BarSize` significa
        // siempre lo mismo en unidades de mundo.
        Vector3 lossy = transform.lossyScale;
        float sx = Mathf.Abs(lossy.x) > 0.0001f ? lossy.x : 1f;
        float sy = Mathf.Abs(lossy.y) > 0.0001f ? lossy.y : 1f;

        GameObject root = new GameObject(name);
        root.transform.SetParent(transform, false);
        root.transform.localPosition = new Vector3(0f, height / sy, -2f);
        root.transform.localScale = new Vector3(1f / sx, 1f / sy, 1f);

        GameObject back = new GameObject("Fondo");
        back.transform.SetParent(root.transform, false);
        back.transform.localScale = new Vector3(BarSize.x, BarSize.y, 1f);

        SpriteRenderer backRenderer = back.AddComponent<SpriteRenderer>();
        backRenderer.sprite = Pixel;
        backRenderer.color = BackColor;
        backRenderer.sortingOrder = BackOrder;

        GameObject fillObject = new GameObject("Relleno");
        fillObject.transform.SetParent(root.transform, false);

        SpriteRenderer fillRenderer = fillObject.AddComponent<SpriteRenderer>();
        fillRenderer.sprite = Pixel;
        fillRenderer.color = color;
        fillRenderer.sortingOrder = FillOrder;

        fill = fillObject.transform;
        paint = fillRenderer;

        BarIcon.Attach(root.transform, icon, BarSize, IconOrder);

        return root.transform;
    }

    private void LateUpdate()
    {
        // ====================== MUERTO NO SE MUESTRA NADA ======================
        //
        // Durante la animacion de muerte y toda la cinematica del Gato, las
        // dos barras siguen colgando sobre un cadaver. Lo que hay que mirar
        // ahi es la muerte, no un indicador que ya no puede cambiar.
        //
        // La tension SIGUE AHI por debajo —se conserva entre muertes, ver
        // `LassoBond.Reset`—: se oculta la barra, no el estado. Al reaparecer
        // vuelve con el mismo nivel que tenia.
        if (health == null) health = GetComponent<Health>();

        ApplyBarOrder();

        bool alive = health == null || health.CurrentHealth > 0;

        bool lassoOn = alive
            && PlayerProgress.StaticPullUnlocked && StaticPullAbility.Active;

        // LA ROSA SOLO CON EL LAZO ENTERO. Rota, la cuenta se reinicia: una
        // barra vacía en pantalla diría "falta mucho" cuando en realidad no
        // está contando nada.
        bool showHeal = lassoOn && LassoBond.Connected;
        bool showTension = lassoOn && LassoBond.Tension > 0.001f;

        // LA BARRA PIDE SU PROPIA EXPLICACION, la primera vez que se prende.
        // Antes la pedia el enganche del lazo y salia con la barra todavia
        // invisible, señalando un hueco vacio; colgada de la misma condicion
        // que la dibuja, eso no puede volver a pasar.
        if (showTension) StaticPullAbility.ExplainTensionOnce();

        SetBar(healRoot, healFill, showHeal, LassoBond.HealProgress,
            healPaint, HealColor);
        SetBar(tensionRoot, tensionFill, showTension, LassoBond.Tension,
            tensionPaint, TensionColor);
    }

    private static void SetBar(Transform root, Transform fill, bool visible,
        float fraction, SpriteRenderer paint, Color color)
    {
        if (root == null) return;

        if (root.gameObject.activeSelf != visible) root.gameObject.SetActive(visible);
        if (!visible || fill == null) return;

        // ====================== EL COLOR SE REAFIRMA, NO SE CONFIA ======================
        //
        // Se ponia UNA SOLA VEZ en `Awake` y despues se daba por hecho que
        // nadie lo iba a tocar. Lo tocan: `ShadowFormCurse` oscurece TODOS los
        // `SpriteRenderer` hijos del jugador —estas barras son hijas suyas— y
        // al terminar devuelve unicamente los que siguen con el color exacto
        // que el escribio. Cualquier cosa que se haya metido en el medio
        // rompe esa coincidencia, y la barra se queda oscura para siempre: no
        // hay nadie mas que le vuelva a escribir el color.
        //
        // Reafirmarlo por cuadro lo arregla para cualquier sistema de
        // tintado, presente o futuro. Mientras la maldicion dure, ella pinta
        // despues (va en `LateUpdate`) y las barras se ven oscuras como todo
        // el resto del jugador, que es lo correcto; al terminar, vuelven
        // solas al cuadro siguiente.
        if (paint != null && paint.color != color) paint.color = color;

        fraction = Mathf.Clamp01(fraction);

        // Se estira desde el borde izquierdo, no desde el centro: el relleno
        // crece y el punto fijo es el arranque de la barra.
        fill.localScale = new Vector3(BarSize.x * fraction, BarSize.y, 1f);
        fill.localPosition = new Vector3(
            -BarSize.x * 0.5f + BarSize.x * fraction * 0.5f, 0f, -0.01f);
    }

    private static Sprite Pixel
    {
        get
        {
            if (pixel != null) return pixel;

            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.filterMode = FilterMode.Point;
            tex.Apply();

            pixel = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f),
                new Vector2(0.5f, 0.5f), 1f);

            return pixel;
        }
    }
}
