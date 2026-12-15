using UnityEngine;

/// <summary>
/// El cartel de controles del techo: *"WASD para moverte · clic izquierdo para
/// disparar"*. Se borra solo en cuanto el jugador dispara.
///
/// POR QUÉ EXISTE, Y POR QUÉ ES LO ÚNICO QUE SE AGREGÓ AL RECORTAR EL TUTORIAL.
/// El tutorial gastaba 920 palabras en lore y sistemas, y **cero en moverse y
/// disparar** — en todo el proyecto no había ninguna enseñanza de controles. Era
/// el hueco más grande que tenía, y cuesta siete palabras taparlo.
///
/// VA COMO CARTEL EN EL MUNDO Y NO COMO LÍNEA DE DIÁLOGO, y eso no es un
/// detalle: mientras hay un diálogo en pantalla el jugador **no puede disparar**
/// (ver `PlayerAttack`), así que explicar el disparo en un cuadro de diálogo
/// sería decirle cómo hacer algo justo mientras se lo impide. En un cartel puede
/// leerlo y probarlo a la vez, que es como se aprende un control.
///
/// SE BORRA AL PRIMER DISPARO porque ya cumplió: el cartel no tiene que
/// desaparecer por tiempo —un jugador que tarda en entender lo necesita más
/// tiempo, no menos— sino cuando queda demostrado que el jugador entendió. Y se
/// desvanece en vez de evaporarse, para que no parezca que algo se rompió.
///
/// ====================== Y EN EL CELULAR DICE OTRA COSA ======================
///
/// Pedido: "hay que explicar en la versión móvil del tutorial (solo tutorial)
/// cómo moverse con la palanca del gato. Explicar en alguna parte del tutorial
/// sin desincronizar el resto del tutorial".
///
/// Este cartel es el único sitio del juego donde se enseñan controles, y es
/// del tutorial y de nadie más: lo crea `RooftopTutorial` y no existe en
/// ningún otro nivel. Así que la explicación de la palanca entra acá y no
/// como paso nuevo — un paso sí movería el resto del tutorial, y un cartel
/// que se borra solo no mueve nada: no espera a nadie, no pausa, y la
/// corrutina del tutorial ni se entera de que existe.
///
/// Además del texto, el gato del minimapa LATE mientras el cartel está en
/// pantalla (ver `MobileMoveStick.Teaching`). El cartel está en medio del
/// techo y la palanca en la esquina: sin el latido, "arrastra al gato del
/// minimapa" obliga a buscar de qué gato habla.
/// </summary>
public class ControlsHint : MonoBehaviour
{
    private const float FadeSeconds = 0.6f;

    /// <summary>Red de seguridad: si el jugador nunca dispara (se queda
    /// caminando y se mete al hueco), el cartel igual se va. Generoso, porque
    /// mientras no dispare sigue siendo útil.</summary>
    private const float MaxSeconds = 45f;

    private TextMesh text;
    private PlayerAttack playerAttack;
    private Color baseColor;

    private float lifeRemaining;
    private float fadeRemaining;

    public static ControlsHint Show(Vector2 position)
    {
        GameObject obj = new GameObject("CartelDeControles");

        // Mismo tratamiento que los otros dos carteles del techo (ver
        // `RooftopTutorial.BuildHolePrompt`): dorado, centrado y por encima de
        // todo lo del piso.
        obj.transform.position = new Vector3(position.x, position.y, 0f);
        obj.transform.localScale = Vector3.one * 0.105f;

        TextMesh text = obj.AddComponent<TextMesh>();

        // LAS DOS VERSIONES MIDEN LO MISMO DE ANCHO. La del celular dice más
        // —hay que nombrar la palanca— así que va repartida en cuatro
        // renglones cortos en vez de dos largos: el cartel vive en medio del
        // techo y uno más ancho se saldría de la pantalla del teléfono.
        //
        // TRADUCIDO ACA Y A MANO: el barrido de idiomas
        // (`LocalizedTextRuntime`) recorre los `Text` de la interfaz, y esto
        // es un `TextMesh` del mundo, que no pasa por ahí.
        text.text = GameLanguage.Translate(InputMode.IsTouch
            ? "Arrastra al gato del minimapa\npara caminar\nMantén el dedo en el mapa\ny suelta para disparar"
            : "WASD para moverte\nClic izquierdo para disparar");
        text.font = UiFont.Pixel;
        text.color = new Color(1f, 0.86f, 0.35f);
        text.fontSize = 32;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = text.font.material;
            renderer.sortingOrder = 10;
        }

        ControlsHint hint = obj.AddComponent<ControlsHint>();
        hint.text = text;
        hint.baseColor = text.color;
        hint.lifeRemaining = MaxSeconds;

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null) hint.playerAttack = player.GetComponent<PlayerAttack>();

        // Mientras el cartel esté, el gato de la palanca late.
        if (InputMode.IsTouch) MobileMoveStick.Teaching = true;

        return hint;
    }

    /// <summary>Si el cartel se va, la clase se terminó — se haya dado o no.
    ///
    /// La palanca ya apaga el latido con el primer paso del jugador, que es
    /// el caso normal. Esto cubre el otro: el que nunca camina y deja que el
    /// cartel caduque solo, o el que se salta el tutorial. Sin esto, el gato
    /// seguiría latiendo toda la partida.</summary>
    private void OnDestroy()
    {
        MobileMoveStick.Teaching = false;
    }

    private void Update()
    {
        // Con tiempo sin escalar, igual que los carteles: un diálogo del gato
        // pausa el juego, y el cartel tiene que seguir comportándose.
        float dt = Time.unscaledDeltaTime;

        if (fadeRemaining > 0f)
        {
            fadeRemaining -= dt;

            Color color = baseColor;
            color.a = Mathf.Clamp01(fadeRemaining / FadeSeconds);
            text.color = color;

            if (fadeRemaining <= 0f) Destroy(gameObject);
            return;
        }

        lifeRemaining -= dt;

        // Cargar el arco ya cuenta como haber entendido: el jugador apretó el
        // botón. No hace falta esperar a que la flecha salga.
        bool fired = playerAttack != null && playerAttack.IsCharging;

        if (fired || lifeRemaining <= 0f) fadeRemaining = FadeSeconds;
    }
}
