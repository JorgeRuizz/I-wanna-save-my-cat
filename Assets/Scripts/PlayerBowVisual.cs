using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El arma de apuntado del mago: arco con cuerda dinámica o ballesta rígida,
/// más la flecha acomodada. Reemplaza a la barra de progreso que rellenaba la
/// curva del apuntado.
///
/// ====================== LA CUERDA ES EL MEDIDOR ======================
///
/// Y esa es toda la idea. La carga iba de 0 a 1 rellenando de color un arco
/// dibujado (`PlayerAttack.UpdateArcFillColor`), o sea una barra de progreso
/// con forma curva: correcta y muda. Ahora ese mismo 0 a 1 es cuánto se tira
/// la cuerda hacia atrás, que es lo que un arco hace y lo que el jugador ya
/// sabe leer sin que nadie se lo explique.
///
/// LOS NÚMEROS DE LA CARGA NO SE TOCARON. Este componente solo DIBUJA el valor
/// que `PlayerAttack` ya calculaba; el daño, el alcance y el tiempo de carga
/// son exactamente los de antes.
///
/// ====================== TRES PIEZAS Y UN SOLO ÁNGULO ======================
///
/// El arma y la flecha cuelgan del mismo objeto, y ese objeto es el que rota.
/// En el arco la cuerda también comparte ese espacio; en la ballesta la cuerda
/// rígida ya está dibujada en el sprite.
/// </summary>
public class PlayerBowVisual : MonoBehaviour
{
    /// <summary>Cuánto se tira la cuerda a carga completa, en unidades de
    /// mundo. Medido contra el dibujo: el arco mide 1 unidad y su pala se
    /// adelanta 0.22, así que 0.26 de tirón se ve claramente y no saca la
    /// flecha del arco.</summary>
    private const float MaxPull = 0.26f;

    /// <summary>Dónde están las puntas de la pala, medidas desde el centro del
    /// sprite. Salen del dibujo (`BowSpriteFactory`: la pala va de -12 a +12
    /// píxeles sobre 32, o sea ±0.375 de unidad).</summary>
    private const float TipSpan = 0.375f;

    /// <summary>Dónde están las puntas en el eje de tiro, o sea dónde se ata
    /// la cuerda.
    ///
    /// NEGATIVO, Y ESO ES LO QUE COSTÓ VER. El sprite tiene las puntas en el
    /// píxel 8 de 32 y la panza en el 15: la madera se comba HACIA EL BLANCO y
    /// la cuerda queda del lado del arquero, que es como se sostiene un arco.
    /// Mi primera versión ató la cuerda en x=0 —el centro del sprite— y el
    /// dibujo salía con la cuerda cruzando la empuñadura por el medio, como si
    /// el arco estuviera partido. (8 - 16) / 32 = -0.25.</summary>
    private const float StringX = -0.25f;

    /// <summary>Lo que tarda la cuerda en volver al soltar. Corto: un arco que
    /// vuelve despacio se lee como goma, no como madera.</summary>
    private const float SnapSeconds = 0.09f;

    /// <summary>Con 0.5 el sector superior empieza a 30 grados sobre el
    /// horizonte; entre 30 y 150 grados el arma queda detrás del cuerpo.</summary>
    // AQUI VIVIA `UpwardAimDepthThreshold`: a partir de cuanto hacia arriba se
    // consideraba que el arco tenia que pasar "detras". Se fue junto con esa
    // regla — ver el comentario largo en `UpdateAim`.

    private static readonly Color StringColor = new Color(0.92f, 0.90f, 0.84f);

    // ====================== EL ARCO ES DE MADERA, Y VUELVE A SERLO ======================
    //
    // En el lote 9 se pidió al revés: "el arco negro con efecto de maldición
    // me gusta para usarlo siempre". Se hizo —se le puso de tinte el factor de
    // `ShadowForm`, la maldición que vuelve silueta al jugador— y se revirtió
    // a pedido: "ya no me gustó, hay que dejarlo de tipo madera como estaba
    // antes".
    //
    // Así que el arco no lleva tinte: su sprite ya es de madera
    // (`BowSpriteFactory`) y se dibuja tal cual. NO se le pone `Color.white`
    // explícito ni nada: un `SpriteRenderer` nace en blanco, y escribirlo
    // sería afirmar que a este color lo maneja alguien — y no lo maneja nadie,
    // que es justamente lo que lo deja volver solo.
    //
    // ====================== Y LO QUE SE OSCURECE, SE DESOSCURECE ======================
    //
    // La otra mitad del pedido: "cuidar de que no se mantenga el color negro
    // cuando está maldito, que al recuperar los niveles de tensión o perder la
    // maldición que vuelva a ser color madera, que antes un bug dejaba al arco
    // siempre oscuro".
    //
    // Con la maldición encima el arco SÍ se oscurece, y tiene que hacerlo: es
    // parte del cuerpo del mago y `ShadowForm` oscurece todo lo que cuelga de
    // él. Lo que estaba mal era la vuelta, y el defecto no vivía acá sino en
    // `ShadowForm` — ahí está explicado con nombre y apellido.

