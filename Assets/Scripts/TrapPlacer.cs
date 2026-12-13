using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Coloca y orienta cualquier `DeployableTrap`: vista previa en vivo, giro antes
/// de confirmar, y lo mismo otra vez cuando el jugador quiere mudarla.
///
/// ====================== EL FANTASMA ES LA TRAMPA DE VERDAD ======================
///
/// No se instancia un objeto aparte "de mentira" para la vista previa. Lo que se
/// ve girando es la trampa misma, con el collider apagado y teñida — y al
/// confirmar simplemente se le devuelven el color y el collider.
///
/// Esto no es un atajo, es lo que evita la clase de bug que tuvieron todas las
/// vistas previas de este juego: con un objeto aparte hay dos posiciones, dos
/// rotaciones y dos sprites que hay que mantener iguales, y el día que no lo
/// están, el jugador coloca la trampa en un lugar y el juego la pone en otro.
/// Con un solo objeto, lo que ves es por construcción lo que queda.
///
/// `DeployableTrap.Update` pregunta `TrapPlacer.IsPlacingThis(this)` antes de
/// buscar blanco, así que el fantasma no dispara mientras se lo está colocando.
///
/// ====================== COLOCAR Y MUDAR SON EL MISMO CAMINO ======================
///
/// Una sola diferencia entre comprar una trampa nueva y mover una ya puesta: qué
/// pasa si el jugador cancela. Comprando, se devuelve la energía y la trampa se
/// destruye (nunca llegó a existir). Mudando, la trampa vuelve exactamente a
/// donde estaba, con su orientación de antes y su munición intacta — cancelar
/// una mudanza no puede costar nada ni perder nada.
///
/// Todo el resto —la celda de enfrente, el giro, la validación, el cartel— es
/// idéntico, así que es el mismo código y no dos parecidos.
///
/// ====================== EL GIRO ES DE A CUARTOS ======================
///
/// Cuatro direcciones y no un ángulo libre. El mundo es una grilla y el carril de
/// tiro mide una celda de ancho (ver `DeployableTrap`): un cañón a 37 grados
/// apuntaría a un pasillo que no existe, y su línea de tiro cruzaría en diagonal
/// celdas por las que nadie camina. Cuatro cuartos son además las cuatro
/// direcciones en las que los enemigos realmente se acercan.
/// </summary>
public class TrapPlacer : MonoBehaviour
{
    [SerializeField] private KeyCode confirmKey = KeyCode.Mouse0;
    [SerializeField] private KeyCode rotateKey = KeyCode.R;
    [SerializeField] private KeyCode cancelKey = KeyCode.Escape;

    [SerializeField] private Color validGhostColor = new Color(0.65f, 1f, 0.65f, 0.6f);
    [SerializeField] private Color invalidGhostColor = new Color(1f, 0.4f, 0.4f, 0.6f);

    [Tooltip("A cuántas celdas enfrente del jugador se engancha la vista previa.")]
    [SerializeField] private float placementDistance = 1f;

    private static TrapPlacer instance;

    private DeployableTrap pending;
    private Tilemap[] obstacleTilemaps;
    private PlayerController playerController;

    private int refundIfCancelled;
    private bool repositioning;
    private Vector2 returnPosition;
    private Quaternion returnRotation;

    private int quarterTurns;
    private bool spotValid;

    private ScreenBannerFactory.Parts hint;

    /// <summary>True mientras hay una trampa esperando confirmación. Lo
    /// consultan los ataques del jugador para no disparar por encima de la
    /// colocación, igual que `SpikeTrapPlacer.IsPlacing`.</summary>
    public static bool IsPlacing => instance != null && instance.pending != null;

    public static bool IsPlacingThis(DeployableTrap trap)
    {
        return instance != null && instance.pending == trap;
    }

