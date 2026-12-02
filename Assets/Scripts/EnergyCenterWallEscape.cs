using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Cuando el Centro queda ATRAPADO DENTRO DE UNA PARED: unas flechas sobre él
/// para sacarlo a mano.
///
/// ====================== POR QUE HACE FALTA UNA SALIDA MANUAL ======================
///
/// Pasa de verdad: el dagazo lanza al Centro ignorando paredes mientras va
/// rápido (ver `EnergyCenterEffects.InFastYoYoImpulse`), y la repulsión que
/// normalmente lo despega de un muro no puede hacer nada si quedó rodeada por
/// los cuatro lados.
///
/// Y ahí el jugador se queda sin herramientas: la daga no alcanza algo que
/// está dentro de la pared, así que no hay forma de empujarlo. El Centro —que
/// si muere es Game Over— queda en un sitio del que nadie lo puede sacar.
///
/// ====================== Y EL JUGADOR NO PIERDE EL CONTROL ======================
///
/// Esto es lo que lo separa de una cinemática de rescate, y fue pedido así:
/// mientras dura, el jugador sigue manejando al mago con normalidad, sigue
/// teniendo su Sombra, y además mueve el Centro con estas flechas. Son tres
/// cosas a la vez, no una en lugar de otra.
///
/// Lo único que cambia es la cámara: pasa a mirar al Centro. Es lo que hace
/// legible el estado — "ahora el que importa es éste" — y es también la razón
/// por la que las flechas van sobre el Centro y no en una esquina del HUD.
///
/// ====================== EL LAZO SIGUE PUESTO, PERO NO TIRA ======================
///
/// La cuerda, la tensión y la curación siguen funcionando. Lo que se apaga es
/// la ATRACCIÓN: un Centro metido en la pared que además intentara seguir al
/// jugador estaría peleando contra el muro todo el tiempo, y las flechas no
/// podrían ganarle.
/// </summary>
public class EnergyCenterWallEscape : MonoBehaviour
{
    /// <summary>Si hay algún Centro atrapado ahora mismo. Lo miran la cámara
    /// y el Lazo.</summary>
    public static bool AnyTrapped => trapped != null;

    /// <summary>El Centro atrapado, para que la cámara sepa a quién mirar y
    /// la Sombra a quién seguir.</summary>
    public static Transform Trapped =>
        trapped != null ? trapped.transform : null;

    private static EnergyCenterEffects trapped;

    /// <summary>Cuánto corre el Centro cada segundo con una flecha apretada.
    /// Lento a propósito: salir de una pared es un rescate, no una forma
    /// rápida de reposicionar el Centro cuando a uno le conviene.</summary>
    private const float EscapeSpeed = 1.6f;

    /// <summary>Cuánto tiene que seguir atrapado antes de que aparezcan las
    /// flechas. El dagazo rápido ATRAVIESA paredes y en ese cruce el Centro
    /// está "dentro" por unos cuadros: sin esta espera, las flechas
    /// parpadearían en cada tiro.</summary>
    private const float ConfirmSeconds = 0.6f;

    private EnergyCenterEffects center;
    private float insideTimer;
    private GameObject pad;
    private RectTransform padRect;
    private Vector2 held;

    private const float ButtonSize = 26f;
    private const float Gap = 3f;

    public static void Ensure(GameObject centerObject)
    {
        if (centerObject == null) return;
        if (centerObject.GetComponent<EnergyCenterWallEscape>() != null) return;

        centerObject.AddComponent<EnergyCenterWallEscape>();
    }

    private void Awake()
    {
        center = GetComponent<EnergyCenterEffects>();
    }

    private void OnDestroy()
    {
        if (trapped == center) trapped = null;
        if (pad != null) Destroy(pad);
    }

    private void Update()
    {
        if (center == null) return;

        // Adentro de un libro o cayéndose a un hueco no cuenta: ahí el Centro
        // está en otro estado que ya tiene su propia salida.
        bool inside = !center.IsUnreachable && center.IsInsideWall;

        insideTimer = inside ? insideTimer + Time.deltaTime : 0f;

        bool show = insideTimer >= ConfirmSeconds;

        if (show && pad == null) BuildPad();
        else if (!show && pad != null) TearDownPad();

        if (!show) return;

        bool justTrapped = trapped != center;
        trapped = center;

        // La camara pasa a mirarlo. Se pide UNA VEZ, al quedar atrapado: la
        // camara ya sabe volver sola (`ReleaseFocus`) y pedirselo por cuadro
        // le reiniciaria el suavizado.
        if (justTrapped)
        {
            CameraFollow camera = FindObjectOfType<CameraFollow>();
            if (camera != null) camera.FocusOn(transform, 0.25f, false);
        }

        FollowCenter();

        if (held.sqrMagnitude > 0.0001f)
            center.TryNudgeRest(held.normalized * EscapeSpeed * Time.deltaTime);
    }

