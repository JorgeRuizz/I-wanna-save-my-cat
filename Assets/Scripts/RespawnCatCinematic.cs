using System.Collections;
using UnityEngine;
using System;

/// <summary>
/// El gato brillante que te devuelve al piso cuando moriste: baja del cielo,
/// te carga, te deja en un lugar tranquilo, te dice algo y se va para arriba
/// echando chispas doradas.
///
/// SOLO AL MORIR, NUNCA AL BAJAR DE PISO, y eso no depende de acordarse de
/// chequearlo: depende de DÓNDE está enganchado. Esto cuelga de
/// `PlayerDeathHandler.HandleRetryConfirmed`, o sea del evento
/// `Shop.OnRetryConfirmed`, que es literalmente "el jugador murió y eligió
/// volver". Bajar un piso no pasa por ahí ni puede pasar: va por
/// `LevelExitDoor` y `LevelExitTrigger`, que es otro camino entero. No hay
/// ninguna bandera que alguien pueda olvidarse de apagar.
///
/// NO REIMPLEMENTA NADA DE LA REAPARICIÓN. Cuando esto arranca, revivir YA
/// pasó: `HandleRetryConfirmed` ya devolvió la rotación, el color, la sombra,
/// el collider y las veintitantas habilidades, y ya reanudó la ronda. Esto no
/// toca nada de eso. Lo único que agrega son tres cosas que antes no existían:
/// el traslado a un lugar seguro, la frase, y la inmunidad de cortesía.
///
/// EL CONTROL SE DEVUELVE EN EL MOMENTO EN QUE TE SUELTA, no cuando el gato
/// termina de irse. El vuelo de salida, la frase y las chispas siguen corriendo
/// solos mientras el jugador ya camina — son dos segundos de cine y después el
/// juego es suyo otra vez. Un gato despidiéndose con el mando bloqueado sería
/// exactamente el tipo de cinemática que la gente aprende a odiar.
///
/// LA GRACIA DE REAPARICIÓN NO SE IMPLEMENTA ACÁ. Esta cinemática solo dice
/// CUÁNDO empieza —en el instante en que suelta al jugador— y la cuenta la
/// lleva `RespawnImmunity`, que es la misma que usa el Centro de Energía. Que
/// el gato tuviera su propia versión de los segundos era pedir que algún día
/// duraran distinto para cada uno.
/// </summary>
public class RespawnCatCinematic : MonoBehaviour
{
    /// <summary>True mientras el jugador no tiene el control.</summary>
    public static bool IsPlaying { get; private set; }
    private static RespawnCatCinematic activeCinematic;
    private OverlaySpeechBubble phraseBubble;

    // ------------------------------------------------------------- tiempos

    /// <summary>Lo que tarda el viaje ENTERO: entrar desde arriba del cuadro y
    /// dejar al jugador en el piso. Es un solo movimiento y es todo el tiempo
    /// que el jugador pasa sin control.
    ///
    /// Eran dos tramos de 0.85 y 1.15 —bajar vacio, y despues cargar y
    /// trasladar— y ese reparto era el bug: el gato bajaba solo a la vista de
    /// todos. Ahora entra ya cargado, asi que es un viaje, y uno mas corto que
    /// la suma de los dos anteriores.</summary>
    private const float DescendSeconds = 1.3f;

    /// <summary>Cuanto por encima del borde de la camara nace el gato. Se suma
    /// a la mitad de la altura visible, que se pregunta en el momento: ver
    /// `SkyHeightAbove`.</summary>
    private const float SkyMargin = 2.5f;

    private const float ExitSeconds = 1.1f;

    // ------------------------------------------------------------- aspecto

    private static readonly Color GoldSpark = new Color(1f, 0.86f, 0.35f);

    /// <summary>Cuánto cuelga el jugador por debajo del gato mientras lo
    /// lleva.</summary>
    private const float CarryOffset = 0.95f;