    /// <summary>Consigue el colocador, montándolo en el Jugador si todavía no
    /// está.
    ///
    /// SE AGREGA POR CÓDIGO y no se asigna en la escena como los colocadores
    /// viejos (`SpikeTrapPlacer`, `BarricadePlacer`, que son campos de `Shop`).
    /// Es el mismo motivo por el que todo lo nuevo de este proyecto se instala
    /// así: un campo `[SerializeField]` nuevo nace en None en la escena ya
    /// guardada, y una trampa comprada que no hace absolutamente nada —cobrando
    /// la energía igual— es el peor error posible de esta mecánica.</summary>
    public static TrapPlacer Ensure()
    {
        if (instance != null) return instance;

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return null;

        instance = playerObj.GetComponent<TrapPlacer>();
        if (instance == null) instance = playerObj.AddComponent<TrapPlacer>();

        return instance;
    }

    private Health ownerHealth;

    private void Awake()
    {
        instance = this;

        // ====================== UN GOLPE TE CLAVA LA TRAMPA DONDE ESTÉS ======================
        //
        // Colocar deja al jugador con el ataque bloqueado y la trampa en la
        // mano: si en ese momento lo rodean, se queda mirando una vista previa
        // mientras le pegan, sin poder defenderse y sin forma rápida de
        // terminar — y lo único que puede hacer es cancelar y perder la
        // compra.
        //
        // Un golpe cierra la decisión por él: la trampa queda puesta en la
        // casilla válida más cercana y empieza a funcionar en el acto si tiene
        // munición. Pierde el control de DÓNDE, que es el precio de haberse
        // dejado alcanzar, pero no pierde la compra ni el turno.
        //
        // Es la misma idea que `ForceConfirmOnDeath` —el estado a medias se
        // resuelve en vez de quedar colgado— solo que esto pasa antes.
        ownerHealth = GetComponent<Health>();
        if (ownerHealth != null) ownerHealth.OnDamaged.AddListener(HandleOwnerDamaged);
    }

    private void OnDestroy()
    {
        if (ownerHealth != null) ownerHealth.OnDamaged.RemoveListener(HandleOwnerDamaged);
    }

    private void HandleOwnerDamaged(int amount, Vector2 from)
    {
        if (pending == null) return;

        // SOLO EN LA PRIMERA COLOCACIÓN, que es lo que el encargo acota. Un
        // cañón que ya estaba puesto y se está mudando no se clava de golpe
        // donde el jugador recibió el golpe: ese ya tenía un sitio, y la
        // mudanza se puede cancelar sin perder nada (vuelve al suyo).
        if (repositioning) return;

        ForceConfirmHere();
    }

    /// <summary>Confirma la trampa en la casilla válida más cercana al
    /// jugador.</summary>
    private void ForceConfirmHere()
    {
        Vector2 spot = GridPathfinder.SnapToCellCenter(transform.position, obstacleTilemaps);

        if (!IsSpotValid(spot))
        {
            spot = GridPathfinder.FindNearestWalkable(transform.position, obstacleTilemaps, 6);

            // Y si ni la más cercana sirve —rodeado de huecos, pegado a la
            // salida— se cancela con devolución en vez de plantarla en un
            // sitio inválido. Perder la energía por un golpe sería castigar
            // dos veces el mismo error.
            if (!IsSpotValid(spot))
            {
                Cancel();
                return;
            }
        }

        Vector3 position = pending.transform.position;
        position.x = spot.x;
        position.y = spot.y;
        pending.transform.position = position;

        Confirm();
    }

    /// <summary>Arranca la colocación de una trampa recién comprada.
    /// `refundIfCancelled` es lo que se devuelve si el jugador cancela.</summary>
    public void BeginPlacement(DeployableTrap trap, int refundIfCancelled)
    {
        if (pending != null || trap == null) return;

        Begin(trap);

        this.refundIfCancelled = refundIfCancelled;
        repositioning = false;
    }

