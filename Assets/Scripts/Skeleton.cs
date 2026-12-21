using System.Collections;
using UnityEngine;

/// <summary>
/// El Esqueleto: un caminante de hueso que cada tantos segundos SE ABRE y
/// descarga una rueda de huesos en 360°.
///
/// ====================== ES LA RÁFAGA DEL JUGADOR, DEL OTRO LADO ======================
///
/// Su ataque especial es, a propósito, el gemelo exacto de "Ráfaga de Huesos"
/// (`BoneBurstAbility`): N huesos repartidos en una circunferencia completa,
/// soltados uno por uno bien rápido, con el ángulo inicial sorteado para que
/// la cruz no caiga siempre igual. El jugador ya conoce esa forma de memoria
/// —es una de sus habilidades— y reconocerla saliendo de un enemigo es
/// justamente lo que hace al Esqueleto memorable: no hay que explicarle nada,
/// ya sabe que tiene que salir del círculo.
///
/// LOS HUESOS SON `EnemyProjectile`, NO `BoneProjectile`. Es la única
/// diferencia de fondo y no es negociable: el hueso del jugador busca goblins
/// (`EnemyTargeting`) y el del Esqueleto tiene que buscar al jugador y al
/// Centro. Son direcciones opuestas, y por eso el proyecto ya tiene dos
/// clases. El DIBUJO sí se comparte (`BoneProjectile.BoneSprite`): que el
/// hueso se vea idéntico es la mitad del reconocimiento.
///
/// ====================== CÓMO SE AVISA ======================
///
/// La rueda no sale de golpe: primero el Esqueleto se queda quieto y sus
/// cuencas se encienden (`WindUpSeconds`). Un ataque en 360° que no se puede
/// esquivar porque no se ve venir es una multa, no un ataque — ese segundo de
/// aviso es lo que lo convierte en algo que el jugador puede leer y esquivar
/// corriendo hacia afuera.
///
/// ====================== SE VISTE SOBRE UN GOBLIN ======================
///
/// Mismo procedimiento que la Araña (`SpiderSpawner.Dress`) y el Slime
/// (`Slime.Dress`), y por los mismos motivos documentados allá: se clona un
/// Prefab que ya tiene el cuerpo a cuerpo, el loot y la vida ajustados, y acá
/// solo se cambia lo que lo hace esqueleto. El día que alguien retoque el
/// golpe del goblin, el Esqueleto acompaña.
/// </summary>
public class Skeleton : MonoBehaviour
{
    // ---- los knobs del ataque especial ----

    /// <summary>Cada cuánto intenta la rueda, sorteado. "Random n segundos"
    /// del encargo: ancho a propósito, para que no se pueda contar.</summary>
    private static readonly Vector2 BurstIntervalRange = new Vector2(7f, 12f);

    /// <summary>El aviso: se planta y las cuencas se encienden antes de
    /// soltar. Ver el comentario de la clase.</summary>
    private const float WindUpSeconds = 0.9f;

    /// <summary>Huesos por rueda y el respiro entre uno y otro — los mismos
    /// números de base que la ráfaga del jugador, para que se vea igual.</summary>
    // ====================== CUANTOS HUESOS, POR DIFICULTAD ======================
    //
    // Era un número fijo de 8. Ahora la dificultad lo decide: Difícil tira el
    // DOBLE que Normal y Fácil la MITAD, pedido así.
    //
    // Lo que NO cambia con la dificultad es que sean dos vueltas (ver
    // `BurstRoutine`): esa es la forma del ataque y tiene que leerse igual en
    // los tres niveles. Lo que cambia es qué tan tupida queda la rueda.
    private const int BoneCountNormal = 8;

    private static int BoneCount
    {
        get
        {
            switch (GameDifficulty.Current)
            {
                case DifficultyLevel.Facil: return BoneCountNormal / 2;
                case DifficultyLevel.Dificil: return BoneCountNormal * 2;
                default: return BoneCountNormal;
            }
        }
    }

    /// <summary>Lo que pega cada hueso, escalado por dificultad.</summary>
    private static float BoneDamageScale()
    {
        switch (GameDifficulty.Current)
        {
            case DifficultyLevel.Facil: return 0.6f;
            case DifficultyLevel.Dificil: return 1.8f;
            default: return 1f;
        }
    }

