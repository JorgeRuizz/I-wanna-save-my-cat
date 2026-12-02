using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Caja rompible: un objeto del mapa con vida propia (componente `Health`
/// en este mismo GameObject — cada caja puede tener su propia cantidad,
/// así unas son más resistentes que otras) que se puede romper a golpes
/// (flechas o daga, ver el retoque en Arrow.cs/PlayerMelee.cs que las deja
/// dañar cualquier cosa con Health, no solo goblins). Al romperse suelta
/// EL MISMO tipo de loot que un cofre (monedas, flechas, una especial al
/// azar, una habilidad al azar) — reusa `LootDropperBase`, la misma base
/// que usa Chest.cs, para no duplicar esa lógica.
///
/// Todo lo demás (vida propia, sprite según daño, partículas al romperse,
/// recordar para siempre que ya se rompió) vive en
/// `BreakableLootObjectBase`, compartida con Bookshelf (estantes de libros).
/// </summary>
public class BreakableCrate : BreakableLootObjectBase, IPathBlocker
{
    private const int MaxEnemyAttackers = 2;

    private bool placedOnExistingSnow;
    private Vector3? registeredBlockerCell;
    private readonly List<GoblinAI> enemyAttackers = new List<GoblinAI>();

    public bool IsBroken => health == null || health.CurrentHealth <= 0;

    // Una caja cubierta por nieve sigue bloqueando físicamente, pero no debe
    // convertirse en objetivo de demolición mientras sea invulnerable.
    public bool IsPlaced => isActiveAndEnabled && !IsBroken &&
        !health.IsInvulnerable && (placedOnExistingSnow || !SnowField.HasSnow(transform.position));

    public Health BlockerHealth => health;

    public Vector2 ClosestPoint(Vector2 from)
    {
        Collider2D crateCollider = GetComponent<Collider2D>();
        return crateCollider != null && crateCollider.enabled
            ? crateCollider.ClosestPoint(from)
            : (Vector2)transform.position;
    }

    public bool TryClaimEnemyAttacker(GoblinAI enemy)
    {
        if (enemy == null || !IsPlaced) return false;
        PruneEnemyAttackers();
        if (enemyAttackers.Contains(enemy)) return true;
        if (enemyAttackers.Count >= MaxEnemyAttackers) return false;

        enemyAttackers.Add(enemy);
        return true;
    }

    public bool HasEnemyAttackerCapacity(GoblinAI enemy)
    {
        if (enemy == null || !IsPlaced) return false;
        PruneEnemyAttackers();
        return enemyAttackers.Contains(enemy) || enemyAttackers.Count < MaxEnemyAttackers;
    }

    private void PruneEnemyAttackers()
    {
        for (int i = enemyAttackers.Count - 1; i >= 0; i--)
        {
            GoblinAI claimant = enemyAttackers[i];
            if (claimant == null || !claimant.isActiveAndEnabled)
                enemyAttackers.RemoveAt(i);
        }
    }

    public void ReleaseEnemyAttacker(GoblinAI enemy)
    {
        if (enemy != null) enemyAttackers.Remove(enemy);
    }

    protected override void OnObstacleCellRegistered(Vector3 center)
    {
        base.OnObstacleCellRegistered(center);
        if (PathfindingGrid == null) return;

        registeredBlockerCell = center;
        BarricadeGrid.Register(center, PathfindingGrid, this);
    }

    protected override void OnObstacleCellUnregistered(Vector3 center)
    {
        if (registeredBlockerCell.HasValue && PathfindingGrid != null)
            BarricadeGrid.Unregister(registeredBlockerCell.Value, PathfindingGrid, this);

        registeredBlockerCell = null;
        base.OnObstacleCellUnregistered(center);
    }

    protected override void OnBroken()
    {
        // Quitar ambos registros junto con el collider antes del Destroy
        // diferido, para que el siguiente cálculo de ruta vea el pasillo libre.
        UnregisterObstacleCell();
        enemyAttackers.Clear();
        base.OnBroken();
    }

    protected override void HandleAlreadyBroken()
    {
        UnregisterObstacleCell();
        base.HandleAlreadyBroken();
    }

    /// <summary>La nieve la tapa. Mide 0.94 de celda, asi que cabe entera en la
    /// suya y ninguna pared puede comerse su dibujo. Ver
    /// `LootDropperBase.SitsUnderFloorOverlays`.</summary>
    protected override bool SitsUnderFloorOverlays
    {
        get { return !placedOnExistingSnow; }
    }

    /// <summary>Marca una caja creada sobre nieve que ya cubría el suelo.
    /// Una nevada posterior sigue pudiendo cubrir e inutilizar esta caja.</summary>
    public void SetSnowSurfacePlacement(bool onExistingSnow)
    {
        if (placedOnExistingSnow == onExistingSnow) return;
        placedOnExistingSnow = onExistingSnow;
        RefreshFloorOverlaySorting();
    }

    /// <summary>Cuando esta puesto, esta caja suelta SIEMPRE esta habilidad y
    /// nada de flechas. Lo usa la caja del techo (ver `RooftopTutorial`), que
    /// tiene que dar la Sombra si o si: el dialogo que sigue habla de esa
    /// habilidad por su nombre, asi que no puede depender de una tirada.</summary>
    private SpecialAbilityType? forcedAbility;
    private ArrowType? forcedArrow;
    private int forcedArrowCount;

    public void ForceAbilityDrop(SpecialAbilityType type)
    {
        forcedAbility = type;
    }

    /// <summary>Hace que esta caja suelte ademas una cantidad fija de un tipo
    /// de flecha. Lo usa la caja del techo, que tiene que dar Flechas de Luz
    /// para que el gato pueda explicarlas.</summary>
    public void ForceArrowDrop(ArrowType type, int count)
    {
        forcedArrow = type;
        forcedArrowCount = count;
    }

    protected override void DropLoot()
    {
        DropCoins();

        // La caja del tutorial suelta exactamente lo prometido y nada mas: la
        // habilidad y las flechas de las que el gato esta por hablar. Sin
        // flechas normales ni sorteo de especiales — en el primer minuto de
        // juego, cinco pickups distintos tirados en el piso convierten un
        // momento que tiene que ser "aprendi algo" en una busqueda de objetos.
        if (forcedAbility.HasValue || forcedArrow.HasValue)
        {
            if (forcedAbility.HasValue) DropSpecificAbility(forcedAbility.Value);
            if (forcedArrow.HasValue) DropSpecificArrows(forcedArrow.Value, forcedArrowCount);
            return;
        }

        DropNormalArrows();
        DropSpecialArrow();
        DropAbility();
    }

    private static Sprite fallbackCrateSprite;

    /// <summary>Cajón de madera generado por código (tablones + marco más
    /// oscuro en los bordes) — mismo truco que el resto de los sprites
    /// placeholder de este juego, para no quedar invisible sin arte propio.</summary>
    protected override Sprite GetFallbackSprite()
    {
        if (fallbackCrateSprite != null) return fallbackCrateSprite;

        const int size = 32;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);

        Color plankLight = new Color(0.62f, 0.42f, 0.22f);
        Color plankDark = new Color(0.5f, 0.33f, 0.16f);
        Color frameColor = new Color(0.32f, 0.19f, 0.08f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                bool isFrame = x < 2 || x >= size - 2 || y < 2 || y >= size - 2;
                bool isDiagonalBrace = Mathf.Abs((x - y)) < 2 || Mathf.Abs((x + y) - (size - 1)) < 2;

                Color c;
                if (isFrame || isDiagonalBrace)
                {
                    c = frameColor;
                }
                else
                {
                    bool plankBand = ((y / 5) % 2) == 0;
                    c = plankBand ? plankLight : plankDark;
                }

                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Point;
        tex.Apply();

        fallbackCrateSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackCrateSprite;
    }

    /// <summary>Una caja enterrada bajo nieve es INVULNERABLE.
    ///
    /// Misma regla que ya tenia el Cofre, que tapado de nieve no deja comprar
    /// (ver `Chest.IsBuriedInSnow`), y por el mismo motivo: lo que esta debajo
    /// de la nieve el jugador no lo VE. Romper a ciegas algo que no se ve no es
    /// una decision, es un accidente — y peor todavia con las cajas, porque las
    /// rompe cualquier cosa que pase cerca (una explosion, un meteorito de
    /// lava, un aliado). Sin esto, media tormenta de nieve podia llevarse el
    /// loot del nivel sin que el jugador se enterara de que existia.
    ///
    /// Se deshace solo: `SnowField` va derritiendo las celdas con el tiempo, y
    /// en cuanto esta se libera la caja vuelve a ser rompible.</summary>
    private void Update()
    {
        if (health == null) return;

        bool hasSnow = SnowField.HasSnow(transform.position);
        if (!hasSnow && placedOnExistingSnow)
        {
            // Al derretirse la nieve, la excepción de superficie deja de
            // aplicar. Una nevada posterior volverá a cubrir la caja.
            SetSnowSurfacePlacement(false);
        }

        health.IsInvulnerable = hasSnow && !placedOnExistingSnow;
    }
}