    private const float HaloScale = 2.1f;
    private const float RaysScale = 2.9f;

    // -------------------------------------------------------------- estado

    private Transform player;
    private Rigidbody2D playerBody;
    private Health playerHealth;
    private Collider2D playerCollider;
    private Behaviour[] suspended;

    /// <summary>Donde hay que dejar al jugador, y la camara y el ancla que hay
    /// que soltar. Son campos y no variables locales porque `OnDestroy` tiene
    /// que poder deshacer todo esto si la cinematica se corta por la mitad.</summary>
    private Vector2 landingPoint;
    private bool hasLanding;
    private CameraFollow focusedCamera;
    private Transform cameraAnchor;
    private bool rabbitRescueMode;
    private Vector2 rabbitRescuePosition;
    private string rabbitRescuePhrase;
    private System.Action rabbitRescueCompleted;
    private System.Action rabbitRescuePickedUp;

    private Transform catRoot;
    private SpriteRenderer catSprite;
    private SpriteRenderer halo;
    private SpriteRenderer rays;

    /// <summary>Arranca la cinemática. Si ya hay una corriendo, o falta el
    /// jugador, no hace nada y se revive como siempre — una cinemática rota
    /// JAMÁS puede dejar a alguien sin poder moverse.</summary>
    public static void Play(Transform player, Rigidbody2D body, Health health, Collider2D collider,
        params Behaviour[] suspendWhileCarried)
    {
        if (IsPlaying || player == null) return;

        // ====================== NUNCA MAS DE UN GATO ======================
        //
        // Es UN gato el que acompania al jugador, asi que dos en escena
        // siempre es un error. Esta red existe porque ya fallo: un
        // `yield break` mal puesto dejaba la corrutina sin llegar a su
        // `Destroy`, y los gatos se iban juntando por el mapa muerte tras
        // muerte (ver el comentario de `Run`).
        //
        // Ese bug esta arreglado en su raiz. Esto es el cinturon: cualquier
        // camino futuro que deje un gato colgado se limpia aca, en vez de
        // acumularse hasta que alguien lo note jugando.
        RespawnCatCinematic[] leftovers = FindObjectsOfType<RespawnCatCinematic>();
        for (int i = 0; i < leftovers.Length; i++)
        {
            if (leftovers[i] != null) Destroy(leftovers[i].gameObject);
        }

        GameObject obj = new GameObject("GatoDeReaparicion");
        RespawnCatCinematic show = obj.AddComponent<RespawnCatCinematic>();
        activeCinematic = show;

        show.player = player;
        show.playerBody = body;
        show.playerHealth = health;
        show.playerCollider = collider;
        show.suspended = suspendWhileCarried;

        show.StartCoroutine(show.Run());
    }

    /// <summary>Una nueva muerte tiene prioridad sobre la frase opcional del
    /// gato; evita que quede superpuesta al menú Game Over.</summary>
    public static void DismissCurrentPhrase()
    {
        if (activeCinematic != null) activeCinematic.DismissPhrase();
    }

    /// <summary>Usa el mismo Gato, halo y rayos de la reaparición para
    /// rescatar a la coneja. Solo ralentiza el gameplay durante la llegada;
    /// la secuencia visual avanza con tiempo no escalado y se detiene si otro
    /// sistema pausa el juego.</summary>
    public static void PlayRabbitRescue(Vector2 position, string phrase,
        System.Action completed = null, System.Action pickedUp = null)
    {
        // ====================== NUNCA MAS DE UN GATO, TAMBIEN ACA ==========
        //
        // `Play` tenia esta red desde que los gatos se juntaron por el mapa;
        // este camino, no. Y se noto igual: con la coneja muriendo en bucle
        // adentro de un Vortice, cada muerte mandaba otro Gato y ninguno se
        // iba. La causa de ese bucle esta arreglada en `EasterRabbit`, pero
        // la red va igual —es exactamente para los caminos que todavia no
        // conocemos—.
        //
        // Se limpia en vez de rechazar: un rescate es la respuesta a algo que
        // ya paso, y descartarlo dejaria a la coneja sin su gato.
        RespawnCatCinematic[] leftovers = FindObjectsOfType<RespawnCatCinematic>();
        for (int i = 0; i < leftovers.Length; i++)
        {
            if (leftovers[i] != null) Destroy(leftovers[i].gameObject);
        }

        GameObject obj = new GameObject("RescateDeConeja");
        RespawnCatCinematic sequence = obj.AddComponent<RespawnCatCinematic>();
        sequence.rabbitRescueMode = true;
        sequence.rabbitRescuePosition = position;
        sequence.rabbitRescuePhrase = phrase;
        sequence.rabbitRescueCompleted = completed;
        sequence.rabbitRescuePickedUp = pickedUp;
        sequence.StartCoroutine(sequence.RunRabbitRescue());
    }

