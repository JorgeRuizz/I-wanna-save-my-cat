using UnityEngine;

/// <summary>
/// Item que dropean los cofres para desbloquear una habilidad especial (sea
/// pasiva o activa). Igual que ArrowPickup con las flechas especiales:
/// agarrarlo del piso es lo que realmente desbloquea la habilidad (queda
/// disponible para siempre), con un aviso grande en el centro de la pantalla
/// la primera vez.
/// </summary>
public class AbilityPickup : PickupBase
{
    [SerializeField] private SpecialAbilityType abilityType = SpecialAbilityType.DagaAutomatica;

    /// <summary>Que habilidad es esta que esta tirada en el piso. Lo necesita
    /// la mesa de los Dados para poder nombrarla antes de apostarla (ver
    /// `LuckyDiceStake`).</summary>
    public SpecialAbilityType Type => abilityType;

    [Header("Sprite por tipo (opcional — dejá en None el que no uses, se queda con el sprite que ya tenga el prefab)")]
    [SerializeField] private Sprite dagaAutomaticaSprite;
    [SerializeField] private Sprite boomerangSprite;
    [SerializeField] private Sprite lluviaDeMeteorosSprite;
    [SerializeField] private Sprite meteorosDirigidosSprite;
    [SerializeField] private Sprite hachaVoladoraSprite;
    [SerializeField] private Sprite dagasArrojadizasSprite;
    [SerializeField] private Sprite disparoTripleSprite;
    [SerializeField] private Sprite crossbowSprite;
    [SerializeField] private Sprite ventiscaHeladaSprite;
    [SerializeField] private Sprite dashSprite;
    [SerializeField] private Sprite huesoRebotanteSprite;
    [SerializeField] private Sprite rafagaDeHuesosSprite;
    [SerializeField] private Sprite tormentaElectricaSprite;
    [SerializeField] private Sprite auraDeEspinasSprite;
    [SerializeField] private Sprite orbeOrbitalSprite;
    [SerializeField] private Sprite vampiroAcompananteSprite;
    [SerializeField] private Sprite imanDeLootSprite;
    [SerializeField] private Sprite trampasAlMorirSprite;
    [Tooltip("Dejalo en None para usar el tridente generado por código (TridentSpriteFactory) — no hace falta arte propio para este.")]
    [SerializeField] private Sprite tridenteSprite;
    [SerializeField] private Sprite golpeCongelanteSprite;
    [Tooltip("Dejalo en None para usar las dos siluetas espalda con espalda dibujadas por código (AbilityIconFactory.BackToBack).")]
    [SerializeField] private Sprite sombraSprite;
    [Header("Habilidades de defensa del Centro de Energía — reusá los MISMOS sprites de arriba (Daga Automática/Vampiro Acompañante/Aura de Espinas), el ícono es igual, solo cambia a quién desbloquea")]
    [SerializeField] private Sprite centroDagaAutomaticaSprite;
    [SerializeField] private Sprite centroVampiroGuardiaSprite;
    [SerializeField] private Sprite centroBarreraDeEspinasSprite;
    [Tooltip("Podés reusar el mismo sprite que ya tengas puesto en \"Golpe Congelante Sprite\" de arriba.")]
    [SerializeField] private Sprite centroGolpeCongelanteSprite;
    [Tooltip("Podés reusar el mismo sprite que ya tengas puesto en \"Tormenta Electrica Sprite\" de arriba, si tiene uno.")]
    [SerializeField] private Sprite centroContragolpeElectricoSprite;
    [Tooltip("Podés reusar el mismo sprite que ya tengas puesto en \"Ventisca Helada Sprite\" de arriba, si tiene uno.")]
    [SerializeField] private Sprite centroCampoDeRalentizacionSprite;

    [Header("Aviso de desbloqueo (mensaje grande centrado en pantalla — se autocompleta solo si lo dejás en None)")]
    [SerializeField] private AbilityUnlockBanner unlockBanner;

    [Header("Si ya tenías esta habilidad, en vez de no hacer nada la mejora directo (gratis, sin pasar por la Tienda) esta cantidad de niveles de una")]
    [SerializeField] private int repeatUpgradeLevels = 2;

