using System.Collections.Generic;
using UnityEngine;

public class ArrowPickup : PickupBase
{
    private static readonly List<ArrowPickup> ActivePickups = new List<ArrowPickup>();

    [SerializeField] private ArrowType arrowType = ArrowType.Normal;

    /// <summary>De que tipo son estas flechas. Lo pregunta `LootValue` para
    /// valorarlas: las de Luz no valen lo mismo que las normales.</summary>
    public ArrowType Type => arrowType;

    [Header("Flecha especial: cuánto da la primera vez que la conseguís vs. las siguientes")]
    [SerializeField] private int specialFirstTimeAmount = 7;
    [SerializeField] private int specialRepeatAmount = 4;

    [Header("La de Vórtice da menos que el resto (instakill + arrastra en área, conviene que sea más escasa)")]
    [SerializeField] private int vortexFirstTimeAmount = 4;
    [SerializeField] private int vortexRepeatAmount = 2;

    [Header("Mensaje de desbloqueo (la primera vez) — reusa el mismo prefab de los números de daño")]
    // ====================== EL AVISO YA NO ES UN NUMERO FLOTANTE ======================
    //
    // Acá había cuatro campos para un `DamageNumber` que salía en el mundo,
    // encima de la flecha recogida. El aviso de habilidad nueva, en cambio,
    // siempre fue un cartel centrado en pantalla
    // (`AbilityPickup.Collect` -> `AbilityUnlockBanner.Show`).
    //
    // O sea que eran dos sistemas distintos diciendo lo mismo, y el reporte
    // es la consecuencia directa: recogiendo las dos cosas juntas, una salía
    // centrada y la otra "a la derecha" — donde estuviera tirada la flecha —
    // y se encimaban.
    //
    // Ahora las dos pasan por el mismo cartel, y por lo tanto por el mismo
    // `BannerStack`, que las reparte en carriles para que no se pisen. Los
    // cuatro campos se fueron con el número flotante.
    [SerializeField] private AbilityUnlockBanner unlockBanner;

    private PlayerAttack playerAttack;

    public void Setup(ArrowType type)
    {
        arrowType = type;
    }

    protected override void Start()
    {
        base.Start();

        if (Player != null)
        {
            playerAttack = Player.GetComponent<PlayerAttack>();
        }
    }

    /// <summary>Con el carcaj de ese tipo lleno, la flecha se queda en el
    /// piso.
    ///
    /// NO SE PIERDE Y NO SE RECOGE: espera. Es la única respuesta que no le
    /// miente al jugador — destruirla le sacaría loot por estar lleno, y
    /// recogerla sin sumar nada sería lo mismo pero sin que se note.
    ///
    /// Quedándose ahí, además, el piso le dice cuánto le sobra: si al volver de
    /// gastar flechas siguen estando, las levanta. El carcaj pasa a ser algo
    /// que se administra en vez de un número que solo sube.
    ///
    /// LA PRIMERA DE UN TIPO SIEMPRE SE PUEDE AGARRAR aunque el tope sea cero
    /// por lo que sea: esa primera es la que DESBLOQUEA el tipo, y bloquear un
    /// desbloqueo dejaría al jugador sin entender nunca qué era esa flecha.
    /// </summary>
    protected override void Awake()
    {
        base.Awake();
        // Mantener una orientación común permite reconocer el diseño de las
        // flechas y evita que una lluvia parezca una pila desordenada.
        transform.rotation = Quaternion.identity;
        ActivePickups.Add(this);
    }

    protected override bool IsAdditionalScatterLandingBlocked(Vector2 position)
    {
        if (!GridRails.Ready) return IsNearAnotherArrow(position);

        Vector2 candidateCenter = GridRails.CellCenter(position);
        for (int i = ActivePickups.Count - 1; i >= 0; i--)
        {
            ArrowPickup other = ActivePickups[i];
            if (other == null)
            {
                ActivePickups.RemoveAt(i);
                continue;
            }
            if (other == this) continue;
            if ((candidateCenter - GridRails.CellCenter(other.ScatterLandingPosition)).sqrMagnitude < 0.0001f)
                return true;
        }
        return false;
    }
    private bool IsNearAnotherArrow(Vector2 position)
    {
        const float minimumSeparation = 0.18f;
        float minimumSqrDistance = minimumSeparation * minimumSeparation;
        for (int i = 0; i < ActivePickups.Count; i++)
        {
            ArrowPickup other = ActivePickups[i];
            if (other == null || other == this) continue;
            if (((Vector2)other.ScatterLandingPosition - position).sqrMagnitude < minimumSqrDistance)
                return true;
        }

        return false;
    }

