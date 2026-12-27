using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// El repartidor de alturas de los avisos: quién se pone dónde cuando hay más
/// de uno en pantalla.
///
/// ====================== EL PROBLEMA ======================
///
/// Cada ventana de aviso de este juego nace con una altura fija escrita en su
/// propio archivo. Mientras sale una sola, funciona. Pero dos avisos
/// disparados en el mismo momento —abrir un cofre que suelta una habilidad
/// mientras se rompe un espejo, por ejemplo— nacen los dos a la MISMA altura
/// y quedan uno encima del otro: se pierde la mitad de la información y lo
/// que se ve es un borrón de dos textos superpuestos.
///
/// ====================== LA SOLUCIÓN: CARRILES ======================
///
/// En vez de que cada ventana elija su altura, PIDE un carril. El carril 0 es
/// la altura de siempre; el 1 queda debajo, el 2 más abajo, y así. Al
/// liberarse un carril de arriba, los de abajo SUBEN para ocupar el hueco, así
/// que la pila siempre está compacta y no quedan agujeros raros a media
/// pantalla.
///
/// TRES COSAS QUE HACEN QUE ESTO FUNCIONE Y NO SEA OTRO SISTEMA MÁS:
///
/// - **No obliga a nadie.** Una ventana que nunca pide carril sigue
///   funcionando exactamente igual que antes. Se adopta de a una.
/// - **La altura base la pone quien pide.** Este archivo no sabe dónde va
///   cada aviso; solo sabe cuánto hay que correr el segundo, el tercero. Así
///   sirve igual para los avisos de arriba y para los de abajo.
/// - **El movimiento es suave.** Cuando un aviso sube porque se fue el de
///   arriba, se desliza en vez de saltar: un salto se lee como un error de
///   dibujo, un deslizamiento se lee como una lista que se acomoda.
///
/// SI SE LLENA, EL MÁS VIEJO SE APRETUJA. Con más avisos que carriles, los
/// últimos comparten el de más abajo — es peor que tener carril propio, pero
/// sigue siendo mejor que el borrón: los primeros, que son los que el jugador
/// ya empezó a leer, conservan su lugar.
/// </summary>
public static class BannerStack
{
    /// <summary>Cuánto baja cada carril respecto del anterior, en píxeles de
    /// UI. Un poco más que el alto de un panel chico, para que entre los dos
    /// quede aire y no parezcan un solo bloque.</summary>
    private const float LaneHeight = 86f;

    /// <summary>Cuántos carriles antes de empezar a apretujar.</summary>
    private const int MaxLanes = 4;

    /// <summary>Qué tan rápido se desliza al cambiar de carril.</summary>
    private const float SlideSpeed = 900f;

    /// <summary>Los que están ocupando carril, en orden de llegada. El índice
    /// en esta lista ES el carril.</summary>
    private static readonly List<Object> occupants = new List<Object>();

    /// <summary>Cuanto bajan TODOS los avisos, ademas de su carril.
    ///
    /// ====================== EL HUD DEL ESPEJO ROTO OCUPA ARRIBA ======================
    ///
    /// Cuando se rompe un espejo aparece su barra de botones pegada al borde
    /// de arriba y al centro (ver `MirrorRepairHud`), que es exactamente
    /// donde salen los avisos. Se empalmaban.
    ///
    /// No alcanzaba con que el espejo pidiera carril: un carril baja 86
    /// pixeles de golpe y su barra mide 30 — los avisos se irian demasiado
    /// abajo y, peor, el espejo le sacaria el carril 0 a avisos que si lo
    /// necesitan. Lo que hace falta es correr el PISO de todos, no meter uno
    /// mas en la fila.
    ///
    /// Lo escribe el propio HUD del espejo mientras vive, y lo devuelve a
    /// cero al irse.</summary>
    public static float ExtraDrop
    {
        get { return Mathf.Max(mirrorDrop, PulseDropHere); }
        set { mirrorDrop = value; }
    }