    /// <summary>Arranca la mudanza de una trampa ya puesta: misma vista previa,
    /// pero cancelar la devuelve a su sitio sin cobrar ni devolver nada.</summary>
    public void BeginReposition(DeployableTrap trap)
    {
        if (pending != null || trap == null) return;

        returnPosition = trap.transform.position;
        returnRotation = trap.transform.rotation;

        Begin(trap);

        refundIfCancelled = 0;
        repositioning = true;

        // SE ARRANCA LA MUDANZA CON LA ORIENTACIÓN QUE YA TENÍA, no en cero.
        // Mover un cañón tres celdas a la izquierda sin querer cambiarle la
        // dirección es el caso normal; obligar a girarlo de nuevo hasta
        // reencontrar la que tenía sería gratuito.
        quarterTurns = Mathf.RoundToInt(trap.transform.eulerAngles.z / 90f) & 3;
    }

    private void Begin(DeployableTrap trap)
    {
        if (playerController == null) playerController = GetComponent<PlayerController>();

        if (obstacleTilemaps == null)
        {
            // Las mismas tres capas que miran los colocadores viejos: paredes,
            // objetos y huecos.
            GameObject wallsObj = GameObject.Find("Tilemap");
            GameObject objectsObj = GameObject.Find("Objects");
            GameObject holesObj = GameObject.Find("Tilemap - Holes");

            obstacleTilemaps = new[]
            {
                wallsObj != null ? wallsObj.GetComponent<Tilemap>() : null,
                objectsObj != null ? objectsObj.GetComponent<Tilemap>() : null,
                holesObj != null ? holesObj.GetComponent<Tilemap>() : null,
            };
        }

        pending = trap;
        quarterTurns = 0;
        spotValid = false;

        pending.SetGhost(true, invalidGhostColor);
    }

    private void Update()
    {
        // SI LA TRAMPA SE DESTRUYÓ MIENTRAS SE LA COLOCABA, hay que soltar el
        // estado y apagar el cartel. Que una explosión o un cambio de piso se
        // lleve el fantasma es raro pero posible, y el cartel de "APUNTA HACIA
        // ARRIBA" quedaría colgado en pantalla para siempre.
        //
        // SE PREGUNTA POR `pending` Y NO POR `pending.gameObject`, que fue mi
        // primer intento y era peor: con el componente ya destruido, leerle
        // `gameObject` lanza MissingReferenceException en vez de dar null. El
        // `==` de UnityEngine.Object, en cambio, contesta true para un objeto
        // destruido — es justo para esto que existe esa rareza suya.
        if (pending == null)
        {
            if (hint != null && hint.Root.activeSelf) Finish();
            return;
        }

        Vector2 spot = SpotInFrontOfPlayer();

        Vector3 position = pending.transform.position;
        position.x = spot.x;
        position.y = spot.y;
        // Ojo con el Z: asignar un Vector2 a transform.position lo pone en 0 y
        // deja la trampa fuera del rango visible de la cámara (el mismo bug
        // que ya documentó `SpikeTrapPlacer.MoveGhostTo`). Por eso se pisan
        // solo X e Y.
        pending.transform.position = position;

        if (PlayerInputLock.Allows && Input.GetKeyDown(rotateKey))
        {
            quarterTurns = (quarterTurns + 1) & 3;
        }

        pending.transform.rotation = Quaternion.Euler(0f, 0f, quarterTurns * 90f);

        spotValid = IsSpotValid(spot);
        pending.SetGhost(true, spotValid ? validGhostColor : invalidGhostColor);

        UpdateHint();


        // ====================== LOS BOTONES DEL CELULAR ======================
        //
        // Las MISMAS acciones que las teclas de abajo. La barra las dibuja
        // solo en modo celular, y el que no gira no ofrece girar (ver
        // `PlacementControls`).
        PlacementControls.Offer(Confirm, RotateOneQuarter, Cancel, spotValid);

        if (PlayerInputLock.Allows && Input.GetKeyDown(cancelKey))
        {
            Cancel();
            return;
        }

        if (PlayerInputLock.Allows && Input.GetKeyDown(confirmKey) && spotValid) Confirm();
    }