    /// <summary>Cuánto espera entre la ida y la vuelta.
    ///
    /// MENOS DE UN SEGUNDO, pedido así, y es lo que las une: con más tiempo
    /// se leerían como dos ataques seguidos en vez de uno solo que barre en
    /// las dos direcciones. Con esto, el jugador que esquivó la primera
    /// vuelta todavía está celebrando cuando llega la segunda.</summary>
    private const float BetweenSweepsSeconds = 0.75f;
    private const float IntervalBetweenBones = 0.05f;

    // ====================== LA RAFAGA DE CALAVERAS ======================
    //
    // El OTRO ataque del Esqueleto: una descarga de calaveras flotantes en
    // todas las direcciones, todas a la vez.
    //
    // ====================== POR QUE ALTERNA Y NO TIENE RELOJ PROPIO ======================
    //
    // El pedido dice mantener "el aviso/telegraph, el rango, el tiempo de
    // preparación y la cadencia del ataque actual salvo que se necesite una
    // ventana de preparación separada". No se necesita: lo que cambia es QUE
    // sale, no CUANDO. Así que el disparador, el rango, el aviso de las
    // cuencas encendidas y el intervalo sorteado son los mismos de siempre, y
    // al soltar se elige uno de los dos ataques.
    //
    // Un segundo reloj habría significado dos ataques pudiendo salir juntos y
    // un esqueleto que dispara el doble — una subida de dificultad que nadie
    // pidió.
    //
    // ====================== Y SALE TODA JUNTA ======================
    //
    // "Una sola ráfaga simultánea, no una rueda de disparos espaciados": la
    // rueda de huesos existe y es lo contrario de esto (sale de a uno, con
    // dos barridos). Las calaveras salen en el mismo cuadro, sin corrutina ni
    // esperas, y por eso se lee como una descarga y no como un barrido.

    /// <summary>Cuántas calaveras. Más que huesos a propósito: lo que tiene
    /// que leerse es "muchas, a la vez", y con ocho no se distingue de la
    /// rueda. Se escala con la dificultad por el mismo camino que los huesos
    /// (`BoneCount`), para no inventar una segunda tabla.</summary>
    private static int SkullCount => BoneCount * 2;

    /// <summary>Despacio: la mitad de lo que corre un hueso. Son cosas que
    /// FLOTAN, y el pedido original lo dice — a la velocidad del hueso se
    /// leerían como huesos de otro color.
    ///
    /// SUBIO UN 50% (L3-03): "que vayan más rápido, a 1.5x de lo actual".
    /// Venía de 2.3, que a cinco segundos de vida no alcanzaba a cruzar una
    /// sala grande. Sigue siendo la mitad del hueso (7), así que la lectura
    /// de "esto flota" no se pierde.</summary>
    private const float SkullSpeed = 3.45f;

    /// <summary>Cuánto se bambolea de lado, en unidades de mundo, y cuántos
    /// ciclos hace por unidad recorrida. Media losa de vaivén cada dos losas
    /// de avance: se ve ondular sin que deje de leerse hacia dónde va.</summary>
    private const float SkullWaveAmplitude = 0.42f;
    private const float SkullWaveFrequency = 0.5f;

    /// <summary>Lo transparente que queda adentro de la piedra. No cero: una
    /// calavera invisible atravesando un muro es una calavera que aparece de
    /// la nada del otro lado.</summary>
    private const float SkullGhostAlpha = 0.25f;

    /// <summary>Y ahora el reloj es solo un TOPE.
    ///
    /// Lo que termina el vuelo de un cráneo es cruzar el borde de la cámara
    /// (ver `EnemyProjectile.exitsTheView`), porque el pedido es que "salgan
    /// completamente de escena" y cuántos segundos hacen falta para eso
    /// depende del tamaño de la sala, que cambia con cada mapa.
    ///
    /// Ocho segundos a 3.45 son casi veintiocho losas: más que cualquier sala
    /// del juego. Si el cráneo llega al borde antes —lo normal— se va ahí
    /// mismo.</summary>
    private const float SkullLifetime = 8f;