    // ====================== LA FRANJA DEL PULSO VIAJA EN PIXELES ======================
    //
    // Y tiene que viajar asi porque el pulso y las alertas NO VIVEN EN EL
    // MISMO CANVAS, y los dos Canvas no escalan igual:
    //
    //   - el Canvas del juego: referencia 800x600, ajustando por ANCHO
    //   - el del pulso (`TopmostCanvas`): referencia 960x540, ajustando mitad
    //     y mitad
    //
    // En 1920x1080 eso es 2.4 pixeles por unidad contra 2.0: la misma "83" no
    // mide lo mismo de un lado que del otro, y segun la proporcion de la
    // pantalla la diferencia cambia de signo. Una reserva que a veces sobra y
    // a veces falta es peor que ninguna, porque nadie puede confiar en ella.
    //
    // En pixeles los dos hablan el mismo idioma: el pulso publica lo que ocupa
    // en pantalla y cada lector lo pasa a SUS unidades dividiendo por la
    // escala de su propio Canvas.
    private static float pulseDropPixels;
    private static Canvas gameCanvas;

    /// <summary>Lo que el pulso del Centro ocupa arriba, EN PIXELES de
    /// pantalla, con su animacion incluida. Lo escribe `EarthPulseMini`
    /// mientras existe, y lo pone en cero al irse.</summary>
    public static float PulseDropPixels
    {
        get { return pulseDropPixels; }
        set { pulseDropPixels = Mathf.Max(0f, value); }
    }

    // ====================== Y LA FRANJA NO ES TODO EL ANCHO ======================
    //
    // Reporte: "las cards de bendiciones quedan encimadas a la hoja de
    // objetivos".
    //
    // La causa era esta franja. La carta pide carril, y `OffsetForLane` le
    // suma `ExtraDrop` a todo el que tenga uno — asi que la carta bajo los
    // ciento sesenta y pico del pulso y aterrizo sobre la hoja de objetivos.
    //
    // Pero la carta cuelga arriba a la DERECHA y el pulso vive arriba al
    // CENTRO, midiendo ciento veinte de ancho: no se tocan ni de lejos. Era
    // exactamente el error contra el que avisa `TopAlertMargin` —"sumarselo a
    // todos moveria carteles que no molestaban"— cometido en el otro lado.
    //
    // La franja del espejo SI es de todo el ancho (su tablero de reparacion
    // cruza la pantalla entera), por eso esa se le sigue sumando a todos. La
    // del pulso solo le toca a quien le cae debajo.
    private static float pulseWidthPixels;

    /// <summary>Lo ANCHO que es el pulso, en pixeles, con su crecimiento
    /// incluido. Lo escribe `EarthPulseMini` junto con la franja.</summary>
    public static float PulseWidthPixels
    {
        get { return pulseWidthPixels; }
        set { pulseWidthPixels = Mathf.Max(0f, value); }
    }

    /// <summary>Si este cartel cae debajo del pulso. En la duda contesta que
    /// si: tapar el pulso es peor que dejar un hueco.</summary>
    private static bool UnderPulse(RectTransform rect)
    {
        if (pulseDropPixels <= 0f) return false;
        if (rect == null) return true;

        Canvas canvas = rect.GetComponentInParent<Canvas>();
        RectTransform canvasRect = canvas != null
            ? canvas.rootCanvas.transform as RectTransform
            : null;

        if (canvasRect == null) return true;

        float scale = canvas.rootCanvas.scaleFactor;
        if (scale <= 0.01f) scale = 1f;

        // El medio ancho del pulso en las unidades de ESTE Canvas. Con algo de
        // aire: dos cosas que se rozan por un pixel se leen encimadas igual.
        float half = pulseWidthPixels * 0.5f / scale + 8f;

        Bounds box = RectTransformUtility.CalculateRelativeRectTransformBounds(canvasRect, rect);

        return box.max.x > -half && box.min.x < half;
    }