    private SpriteRenderer bow;
    private SpriteRenderer arrow;
    private LineRenderer bowString;
    private Text emptyAmmoWarning;
    private RectTransform emptyAmmoWarningRect;
    private RectTransform uiCanvasRect;
    private Canvas uiCanvas;
    private int defaultSortingOrder;

    /// <summary>Cuanto tiene que apuntar hacia arriba para que el arco pase
    /// DETRAS del mago. Ver el comentario en el calculo del orden.</summary>
    private const float UpwardAimThreshold = 0.35f;

    private float snapTimer;

    /// <summary>Centro mundial de la flecha acomodada. El proyectil usa este
    /// punto para reemplazarla sin saltar de altura ni de posición al disparar.</summary>
    public Vector3 NockedArrowCenter => arrow != null ? arrow.bounds.center : transform.position;

    public static PlayerBowVisual Create(Transform owner, int sortingOrder, Sprite nockedArrowSprite)
    {
        GameObject obj = new GameObject("ArcoDelMago");
        obj.transform.SetParent(owner, false);

        PlayerBowVisual visual = obj.AddComponent<PlayerBowVisual>();
        visual.Build(sortingOrder, nockedArrowSprite);

        return visual;
    }

    private void Build(int sortingOrder, Sprite nockedArrowSprite)
    {
        defaultSortingOrder = sortingOrder;

        GameObject bowObj = new GameObject("Madera");
        bowObj.transform.SetParent(transform, false);

        bow = bowObj.AddComponent<SpriteRenderer>();
        bow.sprite = BowSpriteFactory.Bow;
        bow.sortingOrder = sortingOrder;

        GameObject arrowObj = new GameObject("FlechaAcomodada");
        arrowObj.transform.SetParent(transform, false);

        arrow = arrowObj.AddComponent<SpriteRenderer>();
        arrow.sprite = nockedArrowSprite != null ? nockedArrowSprite : BowSpriteFactory.NockedArrow;
        arrow.sortingOrder = sortingOrder + 1;

        GameObject stringObj = new GameObject("Cuerda");
        stringObj.transform.SetParent(transform, false);

        bowString = stringObj.AddComponent<LineRenderer>();
        bowString.useWorldSpace = false;
        bowString.positionCount = 3;
        bowString.widthMultiplier = 0.035f;
        bowString.numCapVertices = 0;

        // Sprites/Default: el material estándar necesita luces y acá no hay.
        bowString.material = new Material(Shader.Find("Sprites/Default"));
        bowString.startColor = StringColor;
        bowString.endColor = StringColor;
        bowString.sortingOrder = sortingOrder + 1;

        // El aviso usa el mismo componente UI y la misma fuente que los
        // menús. TextMesh renderizaba esta fuente con glifos deformados.
        GameObject canvasObject = GameObject.Find("Canvas");
        uiCanvas = canvasObject != null ? canvasObject.GetComponent<Canvas>() : null;
        if (uiCanvas != null)
        {
            uiCanvasRect = uiCanvas.GetComponent<RectTransform>();

            GameObject warningObject = new GameObject("AvisoSinFlechas", typeof(RectTransform));
            warningObject.transform.SetParent(uiCanvas.transform, false);
            warningObject.transform.SetAsLastSibling();

            emptyAmmoWarningRect = warningObject.GetComponent<RectTransform>();
            emptyAmmoWarningRect.anchorMin = new Vector2(0.5f, 0.5f);
            emptyAmmoWarningRect.anchorMax = new Vector2(0.5f, 0.5f);
            emptyAmmoWarningRect.pivot = new Vector2(0.5f, 0.5f);
            emptyAmmoWarningRect.sizeDelta = new Vector2(110f, 24f);

            emptyAmmoWarning = warningObject.AddComponent<Text>();
            emptyAmmoWarning.text = "! 0 flechas";
            emptyAmmoWarning.font = UiFont.Pixel;
            emptyAmmoWarning.fontSize = 13;
            emptyAmmoWarning.fontStyle = FontStyle.Normal;
            emptyAmmoWarning.alignment = TextAnchor.MiddleCenter;
            emptyAmmoWarning.horizontalOverflow = HorizontalWrapMode.Overflow;
            emptyAmmoWarning.verticalOverflow = VerticalWrapMode.Overflow;
            emptyAmmoWarning.color = new Color(1f, 0.18f, 0.16f, 1f);
            emptyAmmoWarning.raycastTarget = false;
        }

        Hide();
    }

