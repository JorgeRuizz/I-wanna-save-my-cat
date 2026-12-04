using UnityEngine;

/// <summary>
/// Quién decide cuándo sale un Esqueleto.
///
/// SALE DE LAS ESCALERAS, COMO EL SLIME, y no de las Grietas: el Esqueleto no
/// es horda, es una interrupción. Que suba por un agujero que el jugador ya
/// cruzó diez veces sin mirar es lo que lo hace sentir una irrupción y no otro
/// bicho de la tanda — mismo criterio y mismas piezas que `SlimeSpawner`
/// (`LadderSpawns`, `EnemySpawnLaunch`), para que salir de un hueco se vea
/// igual venga lo que venga.
///
/// SE CLONA DEL GOBLIN. Su Prefab ya trae el cuerpo a cuerpo, el loot y la
/// vida ajustados a la dificultad de ESTA partida; acá se le cambia solo lo
/// que lo hace esqueleto (dibujo, un poco más lento y duro, y su rueda de
/// huesos). El día que alguien retoque el goblin, el Esqueleto acompaña — que
/// es exactamente lo que se quiere.
///
/// DE A POCOS Y ESPACIADOS. Su ataque especial llena la pantalla de huesos;
/// tres esqueletos sincronizados no se leen como tres enemigos, se leen como
/// una pared de proyectiles sin salida.
/// </summary>
[DisallowMultipleComponent]
public class SkeletonSpawner : MonoBehaviour
{
    /// <summary>Cada cuánto se tira la moneda y con qué probabilidad sale.
    /// Lento a propósito, igual que la Araña: tiene que ser un
    /// acontecimiento, no parte del tránsito.</summary>
    private static readonly Vector2 IntervalRange = new Vector2(18f, 30f);
    private const float SpawnChance = 0.55f;

    /// <summary>Cuántos pueden estar vivos a la vez. Ver el comentario de la
    /// clase: el tope es de diseño, no técnico.</summary>
    private const int MaxAlive = 2;

    /// <summary>La primera ronda en la que puede aparecer. No en la primera:
    /// la rueda de huesos solo se lee como escalada si antes hubo una ronda
    /// normal con la que compararla (mismo criterio que la Araña).</summary>
    private const int FirstRound = 2;

    private const float MinPlayerDistance = 5f;
    private const float MaxPlayerDistance = 14f;
    private const float ClimbHeight = 1.6f;

    private static int alive;
    private static Transform player;

    private float timer;

