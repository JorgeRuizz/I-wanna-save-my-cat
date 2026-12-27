using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El final del contenido disponible: la pantalla que aparece cuando el
/// jugador despierta al segundo Centro, la Luna.
///
/// ====================== NO ES UNA DERROTA, Y ESO ES TODO EL DISEÑO ======================
///
/// Esta pantalla llega en el mismo lugar donde este juego suele poner un Game
/// Over —de golpe, pausando todo—, así que lo primero que tiene que hacer es
/// decir que NO es eso. De ahí vienen las tres decisiones:
///
///   - El titular es un logro ("HASTA AQUÍ LLEGA EL VIAJE"), no un veredicto.
///   - El color es el dorado de la energía y de lo valioso, el mismo del
///     despertar que acaba de pasar — nunca el rojo de las franjas de muerte.
///   - Se cierra con un botón y no con un reloj, igual que el cartel del
///     despertar: el jugador decide cuándo terminó de leer.
///
/// ====================== SE REUSA EL CARTEL DE SIEMPRE ======================
///
/// Está armada con `ScreenBannerFactory`, el mismo del cartel de dificultad,
/// del despertar y de los avisos de habilidad. No hay una ventana nueva: esta
/// es la tercera pantalla de la misma escena (donar → despertar → cerrar), y
/// las tres tienen que verse como la misma cosa.
///
/// ====================== Y NO TOCA EL GUARDADO ======================
///
/// No marca nada, no borra nada y no avanza de nivel. Es un cartel y se va. El
/// jugador queda exactamente donde estaba, con su partida intacta: si vuelve a
/// jugar mañana, sigue teniendo su piso, su energía y sus habilidades.
/// </summary>
public class DemoEndScreen : MonoBehaviour
{
    /// <summary>El dorado de la energía. El mismo que el juego ya usa para lo
    /// valioso, y deliberadamente NO el rojo de las pantallas de muerte.</summary>
    private static readonly Color Gold = new Color(1f, 0.85f, 0.4f);

    private static readonly Color Body = new Color(0.93f, 0.92f, 0.88f);

    private ScreenBannerFactory.Parts parts;
    private bool pauseCaptured;
    private bool pauseRestored;

    /// <summary>La llama `DormantEnergyCenter.Awaken` a través del callback de
    /// cierre del cartel del despertar.</summary>
    public static void Show()
    {
        ScreenBannerFactory.Parts parts = ScreenBannerFactory.Build("CartelDeFinDeDemo",
            new Vector2(0f, -40f), ScreenBannerFactory.StoryHeadlineFontSize,
            ScreenBannerFactory.StorySubtitleFontSize);

        if (parts == null) return;

        DemoEndScreen screen = parts.Root.AddComponent<DemoEndScreen>();
        screen.parts = parts;
        try
        {
            screen.Build();
        }
        catch (System.Exception exception)
        {
            screen.RestorePreviousTimeScale();
            UnityEngine.Object.Destroy(parts.Root);
            Debug.LogException(exception);
        }
    }

    private void Build()
    {
        parts.Headline.text = "HASTA AQUÍ LLEGA EL VIAJE";
        parts.Subtitle.text = "Despertaste a la Luna. Eso es todo lo que hay construido por ahora.";

        parts.Headline.color = Gold;

        pauseCaptured = true;
        GameplayTimeScale.RequestPause(this);

        Line("Lo que sigue de nuestro lado:");
        Line("·  Pulir lo que ya existe y corregir los errores que queden.", Body, 16);
        Line("·  Seguir ajustando y equilibrando el primer piso.", Body, 16);
        Line("·  Construir los pisos que faltan.", Body, 16);

        Line("");
        Line("Gracias por bajar hasta acá. Tu gato sigue esperando, "
            + "y la torre va a tener más pisos.", Gold, 17);

        BuildCloseButton();

        // El mismo arreglo imprescindible que documenta `EnergyDonationDialog`:
        // `ScreenBannerFactory.Build` deja el CanvasGroup sin raycasts ni
        // interacción porque un cartel común es un aviso pasivo. Este tiene un
        // botón, así que hay que volver a prenderlos o el botón se ve bien y no
        // reacciona a nada.
        if (parts.Group != null)
        {
            parts.Group.blocksRaycasts = true;
            parts.Group.interactable = true;
        }

        parts.TopAccent.transform.SetAsFirstSibling();
        parts.BottomAccent.transform.SetAsLastSibling();

        parts.Root.SetActive(true);
        parts.Root.transform.SetAsLastSibling();
        ScreenBannerFactory.FitModal(parts);
    }

    private Text Line(string content, Color? color = null, int size = 17)
    {
        GameObject obj = new GameObject("Linea", typeof(RectTransform));
        obj.transform.SetParent(parts.Root.transform, false);

        Text text = obj.AddComponent<Text>();
        text.text = content;
        text.font = UiFont.Pixel;
        text.fontSize = size;
        text.color = color ?? Body;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        return text;
    }

    private void BuildCloseButton()
    {
        GameObject obj = new GameObject("Seguir", typeof(RectTransform));
        obj.transform.SetParent(parts.Root.transform, false);

        Image background = obj.AddComponent<Image>();
        ScreenBannerFactory.StyleButton(background, MedievalMenuArt.Gold);
        ScreenBannerFactory.AddEmblem(obj.transform, PauseMenuGlyphs.Play, 20f);

        Button button = obj.AddComponent<Button>();
        button.targetGraphic = background;
        button.onClick.AddListener(Close);

        LayoutElement size = obj.AddComponent<LayoutElement>();
        size.minHeight = 40f;
        size.preferredHeight = 40f;

        GameObject labelObj = new GameObject("Texto", typeof(RectTransform));
        labelObj.transform.SetParent(obj.transform, false);

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = Vector2.zero;
        labelRect.anchorMax = Vector2.one;
        labelRect.offsetMin = Vector2.zero;
        labelRect.offsetMax = Vector2.zero;

        Text label = labelObj.AddComponent<Text>();
        label.text = "SEGUIR EXPLORANDO";
        label.font = UiFont.Pixel;
        label.fontSize = 17;
        label.fontStyle = FontStyle.Bold;
        label.color = Gold;
        label.alignment = TextAnchor.MiddleCenter;
    }

    private void Close()
    {
        RestorePreviousTimeScale();

        Destroy(parts.Root);
    }

    /// <summary>Si el cartel se destruye por cualquier otro camino —recargar la
    /// escena mientras está abierto, por ejemplo— el juego NO puede quedarse
    /// pausado para siempre. Mismo recaudo que `EnergyDonationDialog`, y por la
    /// misma razón: una pausa huérfana es un juego muerto sin ningún mensaje de
    /// error que lo explique.</summary>
    private void OnDestroy()
    {
        RestorePreviousTimeScale();
    }

    private void RestorePreviousTimeScale()
    {
        if (!pauseCaptured) return;
        if (pauseRestored) return;
        pauseRestored = true;
        GameplayTimeScale.Release(this);
    }
}