    public void Hide()
    {
        if (bow != null) bow.enabled = false;
        if (arrow != null) arrow.enabled = false;
        if (bowString != null) bowString.enabled = false;
        if (emptyAmmoWarning != null) emptyAmmoWarning.gameObject.SetActive(false);
    }

    /// <summary>Pone el arma apuntando y, para el arco normal, tira de la
    /// cuerda según la carga.
    /// `arrowTint` es el color del tipo de flecha que el jugador tiene
    /// puesto — así se ve QUÉ va a salir antes de que salga.</summary>
    public void UpdateAim(Vector2 aim, float chargeT, Color arrowTint, float visualScale,
        float distance, float centerHeight, bool hasAmmo, bool showNockedArrow,
        bool showEmptyAmmoWarning, bool useCrossbow, Sprite nockedArrowSprite, float nockedArrowScale)
    {
        if (bow == null) return;

        if (aim.sqrMagnitude < 0.0001f) aim = Vector2.right;
        aim = aim.normalized;

        if (nockedArrowSprite != null && arrow.sprite != nockedArrowSprite)
        {
            arrow.sprite = nockedArrowSprite;
        }
        arrow.transform.localScale = Vector3.one * Mathf.Max(0.01f, nockedArrowScale);

        Sprite weaponSprite = useCrossbow ? CrossbowSpriteFactory.Crossbow : BowSpriteFactory.Bow;
        if (bow.sprite != weaponSprite) bow.sprite = weaponSprite;

        bow.enabled = true;
        arrow.enabled = hasAmmo && showNockedArrow;
        bowString.enabled = !useCrossbow;

        // UN SOLO ÁNGULO PARA LAS TRES PIEZAS: se rota el padre.
        float angle = Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg;

        // ====================== EL ARMA VA SIEMPRE POR ENCIMA DE LOS CUERPOS ======================
        //
        // Antes, al apuntar hacia arriba, el arco bajaba a
        // `GroundDepth.GroundOrder - 1` (3) para no taparle la cabeza al
        // jugador. El problema es QUÉ MÁS vive en esa frontera: el 4 es la
        // banda del suelo ENTERA — el jugador, sí, pero también todos los
        // enemigos y los muebles (ver `GroundDepth`). Bajando a 3 el arco no
        // se escondía detrás del mago: se escondía detrás de cualquier goblin
        // de la sala, y eso es justo lo que no cuadra — el arma que estás
        // usando desaparece detrás de aquello a lo que le estás apuntando.
        //
        // No existe un número que sea "detrás del jugador y delante de los
        // enemigos": los dos comparten el 4 y los desempata la Y. Entre tapar
        // media cabeza propia y perder el arma detrás de un enemigo, gana lo
        // primero — el arco es la lectura de lo que estás por disparar y
        // nunca puede quedar oculto.
        //
        // Por eso el arma conserva SU banda (13/14, bien por encima del 4) en
        // todas las direcciones, apunte a donde apunte.
        // ====================== SALVO APUNTANDO HACIA ARRIBA ======================
        //
        // Ahi la regla de arriba se da vuelta, y por perspectiva: con el mago
        // mirando al fondo, el arco esta del OTRO lado de su cuerpo. Dibujado
        // entero sobre el pelo se ve pegado encima en vez de sostenido; lo
        // correcto es que la cabeza le tape un pedazo.
        //
        // Hacia abajo y a los costados sigue todo igual — ahi el arco si esta
        // mas cerca de la camara que el.
        //
        // El umbral no es cero a proposito: justo en la horizontal el brazo
        // esta al costado y da lo mismo, y comparar contra cero haria que el
        // arco cambiara de capa con cada temblor del raton.
        int bowOrder = aim.normalized.y > UpwardAimThreshold
            ? GroundDepth.GroundOrder - 1
            : defaultSortingOrder;
        if (bow.sortingOrder != bowOrder) bow.sortingOrder = bowOrder;

        // La flecha y la cuerda, una capa delante de la madera, para que se
        // sigan leyendo en la mano.
        int heldPartsOrder = bowOrder + 1;
        if (arrow.sortingOrder != heldPartsOrder) arrow.sortingOrder = heldPartsOrder;
        if (bowString.sortingOrder != heldPartsOrder) bowString.sortingOrder = heldPartsOrder;

        transform.localPosition = new Vector3(0f, centerHeight, 0f) + (Vector3)(aim * distance);
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        transform.localScale = Vector3.one * Mathf.Clamp(visualScale, 0.35f, 1f);

        PositionEmptyAmmoWarning(showEmptyAmmoWarning);

        // Mientras vuelve de un disparo, la cuerda manda sobre la carga: el
        // chasquido se tiene que ver aunque el jugador ya esté cargando otra.
        // Un intento sin flechas deja la cuerda quieta. Si acabamos de disparar
        // la última, el chasquido visual todavía puede terminar normalmente.
        float pull = hasAmmo ? chargeT : 0f;

        if (showEmptyAmmoWarning)
        {
            snapTimer = 0f;
        }
        else if (snapTimer > 0f)
        {
            snapTimer -= Time.deltaTime;

            // De donde estaba a cero, rápido.
            pull = Mathf.Max(pull, snapTimer / SnapSeconds) * (snapTimer / SnapSeconds);
        }

        pull = Mathf.Clamp01(pull);

        // En el espacio local del arco, +X es hacia donde apunta. La cuerda se
        // tira hacia -X.
        float nockX = StringX - pull * MaxPull;

        bowString.SetPosition(0, new Vector3(StringX, TipSpan, 0f));
        bowString.SetPosition(1, new Vector3(nockX, 0f, 0f));
        bowString.SetPosition(2, new Vector3(StringX, -TipSpan, 0f));

        // Los proyectiles tienen el pivote en el centro, mientras que la
        // cuerda sostiene la flecha por la cola. Desplaza el centro del sprite
        // para que su cola quede exactamente en el nock.
        // `Sprite.pivot` ya viene en píxeles; dividir entre PPU lo convierte
        // a unidades locales. Multiplicarlo por `rect.width` lo alejaba del arco.
        float tailToPivot = arrow.sprite != null && arrow.sprite.pixelsPerUnit > 0f
            ? arrow.sprite.pivot.x / arrow.sprite.pixelsPerUnit * arrow.transform.localScale.x
            : 0f;
        arrow.transform.localPosition = new Vector3(nockX + tailToPivot, 0f, 0f);
        arrow.transform.localRotation = Quaternion.identity;
        arrow.color = arrowTint;

        if (useCrossbow)
        {
            // La ballesta tiene cuerpo rígido; su cuerda y sus brazos forman
            // parte del sprite y no se deforman con el indicador de recarga.
            bow.transform.localScale = Vector3.one;
        }
        else
        {
            // LA MADERA SE ABRE UN POCO AL TENSAR. Un arco cuya pala no cede
            // se ve rígido; estirarlo en el eje perpendicular al tiro es el
            // gesto que vende que está aguantando fuerza.
            float flex = 1f + pull * 0.12f;
            bow.transform.localScale = new Vector3(1f - pull * 0.08f, flex, 1f);
        }
    }

