using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El gato dorado que abre el Libro de Asistencia.
///
/// ====================== DORADO PORQUE ES ENERGÍA ======================
///
/// No es un gato cualquiera pintado de amarillo: el dorado es el color que
/// este juego ya usa para la energía y para lo valioso —las monedas, los
/// candados permanentes, el halo del gato rescatado— y el ícono se dibuja con
/// un resplandor detrás para que se lea como energía y no como metal.
///
/// Es además el único ícono dorado de la tira del HUD, así que no compite con
/// nada: las habilidades son de sus colores y este es de otro.
///
/// ====================== AVISA SIN ABRIRSE ======================
///
/// Cuando hay entradas nuevas, el gato pulsa. Es la misma idea que el borde
/// parpadeante del botón de comprar ronda: el jugador no tiene que abrir el
/// libro para enterarse de que hay algo adentro.
/// </summary>
[DisallowMultipleComponent]
public class CatCodexButton : MonoBehaviour
{
    private const string ObjectName = "LibroDelGatoBoton";

    /// <summary>Tecla para abrirlo sin el ratón. L de Libro: estaba libre.
    ///
    /// PUBLICA porque la ventana también la lee para cerrarse: desde L2-13 el
    /// libro esconde el HUD, y este botón se va con él —un objeto apagado no
    /// corre su `Update`— así que si la tecla viviera solo acá, abriría pero
    /// no podría cerrar. Una sola definición, dos lectores.</summary>
    public const KeyCode Shortcut = KeyCode.L;

    private const float Size = 46f;

    private Image icon;
    private Image glow;
    private Button button;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        InstallNow();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InstallNow();
    }

    /// <summary>Se instala en cada carga de escena, igual que el resto de lo
    /// que este juego agrega por código — `RuntimeInitializeOnLoadMethod` corre
    /// una sola vez por sesión y acá la escena se recarga para cambiar de
    /// nivel, para morir y para reintentar.</summary>
    private static void InstallNow()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        if (canvas.transform.Find(ObjectName) != null) return;

        GameObject obj = new GameObject(ObjectName, typeof(RectTransform));
        obj.transform.SetParent(canvas.transform, false);

        obj.AddComponent<CatCodexButton>().Build();
    }

    private void Build()
    {
        RectTransform rect = GetComponent<RectTransform>();

        // ABAJO A LA IZQUIERDA, lejos de la tira de habilidades (arriba a la
        // derecha) y de la barra de vida. Es una consulta, no una acción de
        // combate: no tiene por qué estar entre las cosas que se aprietan
        // peleando.
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = new Vector2(0f, 0f);
        rect.pivot = new Vector2(0f, 0f);
        rect.anchoredPosition = new Vector2(14f, 14f);
        rect.sizeDelta = new Vector2(Size, Size);

        // El resplandor va DETRÁS: se crea primero.
        GameObject glowObj = new GameObject("Resplandor", typeof(RectTransform));
        glowObj.transform.SetParent(transform, false);

        RectTransform glowRect = glowObj.GetComponent<RectTransform>();
        glowRect.anchorMin = Vector2.zero;
        glowRect.anchorMax = Vector2.one;
        glowRect.offsetMin = new Vector2(-6f, -6f);
        glowRect.offsetMax = new Vector2(6f, 6f);

        glow = glowObj.AddComponent<Image>();
        glow.sprite = MeteorVisualFactory.Ring;
        glow.color = new Color(1f, 0.82f, 0.3f, 0.25f);
        glow.raycastTarget = false;

        GameObject iconObj = new GameObject("Gato", typeof(RectTransform));
        iconObj.transform.SetParent(transform, false);

        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = Vector2.zero;
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;

        icon = iconObj.AddComponent<Image>();

        // EL GATO ES EL DEL JUEGO, TEÑIDO. Se reusa el mismo dibujo que el
        // jugador ya conoce (`CatSpriteFactory`) en vez de dibujar uno nuevo:
        // así el ícono se lee como "el gato" y no como un gato genérico de
        // interfaz. El dorado sale del tinte, que es lo que ese dibujo ya
        // espera (ver `LockKeyPickup`, que hace lo mismo con la llave).
        icon.sprite = CatSpriteFactory.PlayerCat;
        icon.color = new Color(1f, 0.85f, 0.38f);
        icon.preserveAspect = true;

        button = gameObject.AddComponent<Button>();
        button.targetGraphic = icon;
        button.onClick.AddListener(CatCodexWindow.Toggle);
    }

    private void Update()
    {
        // ====================== EN EL CELULAR ESTE GATO SE VA ======================
        //
        // Porque es el mismo. La palanca de movimiento del celular se dibuja
        // con este dibujo y este dorado, en el centro del minimapa, y dos
        // toques sobre ella abren el mismo libro (ver `MobileMoveStick`). Si
        // el de la esquina siguiera puesto habria dos gatos dorados pegados
        // haciendo lo mismo, y encima uno de los dos estaria debajo de la
        // zona de arrastre — o sea que ni se podria apretar.
        //
        // Se esconde el DIBUJO y se apaga el boton, no el objeto: apagado, un
        // `MonoBehaviour` deja de correr su `Update` y no podria volver a
        // prenderse al cambiar a computadora.
        bool takenOver = MobileMoveStick.Active;

        if (icon != null && icon.enabled == takenOver) icon.enabled = !takenOver;
        if (glow != null && glow.enabled == takenOver) glow.enabled = !takenOver;
        if (button != null && button.enabled == takenOver) button.enabled = !takenOver;

        if (takenOver) return;

        // El pulso del resplandor, solo cuando hay algo nuevo que leer.
        if (glow != null)
        {
            bool hasNews = CatCodex.TotalNewCount() > 0;

            float alpha = hasNews
                ? Mathf.Lerp(0.18f, 0.6f, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3.2f))
                : 0.12f;

            glow.color = new Color(1f, 0.82f, 0.3f, alpha);
        }

        // Solo con el juego corriendo, igual que el resto de las teclas: si no,
        // se abriría el libro encima de la tienda o de un diálogo del gato.
        if (!ScreenBannerFactory.IsLivePlay) return;

        // `PlayerInputLock` NO se consulta acá a propósito: la propia ventana
        // lo toma mientras está abierta, así que preguntarlo impediría volver a
        // cerrarla con la misma tecla.
        // Con el libro abierto este botón está apagado (se lo lleva el
        // escondite del HUD), así que acá solo queda el caso de abrirlo.
        if (!SaveSlotPanel.IsNamingRun && PlayerInputLock.Allows)
        {
            if (Input.GetKeyDown(Shortcut)) CatCodexWindow.Toggle();
        }
    }
}