    /// <summary>Más grandes que un hueso: son cráneos, y a 0.34 de escala un
    /// cráneo de 28 píxeles no se lee.</summary>
    private const float SkullScale = 0.5f;

    /// <summary>Y NO GIRAN. Un hueso gira porque lo tiraron; una calavera que
    /// levita mirando hacia donde va es otra cosa, y el giro la volvería un
    /// hueso más.</summary>
    private const float SkullSpin = 0f;

    /// <summary>El morado de la levitación. El violeta de las Grietas, que es
    /// el color que este juego ya usa para lo que no es de este lado.</summary>
    private static readonly Color SkullTrail = new Color(0.62f, 0.26f, 0.85f);

    /// <summary>Y suelta estela seguido: es lo que comunica que flota. El
    /// hueso deja 0.4 de probabilidad por cuadro; esto, casi siempre.</summary>
    private const float SkullTrailChance = 0.85f;

    /// <summary>El violeta claro de la magia, el par del de arriba. Es el
    /// mismo juego de dos morados que usan la electrocución de las Grietas y
    /// el fuego mágico: con uno solo la estela es una mancha plana.</summary>
    private static readonly Color SkullTrailPale = new Color(0.86f, 0.72f, 1f);

    private const float BoneSpeed = 7f;
    private const float BoneHitRadius = 0.3f;
    /// <summary>Cuánto vive un hueso. 1.6s a 7 u/s son ~11 celdas: pasa el
    /// rango en que se dispara la rueda (7) y se apaga antes de cruzar la
    /// pantalla. Estaba en 2.6s, o sea 18 celdas — más que la cámara entera,
    /// así que un hueso podía pegarte desde fuera de cuadro, viniendo de un
    /// esqueleto que nunca viste (medido en `Tools/sim_esqueleto.py`).</summary>
    private const float BoneLifetime = 1.6f;
    private const float BoneScale = 0.34f;
    private const float BoneSpin = 400f;

    /// <summary>Pega menos que su cuerpo a cuerpo: son ocho a la vez y el
    /// jugador solo puede comerse uno o dos si reacciona.</summary>
    // TRES VECES MAS FUERTE, pedido así: antes eran 3-5 y pasa a 9-15, y la
    // dificultad escala eso todavía más.
    private const int BoneMinDamage = 9;
    private const int BoneMaxDamage = 15;

    /// <summary>Solo tira la rueda si hay a quién: sin nadie cerca sería una
    /// animación para el vacío, y el jugador la vería desde lejos gastada.</summary>
    private const float BurstTriggerRange = 7f;

    private static readonly Color BoneTrail = new Color(0.86f, 0.85f, 0.78f);
    private static readonly Color SocketGlow = new Color(0.42f, 0.95f, 0.86f);

    private GoblinAI body;
    private Health health;
    private SpriteRenderer sprite;
    private Transform player;

    private float burstTimer;
    private float windUpRemaining;
    private bool firing;

    /// <summary>Si fue ESTE componente el que plantó al cuerpo.
    ///
    /// `SetMovementSuppressed` es un booleano compartido, no un contador: lo
    /// usan también las maldiciones (`CursedEnemy`) y los jefes
    /// (`BossAreaSlam`). Soltar uno que no se puso le devolvería el
    /// movimiento a un enemigo que otra cosa dejó quieto a propósito — y eso
    /// se ve como una maldición que no funciona.</summary>
    private bool suppressedByMe;

    /// <summary>Se le cuelga a un cuerpo ya instanciado. Idempotente, igual
    /// que `SpiderAI.Ensure`.</summary>
    public static Skeleton Ensure(GameObject owner)
    {
        if (owner == null) return null;

        Skeleton skeleton = owner.GetComponent<Skeleton>();
        if (skeleton == null) skeleton = owner.AddComponent<Skeleton>();

        return skeleton;
    }

    private void Awake()
    {
        body = GetComponent<GoblinAI>();

        health = GetComponent<Health>();
        sprite = GetComponent<SpriteRenderer>();

        burstTimer = Random.Range(BurstIntervalRange.x, BurstIntervalRange.y);
    }

