using UnityEngine;

/// <summary>
/// Lo que una nube necesita saber de la tormenta que la invocó. Existe para
/// que `AngryCloud` sirva tal cual para la Tormenta de Nieve y para la de
/// Fuego: la nube se ocupa de volar, derivar y elegir CUÁNDO y DÓNDE soltar
/// algo, y la tormenta se ocupa de QUÉ suelta. Sin esto habría dos nubes
/// idénticas con una sola línea de diferencia.
/// </summary>
public interface IStormCloudOwner
{
    /// <summary>Cuánto espera la nube entre disparo y disparo. Lo decide la
    /// tormenta para que subir o bajar la intensidad sea un solo número.</summary>
    float NextThrowDelay();

    /// <summary>False cuando la tormenta ya llegó a su tope y no quiere más
    /// proyectiles (freno de rendimiento).</summary>
    bool CanSpawnMore();

    /// <summary>Suelta UN proyectil desde ese punto, que tiene que posarse a
    /// esa altura.</summary>
    void ThrowFrom(Vector2 origin, float landingY);
}

/// <summary>
/// Una de las nubes enojadas que invoca la Grieta durante la Tormenta de
/// Nieve (ver `SnowstormAttack`). Hace tres cosas:
///
/// 1. Sube hasta el BORDE DE ARRIBA de lo que ve la cámara y se queda ahí.
/// 2. Deriva de lado a lado con cambios de rumbo al azar, siempre dentro del
///    ancho de la vista.
/// 3. Mientras deriva, va soltando bolas de nieve.
///
/// Lo importante es que se engancha a la CÁMARA y no al mapa: si el jugador
/// camina, la nube se reacomoda sola al nuevo borde de la vista. Por eso la
/// tormenta lo persigue a donde vaya en vez de quedarse nevando sobre un
/// pedazo de mapa que el jugador ya abandonó — que es justo lo que haría que
/// el ataque fuera trivial de esquivar.
///
/// Y tiene UN punto débil, a propósito: en cuanto tira su primer proyectil
/// avisa, y si el jugador tiene un gatito rescatado suelto, el gato le
/// contesta con un rayo y la revienta en energía (ver `CatCounterStrike`). La
/// nube avisa DESPUÉS de disparar y no al llegar arriba porque así el jugador
/// ve de qué se salvó: si cayera antes de atacar, el contraataque se vería
/// como que las nubes no funcionan, en vez de como que alguien lo defendió.
/// </summary>
public class AngryCloud : MonoBehaviour
{
    private const float TopMargin = 0.9f;

    private SpriteRenderer spriteRenderer;
    private Camera cam;
    private IStormCloudOwner storm;
    private Color tint = Color.white;

    private float driftSpeed;
    private float driftDirection = 1f;
    private float driftChangeTimer;

    /// <summary>Cuando avanzo el tiempo de juego por ultima vez, en reloj
    /// de pared. Ver `FrozenEffectWatchdog`.</summary>
    private float lastAdvance;
    private float throwTimer;
    private float riseSpeed;
    private bool reachedTop;

    private float fadeIn;

    /// <summary>Cuántas monedas deja al reventar. Es el premio por tener al
    /// gato suelto cuando la Grieta decide defenderse: no apaga la tormenta
    /// de arriba, la CONVIERTE en energía.</summary>
    // NERFEADO a pedido: eran 14 a 26 monedas POR NUBE, y una tormenta trae
    // varias — con el gato suelto, una sola tormenta pagaba media tienda. Sigue
    // siendo un premio claro (una nube reventada vale varias veces lo que un
    // goblin), pero ya no convierte el contraataque del gato en la principal
    // fuente de energia de la partida.
    private static readonly Vector2Int EnergyBurst = new Vector2Int(5, 9);

    private const float ElectrifiedInflate = 2.1f;
    private const float ElectrifiedShake = 0.09f;

    /// <summary>True una vez que ya tiró su primer proyectil. Lo que habilita
    /// el contraataque del gato — y solo una vez por nube.</summary>
    private bool firstThrowDone;

    private bool retreating;
    private Vector2 retreatTarget;
    private float retreatStartDistance;
    private float retreatStartScale = 1f;

    /// <summary>Velocidad con la que vuelve al portal. Rapida: es una salida,
    /// no otra fase del ataque.</summary>
    private const float RetreatSpeed = 9f;

    private float electrifiedRemaining;
    private float electrifiedTotal;
    private Vector3 electrifiedAnchor;

