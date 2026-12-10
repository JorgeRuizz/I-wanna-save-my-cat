using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La ventana que salta la primera vez que el jugador queda adentro de las
/// paredes. Ver `PLAN.md` 8.3.
///
/// ESTA ES LA ÚNICA PANTALLA DEL JUEGO QUE ROMPE EL ESTILO A PROPÓSITO, y vale
/// la pena dejarlo escrito porque contradice la regla de 6.1 (todo cartel usa
/// `ScreenBannerFactory`). Acá el objetivo es exactamente el contrario: tiene
/// que **parecer que el juego se rompió**. Si saliera con el marco dorado y la
/// tipografía de siempre, se leería como un evento más del guion — y entonces
/// el chiste no existe. El estilo de sistema operativo (gris, esquinas duras,
/// barra de título, botón [ Aceptar ]) es el chiste.
///
/// EL TEXTO LO DICE EL JUGADOR, en primera persona, con el tono de alguien que
/// encontró algo que no debería poder hacer. Y tiene que dejar claras las dos
/// reglas del estado, porque son las únicas instrucciones que el jugador va a
/// recibir:
///
/// - adentro de la pared **nada lo alcanza**, y
/// - la salida es **saltar al vacío**.
///
/// SALE UNA SOLA VEZ POR PARTIDA. La segunda vez que el jugador llega a la
/// pared ya sabe lo que es, y repetirle la broma la convierte en un trámite
/// entre él y lo que quiere hacer.
/// </summary>
public static class BugAlertWindow
{
    private static bool shownThisRun;
    private static GameObject activeRoot;

    /// <summary>Muestra la ventana. `onClose` corre al cerrarla — y corre
    /// IGUAL si la ventana no se pudo mostrar, porque de eso depende que la
    /// represalia arranque: un cartel que no se arma no puede dejar al juego a
    /// medio camino.</summary>
    public static void ShowWallDiscovery(Action onClose)
    {
        if (shownThisRun)
        {
            onClose?.Invoke();
            return;
        }

        shownThisRun = true;

        // ============ FUERA DEL CRISTAL ROTO ============
        //
        // Pedido: "con espejos rotos cuando salga la ventana del bug de la
        // pared: la ventana debe salir por encima del efecto del espejo
        // rojo".
        //
        // Colgaba del Canvas del juego, que esta en Screen Space - Camera:
        // ahi el post-proceso del cristal (`MirrorShatterEffect`) la agarra
        // igual que al mundo y la devuelve partida y corrida. Para esta
        // ventana eso es peor que feo — todo su chiste es parecer un error
        // del sistema, y salir rota detras del vidrio la vuelve un error de
        // verdad.
        //
        // Se muda al mismo Canvas en Overlay que ya usan el menu, el tablero
        // de reparacion y la ruleta (`TopmostCanvas`), que se compone
        // DESPUES de la camara. `GetMatchingGameCanvas` le copia la escala
        // del Canvas del juego, asi que mudarla no le cambia el tamanio.
        Canvas overlay = TopmostCanvas.GetMatchingGameCanvas(
            "CanvasBugDePared", TopmostCanvas.Order.WallBug);

        if (overlay == null)
        {
            onClose?.Invoke();
            return;
        }

        Build(overlay.transform, onClose);
    }

    public static void ResetForNewRun()
    {
        DismissForGameOver();
        shownThisRun = false;
    }

    /// <summary>Cierra la ventana al morir sin ejecutar su callback de
    /// aceptación; ese callback arranca una represalia que no corresponde en
    /// la pantalla de Game Over.</summary>
    public static void DismissForGameOver()
    {
        GameObject root = activeRoot;
        activeRoot = null;
        if (root == null) return;

        // Si seguía abierta, el jugador no alcanzó a aceptar el hallazgo.
        // Permite volver a mostrarla en una entrada posterior y no deja un
        // descubrimiento "visto" por un aviso que se canceló al morir.
        shownThisRun = false;

        GameplayTimeScale.Release(root);
        UnityEngine.Object.Destroy(root);
    }

