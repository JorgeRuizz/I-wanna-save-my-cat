using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// El Cañón de Meteoritos: la primera trampa OFENSIVA de la Tienda.
///
/// ====================== QUÉ LA HACE DISTINTA DE LAS OTRAS TRAMPAS ======================
///
/// Los Pinchos, la Barricada y la Reja son trampas de CONTACTO o de BLOQUEO:
/// cuentan con que el enemigo llegue hasta ellas. El Cañón ataca a distancia, y
/// eso cambia todo lo que hay que decidir al ponerlo:
///   - Importa hacia DÓNDE mira, no solo dónde está.
///   - Se gasta: tiene munición, y hay que volver a cargarla.
///   - Puede pegarle a tus propios aliados (ver `CannonMeteor`).
///
/// Las tres cosas son el precio de que pegue fuerte y de lejos. Un cañón sin
/// munición, sin dirección y sin fuego amigo sería simplemente mejor que todo
/// lo demás, y no habría nada que pensar al comprarlo.
///
/// ====================== POR QUÉ NO PERSIGUE ======================
///
/// El encargo lo pide expresamente —"nunca apunta solo"— y vale decir por qué
/// es la decisión correcta y no una limitación: un cañón que girara solo
/// convertiría la compra en una torreta que se resuelve sola, y la única
/// decisión del jugador (dónde y hacia dónde) desaparecería. Tal como está,
/// elegir el pasillo ES el juego: bien puesto limpia una entrada entera, mal
/// puesto no dispara nunca.
///
/// Dispara en cuanto HAY alguien en su línea; lo que no hace es moverla.
///
/// ====================== DE DÓNDE SALEN LOS NÚMEROS ======================
///
/// Los del encargo, tal cual: 20 de munición base con 20 de excedente (40 de
/// tope), unos 10 segundos de espera, 25 a 50 de daño, 2 de energía por
/// meteorito al recargar.
///
/// Los dos que no venían dados se sacaron de lo que ya existe en el juego, no
/// de la nada:
///   - El ALCANCE (9 celdas) es el del pasillo más largo que genera
///     `ProceduralLevelGenerator`, así que un cañón bien puesto cubre un
///     pasillo entero y ni uno de más.
///   - La ESPERA MEJORADA (6 s) sale de la misma proporción que usan las otras
///     mejoras de cadencia del juego (la varita baja de 60 a 30, o sea a la
///     mitad; acá bajar a la mitad daría 5 s y con disparo triple serían 3
///     meteoritos cada 5 segundos, o sea el cargador entero en medio minuto
///     — 6 es el número que deja la combinación de las tres mejoras fuerte sin
///     volver el cargador irrelevante).
/// </summary>
public class MeteorCannon : DeployableTrap
{
    /// <summary>Lo que cuestan las dos opciones de la Tienda, y con cuánta
    /// munición viene cada una. Públicos porque `Shop` los lee para armar las
    /// filas: el precio y la munición tienen que decirse en un solo lugar o el
    /// cartel de la tienda y lo que te dan terminan distintos.</summary>
    // ====================== LAS BALAS, A LA MITAD ======================
    //
    // Pedido: "bajarle precio a las balas del cañon a la mitad: tanto en
    // individual como en paquete".
    //
    // El cañon cargado es el PAQUETE: cuesta lo que el vacio mas sus veinte
    // tiros. Esos tiros valian 50 (100 menos 50) y ahora valen 25, asi que
    // el cargado baja a 75. El cañon en si no cambia de precio: lo que baja
    // son las balas.
    //
    // El individual es `ReloadCostPerUnit`, mas abajo, y baja igual.
    public const int FullCost = 75;
    public const int EmptyCost = 50;
    public const int FullAmmo = 20;

    public const int CooldownUpgradeCost = 60;
    public const int DoubleShotCost = 80;
    public const int TripleShotCost = 120;

    private const float NormalCooldown = 10f;
    private const float FastCooldown = 6f;

    public override string DisplayName => "Cañón de Meteoritos";

    public override int BaseAmmoCapacity => 20;
    public override int OverflowAmmoCapacity => 20;
    /// <summary>Lo que cuesta cada tiro al recargar. A la mitad, como el
    /// paquete.
    ///
    /// De aca salen LOS DOS precios de la recarga: el de un tiro y el del
    /// lote entero, que es este por la cantidad que entre (ver
    /// `DeployableTrap.ReloadBatch`). Por eso bajarlo baja los dos.</summary>
    public override int ReloadCostPerUnit => 1;

