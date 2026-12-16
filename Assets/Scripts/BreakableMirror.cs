using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Un espejo colgado en la pared que se puede romper — y que conviene no
/// romper.
///
/// ====================== ROMPERLO ES LA TRAMPA ======================
///
/// El juego entero le enseña al jugador que todo lo que tiene vida se rompe y
/// suelta algo: cajas, estantes, cofres. El espejo entra en esa costumbre y la
/// castiga. Al romperlo no suelta nada: te suelta a TI — un reflejo que no se
/// puede matar (ver `MirrorShade`) — y te deja la pantalla distorsionada hasta
/// que pagues por arreglarlo. El reflejo tampoco se va solo: vive mientras el
/// espejo siga roto.
///
/// Es deliberado que no haya ningún aviso previo. La primera vez tiene que
/// doler; a partir de la segunda, el jugador ve un espejo y decide.
///
/// ====================== Y REPARARLO CUESTA ======================
///
/// Acercarse y apretar el botón. El precio es lo que convierte romperlo en una
/// decisión con consecuencia en vez de en un susto que se pasa solo: la
/// energía que se va es energía que no se gasta en la Tienda.
///
/// EL BOTÓN ES DE INTERFAZ, no un cartel flotante en el mundo: el mismo
/// patrón que el botón de leer el libro (`KnowledgeBookPickup`). Un botón se
/// aprieta con el mouse y con la tecla E, y muestra el precio siempre —
/// alcance o no — para que el jugador sepa cuánto juntar.
///
/// ====================== CÓMO SE ROMPE SIN ESCRIBIR NADA ======================
///
/// Lleva `Health`, que es la única forma de "esto recibe daño" que este
/// proyecto tiene. Así lo rompen la flecha, la daga, las explosiones y
/// cualquier cosa que se agregue mañana, sin que este archivo se entere de
/// ninguna de ellas.
/// </summary>
[RequireComponent(typeof(Health))]
public class BreakableMirror : MonoBehaviour
{
    /// <summary>Lo que cuesta repararlo.
    ///
    /// Caro en relación a lo que da una sala, y a propósito: tiene que
    /// competir con una compra de la Tienda. Si fuera calderilla, romper
    /// espejos saldría gratis y la mecánica no existiría.</summary>
    // ====================== YA NO SE PAGA ACÁ ======================
    //
    // El precio fijo de 45 y los dos botones que lo cobraban —el de la pared
    // y el que perseguía al reflejo— se fueron enteros. El espejo ahora se
    // arregla pedazo por pedazo, clickeando el cristal roto de la pantalla
    // (ver `MirrorShardGrid`): cada pedazo tiene su propio precio sorteado y
    // cada clic paga una moneda.
    //
    // POR QUÉ ES MEJOR Y NO SOLO DISTINTO. Un botón con un precio fijo es una
    // puerta: o tenés las 45 o no tenés nada que hacer. Repartido en pedazos
    // se vuelve una obra que se puede empezar con una sola moneda, y el
    // jugador elige qué parte de su pantalla recupera primero. Esa elección
    // es lo que convierte el castigo en algo que se juega.

    /// <summary>Vida del cristal. Baja: un espejo se rompe de un golpe, no se
    /// derriba a mazazos. Lo que importa es que se pueda romper POR ACCIDENTE
    /// —un flechazo perdido, una explosión— y eso pide que sea frágil.</summary>
    private const int Glass = 6;

    /// <summary>Todos los que hay en la sala. Hace falta para contar cuántos
    /// están rotos sin barrer la escena en cada cuadro.</summary>
    private static readonly List<BreakableMirror> all = new List<BreakableMirror>();

    private Health health;
    private Health playerHealth;
    private SpriteRenderer sprite;
    private Transform player;

    private MirrorShade shade;


    private bool broken;
    private const float MagicFrameInterval = 0.22f;
    private float magicFrameTimer;
    private bool alternateMagicFrame;

    /// <summary>Cada cuánto cambia el dibujo de la electricidad del marco.
    ///
    /// ====================== LO QUE LO HACE "MAGICO" ======================
    ///
    /// El espejo volvió a su paleta violeta de fuerza enemiga (ver
    /// `MirrorSpriteFactory`), y el morado solo no alcanza: un rectángulo
    /// violeta quieto es un rectángulo violeta. Lo que lo lee como magia es
    /// que las descargas del marco SE MUEVAN.
    ///
    /// Son dos dibujos que se alternan, no una animación de muchos cuadros:
    /// a 24 x 26 píxeles, dos filamentos distintos turnándose ya dan el
    /// chisporroteo, y cada cuadro extra sería un sprite más en memoria por
    /// una diferencia que nadie puede ver.
    ///
    /// 0.22 s es a propósito un ritmo irregular contra los 60 cuadros por
    /// segundo del juego: una electricidad que late en redondo se lee como
    /// un parpadeo de interfaz, no como una descarga.</summary>
    private const float MagicFrameInterval = 0.22f;

