using UnityEngine;

/// <summary>
/// Lo que pasa con la energia que el jugador no llego a gastar: al morir, se
/// le escapa del cuerpo en todas direcciones.
///
/// ====================== LA ENERGIA SE DESCUENTA AL SALIR ======================
///
/// Es la regla que evita duplicarla. En el mismo momento en que las monedas
/// salen volando, `Currency` se queda en cero: lo que antes era un numero en
/// el HUD ahora son objetos en el piso. Recoger una la devuelve, y las que se
/// pierdan en un hueco se perdieron de verdad.
///
/// Sin ese descuento el estallido seria un duplicador: el jugador conservaria
/// su energia Y podria juntar las monedas.
///
/// ====================== POR QUE NO USA EL ESPARCIDO DE SIEMPRE ======================
///
/// `PickupBase` ya esparce el botin, pero lo hace interpolando hacia un
/// destino que ELIGE validando que sea piso firme (`ResolveScatterTarget`).
/// Para el botin normal eso es lo correcto —una moneda que cae en un pozo es
/// una moneda que el jugador nunca va a poder juntar y se siente injusto— y
/// para esto es exactamente lo contrario de lo pedido: aca algunas TIENEN que
/// perderse.
///
/// Asi que estas monedas se mueven solas: velocidad, rebote contra las
/// paredes y rozamiento. Y lo primero que hacen es cancelar el esparcido de
/// la clase base, porque dos sistemas moviendo el mismo objeto es el objeto
/// temblando entre dos destinos.
/// </summary>
public static class DeathEnergyBurst
{
    /// <summary>Cuantas monedas salen, como minimo y como maximo.
    ///
    /// SE REPARTE EL TOTAL ENTRE ELLAS en vez de sacar una por unidad de
    /// energia: con mil de energia guardada, una moneda por unidad serian mil
    /// objetos con fisica propia en el cuadro mas cargado de la partida.
    /// Cada moneda lleva su valor escrito (`CoinPickup.Setup`), que es para lo
    /// que ese campo existe.</summary>
    private static readonly Vector2Int CoinCount = new Vector2Int(6, 16);

    /// <summary>La fuerza del estallido, en unidades por segundo.
    ///
    /// ====================== ARRANCA EN 5 Y NO EN 2.5 ======================
    ///
    /// El minimo importa mas que el maximo. Con 2.5 de piso, y multiplicando
    /// por una intensidad que en Facil con un rasguño baja a 0.48, habia
    /// monedas saliendo a 1.2 unidades por segundo: no se leen como expulsadas,
    /// se leen como soltadas. Y el encargo pide justamente lo contrario — una
    /// perdida repentina, todo saliendo disparado.
    ///
    /// El abanico 5-11 mantiene la variedad (unas llegan al doble de lejos que
    /// otras, que es lo que hace que el monton se abra) sin que ninguna
    /// gotee.</summary>
    private static readonly Vector2 SpeedRange = new Vector2(5f, 11f);

    /// <summary>El techo y el piso de la velocidad REAL, despues de
    /// multiplicar por la intensidad.
    ///
    /// ====================== HACEN FALTA PORQUE LA INTENSIDAD MULTIPLICA MUCHO ======================
    ///
    /// Y esto se me habia pasado: la velocidad sorteada no es la velocidad
    /// final, se multiplica por `intensity`, que es el producto de tres cosas
    /// (dificultad × que tan mortal fue el golpe × azar). Sus extremos son 0.48
    /// y 3.375, o sea que multiplica por siete entre el caso mas flojo y el mas
    /// fuerte.
    ///
    /// Sin topes, los 11 de arriba se convertian en 37 unidades por segundo:
    /// con el rozamiento de abajo son 76 celdas de recorrido y 4.1 segundos
    /// rodando — mas de lo que el menu de Game Over espera antes de congelar
    /// (`Shop.GameOverPauseDelay`), asi que esas monedas se quedaban clavadas
    /// en el aire. Y por el otro lado, los 5 se convertian en 2.4: un goteo.
    ///
    /// Con el techo en 12.5 la mas rapida frena en 1.39 s, holgada dentro de la
    /// ventana. La intensidad sigue mandando en todo el tramo de en medio, y
    /// sobre todo sigue mandando en CUANTAS monedas salen, que es donde de
    /// verdad se ve lo violenta que fue la muerte.</summary>
    private const float MinLaunchSpeed = 5f;
    private const float MaxLaunchSpeed = 12.5f;

