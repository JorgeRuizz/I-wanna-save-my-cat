using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La animación del traspaso: la energía SALE DEL JUGADOR en todas
/// direcciones, queda un instante suspendida, y entonces el Centro de Energía
/// dormido la llama y se la traga.
///
/// DOS FASES, Y EL ORDEN ES TODO. La versión anterior tiraba las monedas
/// directo hacia el Centro desde los íconos del HUD: se veía un caño de
/// monedas cruzando la pantalla, que es un transporte y no un sacrificio.
///
///  1. LA RAFAGA. Estallan desde el jugador hacia TODOS lados, repartidas en
///     ángulos parejos, y frenan en seco. Esto es lo que hace que la energía
///     se lea como algo que SE LE ARRANCA: por un instante está suelta en el
///     aire, sin dueño, y no se sabe a dónde va.
///  2. EL IMAN. Recién ahí el Centro tira, cada vez más fuerte cuanto más
///     cerca. Como las monedas venían quietas, el tirón se ve EMPEZAR — y eso
///     es lo que cuenta quién manda en la escena.
///
/// Y EL CENTRO CONTESTA. Late con cada tanda que absorbe, chisporrotea, y se
/// va encendiendo a medida que se llena (ver `UpdateCenterReaction`). Antes
/// las monedas simplemente desaparecían al llegar, así que el Centro era un
/// agujero y no un destino.
///
/// Corre en el CANVAS y no en el mundo a propósito: el destino es un objeto
/// del mundo, y hacerlo al revés —monedas en el mundo saliendo de una posición
/// de pantalla— obligaría a lidiar con el zoom de la cámara cuadro a cuadro;
/// así solo hay que convertir el destino una vez por cuadro. Las chispas sí
/// son del mundo, pero eso es una llamada por tanda, no una conversión por
/// cuadro.
///
/// LA MERMA se ve acá. Las monedas mermadas salen igual que las demás, van
/// un tramo hacia el Centro y a mitad de camino pierden fuerza: se frenan,
/// se apagan y se caen por abajo de la pantalla. Es la misma información que
/// el número del cartel, pero se entiende sin leer: donaste poco, mirá cuánta
/// se cae.
/// </summary>
public class EnergyTransferAnimation : MonoBehaviour
{
    /// <summary>Cuántas monedas se dibujan como MÁXIMO. Es solo
    /// representación: una donación de 2000 no dibuja 2000 monedas, dibuja
    /// estas y cada una "vale" más. Pasado cierto número la pantalla se
    /// satura y sumar monedas no comunica nada nuevo.</summary>
    private const int MaxCoins = 90;
    private const int MinCoins = 14;

    /// <summary>LA RAFAGA. Rápido y corto: es un estallido, no un vuelo.
    ///
    /// El freno es brutal a propósito (queda ~1/5 de la velocidad al final del
    /// tramo). Lo que tiene que pasar es que las monedas salgan disparadas y
    /// SE QUEDEN COLGADAS un instante, porque es ese instante de quietud el que
    /// hace visible el tirón del Centro cuando empieza. Si todavía se estuvieran
    /// moviendo, el imán sería una curva más en una trayectoria y no se
    /// notaría.</summary>
    private static readonly Vector2 BurstSpeedRange = new Vector2(260f, 540f);
    private static readonly Vector2 BurstTimeRange = new Vector2(0.16f, 0.34f);
    private const float BurstDragPerSecond = 0.008f;

    /// <summary>Cuánto se desordenan los ángulos de la ráfaga.
    ///
    /// Los ángulos se reparten PAREJOS (uno por moneda alrededor del círculo) y
    /// esto nomás los ensucia. Al azar puro, noventa direcciones aleatorias
    /// dejan huecos y grumos: se ve un chorro torcido en vez de una estrella.
    /// Parejo y después sucio da las dos cosas — cubre todas las direcciones y
    /// no se ve calculado.</summary>
    private const float BurstAngleJitter = 11f;

    /// <summary>Cada cuánto suelta una tanda de chispas el Centro. Ver
    /// `UpdateCenterReaction` para por qué son tandas y no una por moneda.
    /// </summary>
    private const float SparkInterval = 0.07f;