    private float magicFrameTimer;
    private bool alternateMagicFrame;

    /// <summary>El reflejo ya cobró y está yéndose; el cristal se arregla
    /// cuando termine (ver `MirrorShade.SinkAway`).
    ///
    /// ====================== ESTO EVITA COBRAR DOS VECES ======================
    ///
    /// Los dos botones —el del espejo y el del reflejo— se aprietan también
    /// con la tecla E, y el reflejo puede estar parado justo al lado de su
    /// espejo. Sin esto, una sola E caía en los dos a la vez y el jugador
    /// pagaba 90 por un espejo de 45; peor todavía, el orden en que corren
    /// dos `Update` no está garantizado, así que habría pasado a veces sí y
    /// a veces no.
    ///
    /// Mientras esté en curso, el espejo no cobra ni muestra su botón: ya
    /// está pago.</summary>
    private bool paymentInProgress;

    /// <summary>La celda de enfrente, resuelta una sola vez: el espejo no se
    /// mueve y la cuenta toca los tilemaps.</summary>
    private Vector2 frontPoint;
    private bool frontPointKnown;

    public static BreakableMirror Create(Vector2 at)
    {
        GameObject obj = new GameObject("Espejo");
        obj.transform.position = new Vector3(at.x, at.y, 0f);

        BreakableMirror mirror = obj.AddComponent<BreakableMirror>();
        mirror.Build();

        return mirror;
    }

    private void Awake()
    {
        all.Add(this);
    }

    private void Build()
    {
        sprite = gameObject.AddComponent<SpriteRenderer>();
        sprite.sprite = MirrorSpriteFactory.Whole;

        // Por encima del muro en el que cuelga y por debajo del jugador.
        sprite.sortingOrder = 3;

        // DISPARADOR Y NO SÓLIDO, y del tamaño del cristal: la pared de atrás
        // ya es la que bloquea el paso. Este collider existe solo para que las
        // flechas y explosiones tengan algo que tocar.
        BoxCollider2D box = gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.72f, 0.78f);
        box.isTrigger = true;

        health = GetComponent<Health>();
        health.OnDied.AddListener(HandleBroken);

