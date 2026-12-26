using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Puerta física que lleva al siguiente nivel — reemplaza al viejo botón
/// "Avanzar de Nivel" de la Tienda (que solo recargaba la escena a cambio de
/// monedas, ver Shop.cs). Mismo patrón de interacción que un Cofre en modo
/// Purchasable (rango + tecla + texto flotante) pero sin costo: la
/// condición es tener abiertos TODOS los candados, uno por Grieta del nivel
/// (`Rifts`, mismo array que `WaveManager`/`LevelExitController`) — cada uno
/// requiere la llave del guardián de esa Grieta y, si el desafío asociado es
/// jugable, su victoria persistente (ver SpawnPointObjective, LockProgress y
/// AbilityBookProgress). Arriba de la puerta se arma solo, por código, un HUD en
/// el mundo con un ícono de candado por Grieta, teñido del color propio de
/// cada una — se ve a simple vista cuántos faltan y cuáles ya están.
/// </summary>
public class LevelExitDoor : MonoBehaviour
{
    [SerializeField] private float interactRange = 1.2f;
    [SerializeField] private KeyCode interactKey = KeyCode.E;
    [SerializeField] private TextMesh promptLabel;
    [SerializeField] private string unlockedPrompt = "Bajar (E)";
    [Tooltip("Nombre de la escena del próximo nivel. Vacío = recarga la escena actual (mismo comportamiento placeholder que tenía el viejo botón de la Tienda) — así se puede probar el flujo completo de punta a punta antes de tener un segundo nivel armado de verdad.")]
    [SerializeField] private string nextSceneName = "";
    [Tooltip("Qué nivel de juego es ESTE (1, 2, 3...) — se lo pasa a ChakraProgress.NotifyLevelCleared al abrir la puerta, para que el Chakra que corresponda suba de nivel, y es la clave con la que se guarda/lee el ranking de tiempos de este nivel (ver LevelRanking). Cada nivel nuevo que se arme tiene que poner su propio número acá.")]
    [SerializeField] private int gameLevelNumber = 1;

    /// <summary>Qué nivel se está jugando. Es el PISO, no el campo de arriba.
    ///
    /// ====================== POR QUE EL CAMPO YA NO DECIDE ======================
    ///
    /// Avanzar de nivel recarga LA MISMA ESCENA (ver `Advance`), así que ese
    /// `1` serializado volvía a valer 1 en el piso 2. Y como
    /// `ChakraProgress.NotifyLevelCleared` solo sube cuando el número es mayor
    /// que el máximo alcanzado, limpiar el piso 2 no registraba nada: el piso 3
    /// era inalcanzable y el ranking guardaba todos los tiempos bajo "nivel 1".
    ///
    /// El piso ya lo lleva `EnergyCenterBallLibrary.CurrentFloor`, derivado del
    /// mismo `ChakraProgress` que esto alimenta. Preguntarle a él es la única
    /// forma de que las dos cuentas no se desfasen.
    ///
    /// El campo se queda porque el Prefab lo serializa y sacarlo sería tocar el
    /// Prefab para nada; ya no decide nada.</summary>
    private int GameLevelNumber => FloorProgression.Floor;

    [Header("Resultados al completar (cronómetro + ranking local, ver LevelTimer/LevelRanking)")]
    [SerializeField] private float resultsDisplayDuration = 5f;

    [Header("Grietas de este nivel — un candado por cada una, mismo array que WaveManager/LevelExitController")]
    [SerializeField] private SpawnPointObjective[] rifts;

    [Header("Condición extra para abrir — con los candados no alcanza: hay que además traer el Centro de Energía cerca (ver EnergyCenterEffects, que mientras esté en este rango sube de voltaje y le salen rayos a cada candado YA abierto, como aviso visual de esta condición)")]
    [SerializeField] private float energyCenterRequiredRange = 3.5f;

    [Tooltip("Cuánto tarda el Centro de Energía en forzar los candados una vez que llega a la puerta, en segundos. Ver UpdateDoorHack: no es una traba, es el lugar donde la escena ocurre — el único momento del piso en el que el jugador no está peleando ni buscando nada.")]
    [SerializeField] private float doorHackSeconds = 13f;

    /// <summary>Pública para que `EnergyCenterEffects` use el MISMO número
    /// al decidir cuándo animarse — así las dos mitades de la condición
    /// (la de verdad, acá, y el aviso visual, allá) nunca pueden
    /// desincronizarse por tener cada una su propio valor.</summary>
    public float EnergyCenterRequiredRange => energyCenterRequiredRange;
    public bool AreRequiredBooksDelivered => AllRequiredBooksDelivered();

    /// <summary>True once this floor's rift list has been supplied either by
    /// the scene or by ProceduralLevelGenerator. A null list is treated as
    /// still being assembled so the HUD does not disappear during a floor
    /// transition.</summary>
    public bool RiftConfigurationReady => rifts != null;

    /// <summary>There is still rift progress to resolve if a placed rift is
    /// alive or finishing its break animation. Uses the actual floor list,
    /// not a HUD counter or the number of spawn points cached by a wave.</summary>
    public bool HasRiftProgress
    {
        get
        {
            if (!RiftConfigurationReady) return true;

            foreach (SpawnPointObjective rift in rifts)
            {
                if (rift == null || !rift.gameObject.activeInHierarchy) continue;
                if (rift.IsAlive || rift.IsResolutionPending) return true;
            }

            return false;
        }
    }

    private List<EnergyCenterEffects> energyCenters;
    private readonly List<int> requiredBookGames = new List<int>();
    private SpriteRenderer[] knowledgeIcons;
    private bool[] lastInsertedKeyState;
    private bool knowledgeRequirementsInitialized;

    /// <summary>Usado por `ProceduralLevelGenerator` — mismo motivo que
    /// `WaveManager.SetSpawnPoints`: las Grietas de un nivel procedural se
    /// crean en runtime, así que no se pueden arrastrar a mano en este
    /// array desde el Inspector. Llamado desde el `Awake` del generador
    /// (que corre antes por `DefaultExecutionOrder`), siempre antes de que
    /// `Start` arme los íconos de candado acá abajo.</summary>
    public void SetRifts(SpawnPointObjective[] newRifts)
    {
        rifts = newRifts;
        knowledgeRequirementsInitialized = false;
    }