    private static readonly Color SparkColor = new Color(0.55f, 0.95f, 1f);

    /// <summary>El color del Centro cuando ya recibió todo. Se interpola desde
    /// el tinte dormido a medida que se llena.</summary>
    private static readonly Color AwakeningTint = new Color(0.62f, 0.96f, 1f);

    private class FlyingCoin
    {
        public RectTransform Rect;
        public Image Image;
        public Vector2 Velocity;
        public float Delay;

        /// <summary>Segundos que le quedan de ráfaga. Mientras sea &gt; 0 el
        /// imán todavía no la toca.</summary>
        public float Burst;

        public bool Lost;
        public bool Arrived;
        public float FallSpeed;
    }

    private readonly List<FlyingCoin> coins = new List<FlyingCoin>();

    private RectTransform canvasRect;
    private Camera cam;
    private Transform target;
    private System.Action onFinished;

    private float elapsed;
    private bool finished;

    /// <summary>Lo que hace falta para que el Centro pueda reaccionar: su
    /// escala y su color de antes, para volver a dejarlos como estaban, y la
    /// cuenta de lo que ya llegó, para saber qué tan lleno está.</summary>
    private SpriteRenderer centerRenderer;
    private Color centerBaseTint;
    private Vector3 centerBaseScale = Vector3.one;

    private int arrivedCount;
    private int expectedArrivals;

    private float pulse;
    private float sparkCooldown;
    private int pendingSparks;

