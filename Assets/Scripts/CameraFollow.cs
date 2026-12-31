using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraFollow : MonoBehaviour
{
    [SerializeField] private Transform target;
    [SerializeField] private PlayerController player;

    [SerializeField] private float followSmoothTime = 0.15f;

    [Tooltip("Subido de 4 a 5.4. Con 4 la camara iba tan encima del jugador que los enemigos aparecian ya al alcance y no habia tiempo de leer la situacion — y el Centro de Energia, que hay que cuidar, se salia de cuadro con solo alejarse unos pasos. Ver mas mapa es, en un juego de defender algo, parte de poder jugarlo.")]
    [SerializeField] private float baseZoom = 5.4f;
    [SerializeField] private float movingZoomOut = 1f;
    [SerializeField] private float zoomSmoothTime = 0.25f;

    [SerializeField] private Vector2 mapMin = new Vector2(-32f, -15f);
    [SerializeField] private Vector2 mapMax = new Vector2(0f, 17f);

    [SerializeField] private float shakeDecay = 6f;

    private Camera cam;
    private Vector3 followVelocity;
    private float zoomVelocity;
    private float shakeMagnitude;

    public void Shake(float magnitude)
    {
        // CON EL JUEGO EN PAUSA NO SE SACUDE NADA.
        //
        // El sacudon se consume con tiempo sin escalar (asi no se congela si
        // algo pausa a mitad de camino), y eso tenia un efecto raro: abrir la
        // pausa justo cuando algo pedia un sacudon dejaba la camara temblando
        // encima del menu, sobre un juego que estaba quieto. Un temblor sin
        // nada que lo cause se lee como que la interfaz esta rota.
        if (Time.timeScale <= 0f) return;

        shakeMagnitude = Mathf.Max(shakeMagnitude, magnitude);
    }

    /// <summary>Pisa los límites de cámara hechos a mano (Map Min/Max) —
    /// usado por `ProceduralLevelGenerator` para pasar la extensión real del
    /// mapa que acaba de generar. Un nivel armado a mano nunca llama esto,
    /// así que no cambia nada para esos.</summary>
    public void SetBounds(Vector2 min, Vector2 max)
    {
        mapMin = min;
        mapMax = max;
    }

    /// <summary>Los limites actuales. Hace falta para poder ensancharlos un rato
    /// y devolverlos despues: lo usa la caida en paracaidas del tutorial (ver
    /// `RooftopArrival`), que necesita que la camara pueda subir muy por encima
    /// del techo mientras dura la caida.</summary>
    public void GetBounds(out Vector2 min, out Vector2 max)
    {
        min = mapMin;
        max = mapMax;
    }

    /// <summary>Planta la camara sobre su objetivo de una, sin el suavizado.
    ///
    /// Sin esto, al empezar la caida la camara estaria donde quedo (encuadrando
    /// el techo) y tardaria un segundo largo en subir hasta los que caen — o
    /// sea que el jugador veria el final del viaje en vez del principio.</summary>
    public void SnapToTarget()
    {
        if (target == null) return;

        Vector3 position = target.position;
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    private Transform defaultTarget;
    private float defaultSmoothTime;

    private void Awake()
    {
        cam = GetComponent<Camera>();

        ApplyTopDownDepthSorting();

        if (target == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) target = playerObj.transform;
        }

        defaultTarget = target;
        defaultSmoothTime = followSmoothTime;
    }

    /// <summary>Quien esta mas ABAJO en pantalla se dibuja ADELANTE.
    ///
    /// EL PROBLEMA QUE RESUELVE. Todos los enemigos que caminan comparten el
    /// mismo `sortingOrder` (4, igual que el jugador), y dos sprites con el mismo
    /// orden los desempata Unity por su cuenta — por distancia en el eje Z, que
    /// en un juego 2D donde todo esta en z=0 es practicamente al azar. Resultado:
    /// un goblin que esta mas lejos (mas arriba en pantalla) podia dibujarse
    /// ENCIMA del que esta mas cerca, que es justo al reves de lo que la
    /// perspectiva de un juego visto desde arriba promete.
    ///
    /// LA SOLUCION NO ES TOCAR LOS ORDENES. La tentacion es derivar el
    /// `sortingOrder` de la altura, pero este proyecto tiene una tabla de capas
    /// bien repartida y apretada (piso 0, objetos 1, arte de piso 2, los que se
    /// arrastran 3, el jugador y los que caminan 4, grietas 5, proyectiles
    /// 6...). Meter variacion por altura adentro de esa tabla haria que un
    /// enemigo se dibujara encima de un proyectil o debajo del arte del piso.
    ///
    /// En vez de eso se cambia COMO SE DESEMPATA dentro de un mismo orden:
    /// `CustomAxis` con el eje Y hace que Unity ordene los sprites del mismo
    /// `sortingOrder` por su altura, dibujando primero (o sea mas atras) a los
    /// que tienen la Y mas alta. La tabla de capas queda intacta y el desempate
    /// pasa a tener sentido.
    ///
    /// Arregla de una sola vez enemigo contra enemigo, enemigo contra jugador y
    /// cualquier cuerpo futuro que comparta capa.
    ///
    /// Se hace por codigo y no en Project Settings a proposito: aca el motivo
    /// queda escrito al lado del valor, y en el .asset de Graphics seria un
    /// par de numeros sin ninguna explicacion.</summary>
    private void ApplyTopDownDepthSorting()
    {
        if (cam == null) return;

        cam.transparencySortMode = TransparencySortMode.CustomAxis;
        cam.transparencySortAxis = new Vector3(0f, 1f, 0f);
    }

    /// <summary>Apunta la cámara a otra cosa temporalmente — lo usa
    /// `LevelIntroSequence` para el recorrido por las Grietas y la puerta al
    /// empezar un nivel. A propósito reusa el seguimiento de siempre (el
    /// SmoothDamp y el recorte contra los bordes del mapa de LateUpdate) en
    /// vez de mover la cámara por fuera: así el recorrido se ve igual de
    /// suave que el juego normal y nunca se sale del mapa.
    ///
    /// Con "snap" se planta de una en el objetivo en vez de viajar hasta él
    /// (para el primer foco del recorrido, que si no arrancaría deslizándose
    /// desde donde haya quedado la cámara).</summary>
    /// <summary>Qué tan cerca del centro de la pantalla tiene que estar algo
    /// para decir que la cámara "ya llegó".
    ///
    /// En unidades de mundo. Media losa: a esa distancia el objetivo ya está
    /// bien dentro del cuadro y lo que falta de recorrido no se nota.</summary>
    private const float ArrivedDistance = 0.5f;

    /// <summary>Si la cámara ya terminó de llegar a lo que está mirando.
    ///
    /// ====================== PARA QUE EXISTE ======================
    ///
    /// La animación de muerte del Centro espera esto antes de empezar (ver
    /// `EnergyCenterEffects.BeginDeathPresentation`). Sin la espera, el
    /// Centro explotaba mientras la cámara todavía estaba viajando y el
    /// jugador veía el enfoque terminar sobre un lugar vacío — "parece que
    /// enfoca a nada", del reporte.
    ///
    /// ====================== SON DOS CONDICIONES, NO UNA ======================
    ///
    /// No alcanza con mirar la distancia al objetivo, porque la cámara se
    /// RECORTA contra los bordes del mapa (`ClampAxis`): un Centro muerto
    /// pegado a la pared del piso es un lugar al que la cámara no puede
    /// llegar nunca, y esperar a que llegue sería esperar para siempre.
    ///
    /// Así que también cuenta como llegada que la cámara se haya DETENIDO:
    /// `followVelocity` es la velocidad que `SmoothDamp` va bajando sola, y
    /// contra un recorte baja igual porque la posición deja de cambiar.
    /// Cualquiera de las dos cosas alcanza.</summary>
    public bool HasArrived
    {
        get
        {
            if (target == null) return true;

            Vector2 delta = new Vector2(target.position.x - transform.position.x,
                target.position.y - transform.position.y);

            if (delta.sqrMagnitude <= ArrivedDistance * ArrivedDistance) return true;

            return followVelocity.sqrMagnitude <= 0.01f;
        }
    }

    public void FocusOn(Transform newTarget, float smoothTime, bool snap)
    {
        if (newTarget == null) return;

        target = newTarget;
        followSmoothTime = Mathf.Max(0.01f, smoothTime);

        if (snap)
        {
            transform.position = new Vector3(newTarget.position.x, newTarget.position.y, transform.position.z);
            followVelocity = Vector3.zero;
        }
    }

    /// <summary>Devuelve la cámara al objetivo normal (el jugador) con la
    /// suavidad de siempre.</summary>
    public void ReleaseFocus()
    {
        target = defaultTarget;
        followSmoothTime = defaultSmoothTime;
    }

    private float curseRoll;

    /// <summary>La maldicion "EL MUNDO SE DIO VUELTA": la camara gira media
    /// vuelta.
    ///
    /// GIRA LA CAMARA, NO EL MUNDO NI LOS CONTROLES. Es puramente visual: las
    /// teclas siguen haciendo lo que siempre hicieron, lo que cambia es para
    /// que lado se ve que empujan. Por eso no se pisa con la maldicion de
    /// controles invertidos —son dos experiencias distintas— y por eso no puede
    /// romper nada: ningun sistema del juego pregunta como esta rotada la
    /// camara.
    ///
    /// Y GIRA DE A POCO, en poco menos de un segundo. De golpe es un corte de
    /// camara y se lee como un bug; girando se lee como que el mundo se da
    /// vuelta, que es lo que el cartel acaba de anunciar.</summary>
    private void ApplyCurseRoll()
    {
        float wanted = RiftCurse.CameraFlipped ? 180f : 0f;

        curseRoll = Mathf.MoveTowards(curseRoll, wanted, 220f * Time.deltaTime);
        transform.rotation = Quaternion.Euler(0f, 0f, curseRoll);
    }

    private void LateUpdate()
    {
        ApplyCurseRoll();

        if (target == null) return;

        // ====================== EL MAGO NO VA EN EL CENTRO ======================
        //
        // Pedido: "ajustar la perspectiva de la cam para que player no este
        // 100% centrado, sino como enfocada mas hacia la derecha".
        //
        // La camara se planta a la IZQUIERDA del mago, y por eso el mago se ve
        // a la derecha del centro. Suena al reves y no lo es: lo que se mueve
        // es el encuadre, no el mago.
        //
        // SE MIDE CON `baseZoom` Y NO CON EL TAMANIO DE AHORA. La camara se
        // aleja un poco al caminar (`movingZoomOut`), asi que un corrimiento
        // atado al tamanio actual crecerian y se encogeria con cada arranque y
        // cada frenada — el mundo se correria de costado al empezar a caminar.
        // Con el zoom de reposo el corrimiento es una distancia fija del mundo
        // y lo unico que cambia al alejarse es cuanto ocupa en pantalla, que es
        // exactamente lo que tiene que pasar: alejandose se ve mas adelante.
        //
        // EL RECORTE CONTRA EL BORDE DEL MAPA SIGUE DESPUES (ver `ClampAxis`),
        // asi que pegado a la pared derecha del piso el mago vuelve al centro
        // solo, sin que haya que pedirselo.
        float lead = HudLean.WorldLead(baseZoom * cam.aspect);

        Vector3 targetPosition = new Vector3(target.position.x - lead, target.position.y, transform.position.z);
        Vector3 smoothedPosition = Vector3.SmoothDamp(transform.position, targetPosition, ref followVelocity, followSmoothTime);

        float speed = player != null ? player.CurrentSpeed : 0f;
        float targetZoom = baseZoom + (speed > 0.1f ? movingZoomOut : 0f);
        cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, targetZoom, ref zoomVelocity, zoomSmoothTime);

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;

        float clampedX = ClampAxis(smoothedPosition.x, mapMin.x, mapMax.x, halfWidth);
        float clampedY = ClampAxis(smoothedPosition.y, mapMin.y, mapMax.y, halfHeight);

        Vector2 shakeOffset = Vector2.zero;
        if (shakeMagnitude > 0.001f)
        {
            shakeOffset = Random.insideUnitCircle * shakeMagnitude;
            // Unscaled a propósito: un sacudido lo puede disparar la Tienda
            // (ej. "No te alcanza") mientras el juego está en pausa real
            // (Time.timeScale = 0, ver Shop.Open/OpenShop) — con deltaTime
            // normal se quedaría temblando congelado hasta reanudar.
            shakeMagnitude = Mathf.Max(0f, shakeMagnitude - shakeDecay * Time.unscaledDeltaTime);
        }

        transform.position = new Vector3(clampedX + shakeOffset.x, clampedY + shakeOffset.y, smoothedPosition.z);
    }

    private static float ClampAxis(float value, float min, float max, float halfExtent)
    {
        float low = min + halfExtent;
        float high = max - halfExtent;
        if (low > high)
        {
            return (min + max) * 0.5f;
        }
        return Mathf.Clamp(value, low, high);
    }
}