    /// <summary>"tint" permite reusar el MISMO dibujo de nube para las dos
    /// tormentas: blanco deja el nubarrón gris con la cara roja de la nieve,
    /// y un naranja la vuelve una nube de brasas sin necesitar otra textura.</summary>
    public static AngryCloud Create(Vector2 spawnPosition, IStormCloudOwner owner, int sortingOrder, Color tint)
    {
        GameObject obj = new GameObject("NubeEnojada");
        obj.transform.position = new Vector3(spawnPosition.x, spawnPosition.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = StormSpriteFactory.AngryCloud;
        renderer.sortingOrder = sortingOrder;
        renderer.color = new Color(tint.r, tint.g, tint.b, 0f);

        AngryCloud cloud = obj.AddComponent<AngryCloud>();
        cloud.storm = owner;
        cloud.tint = tint;

        return cloud;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        cam = Camera.main;

        driftSpeed = Random.Range(1.4f, 3.2f);
        driftDirection = Random.value < 0.5f ? -1f : 1f;
        driftChangeTimer = Random.Range(0.8f, 2.4f);
        riseSpeed = Random.Range(6f, 10f);
        throwTimer = Random.Range(0.1f, 0.5f);
    }

    private void Update()
    {
        // En pausa, nada. Mismo corte que `AvalancheAttack.Update` y por el
        // mismo motivo: `Update` corre igual con `Time.timeScale` en cero, y
        // cualquier linea que trabaje POR CUADRO —el parpadeo de
        // `UpdateElectrified`, sin ir mas lejos— seguiria viva con el juego
        // detenido.
        // Y SI LLEVA DEMASIADO TIEMPO REAL DETENIDA, SE VA. El corte de
        // abajo la deja sin reloj mientras el juego no avance, y una nube
        // congelada no tiene como terminar nunca. Ver
        // `FrozenEffectWatchdog`.
        if (FrozenEffectWatchdog.IsStuck(ref lastAdvance, "Una nube de tormenta"))
        {
            Destroy(gameObject);
            return;
        }

        if (Time.deltaTime <= 0f) return;

        // La vuelta al portal va PRIMERO y corta todo lo demas: una nube que
        // ya se esta yendo no deriva, no dispara y no le importa donde quedo la
        // camara. Tampoco mira `storm`, que para este momento ya puede no
        // existir.
        if (retreating)
        {
            UpdateRetreat();
            return;
        }

        if (cam == null) cam = Camera.main;
        if (cam == null || storm == null) return;

        // Electrificada: no ataca NI SE MUEVE. El return corta todo lo de
        // abajo (la deriva, el pegarse al borde de la vista y el disparo) de
        // una sola vez, que es exactamente lo que significa "incapacitada".
        if (electrifiedRemaining > 0f)
        {
            UpdateElectrified();
            return;
        }

        // Aparece suave en vez de materializarse de golpe.
        if (fadeIn < 1f)
        {
            fadeIn = Mathf.Min(1f, fadeIn + Time.deltaTime * 2.5f);
            spriteRenderer.color = new Color(tint.r, tint.g, tint.b, fadeIn);
        }

        float halfHeight = cam.orthographicSize;
        float halfWidth = halfHeight * cam.aspect;
        Vector3 camPos = cam.transform.position;

        float targetY = camPos.y + halfHeight - TopMargin;

        Vector3 position = transform.position;

        if (!reachedTop)
        {
            position.y = Mathf.MoveTowards(position.y, targetY, riseSpeed * Time.deltaTime);
            if (Mathf.Abs(position.y - targetY) < 0.05f) reachedTop = true;
        }
        else
        {
            // Pegada al borde de arriba de la vista ACTUAL: si la cámara sube
            // o baja siguiendo al jugador, la nube la acompaña.
            position.y = Mathf.Lerp(position.y, targetY, 1f - Mathf.Exp(-6f * Time.deltaTime));
        }

        driftChangeTimer -= Time.deltaTime;
        if (driftChangeTimer <= 0f)
        {
            driftChangeTimer = Random.Range(0.8f, 2.4f);
            driftDirection = Random.value < 0.5f ? -1f : 1f;
            driftSpeed = Random.Range(1.4f, 3.2f);
        }

        position.x += driftDirection * driftSpeed * Time.deltaTime;

        // Rebota contra los costados de la vista en vez de irse de pantalla.
        float leftLimit = camPos.x - halfWidth + 0.8f;
        float rightLimit = camPos.x + halfWidth - 0.8f;

        if (position.x < leftLimit)
        {
            position.x = leftLimit;
            driftDirection = 1f;
        }
        else if (position.x > rightLimit)
        {
            position.x = rightLimit;
            driftDirection = -1f;
        }

        transform.position = position;

        if (!reachedTop) return;

        throwTimer -= Time.deltaTime;
        if (throwTimer <= 0f)
        {
            throwTimer = storm.NextThrowDelay();

            if (!ThrowProjectile(camPos, halfHeight)) return;

            // Recién después de que el ataque SALIÓ la nube queda expuesta. El
            // orden importa: si el aviso fuera antes del disparo, el gato la
            // bajaría con el proyectil todavía en la mano.
            if (firstThrowDone) return;

            firstThrowDone = true;

            if (CatCounterStrike.TryZap(this)) BeginElectrified(CatCounterStrike.BoltDuration);
        }
    }

    /// <summary>Suelta un proyectil que caerá hasta una altura AL AZAR dentro
    /// de la vista, no hasta el piso. Eso es lo que llena la pantalla pareja de
    /// arriba a abajo: si todos cayeran hasta abajo, la nieve (o el fuego) se
    /// acumularía solo en la franja inferior y el jugador caminaría tranquilo
    /// por arriba.</summary>
    private bool ThrowProjectile(Vector3 camPos, float halfHeight)
    {
        if (!storm.CanSpawnMore()) return false;

        float bottom = camPos.y - halfHeight + 0.5f;
        float top = camPos.y + halfHeight - 1.5f;
        float landingY = Random.Range(bottom, top);

        Vector2 origin = new Vector2(transform.position.x + Random.Range(-0.3f, 0.3f), transform.position.y - 0.4f);

        storm.ThrowFrom(origin, landingY);

        return true;
    }

    /// <summary>El gato la agarró con el rayo. Desde acá la nube no hace más
    /// nada: se queda clavada, se infla de estática y revienta.</summary>
    public void BeginElectrified(float seconds)
    {
        electrifiedRemaining = Mathf.Max(0.05f, seconds);
        electrifiedTotal = electrifiedRemaining;
        electrifiedAnchor = transform.position;

        // La nube puede estar todavía apareciendo cuando le llega el rayo
        // (tira su primer proyectil a los pocos décimos de llegar arriba). Se
        // la termina de materializar de golpe: media nube transparente
        // reventando se vería como un error.
        fadeIn = 1f;
    }

    /// <summary>El segundo de carga: la nube se infla, tiembla y se va
    /// poniendo blanca de voltaje. Se infla ACELERANDO (el cuadrado del
    /// avance) en vez de parejo, porque una carga tiene que sentirse como que
    /// va ganando presión — inflarse a ritmo constante se lee como un globo,
    /// no como algo a punto de estallar.</summary>
    private void UpdateElectrified()
    {
        electrifiedRemaining -= Time.deltaTime;

        float t = 1f - Mathf.Clamp01(electrifiedRemaining / electrifiedTotal);
        float eased = t * t;

        float scale = Mathf.Lerp(1f, ElectrifiedInflate, eased);
        transform.localScale = new Vector3(scale, scale, 1f);

        // Tiembla cada vez más fuerte, siempre alrededor de donde estaba: con
        // un temblor que la fuera corriendo, la nube se iría caminando sola
        // mientras supuestamente está paralizada.
        transform.position = electrifiedAnchor +
            (Vector3)(Random.insideUnitCircle * ElectrifiedShake * (0.3f + eased));

        if (spriteRenderer != null)
        {
            // Hacia el blanco azulado del rayo, pero por tramos: el parpadeo
            // es lo que delata que la está recorriendo corriente y no que
            // simplemente se está destiñendo.
            float flicker = Random.value < 0.35f ? 1f : Mathf.Lerp(0.45f, 1f, eased);
            Color charged = Color.Lerp(tint, new Color(0.8f, 0.92f, 1f), eased * flicker);

            spriteRenderer.color = new Color(charged.r, charged.g, charged.b, 1f);
        }

        if (electrifiedRemaining <= 0f) PopIntoEnergy();
    }

    /// <summary>Revienta en energía. Las monedas salen en abanico HACIA ABAJO
    /// (`SetScatterDirection` con media apertura de 115 grados, o sea todo
    /// menos el cono de arriba) y no en círculo completo: la nube está pegada
    /// al borde de arriba de la pantalla, así que las que salieran para arriba
    /// <summary>La nube se vuelve a la Grieta de la que salio, encogiendo por
    /// el camino hasta desaparecer al llegar.
    ///
    /// ANTES SIMPLEMENTE SE DESTRUIAN, y se veia mal: una cosa solida que deja
    /// de existir en el aire. Volviendo al portal, la tormenta termina con una
    /// explicacion — la Grieta se las tragó de vuelta — en vez de con un corte.
    ///
    /// Se desprende de quien la haya tenido colgando antes de arrancar: la
    /// tormenta se destruye apenas termina el ataque, y una nube que fuera hija
    /// suya se iria con ella justo durante el viaje de vuelta.</summary>
    public void Retreat(Vector2 towards)
    {
        if (retreating) return;

        retreating = true;
        retreatTarget = towards;
        retreatStartDistance = Mathf.Max(0.5f, Vector2.Distance(transform.position, towards));
        retreatStartScale = transform.localScale.x;

        transform.SetParent(null, true);
    }

    /// <summary>El encogido va atado al TRAYECTO y no a un reloj aparte: la
    /// escala es la fraccion de camino que falta. Asi llega a cero justo al
    /// tocar el portal — ni se apaga a mitad de camino ni queda un rato parada
    /// encima de la Grieta, que son las dos formas de arruinar la ilusion.</summary>
    private void UpdateRetreat()
    {
        Vector2 position = transform.position;
        Vector2 toTarget = retreatTarget - position;
        float distance = toTarget.magnitude;

        if (distance <= 0.25f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = position + toTarget / distance * (RetreatSpeed * Time.deltaTime);

        float progress = Mathf.Clamp01(distance / retreatStartDistance);
        transform.localScale = Vector3.one * (retreatStartScale * progress);

        if (spriteRenderer != null)
        {
            spriteRenderer.color = new Color(tint.r, tint.g, tint.b, Mathf.Min(fadeIn, progress));
        }
    }

    /// caerían fuera de la vista y el jugador no las vería nunca — ni sabría
    /// que estuvieron.</summary>
    private void PopIntoEnergy()
    {
        Vector3 position = transform.position;

        ArrowFx.Burst(position, 26, new Color(0.7f, 0.9f, 1f), 0.18f, 0.5f, 0.6f);
        ArrowFx.Burst(position, 14, new Color(1f, 0.95f, 0.6f), 0.14f, 0.4f, 0.45f);

        CoinPickup prefab = LootDropperBase.FindSharedCoinPrefab();
        if (prefab != null)
        {
            int count = Random.Range(EnergyBurst.x, EnergyBurst.y + 1);
            for (int i = 0; i < count; i++)
            {
                CoinPickup coin = Instantiate(prefab, position, Quaternion.identity);
                coin.Setup(1);
                coin.SetScatterDirection(Vector2.down, 115f);
                coin.SetScatterRadius(Random.Range(1.8f, 5.5f), 0.4f);
            }
        }

        Destroy(gameObject);
    }
}

/// <summary>
/// Una bola de nieve cayendo. Baja hasta la altura que le tocó y ahí se
/// convierte en un parche de nieve pegado a la celda (ver `SnowPatch`).
///
/// No usa física ni colliders: cae por transform y se "posa" al llegar a su
/// altura. Con cientos de bolas por tormenta, cada una con Rigidbody2D sería
/// un problema de rendimiento sin ganar nada — nadie necesita que una bola de
/// nieve rebote.
/// </summary>
public class Snowball : MonoBehaviour
{
    private float landingY;
    private float fallSpeed;
    private float spin;
    private SnowstormAttack storm;

    public static Snowball Create(Vector2 origin, float landingY, SnowstormAttack storm)
    {
        GameObject obj = new GameObject("BolaDeNieve");
        obj.transform.position = new Vector3(origin.x, origin.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = StormSpriteFactory.Snowball;
        renderer.sortingOrder = SnowstormAttack.SnowballSortingOrder;

        Snowball ball = obj.AddComponent<Snowball>();
        ball.landingY = landingY;
        ball.storm = storm;

        return ball;
    }

    private void Awake()
    {
        fallSpeed = Random.Range(7f, 13f);
        spin = Random.Range(-220f, 220f);
    }

    private void Update()
    {
        Vector3 position = transform.position;
        position.y -= fallSpeed * Time.deltaTime;
        transform.position = position;
        transform.Rotate(0f, 0f, spin * Time.deltaTime);

        if (position.y > landingY) return;

        Land(new Vector2(position.x, landingY));
    }

    private void Land(Vector2 point)
    {
        if (storm != null) storm.PlaceSnowAt(point);
        Destroy(gameObject);
    }
}