    [Tooltip("Se fuerza por código al arrancar — sin esto queda en el mismo Sorting Order (0) que cajas, decoración y demás objetos del piso, así que según en qué orden se dibujen puede terminar tapado por cualquiera de esos en vez de verse siempre por encima.")]
    [SerializeField] private int spriteSortingOrder = 8;

    private SpriteRenderer spriteRenderer;

    protected override void Awake()
    {
        base.Awake();

        // El ícono se dibuja con un SpriteRenderer creado en caliente en un
        // hijo nuevo, no reusando el que ya trae el Prefab en la raíz — igual
        // que el resto de los efectos de este juego (Orbe Orbital, chispas
        // del Centro de Energía, vórtice), todos armados así. Se probó con
        // el SpriteRenderer del Prefab directo y, por algún motivo que no se
        // pudo aislar revisando código/prefab/logs, el ícono nunca se veía
        // aunque el sprite quedaba bien asignado — este mismo patrón sí
        // funciona en todos los demás casos, así que se dejó de insistir con
        // el de la raíz y se apaga (por si acaso, no se borra del Prefab).
        SpriteRenderer legacyRenderer = GetComponent<SpriteRenderer>();
        if (legacyRenderer != null) legacyRenderer.enabled = false;

        GameObject iconObject = new GameObject("Icon");
        iconObject.transform.SetParent(transform, false);
        spriteRenderer = iconObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = spriteSortingOrder;
        spriteRenderer.color = Color.white;
    }

    public void Setup(SpecialAbilityType type)
    {
        abilityType = type;
        ApplySprite();
    }