    private IEnumerator RunRabbitRescue()
    {
        GameplayTimeScale.RequestMultiplier(this, 0.35f);

        Camera cam = Camera.main;
        float sky = rabbitRescuePosition.y + (cam != null ? cam.orthographicSize : 5f) + SkyMargin;
        BuildCat(new Vector2(rabbitRescuePosition.x, sky));

        Vector3 start = catRoot.position;
        Vector3 touch = new Vector3(rabbitRescuePosition.x, rabbitRescuePosition.y + 0.55f, 0f);
        float elapsed = 0f;
        const float descend = 1.15f;
        while (elapsed < descend)
        {
            if (GameplayTimeScale.EffectiveMultiplier > 0f)
                elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / descend);
            float eased = 1f - Mathf.Pow(1f - t, 3f);
            catRoot.position = Vector3.Lerp(start, touch, eased);
            Spin();
            yield return null;
        }

        catRoot.position = touch;
        ArrowFx.Burst(rabbitRescuePosition, 18, GoldSpark, 0.12f, 0.55f, 0.8f);
        CompleteRabbitRescuePickup();
        if (!string.IsNullOrEmpty(rabbitRescuePhrase))
        {
            phraseBubble = OverlaySpeechBubble.Show(catRoot, rabbitRescuePhrase,
                OverlaySpeechBubble.Gold, 1.4f);
            float phraseTime = 0f;
            while (phraseTime < 1.4f)
            {
                if (GameplayTimeScale.EffectiveMultiplier > 0f)
                    phraseTime += Time.unscaledDeltaTime;
                Spin();
                yield return null;
            }
            DismissPhrase();
        }

        if (catSprite != null) catSprite.sprite = CatSpriteFactory.PlayerCatBack;
        elapsed = 0f;
        const float exit = 0.8f;
        while (elapsed < exit)
        {
            if (GameplayTimeScale.EffectiveMultiplier > 0f)
            {
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                catRoot.position += Vector3.up * (4f + 18f * elapsed) * dt;
                if (UnityEngine.Random.value < 0.7f)
                    ArrowFx.Burst(catRoot.position, 1, GoldSpark, 0.09f, 0.5f, 0.25f);
            }
            Spin();
            yield return null;
        }