    /// <summary>La celda de enfrente, por donde está mirando el jugador —
    /// cardinal y a exactamente una celda, calculado desde el CENTRO de la celda
    /// del jugador y no desde su posición exacta.
    ///
    /// Mismo cálculo y mismo orden que `SpikeTrapPlacer`, incluido el detalle
    /// que ahí costó encontrar: encajar a la grilla DESPUÉS de sumar la
    /// dirección hacía que el mismo movimiento terminara en columnas distintas
    /// según en qué pedacito de su propia celda estuviera parado el
    /// jugador.</summary>
    private Vector2 SpotInFrontOfPlayer()
    {
        Vector2 facing = playerController != null ? playerController.FacingDirection : Vector2.zero;
        if (facing == Vector2.zero) facing = Vector2.down;

        Vector2 cardinal = Mathf.Abs(facing.y) >= Mathf.Abs(facing.x)
            ? new Vector2(0f, Mathf.Sign(facing.y))
            : new Vector2(Mathf.Sign(facing.x), 0f);

        Vector2 playerCell = GridPathfinder.SnapToCellCenter(transform.position, obstacleTilemaps);

        return GridPathfinder.SnapToCellCenter(playerCell + cardinal * placementDistance, obstacleTilemaps);
    }

    /// <summary>Celda caminable y sin otra trampa encima — mismas dos preguntas
    /// que el colocador de pinchos, y por el mismo motivo: lo primero ya cubre
    /// paredes, huecos, cofres y barricadas, y lo segundo hace falta aparte
    /// porque para el pathfinding una trampa es "caminable pero cara", no
    /// bloqueada.</summary>
    private bool IsSpotValid(Vector2 point)
    {
        if (!GridPathfinder.IsWalkableWorld(point, obstacleTilemaps)) return false;
        if (GridPathfinder.IsHazardousWorld(point, obstacleTilemaps)) return false;

        // ====================== EL PASILLO DE SALIDA SIEMPRE LIBRE ======================
        //
        // Ahora que el cañón es SÓLIDO (ver `MeteorCannon.Create`), uno puesto
        // delante de la puerta del nivel la tapa — y como además se puede
        // comprar sin haber abierto los candados, el jugador podría encerrarse
        // a sí mismo fuera de la salida sin forma de deshacerlo salvo
        // reiniciar.
        //
        // No es un caso raro: la puerta está al final de un pasillo, que es
        // justo donde uno quiere poner un cañón.
        if (TooCloseToExit(point)) return false;

        // Y SIN OTRA TRAMPA DESPLEGABLE YA PUESTA AHÍ. Dos cañones en la misma
        // celda se dibujarían uno encima del otro y el panel de proximidad no
        // podría decidir a cuál se refiere.
        DeployableTrap[] traps = Object.FindObjectsOfType<DeployableTrap>();
        for (int i = 0; i < traps.Length; i++)
        {
            if (traps[i] == pending) continue;
            if (Vector2.Distance(traps[i].transform.position, point) < 0.5f) return false;
        }

        return true;
    }

    /// <summary>Cuántas celdas alrededor de la puerta de salida quedan
    /// vetadas.
    ///
    /// DOS Y NO UNA. Con una sola se podía tapar la celda de enfrente, que es
    /// por donde hay que pasar: el cañón no estaría SOBRE la puerta pero el
    /// pasillo quedaría cerrado igual. Dos deja el embudo despejado sin
    /// comerse media sala.</summary>
    private const float ExitClearance = 2f;

    private LevelExitDoor exitDoor;