    private void ApplySprite()
    {
        if (spriteRenderer == null) return;

        Sprite sprite = null;
        switch (abilityType)
        {
            case SpecialAbilityType.DagaAutomatica: sprite = dagaAutomaticaSprite; break;
            case SpecialAbilityType.Boomerang: sprite = boomerangSprite; break;
            case SpecialAbilityType.LluviaDeMeteoros: sprite = lluviaDeMeteorosSprite; break;
            case SpecialAbilityType.MeteorosDirigidos: sprite = meteorosDirigidosSprite; break;
            case SpecialAbilityType.HachaVoladora: sprite = hachaVoladoraSprite; break;
            case SpecialAbilityType.DagasArrojadizas: sprite = dagasArrojadizasSprite; break;
            case SpecialAbilityType.DisparoTriple: sprite = disparoTripleSprite; break;
            case SpecialAbilityType.CrossbowAutomatico: sprite = crossbowSprite; break;
            case SpecialAbilityType.VentiscaHelada: sprite = ventiscaHeladaSprite; break;
            case SpecialAbilityType.Dash: sprite = dashSprite; break;
            case SpecialAbilityType.HuesoRebotante: sprite = huesoRebotanteSprite; break;
            case SpecialAbilityType.RafagaDeHuesos: sprite = rafagaDeHuesosSprite; break;
            case SpecialAbilityType.TormentaElectrica: sprite = tormentaElectricaSprite; break;
            case SpecialAbilityType.AuraDeEspinas: sprite = auraDeEspinasSprite; break;
            case SpecialAbilityType.OrbeOrbital: sprite = orbeOrbitalSprite; break;
            case SpecialAbilityType.VampiroAcompanante: sprite = vampiroAcompananteSprite; break;
            case SpecialAbilityType.ImanDeLoot: sprite = imanDeLootSprite; break;
            case SpecialAbilityType.TrampasAlMorir: sprite = trampasAlMorirSprite; break;
            case SpecialAbilityType.FlechasTridente: sprite = tridenteSprite != null ? tridenteSprite : TridentSpriteFactory.BuildIconSprite(); break;
            case SpecialAbilityType.GolpeCongelante: sprite = golpeCongelanteSprite; break;
            case SpecialAbilityType.Sombra: sprite = sombraSprite; break;

            // Sin campo en el Inspector: usa su propio dibujo. La Cobra se
            // agrego por codigo entera, asi que pedir que alguien le arrastre un
            // sprite a mano seria una via mas de que quede invisible por
            // olvido.
            case SpecialAbilityType.Cobra: sprite = CobraSpriteFactory.Still; break;

            // Sin campo en el Inspector, por lo mismo que la Cobra: la
            // habilidad se agrego entera por codigo.
            case SpecialAbilityType.Desvio: sprite = AbilityIconRegistry.Get(SpecialAbilityType.Desvio, 24); break;
            case SpecialAbilityType.Latigo: sprite = AbilityIconRegistry.Get(SpecialAbilityType.Latigo, 24); break;
            case SpecialAbilityType.NinjaDelSol: sprite = AbilityIconRegistry.Get(SpecialAbilityType.NinjaDelSol, 24); break;
            case SpecialAbilityType.Escudo: sprite = AbilityIconRegistry.Get(SpecialAbilityType.Escudo, 24); break;
            case SpecialAbilityType.Proyectada: sprite = AbilityIconRegistry.Get(SpecialAbilityType.Proyectada, 24); break;
            case SpecialAbilityType.Cetro: sprite = AbilityIconRegistry.Get(SpecialAbilityType.Cetro, 24); break;
            case SpecialAbilityType.VaritaDeCuracion: sprite = AbilityIconRegistry.Get(SpecialAbilityType.VaritaDeCuracion, 24); break;
            case SpecialAbilityType.EnergiaEstatica: sprite = AbilityIconRegistry.Get(SpecialAbilityType.EnergiaEstatica, 24); break;
            case SpecialAbilityType.RenacerAutomatico: sprite = AbilityIconRegistry.Get(SpecialAbilityType.RenacerAutomatico, 24); break;
            case SpecialAbilityType.DagaDoble: sprite = AbilityIconRegistry.Get(SpecialAbilityType.DagaDoble, 24); break;
            case SpecialAbilityType.CentroDagaAutomatica: sprite = centroDagaAutomaticaSprite; break;
            case SpecialAbilityType.CentroVampiroGuardia: sprite = centroVampiroGuardiaSprite; break;
            case SpecialAbilityType.CentroBarreraDeEspinas: sprite = centroBarreraDeEspinasSprite; break;
            case SpecialAbilityType.CentroGolpeCongelante: sprite = centroGolpeCongelanteSprite; break;
            case SpecialAbilityType.CentroContragolpeElectrico: sprite = centroContragolpeElectricoSprite; break;
            case SpecialAbilityType.CentroCampoDeRalentizacion: sprite = centroCampoDeRalentizacionSprite; break;

            // Sin campo en el Inspector, como la Cobra y el Desvio: la
            // habilidad se agrego entera por codigo.
            case SpecialAbilityType.CentroEsquiva: sprite = AbilityIconRegistry.Get(SpecialAbilityType.CentroEsquiva, 24); break;
            case SpecialAbilityType.CentroEclipseLunar: sprite = AbilityIconRegistry.Get(SpecialAbilityType.CentroEclipseLunar, 24); break;
            case SpecialAbilityType.CentroEcoLunar: sprite = AbilityIconRegistry.Get(SpecialAbilityType.CentroEcoLunar, 24); break;
            case SpecialAbilityType.CentroYoYo: sprite = AbilityIconRegistry.Get(SpecialAbilityType.CentroYoYo, 24); break;
        }

        // Si no hay sprite puesto a mano en el Inspector, en vez del rombo
        // genérico de antes usa el mismo ícono dibujado por código que ya se
        // ve en la fila equivalente de la Tienda (y en el HUD de
        // habilidades desbloqueadas) — mismo arte en los tres lugares, a
        // pedido del usuario. `AbilityIconRegistry.Get` solo puede devolver
        // null para un tipo que no esté en el switch (no debería pasar, el
        // enum entero está cubierto) así que el rombo se deja como último
        // respaldo para que nunca quede invisible del todo.
        spriteRenderer.sprite = sprite != null
            ? sprite
            : (AbilityIconRegistry.Get(abilityType, 24) ?? GetFallbackIconSprite());

        NormalizeDisplaySize();
    }