    // ====================== LA DERIVA DE FLOTAR ======================
    //
    // La Calavera flota, y en T-pose no tiene ciclo de paso (ver
    // `SkeletonSpriteFactory`). Sin nada que la mueva se veria como una
    // calcomania arrastrada por el mapa.
    //
    // DOS FRECUENCIAS DISTINTAS, una por eje, y a proposito: con la misma en
    // las dos sale un circulo o una diagonal, las dos formas que se leen como
    // mecanicas. Con periodos que no encajan, el recorrido nunca se repite
    // igual y el ojo lo lee como estar suspendido.
    private const float DriftX = 0.07f;
    private const float DriftY = 0.09f;
    private const float DriftSpeedX = 1.3f;
    private const float DriftSpeedY = 2.1f;

    private Vector3 drift;
    private float driftPhase = -1f;

    /// <summary>La deriva se suma DESPUES de que `GoblinAI` escribio la
    /// posicion del cuadro, y por eso va en `LateUpdate`: en `Update` seria
    /// una carrera entre dos componentes del mismo objeto, y el orden entre
    /// ellos no esta definido.
    ///
    /// Se RESTA la de ayer antes de sumar la de hoy. Sin eso cada cuadro
    /// apilaria su desplazamiento sobre el anterior y la Calavera se iria
    /// flotando hasta el borde del mapa.
    ///
    /// Que el collider se mueva con ella es correcto —flota de verdad— y son
    /// menos de un decimo de losa, muy por debajo del margen con el que el
    /// pathfinding da por alcanzado un punto.</summary>
    private void LateUpdate()
    {
        // Cada una con su fase: dos Calaveras flotando sincronizadas se leen
        // como una animacion en bucle, no como dos bichos.
        if (driftPhase < 0f) driftPhase = Random.Range(0f, 10f);

        transform.position -= drift;

        if (health != null && health.CurrentHealth > 0)
        {
            driftPhase += Time.deltaTime;

            drift = new Vector3(
                Mathf.Sin(driftPhase * DriftSpeedX) * DriftX,
                Mathf.Cos(driftPhase * DriftSpeedY) * DriftY,
                0f);
        }
        else
        {
            // Muerta se queda quieta: un cadaver que sigue flotando se lee
            // como que no termino de morirse.
            drift = Vector3.zero;
        }

        transform.position += drift;
    }

    private void Update()
    {
        if (body == null || health == null || health.CurrentHealth <= 0) return;

        // El piso está limpio: no hay a quien pegarle (ver `PeacefulMode`).
        if (PeacefulMode.Active) return;

        // Un Esqueleto convertido por una Flecha de Luz pelea del otro lado;
        // su rueda de huesos sale por el canal de aliado (ver el final de
        // `ThrowBone`), pero el disparador sigue siendo el mismo.
        if (firing) return;

        if (windUpRemaining > 0f)
        {
            windUpRemaining -= Time.deltaTime;

            // El brillo del aviso crece hasta soltar.
            if (sprite != null)
            {
                float t = 1f - Mathf.Clamp01(windUpRemaining / WindUpSeconds);
                sprite.color = Color.Lerp(Color.white, SocketGlow, t * 0.55f);
            }

            if (windUpRemaining <= 0f) ReleaseChosenAttack();

            return;
        }

        burstTimer -= Time.deltaTime;
        if (burstTimer > 0f) return;

        if (!AnyoneNear())
        {
            // No se gasta la rueda contra el vacío: se reintenta enseguida y
            // sale apenas alguien entre en rango.
            burstTimer = 0.5f;
            return;
        }

        burstTimer = Random.Range(BurstIntervalRange.x, BurstIntervalRange.y);
        windUpRemaining = WindUpSeconds;

        // ROTA, no sortea. Sorteándolo, dos o tres rachas seguidas del mismo
        // ataque son normales y el jugador no llega a aprender que hay tres;
        // rotando, los tres llegan siempre.
        turnIndex = (turnIndex + 1) % AttackOrder.Length;

        // Se planta para avisar: la rueda sale de un esqueleto QUIETO.
        body.SetMovementSuppressed(true);
        suppressedByMe = true;
    }