    private void OnDestroy()
    {
        ActivePickups.Remove(this);
    }

    // ====================== CARBONIZADA ======================
    //
    // Pedido (L2-03): "si el fuego termina y la flecha sigue sin recogerse en
    // su área, la flecha queda carbonizada e inmediatamente deja de ser
    // recogible; después desaparece tras un breve feedback visual".
    //
    // Las dos mitades importan y van en ese orden: PRIMERO deja de poder
    // recogerse y DESPUES se ve cómo se consume. Al revés —destruirla tras el
    // efecto, dejándola recogible mientras tanto— el jugador la levantaría
    // mientras se quema, que es exactamente lo que la regla quita.
    //
    // Y quien la quema es la llama al apagarse, no esta clase: la condición
    // es "al terminar ESE fuego", y solo la llama sabe cuándo termina (ver
    // `FirePatch.BurnLeftoverArrows`).
    private bool charred;

    /// <summary>Cuánto dura el humito antes de desaparecer. Corto: es un
    /// aviso de lo que pasó, no una animación.</summary>
    private const float CharSeconds = 0.5f;

    /// <summary>El gris de lo quemado.</summary>
    private static readonly Color CharTint = new Color(0.22f, 0.2f, 0.2f);

    public void Char()
    {
        if (charred) return;
        charred = true;

        // DEJA DE SER RECOGIBLE YA: el collider se apaga en el mismo cuadro.
        // `CanCollect` también lo niega, por si algo llega por otro camino —
        // las dos cosas, porque una sola deja una ventana.
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;

        foreach (SpriteRenderer art in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (art != null) art.color = CharTint;
        }

        ArrowFx.Burst(transform.position, 6, new Color(0.35f, 0.33f, 0.33f),
            0.09f, 0.4f, 0.18f);

        Destroy(gameObject, CharSeconds);
    }

    protected override bool CanCollect()
    {
        // Carbonizada no se recoge, pase lo que pase.
        if (charred) return false;

        if (playerAttack == null) return true;
        if (arrowType == ArrowType.Normal) return !playerAttack.IsFullOf(ArrowType.Normal);

        if (!IsUnlocked(arrowType)) return true;

        return !playerAttack.IsFullOf(arrowType);
    }

    protected override void Collect()
    {
        if (playerAttack == null) return;

        if (arrowType == ArrowType.Normal)
        {
            playerAttack.ReturnAmmo(ArrowType.Normal);
            return;
        }

        // La primera vez que agarrás una flecha especial de un tipo, queda
        // desbloqueada para siempre (goblins y cofres ya pueden dropearla) y
        // te avisa con un mensaje — las siguientes veces solo suma munición.
        bool firstTime = !IsUnlocked(arrowType);
        if (firstTime) SetUnlocked(arrowType);

        int amount;
        if (arrowType == ArrowType.Vortice || arrowType == ArrowType.Luz)
        {
            // La de Luz viene de a pocas igual que el Vortice: las dos cambian
            // una pelea entera de un tiro, asi que llegan contadas.
            amount = firstTime ? vortexFirstTimeAmount : vortexRepeatAmount;
        }
        else
        {
            amount = firstTime ? specialFirstTimeAmount : specialRepeatAmount;
        }
        playerAttack.AddSpecialAmmo(arrowType, amount);

        // ====================== EN EL TUTORIAL, LA DE LUZ SE EQUIPA SOLA ======================
        //
        // Pedido: "cuando player recoge las flechas de luz del tutorial
        // siempre deben seleccionarse como las que se usan actualmente, para
        // que player tenga mas probabilidad de probarlas con el goblin".
        //
        // Y es el unico sitio del juego donde recoger algo cambia lo
        // equipado, a proposito: en una partida normal, cambiarle el arma al
        // jugador porque paso por encima de una municion seria quitarle una
        // decision que el ya tomo. En el tutorial no hay decision todavia —
        // la flecha de Luz esta puesta ahi JUSTO para que la pruebe con el
        // goblin que tiene enfrente, y si se queda en las normales el tutorial
        // le enseña a ignorarla.
        //
        // SIEMPRE, no solo la primera vez: en el techo se recoge mas de una
        // tanda, y si la segunda no reequipa, un jugador que cambio a normales
        // en el medio se queda sin la de Luz cuando mas la necesita.
        if (arrowType == ArrowType.Luz && TutorialLevel.IsActive)
        {
            playerAttack.SelectArrowType((int)ArrowType.Luz);
        }

        if (firstTime) ShowUnlockMessage();
    }