    [Header("Pasillo de salida")]
    [Tooltip("Prendido, abrir la puerta NO pasa de nivel: solo la destraba (se corre de en medio) y el jugador tiene que seguir caminando hasta el trigger del final del pasillo. Lo prende solo `ProceduralLevelGenerator` cuando arma ese pasillo; apagado (el default) la puerta pasa de nivel al abrirla, que es como funcionaba antes y como sigue funcionando en cualquier escena armada a mano sin pasillo.")]
    [SerializeField] private bool requiresWalkThrough;
    // Separado del bool serializado de recorrido: solo el generador procedural
    // lo prende, así los pasillos hechos a mano y el tutorial no heredan este
    // requisito de libros accidentalmente.
    private bool requiresKnowledgeBooks;
    [SerializeField] private string openedPrompt = "El paso está libre — sigue subiendo";

    [Tooltip("Tilemap de referencia para convertir la posición de esta puerta a una celda de la grilla — mismo criterio que GridPathfinder, PaidRoomDoor y los Cofres. Se autocompleta buscando \"Tilemap\".")]
    [SerializeField] private Tilemap pathfindingGrid;

    /// <summary>La celda que esta puerta tiene anotada como bloqueada, si
    /// alguna. Se guarda la celda ANOTADA y no se recalcula al desanotar: el
    /// generador mueve la puerta al armar el nivel, y desanotar la de "ahora"
    /// dejaría la vieja bloqueada para siempre. Mismo cuidado que
    /// `LootDropperBase.OnDestroy`.</summary>
    private Vector3? registeredCell;

    private bool isOpened;

    /// <summary>Si los barrotes ya bajaron. Lo mira `EnergyCenterEffects` para
    /// dejar de tirarle rayos a candados que ya cedieron.</summary>
    public bool IsOpened => isOpened;
    private bool hasAdvanced;

    /// <summary>La llama `ProceduralLevelGenerator` después de tallar el
    /// pasillo de salida y poner el `LevelExitTrigger` al fondo.</summary>
    public void EnableWalkThrough()
    {
        SetWalkThroughEnabled(true);
    }

    /// <summary>El generador lo fija en cada armado, también cuando no pudo
    /// crear el pasillo. Así una escena reutilizada no conserva el estado del
    /// nivel anterior.</summary>
    public void SetWalkThroughEnabled(bool enabled)
    {
        requiresWalkThrough = enabled;
        requiresKnowledgeBooks = enabled;
        knowledgeRequirementsInitialized = false;
    }

    /// <summary>Destraba la puerta: saca su collider sólido de en medio para
    /// que se pueda pasar, y la deja dibujada como abierta.</summary>
    private void Open()
    {
        isOpened = true;
        lastDoorOpenState = true;

        if (!hasCustomSprite && spriteRenderer != null) StartCoroutine(LowerBarsRoutine());
        else RefreshDoorSprite();

        foreach (Collider2D col in GetComponents<Collider2D>())
        {
            if (!col.isTrigger) col.enabled = false;
        }

        if (exitBookshelf != null) exitBookshelf.OpenAsExit();

        RefreshBlocking();
    }

    /// <summary>ANOTA (O DESANOTA) LA CELDA DE LA PUERTA EN LA GRILLA.
    ///
    /// EL COLLIDER SOLO NO ALCANZABA, y ése era el bug del Centro de Energía
    /// atravesando la puerta cerrada. Esta puerta bloqueaba de una sola forma:
    /// con su collider sólido. Eso frena al jugador y a los goblins, que son
    /// cuerpos físicos de verdad, y NO frena al Centro: el Centro no tiene
    /// Rigidbody y su collider es un trigger (ver `EnergyCenterEffects`), así
    /// que para la física no existe. Se mueve escribiendo su posición a mano y
    /// lo único que le dice dónde NO puede entrar es la grilla — ver
    /// `EnergyCenterEffects.CanStep`, que pregunta `IsWalkableWorld`.
    ///
    /// O sea que la puerta estaba cerrada para todo el mundo menos para lo
    /// único que se mueve a empujones. Un dagazo, o el golpe de un goblin, y el
    /// Centro cruzaba los barrotes como si no estuvieran.
    ///
    /// Anotarla en `DynamicObstacles` la vuelve sólida para TODO lo que
    /// consulta la grilla a la vez, sin tocar ninguna física: el Centro
    /// empujado, el Centro arrastrado por el Lazo Eléctrico, su Esquiva (ver
    /// `EnergyCenterDodge`) y el pathfinding de los enemigos, que hasta ahora
    /// también creía que por ahí se pasaba.
    ///
    /// SE ANOTA EL CENTRO DE LA CELDA, NO `transform.position`. El generador
    /// la coloca con `MoveToCellBase`, que apoya la BASE del dibujo en el piso:
    /// el pivote queda corrido hacia arriba y puede caer en la celda de arriba.
    /// Mismo motivo y mismo arreglo que en `LootDropperBase.RefreshObstacleCell`.</summary>
    private void RefreshBlocking()
    {
        if (pathfindingGrid == null) return;

        if (registeredCell.HasValue)
        {
            DynamicObstacles.Unregister(registeredCell.Value, pathfindingGrid);
            registeredCell = null;
        }

        if (isOpened) return;

        Vector3 center = pathfindingGrid.GetCellCenterWorld(pathfindingGrid.WorldToCell(transform.position));

        DynamicObstacles.Register(center, pathfindingGrid);
        registeredCell = center;
    }

    private void OnDestroy()
    {
        if (!registeredCell.HasValue || pathfindingGrid == null) return;

        // Si no se desanotara, la celda quedaría bloqueada para siempre: el
        // registro es estático y sobrevive al cambio de nivel, y la puerta del
        // nivel siguiente se planta en otro lado.
        DynamicObstacles.Unregister(registeredCell.Value, pathfindingGrid);
    }

    [Header("HUD de candados — fila armada sola arriba de la puerta")]
    [SerializeField] private float lockIconSpacing = 0.4f;
    [SerializeField] private float lockIconYOffset = 1.1f;
    [SerializeField] private float lockIconScale = 0.4f;
    [SerializeField] private int lockIconSortingOrder = 5;