    /// <summary>Deja el pickup del mismo tamaño en pantalla, le haya tocado el
    /// sprite que le haya tocado.
    ///
    /// EL PROBLEMA QUE ARREGLA. Las habilidades sacan su ícono de dos lugares
    /// distintos: unas tienen arte propio asignado en el Prefab, y las demás lo
    /// generan por código (`AbilityIconRegistry`). Los dos dibujan "un ícono",
    /// pero no miden lo mismo: los generados salen a 24 píxeles con 24 de
    /// pixels-per-unit, o sea UNA celda exacta, y encima el Prefab del pickup
    /// viene con escala 0.5 — así que terminaban ocupando media celda, y como
    /// el dibujo no llena su propia textura, lo que se veía era una manchita en
    /// el piso. El arte hecho a mano usa otro pixels-per-unit y por eso ESOS sí
    /// se veían bien: no era que algunos estuvieran mal, era que cada uno traía
    /// su propia escala y nadie las ponía de acuerdo.
    ///
    /// SE MIDE EL SPRITE Y SE CORRIGE, en vez de buscar el número correcto para
    /// cada uno. `bounds` ya viene en unidades de mundo —con el
    /// pixels-per-unit adentro— así que esto vale igual para los de arte, los
    /// generados y cualquiera que se agregue mañana, sin tener que acordarse de
    /// nada.
    ///
    /// SE MIRA EL LADO MAS LARGO y no el ancho: un ícono alto y flaco (una
    /// daga) y uno cuadrado (un orbe) tienen que ocupar lo mismo EN PANTALLA, y
    /// eso lo decide su dimensión mayor. Igualando por ancho, la daga quedaría
    /// gigante.</summary>
    private void NormalizeDisplaySize()
    {
        if (spriteRenderer == null || spriteRenderer.sprite == null) return;

        Vector2 size = spriteRenderer.sprite.bounds.size;
        float largest = Mathf.Max(size.x, size.y);

        if (largest < 0.0001f) return;

        // SE ESCALA EL HIJO DEL ICONO, NO LA RAIZ. En la raíz están el
        // collider con el que se recoge y la escala 0.5 del Prefab; tocarla
        // cambiaría también el alcance para levantarlo, que no tiene nada que
        // ver con lo grande que se vea. Escalando solo el dibujo, el pickup se
        // ve mejor sin que cambie en nada cómo se juega.
        //
        // Y por eso se divide por la escala de la raíz: el hijo la hereda, así
        // que sin compensarla el resultado final volvería a quedar a la mitad.
        float rootScale = Mathf.Abs(transform.localScale.y);
        if (rootScale < 0.0001f) rootScale = 1f;

        float scale = TargetWorldSize / largest / rootScale;

        Transform icon = spriteRenderer.transform;
        icon.localScale = new Vector3(scale, scale, icon.localScale.z);
    }

    /// <summary>Cuánto mide un pickup de habilidad en el piso, en celdas.
    ///
    /// Tres cuartos de celda: lo bastante grande para que se lea de un vistazo
    /// qué habilidad es sin agacharse a mirar, y lo bastante chico para que no
    /// tape el piso ni se confunda con un enemigo. Es además el tamaño al que
    /// ya se veían los que tenían arte propio, que son los que el jugador
    /// describe como "normales".</summary>
    private const float TargetWorldSize = 0.75f;

    private static Sprite fallbackIconSprite;