    /// <summary>La cuerda chasquea hacia adelante. La llama quien dispara.</summary>
    public void Release()
    {
        snapTimer = SnapSeconds;
    }

    public void SetNockedArrowVisible(bool visible)
    {
        if (arrow != null) arrow.enabled = visible;
    }

    private void PositionEmptyAmmoWarning(bool visible)
    {
        if (emptyAmmoWarning == null || emptyAmmoWarningRect == null || uiCanvasRect == null) return;
        if (!visible)
        {
            emptyAmmoWarning.gameObject.SetActive(false);
            return;
        }

        Camera worldCamera = Camera.main != null ? Camera.main : uiCanvas.worldCamera;
        if (worldCamera == null)
        {
            emptyAmmoWarning.gameObject.SetActive(false);
            return;
        }

        Vector3 screenPosition = worldCamera.WorldToScreenPoint(transform.position + Vector3.up * 0.42f);
        if (screenPosition.z <= 0f)
        {
            emptyAmmoWarning.gameObject.SetActive(false);
            return;
        }

        Camera uiCamera = uiCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : uiCanvas.worldCamera;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
            uiCanvasRect, screenPosition, uiCamera, out Vector2 canvasPosition))
        {
            emptyAmmoWarningRect.anchoredPosition = canvasPosition;
            emptyAmmoWarning.gameObject.SetActive(true);
        }
        else
        {
            emptyAmmoWarning.gameObject.SetActive(false);
        }
    }
}