    /// <summary>La misma franja, ya en las unidades del Canvas del juego —que
    /// es donde viven las alertas que la respetan.</summary>
    private static float PulseDropHere
    {
        get
        {
            if (pulseDropPixels <= 0f) return 0f;

            if (gameCanvas == null)
            {
                GameObject obj = GameObject.Find("Canvas");
                if (obj != null) gameCanvas = obj.GetComponent<Canvas>();
            }

            float scale = gameCanvas != null ? gameCanvas.scaleFactor : 1f;

            return scale > 0.01f ? pulseDropPixels / scale : pulseDropPixels;
        }
    }

    // ====================== DOS COSAS RESERVAN ARRIBA, NO UNA ======================
    //
    // `ExtraDrop` era un campo con dueño único: el HUD del espejo roto lo
    // escribía al nacer y lo ponía en cero al irse. Ahora el pulso del Centro
    // vive arriba al centro y también necesita su franja, y dos escritores
    // sobre el mismo campo se pisarían: el que escribiera último ganaría, y
    // cuando el espejo se reparara pondría CERO encima de la reserva del pulso
    // —que sigue ahí— y las alertas le caerían arriba.
    //
    // Cada uno tiene el suyo y lo que se lee es el MAYOR. No se suman a
    // propósito: están en el mismo lugar de la pantalla, uno al lado del otro,
    // así que bajar por los dos dejaría el doble de hueco vacío.
    //
    // `ExtraDrop` se conserva como propiedad para no tocar a sus tres lectores,
    // y su `set` sigue siendo el del espejo — que es el único que lo escribía.
    //
    // El del pulso NO es un campo más al lado de este: viaja en píxeles y se
    // convierte al leerse, porque los dos no viven en el mismo Canvas. Ver
    // `PulseDropPixels` arriba. Quedó uno solo a propósito — tener a la vez un
    // `PulseDrop` en unidades y un `PulseDropPixels` invitaba a escribir el
    // equivocado, y el error habría sido mudo: la reserva simplemente no
    // aparecería.
    private static float mirrorDrop;

    /// <summary>Pide carril. Devuelve cuánto hay que BAJAR respecto de la
    /// altura de siempre (0 para el primero).
    ///
    /// El `owner` puede ser cualquier objeto — el componente que muestra el
    /// aviso alcanza. Pedir dos veces sin soltar no suma carriles: devuelve el
    /// que ya tenía.</summary>
    public static float Claim(Object owner)
    {
        if (owner == null) return 0f;

        Compact();

        int existing = occupants.IndexOf(owner);
        if (existing >= 0) return OffsetForLane(existing);

        occupants.Add(owner);
        return OffsetForLane(occupants.Count - 1);
    }

    /// <summary>Si ahora mismo hay algún cartel ocupando la franja de
    /// arriba.
    ///
    /// Lo pregunta lo que VIVE ahí de forma permanente y tiene que hacerse a
    /// un lado — hoy, la miniatura de la radio (ver `WalkieTalkieMini`). Los
    /// carteles se acomodan entre ellos pidiendo carril; algo que está
    /// siempre no quiere un carril, quiere desaparecer mientras dure el
    /// aviso.</summary>
    public static bool AnyLive
    {
        get
        {
            Compact();
            return occupants.Count > 0;
        }
    }

    /// <summary>Suelta el carril. Los de abajo suben solos.</summary>
    public static void Release(Object owner)
    {
        if (owner == null) return;

        occupants.Remove(owner);
        Compact();
    }