        // ====================== EL PERMISO VIVE ACA, NO EN CADA ATACANTE ======================
        //
        // Solo las flechas del jugador y las de su Sombra aliada pueden
        // romper un espejo. Eso ya se habia arreglado DOS VECES, y las dos
        // en `Arrow`: una compuerta en el sondeo de pared y otra en el
        // trigger. Las dos siguen puestas y funcionan.
        //
        // Y aun asi volvia, porque el permiso estaba del lado equivocado. El
        // espejo tiene `Health`, y en este juego hay un monton de cosas que
        // danian A TODO LO QUE TENGA `Health` sin preguntar de que bando es:
        // los meteoritos de la Grieta, y desde hace poco tambien los
        // escarabajos y los murcielagos (ver `RiftSwarmContact`). Cada
        // atacante nuevo de ese tipo reabria el agujero, y cerrarlo en el
        // atacante solo aguantaba hasta el siguiente.
        //
        // Invirtiendolo, el espejo es INMUNE al danio generico y la unica
        // puerta para romperlo es `Shatter()`. Quien no tiene permiso ni
        // siquiera necesita saber que existe un espejo: le pega, no pasa
        // nada, y choca contra el muro como con cualquier otra pared.
        //
        // No es inmortal: `Shatter` mata con `ignoreInvulnerability`.
        health.IsInvulnerable = true;
    }

    private void OnDestroy()
    {
        all.Remove(this);

        if (health != null) health.OnDied.RemoveListener(HandleBroken);

        // El reflejo muere con su espejo: sin espejo no hay nada que reparar
        // y un perseguidor eterno sería un castigo sin salida.
        if (shade != null) shade.Dismiss();

    }

    private void Start()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null)
        {
            player = playerObj.transform;
            playerHealth = playerObj.GetComponent<Health>();
        }

        RestoreGlass();
    }

    private void HandleBroken()
    {
        if (broken) return;

        broken = true;
        alternateMagicFrame = false;
        magicFrameTimer = 0f;
        sprite.sprite = MirrorSpriteFactory.Broken;

        ArrowFx.Burst((Vector2)transform.position, 28,
            new Color(0.78f, 0.88f, 1f), 0.12f, 0.55f, 1.1f);

        CameraFollow camera = Object.FindObjectOfType<CameraFollow>();
        if (camera != null) camera.Shake(0.2f);

        // El reflejo decide solo dónde nacer (lejos del jugador, ver
        // `MirrorShade.ChooseSpawnPoint`) y vive hasta que se repare.
        shade = MirrorShade.Spawn(transform.position, this);

        AbilityUnlockBanner.Alert("SE ROMPIÓ EL ESPEJO",
            "Toca cada pedazo para pegarlo. Cada toque cuesta una moneda.");

        // La pantalla se parte: de acá en más el jugador repara haciendo clic
        // en los pedazos.
        MirrorShatterEffect.Shatter();

    }

    private void Update()
    {
        TickMagicFrame();
        TickReflection();
    }

    /// <summary>Alterna los dos dibujos de la electricidad.
    ///
    /// Usa `Time.deltaTime` y no el sin escalar: con el juego en pausa el
    /// espejo se queda quieto, como todo lo demás. Una pared que chisporrotea
    /// detrás de un menú pausado se lee como que el juego no se pausó.</summary>
    private void TickMagicFrame()
    {
        if (sprite == null) return;

        magicFrameTimer += Time.deltaTime;
        if (magicFrameTimer < MagicFrameInterval) return;

        magicFrameTimer %= MagicFrameInterval;
        alternateMagicFrame = !alternateMagicFrame;
        sprite.sprite = broken
            ? (alternateMagicFrame ? MirrorSpriteFactory.BrokenAlternate : MirrorSpriteFactory.Broken)
            : (alternateMagicFrame ? MirrorSpriteFactory.WholeAlternate : MirrorSpriteFactory.Whole);
    }

    /// <summary>Pararse enfrente con la Sombra prendida devuelve un reflejo
    /// bugueado (ver `MirrorReflectionShades`).
    ///
    /// FUNCIONA CON EL CRISTAL ENTERO Y CON EL ROTO. Parecía más prolijo
    /// pedir que estuviera entero —un espejo roto no refleja—, pero eso
    /// convertía romperlo en la forma de apagar la trampa, y romper espejos
    /// ya es el error que este objeto castiga. Que el roto también te
    /// devuelva reflejos mientras te parás a repararlo es la tensión
    /// correcta: pagar cuesta quedarse quieto justo donde no conviene.
    ///
    /// El punto de disparo es la celda de ENFRENTE y no el espejo: el espejo
    /// está dentro del muro y el jugador nunca puede llegar a una celda de
    /// él (ver `MirrorShade.FrontOf`).</summary>
    private void TickReflection()
    {
        if (player == null) return;

        if (!frontPointKnown)
        {
            frontPoint = MirrorShade.FrontOf(transform.position);
            frontPointKnown = true;
        }

        // Dos losetas seguidas hacia el frente del espejo. El generador
        // valida que ambas sean piso transitable; el frente se obtiene de la
        // misma celda adyacente que usa el espejo para su interacción.
        Vector2 forward = frontPoint - (Vector2)transform.position;
        Vector2 secondFrontPoint = frontPoint + forward;
        // Se pasa el espejo para que el descanso sea SUYO: ver
        // `MirrorReflectionShades.Cooldown`. Sin esto, el primer espejo del
        // pasillo dejaba callados a los demas.
        MirrorReflectionShades.TryTrigger(frontPoint, secondFrontPoint,
            player.position, playerHealth, this);
    }

    /// <summary>Repara el cristal. Lo llama `MirrorGlueFade` cuando el
    /// jugador terminó de pagar todos los pedazos de la pantalla.
    ///
    /// NO COBRA NADA: el cobro ya se hizo, moneda por moneda, en cada clic
    /// sobre un pedazo. Volver a descontar acá haría pagar dos veces.</summary>
    public void RepairPaid()
    {
        if (!broken) return;

        broken = false;
        alternateMagicFrame = false;
        magicFrameTimer = 0f;
        sprite.sprite = MirrorSpriteFactory.Whole;

        // El reflejo se va hundiéndose, no de un plumazo: es la misma salida
        // que tenía cuando cobraba él, y es la señal de que se terminó.
        if (shade != null)
        {
            shade.LeaveInPeace();
            shade = null;
        }

        RestoreGlass();

        ArrowFx.Burst((Vector2)transform.position, 20,
            new Color(0.9f, 0.96f, 1f), 0.11f, 0.5f, 0.8f);

    }

    /// <summary>Todos los espejos rotos a la vez.
    ///
    /// ES UNA SOLA PANTALLA, Y DE AHÍ SALE ESTA REGLA. El cristal roto que el
    /// jugador repara es el de la pantalla, no el de un mueble en
    /// particular: si hay dos espejos rotos, los dos ensucian la misma
    /// pantalla y los pedazos que se pagan son los mismos. Repararlos por
    /// separado no se podría ni representar.
    ///
    /// Romper otro espejo vuelve a poner precio a pedazos ya pagados, hasta
    /// que haya cinco rotos (ver `MirrorShatterEffect.Reshatter`).</summary>
    public static void RepairAllBroken()
    {
        for (int i = all.Count - 1; i >= 0; i--)
        {
            if (all[i] != null && all[i].broken) all[i].RepairPaid();
        }
    }

    /// <summary>Le devuelve el cristal entero.
    ///
    /// HACE FALTA LAS DOS VECES —al nacer y al reparar— y por motivos
    /// distintos. Al nacer, porque este componente se agrega por código y la
    /// vida que trae `Health` es la del Inspector, no la de un espejo. Al
    /// reparar, porque sin esto quedaría en cero y el siguiente roce lo
    /// volvería a romper sin que el jugador entendiera por qué: habría pagado
    /// por nada.</summary>
    private void RestoreGlass()
    {
        if (health == null) return;

        // `SetMaxHealth` ya cura al maximo de paso (ver `Health`), que es
        // justo lo que hace falta en los dos casos.
        health.SetMaxHealth(Glass);
    }

    /// <summary>El espejo entero que cuelga en ese punto, si lo hay.
    ///
    /// ====================== PARA QUE LA FLECHA NO LE PEGUE AL MURO ======================
    ///
    /// La flecha decide que choco contra pared consultando el TILEMAP a lo
    /// largo del tramo que recorrio (ver `Arrow.CheckWallAhead`), y el espejo
    /// cuelga justamente en una celda de pared. Su collider es un trigger, y
    /// los triggers los resuelve el paso de fisica de Unity — que corre en su
    /// propio momento. Las dos cosas competian: unas veces ganaba el trigger y
    /// el espejo se rompia, otras ganaba el sondeo del tilemap y la flecha se
    /// clavaba en el muro con el espejo intacto. Eso era el "a veces".
    ///
    /// Con esto el sondeo pregunta primero si en esa celda hay un espejo, y
    /// deja de ser una carrera.
    ///
    /// EL RADIO ESTA MEDIDO: la celda mide uno, asi que del centro a la
    /// esquina mas lejana hay 0.707. Con 0.75 se cubre la celda entera —
    /// incluidos los rincones, que es por donde se colaba— sin alcanzar a la
    /// celda de al lado.
    ///
    /// Los ROTOS no cuentan: ahi ya no hay nada que romper y la flecha tiene
    /// que clavarse en el muro como siempre.</summary>
    public static BreakableMirror FindWholeAt(Vector2 point)
    {
        const float cellReach = 0.75f;

        BreakableMirror best = null;
        float bestDistance = cellReach;

        for (int i = 0; i < all.Count; i++)
        {
            BreakableMirror mirror = all[i];
            if (mirror == null || mirror.broken) continue;

            float distance = Vector2.Distance(point, mirror.transform.position);
            if (distance > bestDistance) continue;

            best = mirror;
            bestDistance = distance;
        }

        return best;
    }

    /// <summary>Lo rompe de una, venga de donde venga.
    ///
    /// DE UN GOLPE Y SIEMPRE, sin pasar por la vida del cristal. Un espejo no
    /// se derriba a mazazos —ya lo decia el comentario de `Glass`— y encima
    /// una flecha que le acierta y lo deja "casi roto" es el peor resultado
    /// posible: el jugador ve el impacto, no ve consecuencia y aprende que
    /// dispararle a un espejo no hace nada. La trampa solo enseña si salta a
    /// la primera.</summary>
    public void Shatter()
    {
        if (broken) return;

        // PASA POR `Health` y no llama a `HandleBroken` derecho: `OnDied` es
        // el unico camino por el que este espejo se rompe, y saltearlo
        // dejaria el cristal roto en pantalla pero con vida en el componente
        // — el siguiente flechazo lo "mataria" otra vez y `RestoreGlass` al
        // reparar encontraria un numero que no corresponde.
        // `ignoreInvulnerability` porque el espejo esta marcado inmune a
        // proposito (ver `Awake`): esta es la unica puerta que lo rompe.
        if (health != null) health.Kill("Un flechazo", true);
        else HandleBroken();
    }

    /// <summary>Cuántos siguen rotos. Ya no maneja la intensidad del efecto
    /// —eso ahora sale del precio de cada pedazo— pero `MirrorReflectionShades`
    /// y el resto del juego todavía preguntan si queda alguno.</summary>
    public static int BrokenCount
    {
        get
        {
            int count = 0;

            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && all[i].broken) count++;
            }

            return count;
        }
    }


}