    /// <summary>Las mejoras de ESTE cañón, y de ningún otro.
    ///
    /// ====================== POR INSTANCIA, Y NO GLOBALES ======================
    ///
    /// Vivían en un estático (`MeteorCannonProgress`) con un argumento que
    /// sonaba bien: "disparo doble" es algo que el jugador aprende, no una
    /// pieza atornillada a un cañón, y globales no se pierden al cambiar de
    /// piso. El encargo pide lo contrario, y pensándolo con el resto de la
    /// trampa tiene más sentido así:
    ///
    /// El Cañón no es una habilidad del jugador, es un OBJETO que se compra,
    /// se coloca y se recarga. Su munición ya era suya —hay que caminar hasta
    /// él para llenarlo— así que tener la munición por instancia y las mejoras
    /// compartidas era tratar al mismo objeto de dos formas distintas. Y
    /// mejoras por instancia dan la decisión interesante que las globales no:
    /// con dos cañones, ¿mejorás el de la entrada o el del pasillo?
    ///
    /// Comprar un cañón nuevo da uno de fábrica: no hereda nada.</summary>
    private bool fasterCooldown;

    private int shotsPerBurst = 1;

    public override float Cooldown => fasterCooldown ? FastCooldown : NormalCooldown;

    public override int ShotsPerBurst => Mathf.Clamp(shotsPerBurst, 1, 3);

    /// <summary>Lo que separa los tiros de una tanda. Corto, pero no cero: con
    /// cero los tres meteoritos saldrían en el mismo cuadro, superpuestos, y se
    /// leería como UN disparo más gordo en vez de como tres. Y además las tres
    /// explosiones caerían en el mismo punto, desperdiciando dos.</summary>
    public override float SecondsBetweenBurstShots => 0.18f;

    public override float Range => 9f;

    /// <summary>Dónde nace el meteorito: en la boca, no en el centro. Si naciera
    /// en el centro, el collider del propio cañón quedaría en su camino.</summary>
    public override float MuzzleOffset => 0.45f;

    /// <summary>Crea un cañón en el mundo, apagado y sin munición. La llama
    /// `Shop`; quien lo compra le carga la munición y arranca la colocación.</summary>
    public static MeteorCannon Create(Vector2 position)
    {
        GameObject obj = new GameObject("CanonDeMeteoritos");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = CannonSpriteFactory.Cannon;
        // Debajo del jugador y de los enemigos, encima del piso: es un mueble
        // del suelo, no algo que tape a quien camina por delante.
        renderer.sortingOrder = 3;

        // ====================== SÓLIDO: NO SE PISA NI SE ATRAVIESA ======================
        //
        // Era un trigger, o sea que jugador y enemigos le caminaban por encima
        // como si fuera una alfombra. Un cañón de hierro en el suelo es un
        // mueble: hay que rodearlo, y eso lo convierte además en una pieza
        // táctica — puesto en el sitio correcto, estorba el paso de los
        // goblins tanto como les dispara.
        CircleCollider2D collider = obj.AddComponent<CircleCollider2D>();
        collider.radius = 0.32f;
        collider.isTrigger = false;

        return obj.AddComponent<MeteorCannon>();
    }

    /// <summary>El cañón ocupa su celda también para el pathfinding.
    ///
    /// NO ALCANZA CON EL COLLIDER. `GridPathfinder` solo mira los Tilemaps de
    /// paredes, objetos y huecos: un objeto suelto con collider no existe para
    /// él, así que los goblins trazarían la ruta derecho a través del cañón y
    /// se quedarían empujando contra su cuerpo. Es exactamente el problema que
    /// `DynamicObstacles` ya resolvió para cofres y cajas, así que se reusa.
    ///
    /// SE REGISTRA AL CONFIRMAR Y SE BORRA AL MOVERSE, no en `Awake`: durante
    /// la vista previa el cañón todavía no ocupa nada, y mudarlo tiene que
    /// liberar la celda vieja (ver `SetGhost`).</summary>
    private Vector2? registeredCell;

    /// <summary>El tilemap de paredes, que es el que define la grilla. Mismo
    /// camino que usa `LootDropperBase` para lo mismo: se busca por nombre una
    /// vez y se guarda en un estatico, porque es el mismo para todos.</summary>
    private static Tilemap pathfindingGrid;