    /// <summary>Rombo brillante genérico — de relleno para cualquier tipo de
    /// habilidad que por algún motivo se quede sin sprite propio asignado,
    /// para que nunca quede invisible del todo.</summary>
    private static Sprite GetFallbackIconSprite()
    {
        if (fallbackIconSprite != null) return fallbackIconSprite;

        const int size = 24;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Vector2 center = new Vector2(size / 2f, size / 2f);
        float half = size / 2f - 1f;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float manhattan = Mathf.Abs(x + 0.5f - center.x) + Mathf.Abs(y + 0.5f - center.y);
                Color c = manhattan <= half
                    ? new Color(0.95f, 0.85f, 0.2f)
                    : new Color(0f, 0f, 0f, 0f);
                tex.SetPixel(x, y, c);
            }
        }

        tex.filterMode = FilterMode.Bilinear;
        tex.Apply();

        fallbackIconSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        return fallbackIconSprite;
    }

    protected override void Start()
    {
        base.Start();

        if (unlockBanner == null) unlockBanner = FindObjectOfType<AbilityUnlockBanner>();
    }

    protected override void Collect()
    {
        if (!IsOwned(abilityType))
        {
            SetUnlocked(abilityType);
            LuckyCatBuff.PreservePermanentUnlock(abilityType);

            // La primera habilidad nueva es el momento de decir que lo
            // aprendido baja con el jugador y no se queda en este piso.
            CenterVoice.TellProgress();
            if (unlockBanner != null) unlockBanner.Show($"¡{GetLabel(abilityType)} desbloqueada!");
            return;
        }

        // Una mejora cuenta sobre el nivel propio aun si el gato presta otro.
        if (!AbilityUpgradeRegistry.CanStillUpgrade(abilityType)) return;

        AbilityUpgradeRegistry.AddLevels(abilityType, repeatUpgradeLevels);
        int newLevel = LuckyCatBuff.OwnedUpgradeLevel(abilityType);
        if (newLevel >= 0 && unlockBanner != null)
        {
            unlockBanner.Show($"¡Mejora de {GetLabel(abilityType)}! (Nivel {newLevel})");
        }
    }

    public static string GetLabel(SpecialAbilityType type)
    {
        switch (type)
        {
            case SpecialAbilityType.DagaAutomatica: return "Daga Automática";
            case SpecialAbilityType.Boomerang: return "Boomerang Mágico";
            case SpecialAbilityType.LluviaDeMeteoros: return "Lluvia de Meteoros";
            case SpecialAbilityType.MeteorosDirigidos: return "Meteoros Dirigidos";
            case SpecialAbilityType.HachaVoladora: return "Hacha Voladora";
            case SpecialAbilityType.DagasArrojadizas: return "Dagas Arrojadizas";
            case SpecialAbilityType.DisparoTriple: return "Disparo Triple";
            case SpecialAbilityType.CrossbowAutomatico: return "Crossbow Automático";
            case SpecialAbilityType.VentiscaHelada: return "Ventisca Helada";
            case SpecialAbilityType.Dash: return "Dash";
            case SpecialAbilityType.HuesoRebotante: return "Hueso Rebotante";
            case SpecialAbilityType.RafagaDeHuesos: return "Ráfaga de Huesos";
            case SpecialAbilityType.TormentaElectrica: return "Tormenta Eléctrica";
            case SpecialAbilityType.AuraDeEspinas: return "Aura de Espinas";
            case SpecialAbilityType.OrbeOrbital: return "Orbe Orbital";
            case SpecialAbilityType.VampiroAcompanante: return "Vampiro Acompañante";
            case SpecialAbilityType.ImanDeLoot: return "Imán de Loot";
            case SpecialAbilityType.DadosDeLaSuerte: return "Dados de la Suerte";
            case SpecialAbilityType.TrampasAlMorir: return "Trampas al Morir";
            case SpecialAbilityType.FlechasTridente: return "Flechas Tridente";
            case SpecialAbilityType.GolpeCongelante: return "Golpe Congelante";
            case SpecialAbilityType.Desvio: return "Desvío";
            case SpecialAbilityType.Cetro: return "Cetro Persuasivo";
            case SpecialAbilityType.VaritaDeCuracion: return "Varita de Curación";
            case SpecialAbilityType.EnergiaEstatica: return "Lazo Eléctrico";
            case SpecialAbilityType.RenacerAutomatico: return "Renacer del Gato";
            case SpecialAbilityType.DagaDoble: return "Daga Doble";
            case SpecialAbilityType.Sombra: return "Sombra";
            case SpecialAbilityType.Cobra: return "Cobra";
            case SpecialAbilityType.CentroDagaAutomatica: return "Daga Automática del Centro";
            case SpecialAbilityType.CentroVampiroGuardia: return "Vampiro Guardia del Centro";
            case SpecialAbilityType.CentroBarreraDeEspinas: return "Barrera de Espinas del Centro";
            case SpecialAbilityType.CentroGolpeCongelante: return "Golpe Congelante Propio";
            case SpecialAbilityType.CentroContragolpeElectrico: return "Contragolpe Eléctrico";
            case SpecialAbilityType.CentroCampoDeRalentizacion: return "Campo de Ralentización";
            case SpecialAbilityType.CentroEsquiva: return "Esquiva del Centro";
            case SpecialAbilityType.CentroEclipseLunar: return "Eclipse Lunar";
            case SpecialAbilityType.CentroEcoLunar: return "Eco Lunar";
            // Quedo como alias del Lazo Electrico tras la fusion: el enum se
            // conserva porque hay guardados que lo nombran.
            case SpecialAbilityType.CentroYoYo: return "Lazo Eléctrico";
            case SpecialAbilityType.Latigo: return "Látigo";
            case SpecialAbilityType.NinjaDelSol: return "Ninja del Sol";
            case SpecialAbilityType.Escudo: return "Escudo";
            case SpecialAbilityType.Proyectada: return "Proyectada";
            default: return "Habilidad";
        }
    }

    /// <summary>Si la habilidad es DEL JUGADOR, no prestada por el gatito.
    ///
    /// `IsUnlocked` contesta "¿se puede usar ahora?" y eso incluye lo que el
    /// modo gatito presta por un rato (ver `LuckyCatBuff`). Esta contesta
    /// "¿es suya?", que es lo que hay que preguntar antes de venderle una
    /// MEJORA: una mejora es permanente y la habilidad prestada no, asi que
    /// comprarla mientras el gato esta era tirar las monedas.</summary>
    public static bool IsOwned(SpecialAbilityType type)
    {
        return LuckyCatBuff.WasOwnedBeforeLoan(type);
    }

    public static bool IsUnlocked(SpecialAbilityType type)
    {
        switch (type)
        {
            case SpecialAbilityType.DagaAutomatica: return PlayerProgress.AutoDaggerUnlocked;
            case SpecialAbilityType.Boomerang: return PlayerProgress.BoomerangUnlocked;
            case SpecialAbilityType.LluviaDeMeteoros: return PlayerProgress.MeteorRainUnlocked;
            case SpecialAbilityType.MeteorosDirigidos: return PlayerProgress.DirectedMeteorsUnlocked;
            case SpecialAbilityType.HachaVoladora: return PlayerProgress.FlyingAxesUnlocked;
            case SpecialAbilityType.DagasArrojadizas: return PlayerProgress.ThrowingDaggersUnlocked;
            case SpecialAbilityType.DisparoTriple: return PlayerProgress.TripleShotUnlocked;
            case SpecialAbilityType.CrossbowAutomatico: return PlayerProgress.CrossbowUnlocked;
            case SpecialAbilityType.VentiscaHelada: return PlayerProgress.IceBlizzardUnlocked;
            case SpecialAbilityType.Dash: return PlayerProgress.DashUnlocked;
            case SpecialAbilityType.HuesoRebotante: return PlayerProgress.BoneThrowUnlocked;
            case SpecialAbilityType.RafagaDeHuesos: return PlayerProgress.BoneBurstUnlocked;
            case SpecialAbilityType.TormentaElectrica: return PlayerProgress.LightningStormUnlocked;
            case SpecialAbilityType.AuraDeEspinas: return PlayerProgress.ThornsAuraUnlocked;
            case SpecialAbilityType.OrbeOrbital: return PlayerProgress.OrbitalOrbsUnlocked;
            case SpecialAbilityType.VampiroAcompanante: return PlayerProgress.VampireCompanionUnlocked;
            case SpecialAbilityType.ImanDeLoot: return PlayerProgress.LootMagnetUnlocked;
            case SpecialAbilityType.TrampasAlMorir: return PlayerProgress.DeathTrapsUnlocked;
            case SpecialAbilityType.FlechasTridente: return PlayerProgress.TridentUnlocked;
            case SpecialAbilityType.GolpeCongelante: return PlayerProgress.FreezeOnHitUnlocked;
            case SpecialAbilityType.Desvio: return PlayerProgress.DeflectUnlocked;
            case SpecialAbilityType.Cetro: return PlayerProgress.ScepterUnlocked;
            case SpecialAbilityType.VaritaDeCuracion: return PlayerProgress.HealingWandUnlocked;
            case SpecialAbilityType.EnergiaEstatica: return PlayerProgress.StaticPullUnlocked;
            case SpecialAbilityType.RenacerAutomatico: return PlayerProgress.AutoRespawnUnlocked;
            case SpecialAbilityType.DagaDoble: return PlayerProgress.DoubleDaggerUnlocked;
            case SpecialAbilityType.Sombra: return PlayerProgress.ShadowCloneUnlocked;
            case SpecialAbilityType.Cobra: return PlayerProgress.CobraUnlocked;
            case SpecialAbilityType.Latigo: return PlayerProgress.WhipUnlocked;
            case SpecialAbilityType.NinjaDelSol: return PlayerProgress.SunNinjaUnlocked;
            case SpecialAbilityType.Escudo: return PlayerProgress.ShieldUnlocked;
            case SpecialAbilityType.Proyectada: return PlayerProgress.ProjectedBeamUnlocked;
            case SpecialAbilityType.CentroDagaAutomatica: return EnergyCenterProgress.AutoDaggerUnlocked;
            case SpecialAbilityType.CentroVampiroGuardia: return EnergyCenterProgress.VampireGuardUnlocked;
            case SpecialAbilityType.CentroBarreraDeEspinas: return EnergyCenterProgress.ThornsBarrierUnlocked;
            case SpecialAbilityType.CentroGolpeCongelante: return EnergyCenterProgress.FreezeBurstUnlocked;
            case SpecialAbilityType.CentroContragolpeElectrico: return EnergyCenterProgress.ElectricBurstUnlocked;
            case SpecialAbilityType.CentroCampoDeRalentizacion: return EnergyCenterProgress.SlowFieldUnlocked;
            case SpecialAbilityType.CentroEsquiva: return EnergyCenterProgress.DodgeUnlocked;
            case SpecialAbilityType.CentroEclipseLunar: return EnergyCenterProgress.EclipseUnlocked;
            case SpecialAbilityType.CentroEcoLunar: return EnergyCenterProgress.EchoUnlocked;
            case SpecialAbilityType.CentroYoYo: return PlayerProgress.StaticPullUnlocked;
            default: return true;
        }
    }

    /// <summary>Prende (o apaga) el flag de desbloqueo que le corresponda a
    /// esta habilidad — `PlayerProgress` para las del jugador,
    /// `EnergyCenterProgress` para las del Centro (ver el comentario de
    /// `SpecialAbilityType`). El parámetro `value` existe solo para los
    /// desbloqueos TEMPORALES del "modo gatito" (ver `LuckyCatBuff`), que
    /// regala habilidades un rato y después tiene que devolverlas a como
    /// estaban; agarrar el item de verdad siempre llama a esto sin el
    /// segundo parámetro, y eso nunca puede quitar nada.</summary>
    public static void SetUnlocked(SpecialAbilityType type, bool value = true)
    {
        switch (type)
        {
            case SpecialAbilityType.DagaAutomatica: PlayerProgress.AutoDaggerUnlocked = value; break;
            case SpecialAbilityType.Boomerang: PlayerProgress.BoomerangUnlocked = value; break;
            case SpecialAbilityType.LluviaDeMeteoros: PlayerProgress.MeteorRainUnlocked = value; break;
            case SpecialAbilityType.MeteorosDirigidos: PlayerProgress.DirectedMeteorsUnlocked = value; break;
            case SpecialAbilityType.HachaVoladora: PlayerProgress.FlyingAxesUnlocked = value; break;
            case SpecialAbilityType.DagasArrojadizas: PlayerProgress.ThrowingDaggersUnlocked = value; break;
            case SpecialAbilityType.DisparoTriple: PlayerProgress.TripleShotUnlocked = value; break;
            case SpecialAbilityType.CrossbowAutomatico: PlayerProgress.CrossbowUnlocked = value; break;
            case SpecialAbilityType.VentiscaHelada: PlayerProgress.IceBlizzardUnlocked = value; break;
            case SpecialAbilityType.Dash: PlayerProgress.DashUnlocked = value; break;
            case SpecialAbilityType.HuesoRebotante: PlayerProgress.BoneThrowUnlocked = value; break;
            case SpecialAbilityType.RafagaDeHuesos: PlayerProgress.BoneBurstUnlocked = value; break;
            case SpecialAbilityType.TormentaElectrica: PlayerProgress.LightningStormUnlocked = value; break;
            case SpecialAbilityType.AuraDeEspinas: PlayerProgress.ThornsAuraUnlocked = value; break;
            case SpecialAbilityType.OrbeOrbital: PlayerProgress.OrbitalOrbsUnlocked = value; break;
            case SpecialAbilityType.VampiroAcompanante: PlayerProgress.VampireCompanionUnlocked = value; break;
            case SpecialAbilityType.ImanDeLoot: PlayerProgress.LootMagnetUnlocked = value; break;
            case SpecialAbilityType.TrampasAlMorir: PlayerProgress.DeathTrapsUnlocked = value; break;
            case SpecialAbilityType.FlechasTridente: PlayerProgress.TridentUnlocked = value; break;
            case SpecialAbilityType.GolpeCongelante: PlayerProgress.FreezeOnHitUnlocked = value; break;
            case SpecialAbilityType.Desvio: PlayerProgress.DeflectUnlocked = value; break;
            case SpecialAbilityType.Cetro: PlayerProgress.ScepterUnlocked = value; break;
            case SpecialAbilityType.VaritaDeCuracion: PlayerProgress.HealingWandUnlocked = value; break;
            case SpecialAbilityType.EnergiaEstatica: PlayerProgress.StaticPullUnlocked = value; break;
            case SpecialAbilityType.RenacerAutomatico: PlayerProgress.AutoRespawnUnlocked = value; break;
            case SpecialAbilityType.DagaDoble: PlayerProgress.DoubleDaggerUnlocked = value; break;
            case SpecialAbilityType.Sombra: PlayerProgress.ShadowCloneUnlocked = value; break;
            case SpecialAbilityType.Cobra: PlayerProgress.CobraUnlocked = value; break;
            case SpecialAbilityType.Latigo: PlayerProgress.WhipUnlocked = value; break;
            case SpecialAbilityType.NinjaDelSol: PlayerProgress.SunNinjaUnlocked = value; break;
            case SpecialAbilityType.Escudo: PlayerProgress.ShieldUnlocked = value; break;
            case SpecialAbilityType.Proyectada: PlayerProgress.ProjectedBeamUnlocked = value; break;
            case SpecialAbilityType.CentroDagaAutomatica: EnergyCenterProgress.AutoDaggerUnlocked = value; break;
            case SpecialAbilityType.CentroVampiroGuardia: EnergyCenterProgress.VampireGuardUnlocked = value; break;
            case SpecialAbilityType.CentroBarreraDeEspinas: EnergyCenterProgress.ThornsBarrierUnlocked = value; break;
            case SpecialAbilityType.CentroGolpeCongelante: EnergyCenterProgress.FreezeBurstUnlocked = value; break;
            case SpecialAbilityType.CentroContragolpeElectrico: EnergyCenterProgress.ElectricBurstUnlocked = value; break;
            case SpecialAbilityType.CentroCampoDeRalentizacion: EnergyCenterProgress.SlowFieldUnlocked = value; break;
            case SpecialAbilityType.CentroEsquiva: EnergyCenterProgress.DodgeUnlocked = value; break;
            case SpecialAbilityType.CentroEclipseLunar: EnergyCenterProgress.EclipseUnlocked = value; break;
            case SpecialAbilityType.CentroEcoLunar: EnergyCenterProgress.EchoUnlocked = value; break;
            case SpecialAbilityType.CentroYoYo: PlayerProgress.StaticPullUnlocked = value; break;
        }
    }
}