    private void ShowUnlockMessage()
    {
        // Se busca igual que en `AbilityPickup`: el cartel vive en la escena
        // y hay uno solo.
        if (unlockBanner == null) unlockBanner = FindObjectOfType<AbilityUnlockBanner>();
        if (unlockBanner == null) return;

        // MISMA FRASE Y MISMO FORMATO que el de habilidad nueva
        // (`¡X desbloqueada!`): dos avisos que dicen lo mismo y se ven
        // distinto se leen como dos cosas distintas.
        unlockBanner.Show($"¡{ArrowLabel(arrowType)} desbloqueada!");
    }

    private static string ArrowLabel(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return "Flecha de Fuego";
            case ArrowType.Veneno: return "Flecha de Veneno";
            case ArrowType.Explosiva: return "Flecha Explosiva";
            case ArrowType.Rayo: return "Flecha de Rayo";
            case ArrowType.Hielo: return "Flecha de Hielo";
            case ArrowType.Perforante: return "Flecha Perforante";
            case ArrowType.Viento: return "Flecha de Viento";
            case ArrowType.Vortice: return "Flecha de Vórtice";
            case ArrowType.Luz: return "Flecha de Luz";
            case ArrowType.Telarana: return "Flecha de Telaraña";
            case ArrowType.Espejismo: return "Flecha de Espejismo";
            default: return "Flecha";
        }
    }

    private static bool IsUnlocked(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: return PlayerProgress.FireArrowUnlocked;
            case ArrowType.Veneno: return PlayerProgress.PoisonArrowUnlocked;
            case ArrowType.Explosiva: return PlayerProgress.ExplosiveArrowUnlocked;
            case ArrowType.Rayo: return PlayerProgress.LightningArrowUnlocked;
            case ArrowType.Hielo: return PlayerProgress.IceArrowUnlocked;
            case ArrowType.Perforante: return PlayerProgress.PiercingArrowUnlocked;
            case ArrowType.Viento: return PlayerProgress.WindArrowUnlocked;
            case ArrowType.Vortice: return PlayerProgress.VortexArrowUnlocked;
            case ArrowType.Luz: return PlayerProgress.LightArrowUnlocked;
            case ArrowType.Telarana: return PlayerProgress.WebArrowUnlocked;
            case ArrowType.Espejismo: return PlayerProgress.MirageArrowUnlocked;
            default: return true;
        }
    }

    private static void SetUnlocked(ArrowType type)
    {
        switch (type)
        {
            case ArrowType.Fuego: PlayerProgress.FireArrowUnlocked = true; break;
            case ArrowType.Veneno: PlayerProgress.PoisonArrowUnlocked = true; break;
            case ArrowType.Explosiva: PlayerProgress.ExplosiveArrowUnlocked = true; break;
            case ArrowType.Rayo: PlayerProgress.LightningArrowUnlocked = true; break;
            case ArrowType.Hielo: PlayerProgress.IceArrowUnlocked = true; break;
            case ArrowType.Perforante: PlayerProgress.PiercingArrowUnlocked = true; break;
            case ArrowType.Viento: PlayerProgress.WindArrowUnlocked = true; break;
            case ArrowType.Vortice: PlayerProgress.VortexArrowUnlocked = true; break;
            case ArrowType.Luz: PlayerProgress.LightArrowUnlocked = true; break;
            case ArrowType.Telarana: PlayerProgress.WebArrowUnlocked = true; break;
            case ArrowType.Espejismo: PlayerProgress.MirageArrowUnlocked = true; break;
        }
    }
}