    private void TearDownPad()
    {
        if (trapped == center)
        {
            trapped = null;

            // Y la camara vuelve al jugador.
            CameraFollow camera = FindObjectOfType<CameraFollow>();
            if (camera != null) camera.ReleaseFocus();
        }

        held = Vector2.zero;

        Destroy(pad);
        pad = null;
        padRect = null;
    }

    private void FollowCenter()
    {
        if (padRect == null) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        RectTransform canvasRect = padRect.parent as RectTransform;
        if (canvasRect == null) return;

        Vector2 viewport = cam.WorldToViewportPoint(transform.position);

        padRect.anchoredPosition = new Vector2(
            (viewport.x - 0.5f) * canvasRect.rect.width,
            (viewport.y - 0.5f) * canvasRect.rect.height);
    }

    private void BuildPad()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        UiAboveWorld.Ensure();

        pad = new GameObject("FlechasDelCentroAtrapado", typeof(RectTransform));
        pad.transform.SetParent(canvas.transform, false);
        pad.transform.SetAsLastSibling();

        padRect = (RectTransform)pad.transform;
        padRect.anchorMin = padRect.anchorMax = new Vector2(0.5f, 0.5f);
        padRect.pivot = new Vector2(0.5f, 0.5f);
        padRect.sizeDelta = new Vector2(ButtonSize * 3f + Gap * 2f,
            ButtonSize * 3f + Gap * 2f);

        float step = ButtonSize + Gap;

        Arrow(new Vector2Int(0, 1), new Vector2(0f, step), 0f);
        Arrow(new Vector2Int(0, -1), new Vector2(0f, -step), 180f);
        Arrow(new Vector2Int(-1, 0), new Vector2(-step, 0f), 90f);
        Arrow(new Vector2Int(1, 0), new Vector2(step, 0f), -90f);
    }

    private void Arrow(Vector2Int direction, Vector2 offset, float spin)
    {
        GameObject obj = new GameObject("Flecha" + direction.x + "_" + direction.y,
            typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(pad.transform, false);

        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = offset;
        rect.sizeDelta = new Vector2(ButtonSize, ButtonSize);

        Image face = obj.GetComponent<Image>();

        // El turquesa del Centro, no el gris de la interfaz: estas flechas son
        // del Centro y tienen que leerse como suyas.
        face.color = new Color(0.12f, 0.24f, 0.28f, 0.72f);

        Outline edge = obj.AddComponent<Outline>();
        edge.effectColor = new Color(0.38f, 0.78f, 0.82f, 0.9f);
        edge.effectDistance = new Vector2(1f, -1f);

        GameObject tip = new GameObject("Punta", typeof(RectTransform), typeof(Image));
        tip.transform.SetParent(obj.transform, false);

        RectTransform tipRect = (RectTransform)tip.transform;
        tipRect.anchorMin = tipRect.anchorMax = new Vector2(0.5f, 0.5f);
        tipRect.pivot = new Vector2(0.5f, 0.5f);
        tipRect.sizeDelta = new Vector2(ButtonSize * 0.55f, ButtonSize * 0.55f);
        tipRect.localRotation = Quaternion.Euler(0f, 0f, spin);

        Image tipImage = tip.GetComponent<Image>();
        tipImage.sprite = QuickShopIconFactory.ArrowUp(20, Color.white);
        tipImage.color = new Color(0.72f, 0.95f, 1f, 0.9f);
        tipImage.raycastTarget = false;

        // Se mantiene apretado, igual que el pad del minijuego: un `Button`
        // dispararía al soltar y cada paso costaría un clic entero.
        WallEscapeArrow handler = obj.AddComponent<WallEscapeArrow>();
        handler.Setup(this, direction);
    }

    private void SetHeld(Vector2Int direction, bool down)
    {
        if (direction.x != 0) held.x = down ? direction.x : 0f;
        if (direction.y != 0) held.y = down ? direction.y : 0f;
    }

    /// <summary>Una de las cuatro flechas. Separada porque necesita recibir
    /// los eventos del puntero, y esos van al componente del objeto que se
    /// toca — no al padre.</summary>
    private class WallEscapeArrow : MonoBehaviour, IPointerDownHandler,
        IPointerUpHandler, IPointerExitHandler
    {
        private EnergyCenterWallEscape owner;
        private Vector2Int direction;

        public void Setup(EnergyCenterWallEscape escape, Vector2Int dir)
        {
            owner = escape;
            direction = dir;
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (owner != null) owner.SetHeld(direction, true);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (owner != null) owner.SetHeld(direction, false);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            if (owner != null) owner.SetHeld(direction, false);
        }
    }
}