    private bool TooCloseToExit(Vector2 point)
    {
        if (exitDoor == null) exitDoor = Object.FindObjectOfType<LevelExitDoor>();
        if (exitDoor == null) return false;

        return Vector2.Distance(point, exitDoor.transform.position) <= ExitClearance;
    }

    /// <summary>El cartel de abajo, que dice los controles y hacia dónde está
    /// apuntando.
    ///
    /// DICE LA DIRECCIÓN EN PALABRAS y no solo con el dibujo. El dibujo del
    /// cañón ya apunta, pero "arriba" escrito saca cualquier duda en el momento
    /// exacto en que el jugador está decidiendo, que es cuando importa. Y en
    /// rojo dice por qué no se puede: un rechazo sin explicación se lee como un
    /// bug.</summary>
    private void UpdateHint()
    {
        if (hint == null)
        {
            hint = ScreenBannerFactory.BuildForLivePlay("AvisoDeTrampa", new Vector2(0f, -120f),
                ScreenBannerFactory.StoryHeadlineFontSize, ScreenBannerFactory.StorySubtitleFontSize);

            if (hint == null) return;
        }

        if (spotValid)
        {
            hint.Headline.text = "APUNTA HACIA " + DirectionName().ToUpperInvariant();
            hint.Subtitle.text = "Clic: colocar · R: girar · Esc: cancelar";
        }
        else
        {
            hint.Headline.text = "AQUÍ NO";

            // El motivo correcto, no uno genérico: "hace falta piso libre"
            // delante de una puerta despejada se lee como que el juego está
            // roto.
            hint.Subtitle.text = TooCloseToExit(SpotInFrontOfPlayer())
                ? "El pasillo de salida tiene que quedar libre"
                : "Hace falta piso libre, sin huecos ni otra trampa";
        }

        hint.Root.SetActive(true);
    }

    private string DirectionName()
    {
        switch (quarterTurns)
        {
            case 1: return "la izquierda";
            case 2: return "abajo";
            case 3: return "la derecha";
            default: return "arriba";
        }
    }

    /// <summary>Un cuarto de vuelta, lo mismo que la tecla de girar. Existe
    /// como metodo para que el boton del celular pueda pedir exactamente eso
    /// en vez de tener la cuenta escrita dos veces.</summary>
    private void RotateOneQuarter()
    {
        quarterTurns = (quarterTurns + 1) & 3;
    }

    private void Confirm()
    {
        if (pending != null) pending.SetGhost(false, Color.white);

        Finish();
    }

    private void Cancel()
    {
        if (repositioning)
        {
            // Vuelve a su sitio tal cual estaba. La munición nunca se tocó.
            if (pending != null)
            {
                Vector3 back = pending.transform.position;
                back.x = returnPosition.x;
                back.y = returnPosition.y;
                pending.transform.position = back;
                pending.transform.rotation = returnRotation;
                pending.SetGhost(false, Color.white);
            }
        }
        else
        {
            if (pending != null) Destroy(pending.gameObject);
            if (refundIfCancelled > 0) Currency.Add(refundIfCancelled);
        }

        Finish();
    }

    /// <summary>Llamado cuando el jugador muere colocando: se confirma donde
    /// murió, o en la celda válida más cercana.
    ///
    /// Mismo criterio y mismo motivo que `SpikeTrapPlacer.ForceConfirmOnDeath`:
    /// dejar el fantasma huérfano trabaría `IsPlacing` en true para siempre, y
    /// con él el ataque del jugador, incluso después de reaparecer.</summary>
    public void ForceConfirmOnDeath()
    {
        if (pending == null) return;

        // El mismo camino que el golpe: una sola forma de resolver una
        // colocación a medias, y no dos parecidas que se puedan desfasar.
        ForceConfirmHere();
    }

    private void Finish()
    {
        pending = null;
        repositioning = false;
        refundIfCancelled = 0;

        if (hint != null) hint.Root.SetActive(false);
    }
}
