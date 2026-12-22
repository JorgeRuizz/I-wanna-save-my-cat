using UnityEngine;

/// <summary>
/// El puntero con el que el jugador apunta y dispara: el mouse en la
/// computadora, y en el celular el dedo que tocó el mapa.
///
/// ====================== POR QUE EXISTE ======================
///
/// Pedido: "esto se hará con touch global en el mapa, sino choca con otro hud
/// item y player mantiene el dedo empieza la carga del arco, cuando player
/// suelte el dedo se dispara a la dirección apuntada".
///
/// Y eso es, señal por señal, lo que el arco ya hacía con el mouse:
/// `GetMouseButtonDown(0)` empieza la carga, `GetMouseButtonUp(0)` dispara,
/// `Input.mousePosition` dice hacia dónde, y `PointerOverUi.BlocksAttack()`
/// descarta el clic que cayó sobre un botón. O sea que no hay mecánica nueva
/// que escribir: hay que decirle al arco de qué dedo salen esas señales.
///
/// ====================== POR QUE NO ALCANZA LA EMULACION DE UNITY ======================
///
/// En Android y iOS, Unity hace que el PRIMER toque mueva `mousePosition` y
/// apriete el botón 0. Tentador, y alcanza para un solo dedo — pero el juego
/// móvil tiene pad de movimiento: en cuanto el jugador apoya el pulgar
/// izquierdo para caminar, ESE se vuelve el toque primario y el arco empieza a
/// apuntar al pad. Caminar y apuntar al mismo tiempo es justamente lo que un
/// juego de dos pulgares tiene que permitir.
///
/// Así que acá se elige el dedo a mano: el primero que bajó SIN caer sobre
/// interfaz que se pueda apretar. Se lo sigue por su `fingerId` hasta que lo
/// levantan, y los demás dedos no lo pueden robar.
///
/// ====================== UNA SOLA LECTURA POR CUADRO ======================
///
/// Los flancos (`PressedThisFrame`, `ReleasedThisFrame`) solo son correctos si
/// el estado se calcula UNA vez por cuadro. Se hace solo, en la primera
/// consulta de cada cuadro, en vez de depender de que alguien agregue un
/// componente a la escena y que su `Update` corra antes que los demás.
/// </summary>
public static class PlayerPointer
{
    private static int frame = -1;

    private static Vector2 position;
    private static bool held;
    private static bool pressed;
    private static bool released;
    private static bool startedOnUi;
    private static int activeFinger = NoFinger;

    private const int NoFinger = -999;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        frame = -1;
        activeFinger = NoFinger;
        held = pressed = released = startedOnUi = false;
        position = Vector2.zero;
    }

    /// <summary>Dónde está apuntando, en pixeles de pantalla.</summary>
    public static Vector2 ScreenPosition
    {
        get { Refresh(); return position; }
    }

    /// <summary>Si el botón o el dedo acaba de bajar en este cuadro.</summary>
    public static bool PressedThisFrame
    {
        get { Refresh(); return pressed; }
    }

    /// <summary>Si acaba de levantarse en este cuadro.</summary>
    public static bool ReleasedThisFrame
    {
        get { Refresh(); return released; }
    }

    /// <summary>Si está apoyado ahora mismo.</summary>
    public static bool Held
    {
        get { Refresh(); return held; }
    }

    /// <summary>True si el toque/clic que está en curso empezó sobre interfaz
    /// que se puede apretar — un botón de la Tienda, el pad, el HUD. Ese no
    /// dispara, que es la regla de "sino choca con otro hud item".</summary>
    public static bool StartedOnUi
    {
        get { Refresh(); return startedOnUi; }
    }

    /// <summary>El id del puntero activo, para preguntarle al EventSystem por
    /// ESE y no por el último que procesó. Ver `PointerOverUi`.</summary>
    public static int PointerId
    {
        get
        {
            Refresh();
            return activeFinger == NoFinger ? PointerOverUi.MousePointerId : activeFinger;
        }
    }

    public static void CaptureBeforeUiChanges()
    {
        Refresh();
    }

    private static void Refresh()
    {
        if (frame == Time.frameCount) return;
        frame = Time.frameCount;

        // ====================== EL MOUSE TAMBIEN SIRVE EN MODO CELULAR ======================
        //
        // `Input.touchSupported` y no solo el modo elegido, porque si no, el
        // cartel de arranque no serviria para lo que se pidio: en una
        // computadora no hay NINGUN toque, asi que elegir "celular" para mirar
        // el HUD movil dejaba al arco sin poder apuntar ni disparar.
        //
        // Con esto, en modo celular sobre una PC el pad y el boton de la daga
        // se usan con el mouse (son botones de UI) y el arco apunta con el
        // cursor. Lo unico que la PC no puede probar es el segundo dedo:
        // caminar y cargar a la vez necesita dos punteros, y el mouse es uno.
        if (InputMode.IsTouch && Input.touchSupported) RefreshTouch();
        else RefreshMouse();
    }

    private static void RefreshMouse()
    {
        activeFinger = NoFinger;
        position = Input.mousePosition;

        pressed = Input.GetMouseButtonDown(0);
        released = Input.GetMouseButtonUp(0);
        held = Input.GetMouseButton(0);

        if (pressed) startedOnUi = PointerOverUi.BlocksAttack();
        if (released && startedOnUi) released = false;
        if (!held && !pressed) startedOnUi = false;
    }

    private static void RefreshTouch()
    {
        pressed = false;
        released = false;

        // EL DEDO QUE YA SE ELIGIO MANDA. Mientras siga apoyado, ningún otro
        // toque puede robarle el apuntado: el pulgar del pad y el que carga el
        // arco conviven, cada uno con lo suyo.
        if (activeFinger != NoFinger)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.fingerId != activeFinger) continue;

                position = t.position;

                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    // SOLO DISPARA EL QUE EMPEZO EN EL MAPA. Un dedo que bajó
                    // sobre un botón y se levanta no tiene que soltar flecha.
                    released = !startedOnUi;
                    held = false;
                    activeFinger = NoFinger;
                    startedOnUi = false;
                    return;
                }

                held = true;
                return;
            }

            // El dedo desapareció sin avisar (cambio de app, pérdida de foco).
            // Se suelta igual: nadie puede quedar cargando para siempre.
            held = false;
            activeFinger = NoFinger;
            startedOnUi = false;
            return;
        }

        held = false;

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch t = Input.GetTouch(i);
            if (t.phase != TouchPhase.Began) continue;

            bool onUi = PointerOverUi.BlocksAttack(t.fingerId, t.position);

            // Un dedo que empieza sobre un botón no se adopta: que lo maneje
            // el botón. Adoptarlo y marcarlo como "empezó en UI" dejaría al
            // arco sin dedo libre mientras ese siga apoyado.
            if (onUi) continue;

            activeFinger = t.fingerId;
            position = t.position;
            startedOnUi = false;
            pressed = true;
            held = true;
            return;
        }
    }
}