    /// <summary>Cuanto multiplica la dificultad. Mas dura, mas violento: en
    /// Dificil la muerte tiene que doler tambien de mirar.</summary>
    private static float DifficultyScale(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Dificil: return 1.35f;
            case DifficultyLevel.Facil: return 0.75f;
            default: return 1f;
        }
    }

    /// <summary>Y cuanto multiplica el golpe que lo mato, medido contra su
    /// vida maxima.
    ///
    /// UN GOLPE QUE SE PASA DE LARGO REVIENTA MAS. Morir de un rasguño con un
    /// punto de vida es distinto de morir de un mazazo que te saca la barra
    /// entera, y el estallido lo cuenta: la fraccion que el golpe representa
    /// sobre la vida maxima estira la fuerza hasta el doble.</summary>
    private static float LethalScale(int lethalDamage, int maxHealth)
    {
        if (maxHealth <= 0) return 1f;

        float fraction = Mathf.Clamp01(lethalDamage / (float)maxHealth);
        return Mathf.Lerp(0.8f, 2f, fraction);
    }

    /// <summary>Suelta la energia no gastada. Devuelve cuanta salio.
    ///
    /// NO HACE NADA SI NO HAY NADA QUE PERDER: sin energia guardada no hay
    /// estallido, que es lo correcto — el efecto cuenta una perdida, y no
    /// perder nada no se cuenta.</summary>
    /// <summary>UN ESTALLIDO POR MUERTE, Y NO MAS.
    ///
    /// El encargo lo pide expresamente: "evitar que el mismo evento de muerte
    /// procese el descuento o la expulsion mas de una vez".
    ///
    /// Hoy `Health` ya corta la segunda muerte por su cuenta (`TakeDamage` y
    /// `Kill` vuelven temprano con la vida en cero), asi que esto es un
    /// cinturon ademas de los tirantes. Va igual porque el costo de
    /// equivocarse aca no es cosmetico: un segundo estallido descontaria una
    /// energia que ya no esta y duplicaria las monedas del piso.</summary>
    private static bool spilledThisDeath;

    /// <summary>Rearma el estallido para la proxima muerte. La llama
    /// `PlayerDeathHandler` cuando el jugador vuelve a estar jugable.</summary>
    public static void ResetForNewLife()
    {
        spilledThisDeath = false;
    }

    public static int Spill(Vector2 origin, int lethalDamage, int maxHealth)
    {
        if (spilledThisDeath) return 0;

        int total = Currency.Amount;
        if (total <= 0) return 0;

        CoinPickup prefab = LootDropperBase.FindSharedCoinPrefab();
        if (prefab == null) return 0;

        // Se marca RECIEN ACA, despues de los dos motivos por los que el
        // estallido puede no ocurrir. Marcarlo arriba dejaria la muerte
        // "gastada" sin que hubiera pasado nada, y una muerte sin energia no
        // tiene por que consumir el unico estallido de la siguiente.
        spilledThisDeath = true;

        float intensity = DifficultyScale(GameDifficulty.Current)
            * LethalScale(lethalDamage, maxHealth)
            * Random.Range(0.8f, 1.25f);

        int count = Mathf.Clamp(
            Mathf.RoundToInt(Random.Range(CoinCount.x, CoinCount.y + 1) * intensity),
            1, Mathf.Min(CoinCount.y * 2, total));

        // EL DESCUENTO VA PRIMERO. Ver el comentario de la clase: si algo
        // fallara al crear las monedas, es preferible que la energia se haya
        // perdido a que el jugador se quede con ella Y con las monedas.
        Currency.Add(-total);

        // El reparto: todas llevan lo mismo y la primera se queda con el
        // resto, para que la suma cierre exacta.
        int each = total / count;
        int remainder = total - each * count;

        for (int i = 0; i < count; i++)
        {
            int value = each + (i == 0 ? remainder : 0);
            if (value <= 0) continue;

            SpawnCoin(prefab, origin, value, intensity);
        }

        ArrowFx.Burst(origin, 24, new Color(1f, 0.85f, 0.35f), 0.12f, 0.6f, 1.2f);

        return total;
    }

    private static void SpawnCoin(CoinPickup prefab, Vector2 origin, int value, float intensity)
    {
        CoinPickup coin = Object.Instantiate(prefab, origin, Quaternion.identity);
        coin.Setup(value);

        // El esparcido de la clase base se apaga: lo mueve el estallido.
        coin.CancelScatter();

        float angle = Random.Range(0f, Mathf.PI * 2f);

        float speed = Mathf.Clamp(
            Random.Range(SpeedRange.x, SpeedRange.y) * intensity,
            MinLaunchSpeed, MaxLaunchSpeed);

        EnergyBurstCoin burst = coin.gameObject.AddComponent<EnergyBurstCoin>();
        burst.Launch(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed);
    }
}