    /// <summary>Acerca un panel a su altura de carril, suave. Se llama cada
    /// cuadro mientras el aviso está en pantalla.
    ///
    /// SE MUEVE SOLO EN Y: la X la decide el dueño (hay avisos centrados y
    /// avisos pegados a un costado), y pisarla sería meterse donde no
    /// corresponde.</summary>
    public static void Slide(Object owner, RectTransform rect, Vector2 basePosition)
    {
        if (owner == null || rect == null) return;

        // Se anota que ESTE cartel lo maneja la fila, para que
        // `TopAlertMargin` no le escriba la posicion tambien. Ver `Manages`.
        managedRects.Add(rect);

        // El carril de este cartel, contando la franja del pulso SOLO si le
        // cae debajo. Es el unico punto donde se sabe de que cartel se habla:
        // `Claim` devuelve un numero y se olvida.
        int lane = occupants.IndexOf(owner);
        float target = basePosition.y - (lane < 0 ? 0f : OffsetForLane(lane, rect));
        Vector2 at = rect.anchoredPosition;

        // Con tiempo SIN escalar: la mitad de los avisos de este juego salen
        // con el tiempo detenido (la Tienda pausa), y con tiempo normal se
        // quedarían congelados a medio camino.
        float y = Mathf.MoveTowards(at.y, target, SlideSpeed * Time.unscaledDeltaTime);

        rect.anchoredPosition = new Vector2(basePosition.x, y);
    }

    /// <summary>Los carteles cuya posicion maneja esta fila.</summary>
    private static readonly HashSet<RectTransform> managedRects =
        new HashSet<RectTransform>();

    /// <summary>Si la fila le escribe la posicion a ese cartel.
    ///
    /// ====================== PARA QUE DOS COSAS NO PELEEN ======================
    ///
    /// El margen de arriba del espejo roto lo aplican dos cosas distintas:
    /// esta fila se lo suma a su carril (`OffsetForLane`), y `TopAlertMargin`
    /// lo usa de techo para todos los demas carteles. Si las dos le
    /// escribieran al mismo cartel, bajaria el doble y encima temblaria,
    /// porque las dos escriben el mismo campo cada cuadro.
    ///
    /// LA MARCA NO SE BORRA, y es a proposito: un cartel que pidio carril
    /// alguna vez lo maneja esta fila SIEMPRE —son dos en todo el juego, el
    /// de habilidad desbloqueada y la carta de maldicion— asi que caducarla
    /// solo abriria una ventana de un cuadro donde los dos le escriben.
    /// Mientras el cartel esta escondido no hay nada que pelear: su
    /// `LateUpdate` no corre.</summary>
    public static bool Manages(RectTransform rect)
    {
        return rect != null && managedRects.Contains(rect);
    }

    private static float OffsetForLane(int lane)
    {
        // Pasado el último carril, todos comparten el de más abajo. Ver el
        // comentario de la clase: apretujar es feo, perder información es
        // peor.
        //
        // `ExtraDrop` se suma a TODOS por igual: no es un carril, es el piso
        // corrido. Ver su comentario.
        return ExtraDrop + Mathf.Min(lane, MaxLanes - 1) * LaneHeight;
    }

    /// <summary>El mismo carril, pero sabiendo si el cartel cae debajo del
    /// pulso o no. Ver `UnderPulse`.</summary>
    private static float OffsetForLane(int lane, RectTransform rect)
    {
        float drop = UnderPulse(rect) ? ExtraDrop : mirrorDrop;

        return drop + Mathf.Min(lane, MaxLanes - 1) * LaneHeight;
    }

    /// <summary>Saca los que ya no existen. Un aviso cuyo dueño se destruyó
    /// sin soltar el carril dejaría un hueco permanente en la pila, y con
    /// unos pocos la pila entera quedaría fuera de la pantalla.</summary>
    private static void Compact()
    {
        for (int i = occupants.Count - 1; i >= 0; i--)
        {
            if (occupants[i] == null) occupants.RemoveAt(i);
        }
    }

    /// <summary>Al cambiar de escena no queda nadie: los carriles se vacían.
    /// Sin esto, un nivel nuevo empezaría creyendo que hay cuatro avisos
    /// puestos y mandaría el primero al fondo de la pantalla.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        occupants.Clear();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        occupants.Clear();

        // Y las reservas: un nivel nuevo empieza sin espejo roto y sin pulso
        // hasta que cada uno se vuelva a anunciar. Sin esto, la franja del
        // nivel anterior seguiria empujando las alertas de este.
        mirrorDrop = 0f;
        pulseDropPixels = 0f;
        pulseWidthPixels = 0f;
        gameCanvas = null;
    }
}