    /// <summary>Se instala solo, en cada carga de escena.
    ///
    /// LAS DOS COSAS HACEN FALTA, y es la lección que ya está escrita en
    /// `SpiderSpawner.Install`: `RuntimeInitializeOnLoadMethod` corre UNA sola
    /// vez por sesión, y este juego recarga la misma escena para cambiar de
    /// nivel, para morir y para reintentar — sin el enganche a `sceneLoaded`,
    /// el spawner desaparecía en la primera recarga y no volvía nunca.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        InstallNow();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InstallNow();
    }

    private static void InstallNow()
    {
        // Los estáticos sobreviven a la recarga; los cuerpos que contaban, no.
        // Sin esto, un nivel nuevo empezaría creyendo que el cupo está lleno y
        // no saldría ningún Esqueleto nunca más.
        alive = 0;
        player = null;

        if (FindObjectOfType<SkeletonSpawner>() != null) return;

        GameObject obj = new GameObject("SkeletonSpawner");
        obj.AddComponent<SkeletonSpawner>();
    }

    /// <summary>Lo llama el propio Esqueleto al morir o al descargarse la
    /// escena: sin esto el cupo quedaría tapado para siempre.</summary>
    public static void NotifyGone()
    {
        alive = Mathf.Max(0, alive - 1);
    }

    private void Awake()
    {
        timer = Random.Range(IntervalRange.x, IntervalRange.y);
    }

    private void Update()
    {
        // En el tutorial no, nunca: el techo es una secuencia guionada y un
        // esqueleto suelto no enseña nada. Se pregunta acá y no al instalar
        // porque el techo y el nivel 1 son la misma escena separadas por un
        // flag (misma razón que en `SlimeSpawner`).
        if (TutorialLevel.IsActive) return;
        if (LadderSpawns.Count == 0) return;
        if (CurrentRound() < FirstRound) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = Random.Range(IntervalRange.x, IntervalRange.y);

        if (alive >= MaxAlive) return;
        if (Random.value > SpawnChance) return;

        TrySpawnFromLadder();
    }

    private static int CurrentRound()
    {
        RoundManager rounds = FindObjectOfType<RoundManager>();
        return rounds != null ? rounds.CurrentRound : 1;
    }

    private bool TrySpawnFromLadder()
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) return false;

            player = playerObj.transform;
        }

        Vector2 hole;
        if (!LadderSpawns.TryPickNear(player.position, MinPlayerDistance,
                MaxPlayerDistance, out hole))
        {
            return false;
        }

        GoblinAI prefab = WaveManager.FindPrefabForType("goblin");
        if (prefab == null) return false;

        GoblinAI bodyObject = Instantiate(prefab, new Vector3(hole.x, hole.y, 0f),
            Quaternion.identity);
        if (bodyObject == null) return false;

        Dress(bodyObject);
        alive++;

        // Sube por la escalera, igual que un refuerzo. VA DESPUÉS DE VESTIRLO:
        // `EnemySpawnLaunch.Begin` se guarda la escala del transform en ese
        // momento como la escala "real" a la que crece durante el vuelo, así
        // que puesto antes el Esqueleto terminaría el vuelo con el tamaño del
        // goblin en vez del suyo (la lección está escrita en `SlimeSpawner`).
        bodyObject.gameObject.AddComponent<EnemySpawnLaunch>()
            .SetupClimb(bodyObject.ObstacleTilemaps, ClimbHeight);

        return true;
    }

    /// <summary>Convierte el clon de goblin en Esqueleto: el dibujo, los
    /// números propios y su rueda de huesos.</summary>
    private static void Dress(GoblinAI body)
    {
        body.name = "Esqueleto";

        // EL DIBUJO. Mismo procedimiento que la Araña y el Slime, y por los
        // mismos motivos documentados allá: el goblin trae su propio animador
        // (un `SpriteSheetAnimator`, no un `Animator` de Unity) y los dos
        // implementan `IEnemyAnimator`, así que dejar cualquiera de los dos
        // puesto hace que el cuerpo se siga dibujando como un goblin encima
        // del esqueleto.
        Animator unityAnimator = body.GetComponent<Animator>();
        if (unityAnimator != null) Destroy(unityAnimator);

        SpriteSheetAnimator sheet = body.GetComponent<SpriteSheetAnimator>();
        if (sheet != null) DestroyImmediate(sheet);

        ProceduralSpriteAnimator sprites = body.GetComponent<ProceduralSpriteAnimator>();
        if (sprites == null) sprites = body.gameObject.AddComponent<ProceduralSpriteAnimator>();

        sprites.ForceKind(ProceduralEnemyKind.Skeleton);
        body.UseProceduralAnimator();

        // Y el cuerpo se cambia en el acto, sin esperar al primer cambio de
        // animación: si no, se ve un goblin durante el vuelo de la escalera.
        SpriteRenderer renderer = body.GetComponent<SpriteRenderer>();
        if (renderer != null) renderer.sprite = SkeletonSpriteFactory.Still;

        // MÁS LENTO Y MÁS DURO QUE UN GOBLIN. Es lo que lo hace jugable: un
        // enemigo que llena la pantalla de huesos cada tantos segundos no
        // puede además alcanzarte caminando, o no habría forma de salir del
        // círculo. Lento se le escapa, y por eso aguanta más.
        body.MultiplyMoveSpeed(0.72f);

        // ====================== TRES VECES MAS DURO ======================
        //
        // Era 1.6 veces un goblin. Pedido: tres veces lo que era, o sea 4.8.
        // Tiene sentido con lo que hace — un enemigo que barre la pantalla
        // entera con huesos DOS veces seguidas (ver `Skeleton.BurstRoutine`)
        // no puede caer en tres dagazos, o el ataque nunca se llega a ver.
        Health health = body.GetComponent<Health>();
        if (health != null) health.SetMaxHealth(Mathf.RoundToInt(health.MaxHealth * 4.8f));

        // ====================== EL COLLIDER TIENE QUE SER DEL ESQUELETO ======================
        //
        // El cuerpo se clona de un goblin, y con el viene su collider: un
        // circulo de radio 0.16 centrado en el pivote. En un goblin eso cubre
        // casi todo el bicho; en la Calavera, que mide 1.75 losas y tiene el
        // pivote EN LOS PIES, cubre nada mas los tobillos.
        //
        // De ahi el defecto reportado: un flechazo a la altura de las piernas
        // la atravesaba sin tocarla. No era punteria — arriba de los tobillos
        // no habia con que chocar.
        //
        // SE REDIMENSIONA, NO SE REEMPLAZA. `GoblinAI` se guarda su collider
        // en el `Awake` —que ya corrio— y lo usa despues (el Vortice le
        // cambia el `isTrigger`): cambiarlo por otro componente le dejaria la
        // referencia colgando.
        //
        // Las medidas salen del sprite y no de numeros sueltos: alto 1 unidad
        // local (28 pixeles a 28 por unidad) con el pivote en 0.07, asi que
        // el centro del cuerpo esta a 0.43 del pivote. El radio se amplía para
        // cubrir el cuerpo completo a la escala 2 del prefab; el valor previo
        // dejaba fuera el pecho y parte de la cabeza, y las flechas parecían
        // atravesar al Esqueleto.
        CircleCollider2D hitbox = body.GetComponent<CircleCollider2D>();
        if (hitbox != null)
        {
            const float pivotY = 0.07f;      // SkeletonSpriteFactory.FeetPivot
            const float spriteHeight = 1f;   // Size / pixelsPerUnit

            hitbox.offset = new Vector2(hitbox.offset.x,
                spriteHeight * 0.5f - pivotY);

            hitbox.radius = spriteHeight * 0.48f;
        }

        // ====================== LA BARRA, SOBRE LA CABEZA ======================
        //
        // Estaba en 0.1 y a escala 1: a la altura del PECHO y tan finita como
        // la de un slime chico. En un bicho de casi dos losas eso se leia
        // como la barra de otra cosa que pasaba por detras.
        //
        // Ahora va arriba del todo y mas gruesa, a la medida de su porte.
        //
        // EL 1.78 ESTA MEDIDO, no estimado. Con el pivote en los pies (ver
        // `SkeletonSpriteFactory.FeetPivot`, 0.07) el `transform` queda en el
        // piso, asi que la coronilla esta a (1 - 0.07) x 1.75 de porte =
        // 1.63 sobre el. Mi primer intento puso la barra en 1.15 y quedaba
        // DENTRO del cuerpo — lo cazo `Tools/sim_calavera.py`, que compara la
        // altura de la barra contra la de la cabeza en vez de confiar en el
        // numero escrito.
        //
        // Y AL FINAL, siempre: se arma midiendo el cuerpo, y recien ahora el
        // cuerpo mide lo que va a medir (ver `GoblinAI.RebuildHealthBar`).
        body.RebuildHealthBar(1.9f, new Vector2(0f, 1.78f));

        // ====================== LA MAGIA MORADA ======================
        //
        // El mismo efecto que la mesa de apuestas (ver `ArcaneAura`), pedido
        // asi: electricidad morada emanandole del contorno. Es lo que lo
        // separa de un esqueleto cualquiera y lo emparenta con la magia de
        // las Grietas.
        ArcaneAura.AttachToWorld(body.transform, 0.55f, 11);

        Skeleton.Ensure(body.gameObject);
    }
}