/// <summary>
/// Una moneda del estallido: vuela, rebota contra las paredes, se va
/// frenando, y si termina en un hueco o fuera del mapa se pierde.
///
/// ====================== SE MUEVE SOLA, SIN RIGIDBODY ======================
///
/// Se integra a mano en vez de pedirle un `Rigidbody2D` al motor, y hay dos
/// razones. La primera es que la moneda ya tiene un collider de recogida
/// (`PickupBase`) y darle cuerpo fisico la haria empujar al jugador y a los
/// enemigos justo en el peor momento. La segunda es que las paredes de este
/// juego no son todas colliders: el tilemap manda, y quien lo sabe leer es
/// `LavaTerrain` — el mismo juez que ya usan las telarañas, las flechas y el
/// fuego.
///
/// ====================== Y SE PIERDE DE VERDAD ======================
///
/// Si se detiene sobre un hueco, o se va mas alla del borde del mapa, se
/// destruye. Eso es lo que el encargo pide expresamente, y es tambien lo que
/// le da peso al estallido: si todas se pudieran juntar, morir no costaria
/// energia, costaria el paseo de ir a buscarla.
/// </summary>
public class EnergyBurstCoin : MonoBehaviour
{
    /// <summary>Cuanto conserva de su velocidad en cada rebote. Menos de la
    /// mitad: una moneda que rebota como pelota de goma se lee como un error
    /// de fisica, no como metal contra piedra.</summary>
    private const float BounceDamping = 0.45f;

    /// <summary>Y cuanto pierde por segundo rodando. Alto: tiene que frenar
    /// en un segundo o dos, no seguir deslizandose.
    ///
    /// SUBIO DE 4.5 A 9 PORQUE LA VELOCIDAD SUBIO. Una moneda lanzada a S con
    /// rozamiento f recorre S²/(2f) y tarda S/f en parar: con los 11 nuevos y
    /// los 4.5 viejos serian 13 celdas y 2.4 segundos de deslizamiento, o sea
    /// monedas todavia rodando cuando el juego ya se pauso. Con 9 son 6.7
    /// celdas y 1.2 segundos — entran holgadas en la ventana de 2.5 que el
    /// menu de Game Over espera antes de congelar (ver `Shop.OpenForRetry`).
    /// Medido en `Tools/sim_estallido.py`.</summary>
    private const float Friction = 9f;

    /// <summary>Por debajo de esto se considera quieta.</summary>
    private const float StopSpeed = 0.25f;

    /// <summary>Cuanto puede alejarse del punto donde nacio antes de darse
    /// por perdida. Es el "salir del mapa" del encargo: mas alla de esto ya
    /// no hay nivel.</summary>
    private const float LostDistance = 40f;

    /// <summary>Tope de tiempo volando, por si queda atrapada rebotando en un
    /// rincon. Un seguro, no la via normal.</summary>
    private const float MaxFlightSeconds = 6f;

    private Vector2 velocity;
    private Vector2 origin;
    private float flying;
    private bool settled;

    public void Launch(Vector2 initialVelocity)
    {
        velocity = initialVelocity;
        origin = transform.position;
        CoinPickup coin = GetComponent<CoinPickup>();
        if (coin != null) coin.SetAirborneDepth(true);
    }

    /// <summary>El slime puede atrapar una moneda en vuelo. Se detiene la
    /// simulación antes de parentarla para que no siga moviéndola desde su
    /// propio Update.</summary>
    public void CancelForCarry()
    {
        settled = true;
        Destroy(this);
    }

    private void Update()
    {
        if (settled) return;

        flying += Time.deltaTime;

        Step();

        if (settled) return;

        if (velocity.magnitude <= StopSpeed || flying >= MaxFlightSeconds) Settle();
    }