    private bool AnyoneNear()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }

        if (player != null
            && Vector2.Distance(player.position, transform.position) <= BurstTriggerRange)
        {
            return true;
        }

        // El Centro también cuenta: en la Ronda de Asalto es el blanco.
        GameObject center = GameObject.FindWithTag("EnergyCenter");
        return center != null
            && Vector2.Distance(center.transform.position, transform.position) <= BurstTriggerRange;
    }

    /// <summary>La rueda: `BoneCount` huesos repartidos en 360°, soltados uno
    /// por uno. Calcada de `BoneBurstAbility.BurstRoutine`, ángulo inicial
    /// sorteado incluido.</summary>
    private System.Collections.IEnumerator BurstRoutine()
    {
        firing = true;

        int bones = BoneCount;
        float angleStep = 360f / bones;
        float startAngle = Random.Range(0f, 360f);

        ArrowFx.Burst(transform.position, 18, SocketGlow, 0.12f, 0.5f, 0.6f);

        // ====================== DOS VUELTAS, UNA DE IDA Y UNA DE VUELTA ======================
        //
        // La primera barre de 0 a 360 y la segunda de 360 a 0. No es "el
        // ataque dos veces": es el mismo barrido devolviéndose, y por eso
        // castiga lo contrario que la ida. Esquivar la primera vuelta
        // moviéndose en el sentido del barrido te deja justo delante de la
        // segunda — hay que leer hacia dónde gira.
        //
        // La pausa corta entre las dos (`BetweenSweepsSeconds`) es lo único
        // que las separa, y tiene que ser corta: con más, se leen como dos
        // ataques y el truco se pierde.
        for (int sweep = 0; sweep < 2; sweep++)
        {
            int direction = sweep == 0 ? 1 : -1;

            for (int i = 0; i < bones; i++)
            {
                // Si lo matan a mitad de la rueda, la rueda se corta. Un
                // cadáver que sigue escupiendo huesos es el clásico efecto
                // huérfano.
                if (health == null || health.CurrentHealth <= 0)
                {
                    firing = false;
                    if (sprite != null) sprite.color = Color.white;
                    ReleaseMovement();
                    yield break;
                }

                float angleRad = (startAngle + angleStep * i * direction) * Mathf.Deg2Rad;
                ThrowBone(transform.position,
                    new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)));

                if (i < bones - 1) yield return new WaitForSeconds(IntervalBetweenBones);
            }

            if (sweep == 0)
            {
                ArrowFx.Burst(transform.position, 12, ArcaneAura.Glow, 0.12f, 0.4f, 0.5f);
                yield return new WaitForSeconds(BetweenSweepsSeconds);
            }
        }

        firing = false;
        if (sprite != null) sprite.color = Color.white;
        ReleaseMovement();
    }

    // ====================== TRES ATAQUES, UN SOLO RELOJ ======================
    //
    // La rueda de huesos, la descarga de calaveras y la bola de fuego púrpura
    // salen por turno del MISMO disparador: el mismo rango, el mismo aviso de
    // las cuencas encendidas y el mismo intervalo sorteado.
    //
    // Un reloj por ataque habría significado tres ataques pudiendo salir
    // juntos y un Esqueleto que dispara el triple — una subida de dificultad
    // que nadie pidió.
    // ====================== Y EL FUEGO SALE LA MITAD DE SEGUIDO ======================
    //
    // Pedido (L2-21): "reduce a la mitad la probabilidad actual de que el
    // esqueleto elija el ataque de fuego púrpura. (...) No reducir la
    // probabilidad de las demás acciones ni cambiar el cooldown global".
    //
    // La rotación era de tres turnos —rueda, calaveras, fuego— así que el
    // fuego salía 1 de cada 3. La vuelta ahora es de seis y el fuego aparece
    // UNA vez: 1 de cada 6, exactamente la mitad.
    //
    // Y ese sexto que el fuego suelta no se reparte: se lo queda la rueda de
    // huesos, el ataque más barato de los tres. Las calaveras se quedan en 2
    // de 6, que es el mismo 1 de 3 que tenían — ninguna acción baja, que es
    // lo que el pedido pide, y la dificultad no sube por la puerta de atrás.
    //
    // El ORDEN importa tanto como la cuenta: el fuego va al final de la vuelta
    // y las calaveras quedan separadas entre sí, así que entre dos campos de
    // fuego siempre pasan cinco ataques y el jugador nunca ve dos seguidos.
    private static readonly int[] AttackOrder = { 0, 1, 0, 1, 0, 2 };

    private int turnIndex;

    private void ReleaseChosenAttack()
    {
        switch (AttackOrder[turnIndex])
        {
            case 1:
                SkullVolley();
                return;

            case 2:
                if (PurpleFire != null)
                {
                    // Sobre la celda del jugador: es un ataque de zona, y una
                    // zona que cae donde no hay nadie no es un ataque.
                    if (sprite != null) sprite.color = Color.white;
                    ReleaseMovement();

                    PurpleFire.DropOn(player != null
                        ? (Vector2)player.position : (Vector2)transform.position);
                    return;
                }

                // Sin la pieza del fuego, cae a la rueda: nunca un turno
                // perdido.
                break;
        }

        StartCoroutine(BurstRoutine());
    }

    private SkeletonPurpleFire purpleFire;

    private SkeletonPurpleFire PurpleFire
    {
        get
        {
            if (purpleFire != null) return purpleFire;

            purpleFire = GetComponent<SkeletonPurpleFire>();
            if (purpleFire == null) purpleFire = gameObject.AddComponent<SkeletonPurpleFire>();

            return purpleFire;
        }
    }

    /// <summary>La descarga: una calavera por vez, repartidas en 360 grados.
    ///
    /// ESCALONADAS Y NO TODAS JUNTAS. Salían en el mismo cuadro, y así el
    /// ataque se leía como una explosión: doce calaveras apareciendo a la vez
    /// no dejan ver de dónde salió ninguna. De a una cada 45 milésimas se ve
    /// el abanico abrirse, que es lo que el jugador necesita para elegir por
    /// dónde salir.
    ///
    /// Y POR ESO HAY CORRUTINA, con el costo que eso trae: la ráfaga puede
    /// quedar a medias si lo matan en el medio. Se comprueba la vida en cada
    /// paso —igual que la rueda de huesos— así que un esqueleto muerto deja
    /// de emitir en vez de terminar la tanda desde un cadáver.</summary>
    private void SkullVolley()
    {
        if (health == null || health.CurrentHealth <= 0) return;
        StartCoroutine(SkullVolleyRoutine());
    }

    private IEnumerator SkullVolleyRoutine()
    {
        int skulls = SkullCount;
        float startAngle = Random.Range(0f, 360f);
        float step = 360f / skulls;
        for (int i = 0; i < skulls; i++)
        {
            if (health == null || health.CurrentHealth <= 0) yield break;
            float angle = (startAngle + step * i) * Mathf.Deg2Rad;
            ThrowSkull(SkullLaunchOrigin(), new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
            yield return new WaitForSeconds(0.045f);
        }
        if (sprite != null) sprite.color = Color.white;
        ReleaseMovement();
    }

    /// <summary>Cuánto espacio libre necesita la calavera para nacer, en
    /// unidades. La mitad de su radio de golpe: lo que hace falta para que no
    /// aparezca ya metida en la piedra.</summary>
    private const float SkullSpawnClearance = 0.18f;

    /// <summary>De dónde sale la calavera.
    ///
    /// ====================== LA ALTURA ES VISUAL; EL LUGAR, FÍSICO ======================
    ///
    /// Que salga de la cabeza y no de los pies es una decisión de DIBUJO: se
    /// ve bien y dice quién la tiró. Pero el punto de salida también es el
    /// lugar donde el proyectil empieza a existir y a chocar, y la cabeza del
    /// esqueleto está medio cuerpo más arriba que su casilla — pegado a una
    /// pared por abajo, esa altura cae dentro de la piedra de la fila de
    /// arriba, y la calavera nace trabada.
    ///
    /// Así que la altura se PIDE y se baja si no entra: se prueba desde la
    /// cabeza hacia el cuerpo y se usa el primer punto libre. En campo abierto
    /// —que es casi siempre— sale de la cabeza igual que antes; pegado a una
    /// pared, sale un poco más abajo en vez de salir mal.
    ///
    /// Se mide contra la capa de obstáculos, que es el mismo criterio con el
    /// que el goblin arquero decide si puede disparar (ver
    /// `SunNinjaTargets.ObstacleMask`, que es donde quedó escrita esa capa).</summary>
    private Vector2 SkullLaunchOrigin()
    {
        Vector2 body = transform.position;
        if (sprite == null) return body;

        Vector2 head = (Vector2)sprite.bounds.center
            + Vector2.up * sprite.bounds.extents.y * 0.65f;

        for (float t = 1f; t > 0.01f; t -= 0.25f)
        {
            Vector2 probe = Vector2.Lerp(body, head, t);
            if (Physics2D.OverlapCircle(probe, SkullSpawnClearance,
                SunNinjaTargets.ObstacleMask) == null) return probe;
        }

        return body;
    }

    private void ThrowSkull(Vector2 origin, Vector2 dir)
    {
        GameObject go = new GameObject("CalaveraDelEsqueleto");
        EnemyProjectile skull = go.AddComponent<EnemyProjectile>();

        // MISMO DAÑO Y MISMOS BLANCOS que el hueso: el pedido dice "conserva
        // el daño y los objetivos válidos del proyectil enemigo actual", así
        // que la cuenta es la de `ThrowBone` sin tocar nada.
        float scale = BoneDamageScale();
        int minDamage = Mathf.Max(1, Mathf.RoundToInt(BoneMinDamage * scale));
        int maxDamage = Mathf.Max(minDamage, Mathf.RoundToInt(BoneMaxDamage * scale));

        skull.Launch(origin, dir, SkullSpeed, minDamage, maxDamage, BoneHitRadius,
            SkullLifetime, SkeletonSpriteFactory.SkullSprite, SkullScale, SkullSpin,
            SkullTrail, SkullTrailChance, "Calavera del Esqueleto",
            sprite != null ? sprite.sprite : null);

        // Y acá empieza a flotar: onda lateral y fantasma en la piedra. Ver
        // `EnemyProjectile.ConfigureFloating` — es por instancia, el hueso de
        // la rueda sigue volando como siempre.
        skull.ConfigureFloating(SkullWaveAmplitude, SkullWaveFrequency,
            SkullGhostAlpha, SkullTrailPale);

        if (body != null && body.IsConvertedAlly) skull.MarkAsFiredByAlly();
    }

    private void ThrowBone(Vector2 origin, Vector2 dir)
    {
        GameObject go = new GameObject("HuesoDelEsqueleto");
        EnemyProjectile bone = go.AddComponent<EnemyProjectile>();

        // El daño base ya es el triple del original; la dificultad lo mueve
        // encima de eso.
        float scale = BoneDamageScale();
        int minDamage = Mathf.Max(1, Mathf.RoundToInt(BoneMinDamage * scale));
        int maxDamage = Mathf.Max(minDamage, Mathf.RoundToInt(BoneMaxDamage * scale));

        bone.Launch(origin, dir, BoneSpeed, minDamage, maxDamage, BoneHitRadius,
            BoneLifetime, BoneProjectile.BoneSprite, BoneScale, BoneSpin, BoneTrail,
            0.4f, "Hueso del Esqueleto",
            sprite != null ? sprite.sprite : null);

        // Si este bicho cambió de bando, su tiro también (ver
        // `EnemyProjectile.MarkAsFiredByAlly`) — mismo criterio que el
        // disparo del Vampiro en `GoblinAI.FireRangedAttack`.
        if (body != null && body.IsConvertedAlly) bone.MarkAsFiredByAlly();
    }

    private void ReleaseMovement()
    {
        if (!suppressedByMe) return;

        suppressedByMe = false;
        if (body != null) body.SetMovementSuppressed(false);
    }

    private void OnDestroy()
    {
        // Si lo matan plantado durante el aviso, el cuerpo no puede quedarse
        // con el movimiento suprimido — da igual que esté muriendo, porque la
        // conversión por Flecha de Luz reusa el mismo objeto.
        ReleaseMovement();

        // Y SE LIBERA EL CUPO. Sin esto el contador de vivos del spawner solo
        // sube: dos esqueletos muertos y no vuelve a salir ninguno en toda la
        // partida. Va en `OnDestroy` y no en un "al morir" porque también
        // tiene que contar la descarga de la escena — el mismo cinturón que
        // `Slime.ResetAliveCount`, pero por cuerpo.
        SkeletonSpawner.NotifyGone();
    }
}