    private static Tilemap PathfindingGrid()
    {
        if (pathfindingGrid != null) return pathfindingGrid;

        GameObject wallsObj = GameObject.Find("Tilemap");
        if (wallsObj != null) pathfindingGrid = wallsObj.GetComponent<Tilemap>();

        return pathfindingGrid;
    }

    private void RegisterCell()
    {
        UnregisterCell();

        Tilemap grid = PathfindingGrid();
        if (grid == null) return;

        // SE ANOTA EL CENTRO DE LA CELDA y no la posicion exacta, igual que
        // `LootDropperBase`: `DynamicObstacles` guarda celdas, y registrar con
        // un punto y desregistrar con otro de la misma celda funcionaria por
        // casualidad hasta el dia que no.
        Vector3 center = grid.GetCellCenterWorld(grid.WorldToCell(transform.position));

        DynamicObstacles.Register(center, grid);
        registeredCell = center;
    }

    private void UnregisterCell()
    {
        if (registeredCell == null) return;

        Tilemap grid = PathfindingGrid();
        if (grid != null) DynamicObstacles.Unregister(registeredCell.Value, grid);

        registeredCell = null;
    }

    private void OnDestroy()
    {
        UnregisterCell();
    }

    public override void SetGhost(bool ghost, Color ghostTint)
    {
        base.SetGhost(ghost, ghostTint);

        // Fantasma: no ocupa celda. Confirmado: la ocupa donde haya quedado.
        if (ghost) UnregisterCell();
        else RegisterCell();
    }

    protected override void FireOne(Vector2 muzzle, Vector2 direction)
    {
        CannonMeteor.Fire(muzzle, direction);

        // El fogonazo. Corto y naranja, en la boca: es lo que avisa al jugador
        // que el cañón acaba de actuar incluso si está mirando para otro lado
        // cuando pasa.
        ArrowFx.Burst(muzzle, 8, new Color(1f, 0.8f, 0.35f), 0.12f, 0.25f, 0.3f);
    }

    public override List<ShopRowData> GetUpgradeRows()
    {
        return new List<ShopRowData>
        {
            new ShopRowData
            {
                label = "Recarga rápida (" + FastCooldown + "s)",
                icon = QuickShopIconFactory.Bolt(24, new Color(0.95f, 0.85f, 0.4f)),
                getCost = () => CooldownUpgradeCost,
                getPurchases = () => fasterCooldown ? 1 : 0,
                maxLevel = 1,
                buy = BuyFasterCooldown,
            },
            new ShopRowData
            {
                label = "Disparo doble",
                icon = QuickShopIconFactory.Blade(24, new Color(0.85f, 0.6f, 0.35f)),
                getCost = () => DoubleShotCost,
                getPurchases = () => shotsPerBurst >= 2 ? 1 : 0,
                maxLevel = 1,
                buy = BuyDoubleShot,
            },
            new ShopRowData
            {
                label = "Disparo triple",
                icon = QuickShopIconFactory.Blade(24, new Color(1f, 0.5f, 0.25f)),
                getCost = () => TripleShotCost,
                getPurchases = () => shotsPerBurst >= 3 ? 1 : 0,
                maxLevel = 1,

                // EL TRIPLE SE BLOQUEA HASTA TENER EL DOBLE. No por avaricia:
                // sin esto, comprar el triple directo haría que los 80 del doble
                // nunca tuvieran sentido para nadie que pudiera pagar los 120, y
                // la mejora del medio sería dinero tirado para quien ya la
                // compró. Son un escalón, y se suben en orden.
                isLocked = () => shotsPerBurst < 2,
                buy = BuyTripleShot,
            },
        };
    }

    private void BuyFasterCooldown()
    {
        if (fasterCooldown) return;
        if (!Currency.TrySpend(CooldownUpgradeCost)) return;

        fasterCooldown = true;
    }

    private void BuyDoubleShot()
    {
        if (shotsPerBurst >= 2) return;
        if (!Currency.TrySpend(DoubleShotCost)) return;

        shotsPerBurst = 2;
    }

    private void BuyTripleShot()
    {
        if (shotsPerBurst >= 3) return;

        // Se vuelve a preguntar acá y no solo en `isLocked`: la fila bloqueada
        // ya no deja hacer clic, pero este método es público para el juego
        // entero y una regla que solo vive en la UI es una regla que se puede
        // saltear.
        if (shotsPerBurst < 2) return;
        if (!Currency.TrySpend(TripleShotCost)) return;

        shotsPerBurst = 3;
    }
}