    /// <summary>Un paso de movimiento, con rebote.
    ///
    /// SE PRUEBAN LOS DOS EJES POR SEPARADO, y eso no es un detalle: rebotando
    /// con el vector entero, una moneda que roza una esquina sale despedida
    /// hacia atras por donde vino. Probando x e y por separado, una pared
    /// vertical invierte solo la x y la moneda se desliza a lo largo de ella,
    /// que es lo que hace una moneda de verdad.</summary>
    private void Step()
    {
        Vector2 position = transform.position;
        Vector2 step = velocity * Time.deltaTime;

        Vector2 tryX = new Vector2(position.x + step.x, position.y);
        if (LavaTerrain.IsBlocked(tryX))
        {
            velocity.x = -velocity.x * BounceDamping;
            step.x = 0f;
        }

        Vector2 tryY = new Vector2(position.x + step.x, position.y + step.y);
        if (LavaTerrain.IsBlocked(tryY))
        {
            velocity.y = -velocity.y * BounceDamping;
            step.y = 0f;
        }

        Vector2 nextPosition = new Vector2(position.x + step.x, position.y + step.y);
        float distance = Vector2.Distance(position, nextPosition);
        int samples = Mathf.Max(1, Mathf.CeilToInt(distance / 0.15f));
        for (int i = 0; i <= samples; i++)
        {
            Vector2 sample = Vector2.Lerp(position, nextPosition, i / (float)samples);
            if (!LavaTerrain.IsHole(sample)) continue;
            transform.position = new Vector3(sample.x, sample.y, transform.position.z);
            Lose();
            return;
        }

        transform.position = new Vector3(nextPosition.x, nextPosition.y, transform.position.z);

        // El rozamiento, igual en los dos ejes.
        velocity = Vector2.MoveTowards(velocity, Vector2.zero, Friction * Time.deltaTime);

        // Demasiado lejos: se fue del mapa.
        if (((Vector2)transform.position - origin).sqrMagnitude > LostDistance * LostDistance)
        {
            Lose();
        }
    }

    /// <summary>Ya freno. Si quedo sobre piso, se queda para que la junten; si
    /// quedo sobre un hueco, se la trago el vacio.</summary>
    private void Settle()
    {
        if (settled) return;

        // ====================== NINGUNA MONEDA SE QUEDA EN UNA PARED ======================
        //
        // Pasa de verdad y no es raro: trepar paredes es una mecanica de este
        // juego, asi que el jugador puede morirse ADENTRO de un muro y las
        // monedas estallan desde ahi. Tambien alcanza con morir pegado a una
        // esquina y que un rebote la meta.
        //
        // Antes la moneda que frenaba en una pared se PERDIA. Es peor que el
        // defecto visual: el jugador pierde energia por donde estaba parado
        // cuando lo mataron, que no es una decision suya.
        //
        // Ahora se desliza a la celda pisable mas cercana — el mismo rescate
        // que usan `PlayerController.RescueToSafeCell` y el goblin que el
        // Vortice dejo afuera. Solo se pierde si no hay ninguna cerca, que es
        // lo que de verdad significa haber caido al vacio.
        if (!LavaTerrain.IsLandable(transform.position))
        {
            Vector2 rescued = GridPathfinder.FindNearestWalkable(transform.position,
                GridPathfinder.SceneObstacles(), 6);

            if (!LavaTerrain.IsLandable(rescued))
            {
                Lose();
                return;
            }

            transform.position = new Vector3(rescued.x, rescued.y, transform.position.z);
        }

        settled = true;

        // Se va este componente y la moneda vuelve a ser una moneda normal.
        CoinPickup coin = GetComponent<CoinPickup>();
        if (coin != null)
        {
            coin.ClearBurstLanding();
            coin.SetAirborneDepth(false);
        }
        Destroy(this);
    }

    /// <summary>Se perdio. Un polvito oscuro y nada mas: lo que paso es que
    /// algo se fue, no que exploto.</summary>
    private void Lose()
    {
        if (settled) return;
        settled = true;
        ArrowFx.Burst(transform.position, 4, new Color(0.55f, 0.48f, 0.3f), 0.08f, 0.25f, 0.2f);
        Destroy(gameObject);
    }
}