    /// <summary>Arranca la animación. "lostFraction" es la merma ya resuelta
    /// (ver `EnergyDonation.Execute`), así que lo que se dibuja coincide
    /// exactamente con los números que ya se calcularon.</summary>
    public static EnergyTransferAnimation Play(Transform centerTarget, int donatedEnergy, float lostFraction,
        System.Action onFinished)
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null)
        {
            if (onFinished != null) onFinished();
            return null;
        }

        GameObject obj = new GameObject("TraspasoDeEnergia", typeof(RectTransform));
        obj.transform.SetParent(canvasObj.transform, false);

        EnergyTransferAnimation animation = obj.AddComponent<EnergyTransferAnimation>();
        animation.Setup(canvasObj, centerTarget, donatedEnergy, lostFraction, onFinished);

        return animation;
    }

    private void Setup(GameObject canvasObj, Transform centerTarget, int donatedEnergy, float lostFraction,
        System.Action finishedCallback)
    {
        canvasRect = canvasObj.GetComponent<RectTransform>();
        cam = Camera.main;
        target = centerTarget;
        onFinished = finishedCallback;

        // Se guarda cómo estaba el Centro ANTES de tocarlo: la animación le
        // mueve la escala y el color, y si se interrumpe a la mitad hay que
        // poder devolverlo.
        if (target != null)
        {
            centerBaseScale = target.localScale;

            centerRenderer = target.GetComponent<SpriteRenderer>();
            if (centerRenderer != null) centerBaseTint = centerRenderer.color;
        }

        RectTransform self = (RectTransform)transform;
        self.anchorMin = Vector2.zero;
        self.anchorMax = Vector2.one;
        self.offsetMin = Vector2.zero;
        self.offsetMax = Vector2.zero;

        CanvasGroup group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        transform.SetAsLastSibling();

        BuildCoins(canvasObj, donatedEnergy, lostFraction);
    }

    private void BuildCoins(GameObject canvasObj, int donatedEnergy, float lostFraction)
    {
        List<Vector2> origins = CollectOrigins(canvasObj);

        int count = Mathf.Clamp(donatedEnergy / 12, MinCoins, MaxCoins);
        int lostCount = Mathf.RoundToInt(count * lostFraction);

        // Lo que de verdad tiene que llegar: es con esto que se mide qué tan
        // lleno está el Centro, así que la merma no puede contar.
        expectedArrivals = Mathf.Max(1, count - lostCount);

        for (int i = 0; i < count; i++)
        {
            FlyingCoin coin = new FlyingCoin();

            GameObject obj = new GameObject("Energia", typeof(RectTransform));
            obj.transform.SetParent(transform, false);

            coin.Rect = (RectTransform)obj.transform;
            coin.Rect.anchorMin = new Vector2(0.5f, 0.5f);
            coin.Rect.anchorMax = new Vector2(0.5f, 0.5f);
            coin.Rect.pivot = new Vector2(0.5f, 0.5f);
            coin.Rect.sizeDelta = new Vector2(14f, 14f);

            // Sale del ícono de una habilidad al azar, con un poco de
            // dispersión: tienen que verse brotando de los íconos, no
            // formados en una fila.
            // Salen todas de MUY cerca una de otra: son la energía de un solo
            // cuerpo. Dispersar el origen las haría parecer una nube que ya
            // estaba ahí en vez de algo que acaba de salir del jugador.
            Vector2 origin = origins[Random.Range(0, origins.Count)];
            coin.Rect.anchoredPosition = origin + Random.insideUnitCircle * 9f;

            // Ver `BurstAngleJitter`: ángulos repartidos parejos y después
            // ensuciados, para cubrir todas las direcciones sin verse armado.
            float angle = (i / (float)count) * 360f + Random.Range(-BurstAngleJitter, BurstAngleJitter);
            float rad = angle * Mathf.Deg2Rad;

            coin.Velocity = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad))
                * Random.Range(BurstSpeedRange.x, BurstSpeedRange.y);

            coin.Burst = Random.Range(BurstTimeRange.x, BurstTimeRange.y);

            coin.Image = obj.AddComponent<Image>();
            coin.Image.sprite = GetCoinSprite();
            coin.Image.raycastTarget = false;
            coin.Image.color = new Color(1f, 0.85f, 0.3f);

            // Las mermadas son las primeras de la lista, pero salen mezcladas
            // en el tiempo para que no se vea que "las primeras se caen".
            coin.Lost = i < lostCount;

            // APENAS NADA DE DEMORA, y esto es lo que decide si la ráfaga
            // existe. Antes se repartía en casi un segundo: así no hay
            // estallido, hay un goteo. Una ráfaga tiene que salir JUNTA; el
            // desorden que la hace ver viva ya lo ponen el ángulo y la
            // velocidad.
            coin.Delay = Random.Range(0f, 0.12f);
            coin.FallSpeed = Random.Range(220f, 420f);

            coins.Add(coin);
        }
    }

    /// <summary>De dónde salen las monedas: DEL JUGADOR.
    ///
    /// Antes salían de los íconos de habilidad del HUD. Tenía su lógica —la
    /// energía está guardada en las mejoras— pero en pantalla se veía mal: el
    /// jugador está parado JUNTO al Centro cuando dona, así que las monedas
    /// nacían en una esquina y cruzaban toda la pantalla por delante de él. La
    /// imagen decía que la energía venía de la interfaz.
    ///
    /// Saliendo del cuerpo del jugador, la escena se cuenta sola: es suya, se
    /// la está sacando, y está ahí mirándola irse.
    ///
    /// Los íconos quedan de respaldo, y el centro de la pantalla de último
    /// respaldo: esto corre con el juego ya resuelto y no puede quedarse sin
    /// dibujar nada porque no encontró al jugador.</summary>
    private List<Vector2> CollectOrigins(GameObject canvasObj)
    {
        List<Vector2> origins = new List<Vector2>();

        GameObject player = GameObject.FindWithTag("Player");

        if (player != null && cam != null && canvasRect != null)
        {
            Vector2 screen = cam.WorldToScreenPoint(player.transform.position);

            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null,
                out Vector2 local))
            {
                origins.Add(local);
                return origins;
            }
        }

        foreach (RectTransform child in canvasObj.transform)
        {
            if (child == null || !child.gameObject.activeInHierarchy) continue;
            if (!child.name.EndsWith("Hud Row")) continue;

            origins.Add(child.anchoredPosition);
        }

        if (origins.Count == 0) origins.Add(Vector2.zero);

        return origins;
    }

    private void Update()
    {
        if (finished) return;

        float dt = Time.unscaledDeltaTime;
        elapsed += dt;

        Vector2 destination = GetTargetAnchoredPosition();

        bool anyAlive = false;

        foreach (FlyingCoin coin in coins)
        {
            if (coin.Arrived) continue;

            anyAlive = true;

            if (coin.Delay > 0f)
            {
                coin.Delay -= dt;
                continue;
            }

            Vector2 position = coin.Rect.anchoredPosition;

            // FASE 1 — LA RAFAGA. El Centro todavía no existe para ella: sale
            // disparada a donde la mandaron y va frenando. Ver
            // `BurstSpeedRange`.
            if (coin.Burst > 0f)
            {
                coin.Burst -= dt;
                coin.Velocity *= Mathf.Pow(BurstDragPerSecond, dt);
                coin.Rect.anchoredPosition = position + coin.Velocity * dt;
                continue;
            }

            Vector2 toTarget = destination - position;
            float distance = toTarget.magnitude;

            if (coin.Lost)
            {
                // Pierde fuerza a mitad de camino: deja de atraerla el imán,
                // se frena y se cae. Que recorra un tramo ANTES de caerse es
                // lo que lo hace leer como "no llegó", y no como "nunca
                // salió".
                coin.Velocity = Vector2.Lerp(coin.Velocity, Vector2.down * coin.FallSpeed, 2.2f * dt);
                coin.Velocity += toTarget.normalized * 320f * dt * Mathf.Clamp01(1.2f - elapsed);

                Color color = coin.Image.color;
                coin.Image.color = new Color(color.r, color.g * 0.995f, color.b, Mathf.MoveTowards(color.a, 0.25f, dt));
            }
            else
            {
                // Imán: acelera cuanto más cerca está, que es lo que hace que
                // el final se vea como una absorción y no como un desfile.
                float pull = Mathf.Lerp(900f, 2600f, Mathf.Clamp01(1f - distance / 700f));
                coin.Velocity += toTarget.normalized * pull * dt;
                coin.Velocity = Vector2.ClampMagnitude(coin.Velocity, 1500f);
            }

            Vector2 step = coin.Velocity * dt;
            coin.Rect.anchoredPosition = position + step;

            // LLEGA DE VERDAD, QUE ES LO QUE SE PIDIO. Antes desaparecía a 24
            // píxeles del Centro: a esa velocidad son dos cuadros, pero se
            // notaba igual — las monedas se apagaban formando un anillo
            // alrededor del destino en vez de entrar en él.
            //
            // El umbral no puede ser simplemente más chico: con el imán a
            // 1500 px/s un cuadro mide más de 24 píxeles, así que una moneda
            // puede SALTAR por encima de cualquier radio y quedar orbitando.
            // Por eso la condición es "si el paso de este cuadro la pasa de
            // largo, se clava en el destino": no hay radio que esquivar.
            if (!coin.Lost && (distance <= step.magnitude || distance < 8f))
            {
                coin.Rect.anchoredPosition = destination;
                Absorb(coin);
                continue;
            }

            if (IsOffBottom(coin.Rect.anchoredPosition))
            {
                coin.Arrived = true;
                coin.Rect.gameObject.SetActive(false);
            }
        }

        UpdateCenterReaction(dt);

        // Tope duro: si por lo que sea alguna moneda queda dando vueltas, la
        // animación no puede dejar al jugador esperando para siempre con el
        // juego en pausa.
        if (!anyAlive || elapsed > 8f) Finish();
    }

    /// <summary>Una moneda entró al Centro.</summary>
    private void Absorb(FlyingCoin coin)
    {
        coin.Arrived = true;
        coin.Rect.gameObject.SetActive(false);

        arrivedCount++;
        pendingSparks++;
    }

    /// <summary>Lo que hace el Centro mientras lo alimentan: chisporrotea,
    /// late, y se enciende.
    ///
    /// CHISPAS EN TANDAS Y NO UNA POR MONEDA. Con noventa monedas serían
    /// noventa estallidos encimados: eso no es más intenso, es una mancha
    /// blanca donde deja de distinguirse que algo está llegando. Juntando las
    /// que entraron en las últimas centésimas sale un chisporroteo continuo que
    /// sí se lee, y de paso el costo no depende de cuánto donó el jugador.
    ///
    /// EL LATIDO vuelve a cero solo. Cada tanda lo empuja hacia arriba y el
    /// resto del tiempo cae, así que el Centro se ve RECIBIENDO golpes en vez
    /// de inflarse una vez — y cuando la lluvia de monedas se termina, se
    /// acomoda solo sin que nadie lo apague.
    ///
    /// Y SE VA ENCENDIENDO, que es la parte que cuenta la historia. Sin esto el
    /// Centro es un recipiente inerte al que le pegan monedas; con esto, se
    /// está llenando, y el jugador VE cuánto falta sin leer ningún número.
    /// </summary>
    private void UpdateCenterReaction(float dt)
    {
        sparkCooldown -= dt;

        if (pendingSparks > 0 && sparkCooldown <= 0f && target != null)
        {
            ArrowFx.Burst(target.position, Mathf.Clamp(pendingSparks * 2, 3, 14),
                SparkColor, 0.1f, 0.3f, 0.34f);

            // EL GOLPE VA CON LA TANDA, no con cada moneda. Sumando de a una,
            // el latido se clavaba en el tope y el Centro quedaba simplemente
            // inflado todo el rato: un globo, no algo recibiendo impactos.
            // Atado a la tanda late unas catorce veces por segundo mientras
            // llueven monedas, y cada temblor coincide con su chispazo — una
            // sola cosa pasando, no dos efectos sueltos.
            //
            // Y las tandas grandes pegan más fuerte, que es lo que hace que el
            // chorro del principio se sienta distinto del goteo del final.
            pulse = Mathf.Min(pulse + 0.03f + pendingSparks * 0.012f, 0.22f);

            pendingSparks = 0;
            sparkCooldown = SparkInterval;
        }

        // Cae lo bastante rápido como para notarse entre tanda y tanda: si
        // bajara despacio, los golpes se sumarían en una rampa y volveríamos
        // al globo.
        pulse = Mathf.MoveTowards(pulse, 0f, dt * 0.9f);

        if (target != null) target.localScale = centerBaseScale * (1f + pulse);

        if (centerRenderer != null)
        {
            float filled = Mathf.Clamp01(arrivedCount / (float)expectedArrivals);
            centerRenderer.color = Color.Lerp(centerBaseTint, AwakeningTint, filled);
        }
    }

    private bool IsOffBottom(Vector2 anchored)
    {
        float halfHeight = canvasRect != null ? canvasRect.rect.height * 0.5f : 360f;
        return anchored.y < -halfHeight - 40f;
    }

    /// <summary>La posición del Centro, en coordenadas del Canvas. Se
    /// recalcula cada cuadro porque la cámara puede moverse mientras dura la
    /// animación.</summary>
    private Vector2 GetTargetAnchoredPosition()
    {
        if (target == null || cam == null || canvasRect == null) return Vector2.zero;

        Vector2 screenPoint = cam.WorldToScreenPoint(target.position);

        RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screenPoint, null, out Vector2 local);
        return local;
    }

    private void Finish()
    {
        if (finished) return;
        finished = true;

        // La escala vuelve a la de siempre: el latido es un efecto de esta
        // animación y no puede quedar puesto. El COLOR encendido se deja — el
        // que sigue es `DormantEnergyCenter.Awaken`, que lo reemplaza por el
        // Centro vivo en el mismo cuadro, y apagarlo antes sería un parpadeo
        // hacia atrás justo en el momento en que despierta.
        if (target != null) target.localScale = centerBaseScale;

        System.Action callback = onFinished;
        onFinished = null;

        Destroy(gameObject);

        if (callback != null) callback();
    }

    private static Sprite coinSprite;

    /// <summary>Un disco dorado chiquito. Se genera acá y no se reusa el
    /// sprite de `CoinPickup` a propósito: ese es un Prefab del mundo que
    /// puede no estar en escena cuando corre esto.</summary>
    private static Sprite GetCoinSprite()
    {
        if (coinSprite != null) return coinSprite;

        const int size = 12;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;

        float radius = size * 0.5f;
        Vector2 center = new Vector2(radius - 0.5f, radius - 0.5f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                float alpha = distance <= 1f ? Mathf.Clamp01((1f - distance) * 3f) : 0f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();

        coinSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return coinSprite;
    }
}