    private static void Build(Transform canvas, Action onClose)
    {
        // Gris de sistema, nada del dorado del juego.
        Color windowGray = new Color(0.78f, 0.78f, 0.79f);
        Color titleBar = new Color(0.16f, 0.22f, 0.45f);
        Color bodyText = new Color(0.08f, 0.08f, 0.1f);

        GameObject root = NewUI("VentanaDeError", canvas);
        activeRoot = root;

        RectTransform rect = root.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(470f, 210f);

        Image background = root.AddComponent<Image>();
        background.color = windowGray;

        // Se come los clics: es modal, y ademas sin esto el clic con el que se
        // cierra la ventana dispararia una flecha (mismo problema que tuvo el
        // cuadro de dialogo del tutorial).
        background.raycastTarget = true;

        // ---- la barra de titulo
        GameObject bar = NewUI("BarraDeTitulo", root.transform);

        RectTransform barRect = bar.GetComponent<RectTransform>();
        barRect.anchorMin = new Vector2(0f, 1f);
        barRect.anchorMax = new Vector2(1f, 1f);
        barRect.pivot = new Vector2(0.5f, 1f);
        barRect.anchoredPosition = Vector2.zero;
        barRect.sizeDelta = new Vector2(0f, 26f);

        bar.AddComponent<Image>().color = titleBar;

        AddLabel(bar.transform, "  ERROR  -  colision_mapa.dll", 13, FontStyle.Bold,
            Color.white, TextAnchor.MiddleLeft);

        // ---- el cuerpo
        GameObject body = NewUI("Cuerpo", root.transform);

        RectTransform bodyRect = body.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0f, 0f);
        bodyRect.anchorMax = new Vector2(1f, 1f);
        bodyRect.offsetMin = new Vector2(18f, 56f);
        bodyRect.offsetMax = new Vector2(-18f, -36f);

        AddLabel(body.transform,
            "Espera. Estoy adentro de las paredes y me puedo mover sin problema.\n\n" +
            "Creo que voy a aprovecharlo: aquí adentro nada me alcanza. Y para volver, " +
            "salto al vacío con fe — [Espacio] y reaparezco abajo, en plena pelea.",
            14, FontStyle.Normal, bodyText, TextAnchor.UpperLeft);

        // ---- el boton
        GameObject buttonObj = NewUI("Aceptar", root.transform);

        RectTransform buttonRect = buttonObj.GetComponent<RectTransform>();
        buttonRect.anchorMin = new Vector2(0.5f, 0f);
        buttonRect.anchorMax = new Vector2(0.5f, 0f);
        buttonRect.pivot = new Vector2(0.5f, 0f);
        buttonRect.anchoredPosition = new Vector2(0f, 16f);
        buttonRect.sizeDelta = new Vector2(132f, 28f);

        Image buttonBg = buttonObj.AddComponent<Image>();
        buttonBg.color = new Color(0.88f, 0.88f, 0.89f);

        Button button = buttonObj.AddComponent<Button>();
        button.targetGraphic = buttonBg;

        AddLabel(buttonObj.transform, "Aceptar", 14, FontStyle.Normal, bodyText, TextAnchor.MiddleCenter);

        GameplayTimeScale.RequestPause(root);

        button.onClick.AddListener(() =>
        {
            GameplayTimeScale.Release(root);
            if (activeRoot == root) activeRoot = null;
            UnityEngine.Object.Destroy(root);

            onClose?.Invoke();
        });

        root.transform.SetAsLastSibling();
    }

    private static GameObject NewUI(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        return obj;
    }

    private static void AddLabel(Transform parent, string content, int size, FontStyle style,
        Color color, TextAnchor anchor)
    {
        GameObject obj = NewUI("Texto", parent);

        RectTransform rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        Text text = obj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = color;
        text.alignment = anchor;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.text = content;
    }
}