    [Header("Sprite de la puerta — vacío = generado por código (arco de piedra, se ilumina de dorado con todos los candados abiertos)")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    /// <summary>Donde esta la fila de candados, en mundo. La usa el infinito
    /// del librero para tirarle su cuerda (ver `BookshelfInfinity`): el
    /// circuito cerrado se conecta con los candados, y esa conexion tiene que
    /// apuntar a donde el jugador los ve, no al centro de la puerta.</summary>
    public Vector3 LockRowPosition =>
        transform.position + Vector3.up * lockIconYOffset;

    /// <summary>Lo ANCHO que es la fila de candados, de borde a borde, en
    /// unidades de mundo.
    ///
    /// Se expone por lo mismo que la posicion: el infinito del librero se
    /// dibuja justo encima y tiene que medir lo mismo que los tres candados
    /// juntos (ver `BookshelfInfinity`). Calculado y no escrito a mano — si
    /// el espaciado o el tamanio de los candados cambian, el infinito los
    /// sigue.</summary>
    /// <summary>Si la fila de candados ya existe.
    ///
    /// HACE FALTA POR EL ORDEN DE ARRANQUE: la fila se arma en `Start` (ver
    /// `BuildLockIcons`), y Unity no promete en que orden corren dos objetos
    /// distintos. Quien pregunte el ancho antes de eso se lleva el ancho de
    /// UN candado en vez del de los tres — y como el infinito del librero se
    /// mide una sola vez, se quedaria chico para siempre.</summary>
    public bool LocksReady => lockIcons != null && lockIcons.Length > 0;

    public float LockRowWidth
    {
        get
        {
            int count = lockIcons != null ? lockIcons.Length : 0;
            if (count <= 0) return lockIconScale;

            return (count - 1) * lockIconSpacing + lockIconScale;
        }
    }

    /// <summary>Alto de un candado, para saber cuanto despegar lo que se
    /// ponga encima de la fila.</summary>
    public float LockIconHeight => lockIconScale;

    private Transform player;
    private SpriteRenderer[] lockIcons;
    private bool[] lastUnlockedState;
    private bool lastDoorOpenState;
    private bool hasCustomSprite;
    private Bookshelf exitBookshelf;

    /// <summary>Oculta la puerta antigua detrás del librero y mantiene a este
    /// como el punto visual de salida; llaves, victoria y apertura siguen
    /// usando la lógica existente de esta puerta.</summary>
    public void SetBookshelfExit(Bookshelf shelf, Vector2 openingDirection)
    {
        exitBookshelf = shelf;
        if (exitBookshelf != null)
        {
            exitBookshelf.SetAsExitDisplay(openingDirection);
            Vector3 shelfPosition = exitBookshelf.transform.position;
            transform.position = new Vector3(shelfPosition.x, shelfPosition.y, transform.position.z);
        }
        lockIconYOffset = Mathf.Max(lockIconYOffset, 1.4f);
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) spriteRenderer.enabled = false;
        RefreshBlocking();
    }

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        // Respeta el sprite que el usuario haya dejado puesto a mano en el
        // Inspector (ver header "vacío = generado por código") — se lee ACÁ,
        // antes de que RefreshDoorSprite lo pise con el placeholder.
        hasCustomSprite = spriteRenderer != null && spriteRenderer.sprite != null;
    }

    private void Start()
    {
        if (promptLabel != null)
        {
            promptLabel.font = UiFont.Pixel;
            promptLabel.color = new Color(1f, 0.9f, 0.62f);
            MeshRenderer promptRenderer = promptLabel.GetComponent<MeshRenderer>();
            if (promptRenderer != null && promptLabel.font != null)
                promptRenderer.material = promptLabel.font.material;
        }

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        InitializeKnowledgeRequirements();
        BuildLockIcons();
        RefreshDoorSprite();

        if (pathfindingGrid == null)
        {
            GameObject wallsObj = GameObject.Find("Tilemap");
            if (wallsObj != null) pathfindingGrid = wallsObj.GetComponent<Tilemap>();
        }

        // VA EN `Start` Y NO EN `Awake`, por la misma razón que lo explica en
        // detalle `EnergyCenterEffects.Start`: `ProceduralLevelGenerator` talla
        // el mapa Y MUEVE ESTA PUERTA en su propio `Awake`, y Unity no garantiza
        // en qué orden corren dos `Awake` de objetos distintos. Anotada ahí, la
        // celda bloqueada podía ser la de ANTES de que el generador la pusiera
        // en su lugar: un pedazo de piso bloqueado al azar y la puerta de verdad
        // sin bloquear. Todos los `Awake` corren antes que cualquier `Start`.
        RefreshBlocking();
    }

    private void BuildLockIcons()
    {
        int count = rifts != null ? rifts.Length : 0;
        lockIcons = new SpriteRenderer[count];
        lastUnlockedState = new bool[count];
        knowledgeIcons = new SpriteRenderer[count];
        lastInsertedKeyState = new bool[count];

        float startX = -(count - 1) * lockIconSpacing * 0.5f;

        for (int i = 0; i < count; i++)
        {
            GameObject iconObj = new GameObject($"LockIcon_{i}");
            iconObj.transform.SetParent(transform, false);
            iconObj.transform.localPosition = new Vector3(startX + i * lockIconSpacing, lockIconYOffset, -0.2f);
            iconObj.transform.localScale = Vector3.one * lockIconScale;

            SpriteRenderer sr = iconObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = lockIconSortingOrder;

            lockIcons[i] = sr;
            lastUnlockedState[i] = false;
            RefreshLockIcon(i);

            int gameIndex = FindBookIndexForRift(i);
            if (gameIndex >= 0 && IsKnowledgeRequired(gameIndex))
            {
                GameObject bookObj = new GameObject($"KnowledgeIcon_{i}");
                bookObj.transform.SetParent(transform, false);
                bookObj.transform.localPosition = iconObj.transform.localPosition
                    + new Vector3(0f, -lockIconScale * 0.7f, -0.1f);
                bookObj.transform.localScale = Vector3.one * lockIconScale * 0.55f;

                SpriteRenderer bookRenderer = bookObj.AddComponent<SpriteRenderer>();
                bookRenderer.sprite = BookPageSpriteFactory.ClosedBook;
                bookRenderer.sortingOrder = lockIconSortingOrder + 1;
                knowledgeIcons[i] = bookRenderer;
                RefreshKnowledgeIcon(i);
            }
        }
    }

    private void InitializeKnowledgeRequirements()
    {
        if (knowledgeRequirementsInitialized) return;
        knowledgeRequirementsInitialized = true;
        requiredBookGames.Clear();

        // El pasillo procedural es la única salida que tiene libros físicos.
        // Las escenas hechas a mano y tutorial conservan su requisito antiguo.
        if (!requiresKnowledgeBooks || !requiresWalkThrough || rifts == null || rifts.Length == 0) return;

        KnowledgeBookPickup[] placedBooks = FindObjectsOfType<KnowledgeBookPickup>();
        int floor = EnergyCenterBallLibrary.CurrentFloor;

        for (int game = 0; game < AbilityBookProgress.GamesPerFloor; game++)
        {
            if (FindRiftIndexForGame(game) < 0) continue;

            // Los juegos provisionales no pueden bloquear una salida. Se
            // agregarán solos cuando tengan interfaz jugable real.
            if (!BookshelfChallenge.IsGamePlayable(game)) continue;

            bool placed = false;
            for (int i = 0; i < placedBooks.Length; i++)
            {
                if (placedBooks[i] != null && placedBooks[i].Floor == floor
                    && placedBooks[i].GameIndex == game)
                {
                    placed = true;
                    break;
                }
            }

            // Si un mapa extremo no tuvo ninguna celda segura para el libro,
            // no convertir ese fallo de colocación en una salida imposible.
            // La marca entregada también cuenta aunque ya no exista objeto.
            if (!placed && !AbilityBookProgress.IsDelivered(floor, game)) continue;

            requiredBookGames.Add(game);
        }
    }

    private bool IsKnowledgeRequired(int gameIndex)
    {
        InitializeKnowledgeRequirements();
        return requiredBookGames.Contains(gameIndex);
    }

    private int FindBookIndexForRift(int riftIndex)
    {
        if (rifts == null || riftIndex < 0 || riftIndex >= rifts.Length || rifts[riftIndex] == null)
            return -1;

        for (int game = 0; game < AbilityBookProgress.GamesPerFloor; game++)
        {
            if (ColorsMatch(rifts[riftIndex].LockColor, LockColors.For(game))) return game;
        }

        return -1;
    }

    private int FindRiftIndexForGame(int gameIndex)
    {
        if (rifts == null) return -1;
        Color wanted = LockColors.For(gameIndex);
        for (int i = 0; i < rifts.Length; i++)
        {
            if (rifts[i] != null && ColorsMatch(rifts[i].LockColor, wanted)) return i;
        }
        return -1;
    }

    private static bool ColorsMatch(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f
            && Mathf.Abs(a.b - b.b) < 0.02f;
    }

    private void RefreshKnowledgeIcon(int riftIndex)
    {
        if (knowledgeIcons == null || riftIndex < 0 || riftIndex >= knowledgeIcons.Length
            || knowledgeIcons[riftIndex] == null) return;

        int gameIndex = FindBookIndexForRift(riftIndex);
        bool delivered = gameIndex >= 0
            && AbilityBookProgress.IsDelivered(EnergyCenterBallLibrary.CurrentFloor, gameIndex);
        knowledgeIcons[riftIndex].color = delivered
            ? Color.white
            : new Color(0.42f, 0.40f, 0.38f, 0.75f);
    }

    private void RefreshLockIcon(int index)
    {
        if (rifts == null || index >= rifts.Length) return;

        SpawnPointObjective rift = rifts[index];
        if (rift == null || lockIcons[index] == null) return;

        bool unlocked = rift.IsUnlocked;
        bool keyInserted = rift.HasInsertedKey;
        lastUnlockedState[index] = unlocked;
        lastInsertedKeyState[index] = keyInserted;
        lockIcons[index].sprite = unlocked
            ? PadlockSpriteFactory.BuildUnlocked(rift.LockColor)
            : keyInserted
                ? PadlockSpriteFactory.BuildKeyInserted(rift.LockColor)
                : PadlockSpriteFactory.BuildLocked(rift.LockColor);
    }

    /// <summary>Registra la llegada de una llave. La conserva como insertada
    /// si la victoria asociada aún falta; cuando ambas condiciones ya existen,
    /// abre el candado una sola vez.</summary>
    public void RegisterInsertedKey(SpawnPointObjective rift)
    {
        if (rift == null) return;

        bool changed = LockProgress.SetKeyInserted(rift.LockProgressId);
        changed |= ResolveKeyAndVictoryRequirements();
        if (changed) SaveSlots.AutoSave();
    }

    private bool ResolveKeyAndVictoryRequirements()
    {
        if (rifts == null) return false;

        int floor = EnergyCenterBallLibrary.CurrentFloor;
        bool changed = false;

        for (int i = 0; i < rifts.Length; i++)
        {
            SpawnPointObjective rift = rifts[i];
            if (rift == null) continue;

            int gameIndex = FindBookIndexForRift(i);
            bool requiresVictory = gameIndex >= 0
                && requiresWalkThrough
                && requiresKnowledgeBooks
                && IsKnowledgeRequired(gameIndex);
            bool hasVictory = gameIndex >= 0 && AbilityBookProgress.IsDone(floor, gameIndex);

            // Ranuras anteriores a este requisito pueden tener el candado
            // abierto por la llegada de la llave. Conservamos esa llave como
            // insertada y volvemos a exigir la victoria si corresponde.
            if (rift.IsUnlocked && requiresVictory && !hasVictory)
            {
                changed |= LockProgress.RevertUnlockedToInserted(rift.LockProgressId);
            }

            if (!rift.IsUnlocked && rift.HasInsertedKey && (!requiresVictory || hasVictory))
            {
                rift.MarkUnlocked();
                changed = true;
            }
        }

        return changed;
    }

    /// <summary>Posición en el mundo del ícono de candado que le corresponde
    /// a "forRift" — usado por `FlyingKeyEffect` para saber hacia dónde
    /// volar. Si por algún motivo no lo encuentra (puerta sin construir
    /// todavía, Grieta que no está en Rifts), devuelve la posición de la
    /// puerta misma como respaldo razonable.</summary>
    public Vector2 GetLockIconWorldPosition(SpawnPointObjective forRift)
    {
        if (rifts != null && lockIcons != null)
        {
            for (int i = 0; i < rifts.Length; i++)
            {
                if (rifts[i] == forRift && i < lockIcons.Length && lockIcons[i] != null)
                {
                    return lockIcons[i].transform.position;
                }
            }
        }

        return transform.position;
    }

    /// <summary>Índice estable del minijuego/libro que corresponde a una
    /// grieta. Lo usa el circuito del bookshelf para permitir que solo la
    /// llave respaldada por su libro entregado viaje por el pulso.</summary>
    public int GetBookIndexForRift(SpawnPointObjective rift)
    {
        if (rift == null || rifts == null) return -1;
        for (int i = 0; i < rifts.Length; i++)
            if (rifts[i] == rift) return FindBookIndexForRift(i);
        return -1;
    }

    private bool AllRiftsUnlocked()
    {
        if (rifts == null || rifts.Length == 0) return true;

        foreach (SpawnPointObjective rift in rifts)
        {
            if (rift == null || !rift.IsUnlocked) return false;
        }

        return true;
    }

    private bool AllRequiredBooksDelivered()
    {
        InitializeKnowledgeRequirements();
        int floor = EnergyCenterBallLibrary.CurrentFloor;
        for (int i = 0; i < requiredBookGames.Count; i++)
        {
            if (!AbilityBookProgress.IsDelivered(floor, requiredBookGames[i])) return false;
        }
        return true;
    }

    private int CountUndeliveredRequiredBooks()
    {
        InitializeKnowledgeRequirements();
        int floor = EnergyCenterBallLibrary.CurrentFloor;
        int count = 0;
        for (int i = 0; i < requiredBookGames.Count; i++)
        {
            if (!AbilityBookProgress.IsDelivered(floor, requiredBookGames[i])) count++;
        }
        return count;
    }

    private string DescribeMissingKnowledge()
    {
        int pending = CountUndeliveredRequiredBooks();
        if (pending != 1) return "Faltan " + pending + " libros de conocimiento";

        for (int i = 0; i < requiredBookGames.Count; i++)
        {
            int game = requiredBookGames[i];
            if (!AbilityBookProgress.IsDelivered(EnergyCenterBallLibrary.CurrentFloor, game))
            {
                string color = MiniGameCodes.ColorNameOf(game);
                return AbilityBookProgress.IsDone(EnergyCenterBallLibrary.CurrentFloor, game)
                    ? "Lleva el libro del candado " + color + " al estante"
                    : "Vence el libro del candado " + color + " y llévalo al estante";
            }
        }

        return "Falta entregar un libro de conocimiento";
    }

    /// <summary>Si CUALQUIER Centro de Energía vivo está a
    /// `energyCenterRequiredRange` o menos — la lista se arma una sola vez
    /// (los Centros no se destruyen entre rondas) y se filtra `IsAlive` acá
    /// mismo: uno recién explotado no cuenta, tiene que estar generando
    /// electricidad de verdad.</summary>
    private bool IsEnergyCenterNear()
    {
        if (energyCenters == null) energyCenters = new List<EnergyCenterEffects>(FindObjectsOfType<EnergyCenterEffects>());

        foreach (EnergyCenterEffects center in energyCenters)
        {
            if (center == null || !center.IsAlive) continue;
            if (Vector2.Distance(transform.position, center.transform.position) <= energyCenterRequiredRange) return true;
        }

        return false;
    }

    /// <summary>Posiciones en el mundo de los íconos de candado que YA
    /// están abiertos — usado por `EnergyCenterEffects` para saber a cuáles
    /// apuntar los rayos (nunca a uno que siga cerrado). Rellena "result"
    /// en vez de devolver una lista nueva para no generar basura todos los
    /// frames mientras el Centro esté cerca.</summary>
    public void GetUnlockedLockPositions(List<Vector2> result)
    {
        result.Clear();
        if (rifts == null || lockIcons == null) return;

        for (int i = 0; i < rifts.Length; i++)
        {
            if (rifts[i] != null && rifts[i].IsUnlocked && i < lockIcons.Length && lockIcons[i] != null)
            {
                result.Add(lockIcons[i].transform.position);
            }
        }
    }

    private int CountRemainingLocks()
    {
        if (rifts == null) return 0;

        int remaining = 0;
        foreach (SpawnPointObjective rift in rifts)
        {
            if (rift == null || !rift.IsUnlocked) remaining++;
        }

        return remaining;
    }

    /// <summary>"Falta 1 sello" / "Faltan 2 sellos" — los candados de la
    /// puerta son los sellos que la torre le puso para que nadie suba sin
    /// antes limpiar el piso; la llave de cada uno la guarda el jefe de su
    /// Grieta.</summary>
    private string DescribeMissingLocks()
    {
        if (rifts != null)
        {
            int floor = EnergyCenterBallLibrary.CurrentFloor;
            for (int i = 0; i < rifts.Length; i++)
            {
                SpawnPointObjective rift = rifts[i];
                if (rift == null || !rift.HasInsertedKey) continue;

                int gameIndex = FindBookIndexForRift(i);
                if (gameIndex >= 0 && IsKnowledgeRequired(gameIndex)
                    && !AbilityBookProgress.IsDone(floor, gameIndex))
                    return "Llave insertada; vence su minijuego asociado";
            }
        }

        int remaining = CountRemainingLocks();
        return remaining == 1
            ? "Falta 1 sello por romper"
            : $"Faltan {remaining} sellos por romper";
    }

    private void Update()
    {
        if (ResolveKeyAndVictoryRequirements()) SaveSlots.AutoSave();
        RefreshChangedLockIcons();

        bool allKeysOpen = AllRiftsUnlocked();
        bool allBooksDelivered = AllRequiredBooksDelivered();
        bool allAccessRequirementsMet = allKeysOpen && allBooksDelivered;
        if (allAccessRequirementsMet != lastDoorOpenState)
        {
            lastDoorOpenState = allAccessRequirementsMet;
            RefreshDoorSprite();
        }

        UpdateDoorHack(allAccessRequirementsMet);

        if (player == null) return;

        bool inRange = Vector2.Distance(transform.position, player.position) <= interactRange;
        bool centerNear = IsEnergyCenterNear();

        if (promptLabel != null)
        {
            if (!inRange) promptLabel.text = "";
            else if (isOpened) promptLabel.text = openedPrompt;
            else
            {
                string prompt = !allKeysOpen ? DescribeMissingLocks()
                    : !allBooksDelivered ? DescribeMissingKnowledge()
                    : !centerNear ? "Trae el Centro de Energía hasta la puerta"
                    : hackTimer > 0f ? ForcingPrompt() : unlockedPrompt;

                if (requiresKnowledgeBooks && requiredBookGames.Count > 0
                    && (!allKeysOpen || !allBooksDelivered))
                {
                    prompt = BookshelfArchive.ProgressLegend(EnergyCenterBallLibrary.CurrentFloor)
                        + "\n" + prompt;
                }

                promptLabel.text = prompt;
            }
        }
    }

    /// <summary>El Centro fuerza los candados, y cuando termina la puerta se
    /// abre sola.
    ///
    /// POR QUE YA NO HAY QUE APRETAR NADA. Antes la puerta pedía tener los
    /// candados, tener el Centro cerca Y ADEMAS que el jugador se parara
    /// enfrente y apretara la tecla de interactuar. Las dos primeras son
    /// trabajo que el jugador hizo; la tercera no es nada — y era la única que
    /// no estaba explicada en ningún lado, así que el que empujaba el Centro
    /// hasta la puerta y se iba a hacer otra cosa veía que no pasaba nada y no
    /// tenía forma de saber qué le faltaba. Que el Centro trabaje solo convierte
    /// esa confusión en lo único que tenía sentido que pasara.
    ///
    /// Y TARDA. Trece segundos no son una traba: son el lugar donde la escena
    /// ocurre. En ese rato el Centro chisporrotea como si forzara algo que se
    /// le resiste (ver `EnergyCenterEffects`), y el jugador mira — que es
    /// justamente el único momento de todo el piso en el que no está peleando
    /// ni buscando nada.
    ///
    /// SE PAUSA, NO SE CANCELA. Si el Centro sale de rango el reloj se
    /// congela y retoma donde iba al volver. Cancelar castigaría un empujón
    /// mal medido con trece segundos de volver a empezar, y el jugador no
    /// empuja el Centro con precisión: lo empuja a dagazos.</summary>
    private void UpdateDoorHack(bool allRequirementsMet)
    {
        if (isOpened) return;

        EnergyCenterEffects center = allRequirementsMet ? NearestEnergyCenterInRange() : null;

        if (center == null)
        {
            // Se suelta el Centro pero NO se pierde el progreso.
            if (hackingCenter != null)
            {
                hackingCenter.EndDoorHack();
                hackingCenter = null;
            }

            return;
        }

        if (hackingCenter != center)
        {
            if (hackingCenter != null) hackingCenter.EndDoorHack();

            hackingCenter = center;
            hackingCenter.BeginDoorHack();
        }

        hackTimer += Time.deltaTime;
        hackingCenter.ReportHackProgress(hackTimer / Mathf.Max(0.01f, doorHackSeconds));

        if (hackTimer < doorHackSeconds) return;

        hackingCenter.EndDoorHack();
        hackingCenter = null;

        ArrowFx.Burst(transform.position, 40, new Color(0.6f, 0.9f, 1f), 0.18f, 0.9f, 0.6f);

        // Con pasillo de salida la puerta solo se destraba y el nivel se cambia
        // recién al llegar al fondo (ver `LevelExitTrigger`); sin pasillo pasa
        // de nivel acá mismo, como siempre.
        if (requiresWalkThrough) Open();
        else Advance();
    }

    private string ForcingPrompt()
    {
        int left = Mathf.CeilToInt(doorHackSeconds - hackTimer);
        return "Forzando los sellos... " + Mathf.Max(1, left);
    }

    private EnergyCenterEffects NearestEnergyCenterInRange()
    {
        if (energyCenters == null) energyCenters = new List<EnergyCenterEffects>(FindObjectsOfType<EnergyCenterEffects>());

        EnergyCenterEffects best = null;
        float bestDistance = float.MaxValue;

        foreach (EnergyCenterEffects center in energyCenters)
        {
            if (center == null || !center.IsAlive) continue;

            float distance = Vector2.Distance(transform.position, center.transform.position);
            if (distance > energyCenterRequiredRange || distance >= bestDistance) continue;

            best = center;
            bestDistance = distance;
        }

        return best;
    }

    private EnergyCenterEffects hackingCenter;
    private float hackTimer;

    private void RefreshChangedLockIcons()
    {
        if (rifts == null) return;

        for (int i = 0; i < rifts.Length; i++)
        {
            if (rifts[i] == null) continue;
            if (rifts[i].IsUnlocked != lastUnlockedState[i]
                || rifts[i].HasInsertedKey != lastInsertedKeyState[i])
                RefreshLockIcon(i);
            RefreshKnowledgeIcon(i);
        }

        ResolveStartedClean();
        AnnounceAllLocksOpenOnce();
    }

    /// <summary>Si ya no falta ningun candado, se lo dice al jugador — una sola
    /// vez.
    ///
    /// POR QUE HACE FALTA DECIRLO. Con los tres candados abiertos la puerta
    /// TODAVIA no se abre: falta traerle el Centro de Energia cerca (ver
    /// `EnergyCenterRequiredRange`). Esa segunda condicion no esta escrita en
    /// ningun lado — el unico aviso eran los rayitos que le salen al Centro
    /// cuando ya esta en rango, que solo se ven si el jugador por casualidad
    /// ya lo trajo. O sea que el que no adivinaba se quedaba dando vueltas con
    /// el nivel entero resuelto y ninguna pista de que le faltaba.
    ///
    /// UNA SOLA VEZ, Y POR ESO EL FLAG. Esto corre en `Update`: sin la marca
    /// seria un cartel por cuadro.
    ///
    /// Y ES TAMBIEN EL MOMENTO EN QUE EL PISO QUEDA LIMPIO. Los candados se
    /// abren de a uno por Grieta vencida, asi que tenerlos todos significa
    /// exactamente "las tres Grietas cayeron con sus tres jefes". Por eso la
    /// lluvia de gatitos arranca aca y YA NO SE APAGA: es la senial de que no
    /// queda nada que pelear y lo unico que falta es irse.</summary>
    private void AnnounceAllLocksOpenOnce()
    {
        if (allLocksAnnounced || rifts == null || rifts.Length == 0) return;

        // NO DURANTE LA INTRO. Al abrir una partida en un piso ya limpio esto
        // se cumple desde el primer cuadro, y el cartel salia encima del de la
        // presentacion — dos avisos peleando por el mismo lugar de la pantalla,
        // que es peor que cualquiera de los dos solo. Esperando a que la camara
        // termine, el aviso llega justo cuando el jugador recupera el control y
        // puede hacer algo con el.
        if (LevelIntroSequence.IsPlaying) return;

        for (int i = 0; i < rifts.Length; i++)
        {
            if (rifts[i] != null && !rifts[i].IsUnlocked) return;
        }

        allLocksAnnounced = true;

        // LA LLUVIA DE GATITOS ARRANCA SIEMPRE: es la seniial de "no queda nada
        // que pelear" y vale igual se haya limpiado el piso ahora o en la
        // partida anterior.
        CatRainOverlay.Ensure().StartRain();

        // EL CARTEL, EN CAMBIO, SOLO SI ACABA DE PASAR. Al abrir una partida en
        // un piso ya limpio, la presentacion de camara YA lo explico con el
        // cartel de la puerta (ver `LevelIntroSequence.ExitTextFor`, caso "sin
        // grietas"), que ademas estuvo varios segundos en pantalla. Repetirlo
        // en cuanto termina la camara es decir dos veces lo mismo, y lo segundo
        // que se dice tapa a lo primero.
        if (startedClean) return;

        string nextStep = CountUndeliveredRequiredBooks() > 0
            ? "Lleva el libro pendiente al estante y después acerca el Centro de Energía a la puerta."
            : "Lleva el Centro de Energía hasta la puerta para abrirla y bajar.";
        AbilityUnlockBanner.Alert("ESTE PISO YA ES TUYO", nextStep);
    }

    /// <summary>Si el nivel ARRANCO sin grietas vivas.
    ///
    /// Se mira una sola vez, en el primer cuadro util: despues deja de ser
    /// cierto en cuanto el jugador rompe la ultima, y lo que hace falta saber
    /// es como estaba al entrar, no como esta ahora.</summary>
    private bool startedClean;
    private bool startedCleanResolved;

    private void ResolveStartedClean()
    {
        if (startedCleanResolved || rifts == null || rifts.Length == 0) return;

        startedCleanResolved = true;
        startedClean = true;

        for (int i = 0; i < rifts.Length; i++)
        {
            if (rifts[i] != null && !rifts[i].IsUnlocked) startedClean = false;
        }
    }

    /// <summary>Ver `AnnounceAllLocksOpenOnce`: el cartel y la lluvia son de una
    /// sola vez, y esto corre todos los cuadros.</summary>
    private bool allLocksAnnounced;

    private void RefreshDoorSprite()
    {
        if (spriteRenderer == null || hasCustomSprite) return;

        // LA REJA NO TIENE ESTADO "ABIERTA": tiene estado "no está".
        //
        // Antes había dos dibujos de puerta, uno cerrado y uno dorado de
        // abierto, y el abierto seguía ocupando el paso — una puerta abierta es
        // una puerta que sigue ahí. Lo que pasa acá es otra cosa: los barrotes
        // se meten en el piso y no queda nada, solo las ranuras por donde
        // salían (ver `IronBarsSpriteFactory`).
        spriteRenderer.sprite = isOpened ? IronBarsSpriteFactory.Sockets : IronBarsSpriteFactory.Bars;
    }

    /// <summary>Los barrotes se hunden en el piso.
    ///
    /// SE HUNDEN, NO DESAPARECEN. Un sprite que se apaga de golpe se lee como
    /// un objeto borrado; uno que baja detrás del borde del piso se lee como un
    /// mecanismo. Son los mismos segundos y la diferencia es entera.
    ///
    /// EL TRUCO ES BAJAR EL DIBUJO Y RECORTARLO POR ABAJO. Se corre el
    /// `SpriteRenderer` hacia abajo y a la vez se le achica el alto visible
    /// (`size` sobre un sprite en modo Sliced no sirve acá, así que se usa la
    /// escala en Y con el pivote abajo): el resultado es que la reja parece
    /// entrar por una ranura. No hace falta ninguna máscara ni hornear
    /// fotogramas intermedios.
    ///
    /// Y AL FINAL SE CAMBIA EL DIBUJO por el del piso agujereado, que es lo que
    /// queda para siempre.</summary>
    private System.Collections.IEnumerator LowerBarsRoutine()
    {
        Transform visual = spriteRenderer.transform;

        Vector3 startPosition = visual.localPosition;
        Vector3 startScale = visual.localScale;

        float elapsed = 0f;

        while (elapsed < BarsLowerSeconds)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / BarsLowerSeconds);

            // Arranca lento y termina rápido: un mecanismo pesado que se suelta.
            float eased = t * t;

            visual.localScale = new Vector3(startScale.x, Mathf.Lerp(startScale.y, 0.02f, eased), startScale.z);
            visual.localPosition = startPosition + Vector3.down * (eased * 0.18f);

            yield return null;
        }

        visual.localPosition = startPosition;
        visual.localScale = startScale;

        RefreshDoorSprite();

        ArrowFx.Burst(transform.position, 14, new Color(0.7f, 0.72f, 0.78f), 0.12f, 0.35f, 0.4f);
    }

    /// <summary>Lo que tardan los barrotes en meterse en el piso.</summary>
    private const float BarsLowerSeconds = 0.7f;

    private static Sprite fallbackLockedDoorSprite;
    private static Sprite fallbackUnlockedDoorSprite;

    private static Sprite GetFallbackDoorSprite(bool unlocked)
    {
        if (unlocked && fallbackUnlockedDoorSprite != null) return fallbackUnlockedDoorSprite;
        if (!unlocked && fallbackLockedDoorSprite != null) return fallbackLockedDoorSprite;

        const int size = 32;
        Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(size);

        Color stone = new Color(0.35f, 0.33f, 0.37f);
        Color stoneDark = new Color(0.22f, 0.2f, 0.24f);
        Color glow = unlocked ? new Color(0.95f, 0.75f, 0.2f) : new Color(0.15f, 0.12f, 0.2f);

        // Marco de piedra (arco) + hueco de la puerta al medio, que se ve
        // negro/cerrado sin abrir todos los candados y dorado/brillante una
        // vez que están todos.
        ProceduralSpriteUtils.DrawRect(tex, size, 16, 16, 9, 14, stone);
        ProceduralSpriteUtils.DrawRect(tex, size, 16, 13, 6, 10, glow);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 9, 27, stoneDark);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 23, 27, stoneDark);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 9, 5, stoneDark);
        ProceduralSpriteUtils.SetPixelSafe(tex, size, 23, 5, stoneDark);

        ProceduralSpriteUtils.ApplyOutline(tex, size, new Color(0f, 0f, 0f, 1f));
        tex.Apply();

        Sprite sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        if (unlocked) fallbackUnlockedDoorSprite = sprite; else fallbackLockedDoorSprite = sprite;
        return sprite;
    }

    /// <summary>Pública para que la pueda llamar el `LevelExitTrigger` del
    /// fondo del pasillo de salida. Es idempotente: si ya se disparó una vez
    /// (el jugador podría volver a pisar el trigger mientras corre la
    /// pantalla de resultados), las llamadas siguientes no hacen nada.</summary>
    public void Advance()
    {
        if (hasAdvanced) return;
        hasAdvanced = true;

        // El próximo nivel es un nivel NUEVO, así que ahí sí va la
        // presentación de cámara (ver LevelIntroState).
        LevelIntroState.Request();

        // Avisa que ESTE nivel se superó (ver ChakraProgress — cada Chakra
        // sube de nivel la primera vez que esto pasa para su número de
        // nivel, y nunca más baja). Va ANTES de cargar la escena, no
        // después, por las dudas algún día "cargar la escena" tarde más de
        // un frame.
        ChakraProgress.NotifyLevelCleared(GameLevelNumber);

        // Cronómetro + ranking local (Item 22) — se guarda el tiempo de
        // ESTE nivel antes de reiniciar el reloj para el próximo.
        // El tramo de este piso entra al total de la partida antes de que
        // el cronometro se reinicie para el proximo (ver `LevelTimer.Bank`).
        float finalTime = LevelTimer.ElapsedSeconds;
        LevelTimer.Bank();
        int clearedLevel = GameLevelNumber;
        string autoName = LevelRanking.GenerateAutoName(clearedLevel);
        int placement = LevelRanking.SaveTime(clearedLevel, autoName, finalTime);
        LevelTimer.ResetAll();

        StartCoroutine(ShowResultsThenAdvance(finalTime, placement));
    }

    private IEnumerator ShowResultsThenAdvance(float finalTime, int placement)
    {
        ShowResultsPanel(finalTime, placement);

        yield return new WaitForSeconds(resultsDisplayDuration);

        // LAS RONDAS VUELVEN A CERO EN EL PISO NUEVO.
        //
        // Va aca, justo antes de cargar, y no arriba junto a
        // `NotifyLevelCleared`: el panel de resultados que se acaba de mostrar
        // habla del piso que termino, asi que sus numeros tienen que seguir
        // siendo los de ese piso mientras se lee.
        PlayerProgress.ResetRoundProgressForNewLevel();

        string target = string.IsNullOrEmpty(nextSceneName) ? SceneManager.GetActiveScene().name : nextSceneName;
        SceneManager.LoadScene(target);
    }

    /// <summary>Panel simple armado por código (sin Prefab, cuelga del
    /// Canvas que ya existe en la escena) con el tiempo de este intento y
    /// el top 5 del ranking local de este nivel — se ve unos segundos antes
    /// de pasar a la escena siguiente.</summary>
    private void ShowResultsPanel(float finalTime, int placement)
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        Canvas canvas = canvasObj != null ? canvasObj.GetComponent<Canvas>() : null;
        if (canvas == null) return;

        GameObject panel = new GameObject("LevelResultsPanel");
        panel.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panel.AddComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(420f, 320f);

        Image background = panel.AddComponent<Image>();
        background.color = new Color(0f, 0f, 0f, 0.75f);

        GameObject textObj = new GameObject("LevelResultsText");
        textObj.transform.SetParent(panel.transform, false);

        RectTransform textRect = textObj.AddComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(16f, 16f);
        textRect.offsetMax = new Vector2(-16f, -16f);

        Text text = textObj.AddComponent<Text>();
        text.font = UiFont.Pixel;
        text.fontSize = 22;
        text.color = Color.white;
        text.alignment = TextAnchor.UpperLeft;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("¡Nivel completado!");
        sb.AppendLine($"Tu tiempo: {FormatTime(finalTime)}");
        sb.AppendLine(placement > 0 ? $"Puesto #{placement} en el ranking" : "Fuera del top del ranking");
        sb.AppendLine();
        sb.AppendLine("Mejores tiempos:");

        List<LevelRanking.Entry> top = LevelRanking.GetTopTimes(GameLevelNumber);
        for (int i = 0; i < top.Count && i < 5; i++)
        {
            sb.AppendLine($"{i + 1}. {top[i].playerName} — {FormatTime(top[i].seconds)}");
        }

        text.text = sb.ToString();
    }

    private static string FormatTime(float seconds)
    {
        int minutes = Mathf.FloorToInt(seconds / 60f);
        int secs = Mathf.FloorToInt(seconds % 60f);
        return $"{minutes:00}:{secs:00}";
    }
}