        GameplayTimeScale.Release(this);
        CompleteRabbitRescue();
        Destroy(gameObject);
    }

    private void CompleteRabbitRescue()
    {
        System.Action callback = rabbitRescueCompleted;
        rabbitRescueCompleted = null;
        callback?.Invoke();
    }

    private void CompleteRabbitRescuePickup()
    {
        System.Action callback = rabbitRescuePickedUp;
        rabbitRescuePickedUp = null;
        callback?.Invoke();
    }

    private void DismissPhrase()
    {
        if (phraseBubble == null) return;
        phraseBubble.Dismiss();
        phraseBubble = null;
    }

    private IEnumerator Run()
    {
        IsPlaying = true;
        SetSuspended(true);

        // UN CUADRO DE ESPERA ANTES DE MIRAR DONDE ESTA EL JUGADOR, y no es
        // decorativo. `Shop.OnRetryConfirmed` tiene VARIOS suscriptores, y uno
        // de ellos —`HoleFallHazard`— devuelve al jugador a la ultima posicion
        // firme donde estuvo parado, que es justo lo que corta el bucle de
        // revivir al borde del pozo y volver a caerse.
        //
        // `StartCoroutine` corre el cuerpo hasta el primer yield EN EL ACTO, o
        // sea todavia dentro del evento: sin esta espera, el punto de recogida
        // se leia antes de que el resto de los suscriptores terminara, y si el
        // jugador habia muerto en un hueco el gato bajaba a buscarlo a un lugar
        // donde ya no estaba. Esperando un cuadro, todos terminaron y la
        // posicion es la definitiva — venga de quien venga, hoy o el dia que
        // alguien sume otro suscriptor.
        yield return null;

        if (player == null)
        {
            IsPlaying = false;
            yield break;
        }

        // --- EL DESTINO ES DONDE QUEDO EL JUGADOR, Y NADA MAS ---
        //
        // Antes aca se buscaba "un lugar mejor" y se lo llevaba hasta ahi. Eso
        // estaba mal por dos motivos: lo dejaba lejos de donde murio —o sea
        // lejos de lo que estaba haciendo— y encima partia la cinematica en dos
        // viajes, que es de donde salia que el gato bajara vacio.
        //
        // Lo que SI se respeta es lo que hayan decidido los otros suscriptores
        // de `OnRetryConfirmed` durante el cuadro que acabamos de esperar: si
        // el jugador murio en un hueco, `HoleFallHazard` ya lo movio al ultimo
        // piso firme, y ESA es su posicion de muerte util. Leerla aca y no
        // antes es lo que hace que las dos cosas no se peleen.
        Vector2 landing = SafeLanding(player.position);

        landingPoint = landing;
        hasLanding = true;

        // --- LA CAMARA SE QUEDA CLAVADA EN EL PUNTO DE LLEGADA ---
        //
        // IMPRESCINDIBLE, y no es un detalle de pulido. La camara sigue al
        // jugador; en un segundo lo vamos a mandar al cielo para que el gato lo
        // baje cargado, y sin esto la camara se iria detras suyo y el descenso
        // entero se veria quieto. Fijandola al punto de llegada, lo que se ve
        // es lo que tiene que verse: el gato entrando desde arriba del cuadro.
        //
        // Se usa el enfoque que `CameraFollow` ya tiene para esto, sin snap:
        // la camara ya esta mirando ese punto, asi que no hay nada que saltar.
        Transform anchor = new GameObject("AnclaDeCamara").transform;
        anchor.position = new Vector3(landing.x, landing.y, 0f);

        cameraAnchor = anchor;

        focusedCamera = FindObjectOfType<CameraFollow>();
        if (focusedCamera != null) focusedCamera.FocusOn(anchor, 0.12f, false);

        // --- EL GATO ENTRA DESDE FUERA DEL CUADRO, YA CARGANDO AL JUGADOR ---
        //
        // La altura sale de la camara y no de un numero fijo: con zoom amplio,
        // una constante de 9 dejaba al gato apareciendo DENTRO de la pantalla,
        // que es el "arranca desde la posicion del jugador" del reporte.
        float skyY = landing.y + SkyHeightAbove(focusedCamera);

        BuildCat(new Vector2(landing.x, skyY));

        // Y el jugador sube con el EN EL MISMO CUADRO en que nace el gato. Sin
        // esta linea, el jugador se quedaba parado y visible en el piso
        // mientras el gato bajaba a buscarlo: aparecia por su cuenta antes de
        // que la cinematica lo depositara, que es el otro sintoma del reporte.
        PlacePlayer(new Vector2(landing.x, skyY - CarryOffset));

        // ====================== PROTEGIDO YA, EN EL AIRE ======================
        //
        // El cuerpo del jugador esta puesto en el mundo desde esta linea, con
        // su collider, bajando por una trayectoria que puede cruzar cualquier
        // cosa — una Grieta, por ejemplo, que lo electrocutaba antes de que
        // tocara el piso. El escudo del viaje tapa justo ese hueco y NO gasta
        // los tres segundos: esos siguen arrancando al aterrizar.
        RespawnImmunity.ShieldWhileReturning(playerHealth);

        // --- UN SOLO VIAJE: baja hasta que el jugador quede EXACTAMENTE en
        // "landing". El gato frena una altura de carga mas arriba, que es justo
        // lo que el jugador cuelga por debajo suyo. ---
        yield return Move(catRoot.position, new Vector2(landing.x, landing.y + CarryOffset),
            DescendSeconds, EaseOutCubic, true);

        // --- LO SUELTA: ACA, Y RECIEN ACA, VUELVE EL CONTROL ---
        PlacePlayer(landing);
        SetSuspended(false);
        IsPlaying = false;

        ReleaseCamera();
        hasLanding = false;

        ArrowFx.Burst(landing, 16, GoldSpark, 0.11f, 0.5f, 0.8f);

        // LOS TRES SEGUNDOS ARRANCAN EXACTAMENTE ACA: el gato acaba de soltarlo
        // y el control acaba de volver. Antes estaba en brazos del gato, donde
        // no lo podia tocar nadie, asi que empezar a contar durante el descenso
        // habria regalado la mitad de la gracia a una cinematica.
        //
        // La cuenta no vive aca (ver `RespawnImmunity`): el Centro usa la misma
        // y con dos copias terminarian durando distinto. Esta llamada ademas
        // SUELTA el escudo del viaje (ver `ShieldWhileReturning`).
        RespawnImmunity.GrantIfDied(playerHealth);

        // --- la frase, con el jugador ya libre ---
        //
        // UNA SOLA FRASE, Y A VECES ES OTRA. Una de cada cinco veces el gato
        // comenta CÓMO moriste en vez de darte ánimo (ver
        // `RespawnCatSpecialPhrases`); las otras cuatro dice lo de siempre.
        //
        // Se elige acá con un `if` y no sumando una segunda burbuja a
        // propósito: lo que convierte a un acompañante en un sistema de
        // diálogos es que hable de más, no que hable distinto.
        // ====================== Y CASI SIEMPRE SE CALLA ======================
        //
        // Antes hablaba en TODAS las muertes. Con lo seguido que se cae, eso
        // convertía el ánimo en un trámite: el jugador aprendía a cerrar el
        // cartel sin leerlo, y la frase que de verdad importaba pasaba junto
        // a las otras cuarenta.
        //
        // Ahora habla una de cada diez veces. Es la misma idea que ya hace
        // `MirrorShadePhrases` con sus pausas largas: lo que hace especial a
        // una frase no es cuál es, es cuánto hacía que no decía nada.
        //
        // El comentario especial (cómo moriste) sigue teniendo su propio
        // sorteo adentro de esas diez.
        string phrase = null;

        if (UnityEngine.Random.value < SpeakChance
            && !RespawnCatSpecialPhrases.TryPick(out phrase))
        {
            phrase = RespawnCatPhrases.Next();
        }

        // ====================== OJO: ACA NO VA UN `yield break` ======================
        //
        // Lo puse, y rompio el gato. Salir de la corrutina cuando no hay
        // frase se salta TODO lo que viene abajo: la salida hacia arriba y
        // el `Destroy` del final. El resultado era un gato congelado en el
        // sitio donde te revivio, que no se iba nunca; a la muerte siguiente
        // aparecia otro, y se iban juntando por el mapa.
        //
        // Y pasaba nueve de cada diez muertes, porque justamente nueve de
        // cada diez no hay frase.
        //
        // La frase es OPCIONAL; el resto de la cinematica no. Por eso se
        // saltea solo este bloque y la corrutina sigue.
        if (!string.IsNullOrEmpty(phrase))
        {
        // ====================== POR ENCIMA DEL CRISTAL ROTO ======================
        //
        // El globo del MUNDO lo dibuja la cámara, así que el efecto del
        // espejo roto lo agarraba igual que a todo lo demás: el gato te daba
        // ánimo con el texto borroso y corrido detrás del vidrio. Y el
        // momento en que te están reviviendo es justamente cuando esa frase
        // importa.
        //
        // Se perdió algo con el cambio y conviene saberlo: el globo del mundo
        // se escalaba con el zoom junto al gato y pertenecía a la escena de
        // una forma que este no. Pero un globo que pertenece a la escena y no
        // se puede leer vale menos que uno de interfaz que sí.
        phraseBubble = OverlaySpeechBubble.Show(
            catRoot, phrase, OverlaySpeechBubble.Gold, 1.5f);

        yield return new WaitForSeconds(RespawnCatPhrases.ReadSecondsFor(phrase));

        DismissPhrase();
        }

        // --- y se va para arriba ---
        yield return ExitUpwards();

        Destroy(gameObject);
    }

    // ==================================================== las partes del show

    private void BuildCat(Vector2 at)
    {
        GameObject catObj = new GameObject("Gato");
        catObj.transform.SetParent(transform, false);
        catObj.transform.position = new Vector3(at.x, at.y, 0f);
        catRoot = catObj.transform;

        // El halo y los rayos van en objetos APARTE y detrás, nunca encima de
        // la textura del gato: mismo criterio que `TrappedCat`, de donde sale
        // este aspecto. El pixel art queda intacto.
        rays = Glow("RayosDeSol", GlowSpriteFactory.Rays, RaysScale, 0.5f, -2);
        halo = Glow("Halo", GlowSpriteFactory.Halo, HaloScale, 0.7f, -1);

        GameObject body = new GameObject("Cuerpo");
        body.transform.SetParent(catRoot, false);
        body.transform.localScale = Vector3.one * 1.5f;

        catSprite = body.AddComponent<SpriteRenderer>();
        catSprite.sprite = CatSpriteFactory.PlayerCat;
        catSprite.sortingOrder = 60;
    }

    private SpriteRenderer Glow(string name, Sprite sprite, float scale, float alpha, int order)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(catRoot, false);
        obj.transform.localScale = Vector3.one * scale;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = new Color(GoldSpark.r, GoldSpark.g, GoldSpark.b, alpha);
        renderer.sortingOrder = 59 + order;

        return renderer;
    }

    private IEnumerator Move(Vector3 from, Vector2 to, float seconds, System.Func<float, float> ease, bool carrying)
    {
        float elapsed = 0f;
        Vector3 target = new Vector3(to.x, to.y, 0f);

        while (elapsed < seconds)
        {
            elapsed += Time.deltaTime;
            float t = ease(Mathf.Clamp01(elapsed / seconds));

            Vector3 at = Vector3.Lerp(from, target, t);
            catRoot.position = at;

            if (carrying) PlacePlayer(new Vector2(at.x, at.y - CarryOffset));

            Spin();
            yield return null;
        }

        catRoot.position = target;
        if (carrying) PlacePlayer(new Vector2(to.x, to.y - CarryOffset));
    }

    /// <summary>Donde murio, SI AHI SE PUEDE ESTAR PARADO; y si no, la casilla
    /// buena mas cercana.
    ///
    /// ESTE ERA EL BUG DE SALIRSE DEL MAPA, y la causa no estaba en la
    /// cinematica sino en de donde sacaba el punto.
    ///
    /// La muerte por cerca electrica manda el CADAVER a volar (ver
    /// `PlayerDeathHandler.ShockDeathRoutine`), y ese vuelo —textual en su
    /// propio comentario— "no usa fisica": el collider del jugador ya esta
    /// apagado y el cuerpo se mueve escribiendo `transform.position`. O sea
    /// que un cadaver puede terminar en lugares donde un jugador vivo no
    /// cabe: adentro de una pared, o del otro lado del borde del mapa.
    ///
    /// La cinematica leia esa posicion y la trataba como destino. El gato
    /// bajaba, depositaba al jugador adentro de la pared, le devolvia el
    /// collider — y a partir de ahi caminaba a traves de las paredes y se
    /// salia del mapa. No fallaba "a veces": fallaba exactamente cuando te
    /// mataba una Grieta cerca de un borde.
    ///
    /// Se arregla preguntando, y con el rescate que el juego YA tiene:
    /// `GridRails.NearestSafeCellCenter`, el mismo que usa
    /// `PlayerController.RescueToSafeCell` cuando un empujon deja al jugador
    /// en un lugar imposible. Una segunda forma de decidir que es piso bueno
    /// seria una segunda forma de equivocarse.
    ///
    /// EN EL CASO NORMAL NO CAMBIA NADA: si moriste parado en piso bueno —que
    /// es casi siempre— `IsCellSafe` dice que si y el punto queda intacto. El
    /// rescate solo entra cuando el cadaver termino donde no se puede estar.</summary>
    private static Vector2 SafeLanding(Vector2 wanted)
    {
        // PRIMERO LOS VORTICES. Tiene que ir antes del atajo de abajo: la
        // celda donde un Vórtice te mató es perfectamente caminable, así que
        // `IsCellSafe` decía que sí y te devolvía adentro del mismo remolino,
        // que te volvía a agarrar en cuanto se acababa la inmunidad. Y otra
        // vez. Ver `VortexEffect.PushOutOfRespawnClearance`, que es quien sabe
        // dónde hay vórtices y a cuántas cuadrículas hay que quedarse.
        wanted = VortexEffect.PushOutOfRespawnClearance(wanted);

        if (!GridRails.Ready) return wanted;
        if (GridRails.IsCellSafe(wanted)) return wanted;

        return GridRails.NearestSafeCellCenter(wanted);
    }

    /// <summary>Mueve al jugador SIN FÍSICA y con la velocidad en cero.
    ///
    /// Escribir la posición a mano y dejarle velocidad vieja al Rigidbody hace
    /// que, apenas se suelta el control, el cuerpo salga disparado hacia donde
    /// venía yendo cuando lo mataron. Se ve como un tirón y no hay forma de que
    /// el jugador lo entienda.</summary>
    private void PlacePlayer(Vector2 at)
    {
        if (player == null) return;

        // SE MUEVE EL RIGIDBODY, no solo el transform. Escribir
        // `transform.position` sobre un cuerpo dinamico deja al motor de
        // fisica con la posicion vieja hasta su proximo paso, y en ese hueco
        // el cuerpo puede resolver contactos contra paredes que ya no tiene al
        // lado. Es la misma forma de mover que usa `PlayerController` cuando
        // clava al jugador en el centro de una casilla (`rb.position`).
        if (playerBody != null)
        {
            playerBody.position = at;
            playerBody.velocity = Vector2.zero;
        }

        player.position = new Vector3(at.x, at.y, player.position.z);
    }

    private IEnumerator ExitUpwards()
    {
        // De espaldas: se va hacia arriba, o sea alejándose de la cámara.
        if (catSprite != null) catSprite.sprite = CatSpriteFactory.PlayerCatBack;

        float elapsed = 0f;
        float speed = 4f;

        while (elapsed < ExitSeconds)
        {
            elapsed += Time.deltaTime;

            // Acelera: arranca despegando y termina disparado. Eso es lo que
            // lo hace leer como "se fue" y no como "subió".
            speed += 26f * Time.deltaTime;
            catRoot.position += Vector3.up * speed * Time.deltaTime;

            if (UnityEngine.Random.value < 0.6f)
            {
                ArrowFx.Burst(catRoot.position, 1, GoldSpark, 0.09f, 0.5f, 0.25f);
            }

            Spin();
            yield return null;
        }
    }

    /// <summary>Una de cada diez muertes. Ver el comentario de arriba.</summary>
    private const float SpeakChance = 0.1f;

    private void Spin()
    {
        if (rays != null)
        {
            rays.transform.localRotation = Quaternion.Euler(0f, 0f,
                rays.transform.localEulerAngles.z + 90f * Time.deltaTime);
        }

        if (halo != null)
        {
            float pulse = 1f + Mathf.Sin(Time.time * 3.2f) * 0.18f;
            halo.transform.localScale = Vector3.one * (HaloScale * pulse);
        }
    }

    /// <summary>Cuanto mas arriba del punto de llegada tiene que nacer el gato
    /// para estar FUERA del cuadro.
    ///
    /// SE PREGUNTA A LA CAMARA EN VEZ DE SUPONERLO. La camara de este juego
    /// cambia de zoom segun si el jugador se esta moviendo (ver
    /// `CameraFollow`), asi que no hay una altura fija que sirva siempre: la
    /// constante de 9 que habia antes funcionaba con el encuadre cerrado y
    /// dejaba al gato naciendo a la vista con el encuadre abierto.</summary>
    private static float SkyHeightAbove(CameraFollow follow)
    {
        Camera cam = Camera.main;
        if (cam == null) return 9f;

        return cam.orthographicSize + SkyMargin;
    }

    // ============================================================ auxiliares

    private void SetSuspended(bool carried)
    {
        if (suspended != null)
        {
            for (int i = 0; i < suspended.Length; i++)
            {
                if (suspended[i] != null) suspended[i].enabled = !carried;
            }
        }

        if (carried && playerBody != null) playerBody.velocity = Vector2.zero;

        // EL CUERPO TAMBIEN SE APAGA MIENTRAS LO LLEVAN. El gato vuela en linea
        // recta hacia el lugar tranquilo, y esa linea puede cruzar por encima de
        // una pared: volando se ve bien, pero el collider del jugador arrastrado
        // por adentro de la pared hace que la fisica lo expulse de un empujon al
        // soltarlo. Sin collider no hay nada que expulsar, y ademas es lo que
        // corresponde: en brazos del gato no esta tocando el piso.
        if (playerCollider != null) playerCollider.enabled = !carried;
    }

    /// <summary>Red de seguridad. Si algo destruye este objeto a mitad del
    /// traslado —un cambio de escena, la tecla R— el jugador se quedaría sin
    /// control para siempre. Devolverlo acá hace que eso sea imposible.</summary>
    private void OnDestroy()
    {
        // La camara y el ancla se sueltan SIEMPRE, haya terminado bien o no:
        // una camara enfocada en un ancla destruida se queda clavada, y eso
        // no se arregla solo.
        ReleaseCamera();
        DismissPhrase();
        GameplayTimeScale.Release(this);
        if (activeCinematic == this) activeCinematic = null;

        if (rabbitRescueMode)
        {
            CompleteRabbitRescuePickup();
            CompleteRabbitRescue();
            return;
        }

        if (!IsPlaying) return;

        // Y si se corto en pleno descenso, el jugador esta en el cielo. Antes
        // de devolverle el control hay que bajarlo a donde iba, o reaparece
        // flotando arriba del mapa.
        if (hasLanding) PlacePlayer(landingPoint);

        SetSuspended(false);
        IsPlaying = false;
    }

    private void ReleaseCamera()
    {
        if (focusedCamera != null)
        {
            focusedCamera.ReleaseFocus();
            focusedCamera = null;
        }

        if (cameraAnchor != null)
        {
            Destroy(cameraAnchor.gameObject);
            cameraAnchor = null;
        }
    }

    private static float EaseOutCubic(float t)
    {
        float inv = 1f - t;
        return 1f - inv * inv * inv;
    }

    private static float EaseInOutCubic(float t)
    {
        return t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) / 2f;
    }
}
