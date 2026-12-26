using UnityEngine;

/// <summary>
/// El Centro de Energía dormido que espera detrás de la puerta de salida, a
/// unas celdas por el pasillo (ver
/// `ProceduralLevelGenerator.PlaceDormantEnergyCenter`).
///
/// Dormido se ve y se comporta como lo contrario de un Centro vivo: APOYADO
/// en el piso, apagado, gris, sin flotar y sin electricidad. Esa diferencia
/// es lo único que le cuenta al jugador que ahí hay algo que todavía no es
/// suyo, y hace que despertarlo se note.
///
/// Al tocarlo, DESPUÉS de abrirse la puerta del pasillo, se abre la elección
/// (ver `EnergyDonationDialog`), que pausa el juego porque la decisión no se
/// puede deshacer en toda la partida. La cinemática del gato no activa el
/// contacto. Elegida
/// la opción, corre la animación del traspaso (`EnergyTransferAnimation`) y
/// recién al terminar despierta de verdad.
///
/// CÓMO DESPIERTA. No "se transforma": instancia una copia del Centro de
/// Energía que ya está en la escena y se borra a sí mismo. Es a propósito y
/// es lo que el pedido pidió para probar ("por mientras repetimos el mismo
/// centro"): así el Centro nuevo nace con TODO lo que el viejo sabe hacer
/// —tienda, defensas, barra de vida, efectos— sin tener que mantener una
/// segunda versión en paralelo que se iría desincronizando.
///
/// LIMITACIÓN CONOCIDA, a resolver cuando toque el selector de Centros de la
/// tienda: `EnergyCenterProgress` es GLOBAL, no por-Centro (está dicho en su
/// propio comentario). O sea que las defensas que compra la donación las
/// tienen LOS DOS Centros, no solo el nuevo. Para probar el flujo está bien;
/// para la versión final, ese estático tiene que pasar a ser por-instancia.
/// </summary>
public class DormantEnergyCenter : MonoBehaviour
{
    private static readonly Color AsleepTint = new Color(0.82f, 0.85f, 0.95f);

    [SerializeField] private float touchRadius = 1.1f;
    [SerializeField] private float coreScale = 0.5f;

    private SpriteRenderer spriteRenderer;
    private Transform player;
    private LevelExitDoor exitDoor;
    private bool resolved;
    private bool dialogOpen;
    private bool awakeningStarted;

    /// <summary>True si en esta partida el jugador ya decidió qué hacer con
    /// un Centro dormido. Es estático porque la decisión es de la PARTIDA, no
    /// del objeto: el jugador no puede volver sobre sus pasos, ni acá ni
    /// reentrando al pasillo.</summary>
    public static bool AlreadyDecidedThisRun { get; private set; }


    // ------------------------------------------------- guardado de partidas
    //
    // Este estado es privado a proposito y asi tiene que seguir: nadie de
    // afuera deberia poder manosearlo. Lo unico que se abre es una puerta
    // chica para el guardado (ver `SaveSlots`), que necesita sacarlo entero y
    // volverlo a poner entero.

    public static void Import(bool decided)
    {
        AlreadyDecidedThisRun = decided;
    }

    public static void ResetRunState()
    {
        AlreadyDecidedThisRun = false;
    }

    public static DormantEnergyCenter Create(Vector3 worldPosition)
    {
        GameObject obj = new GameObject("CentroDeEnergiaDormido");
        obj.transform.position = new Vector3(worldPosition.x, worldPosition.y, 0f);

        return obj.AddComponent<DormantEnergyCenter>();
    }

    private void Awake()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        exitDoor = FindObjectOfType<LevelExitDoor>();

        BuildVisual();
    }

    /// <summary>Se copia el sprite del Centro que ya está en la escena y se
    /// pinta gris apagado. Copiarlo en vez de dibujar uno nuevo garantiza que
    /// el jugador reconozca de inmediato QUÉ es lo que está viendo: es el
    /// mismo objeto que ya defiende su base, pero muerto.</summary>
    private void BuildVisual()
    {
        spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
        spriteRenderer.sortingOrder = 2;

        // ES UNA LUNA, NO OTRA TIERRA GRIS.
        //
        // Antes se copiaba el sprite del Centro vivo y se le pasaba un tinte
        // gris por encima. Era practico, pero el resultado era el mismo planeta
        // otra vez con un filtro: se leia como un marcador de programador y no
        // como un objeto.
        //
        // La Luna arregla las dos cosas de una. Sigue siendo obviamente de la
        // misma familia que la Tierra —un cuerpo celeste redondo del mismo
        // tamanio—, asi que el jugador entiende que es sin que nadie se lo
        // diga; y la Luna NO BRILLA CON LUZ PROPIA, que es exactamente lo que
        // hay que contar de un Centro apagado. El objeto y su estado dicen lo
        // mismo. Ver `MoonSpriteFactory`.
        spriteRenderer.sprite = MoonSpriteFactory.Dormant;

        // Apenas tocada de azul frio, no gris encima de gris: el dibujo ya
        // viene apagado, asi que el tinte solo tiene que enfriarlo un poco.
        spriteRenderer.color = AsleepTint;

        GameObject liveCenter = GameObject.FindWithTag("EnergyCenter");
        if (liveCenter != null)
        {
            transform.localScale = liveCenter.transform.localScale * coreScale;
        }

        // Sin sombra separada y sin flotar: apoyado en el piso. La ausencia de
        // esas dos cosas es justamente lo que lo lee como "apagado", porque
        // son las dos que tiene el Centro vivo.
    }

    private void Update()
    {
        if (resolved || dialogOpen || player == null) return;
        if (AlreadyDecidedThisRun) return;

        // El Centro solo se puede descubrir después de que el pasillo se abra.
        // La cinemática del gato traslada al jugador por el mapa y no debe
        // contar como una aproximación voluntaria al objeto.
        if (exitDoor == null) exitDoor = FindObjectOfType<LevelExitDoor>();
        if (exitDoor == null || !exitDoor.IsOpened || RespawnCatCinematic.IsPlaying) return;

        if (Vector2.Distance(transform.position, player.position) > touchRadius) return;

        OpenDialog();
    }

    private void OpenDialog()
    {
        dialogOpen = true;
        EnergyDonationDialog.Show(HandleChoice);
    }

    private void HandleChoice(EnergyDonationChoice choice, EnergyDonation.Plan plan)
    {
        dialogOpen = false;
        resolved = true;
        AlreadyDecidedThisRun = true;

        if (choice == EnergyDonationChoice.Nada)
        {
            ShowBanner("SIGUES SOLO",
                "El corazón dormido se queda en el umbral. Subes entero, y lo que venga lo enfrentas con tus propias manos.");
            return;
        }

        EnergyDonation.Result result = EnergyDonation.Execute(plan);

        float lostFraction = result.Donated > 0 ? (float)result.Lost / result.Donated : 0f;

        EnergyTransferAnimation.Play(transform, result.Donated, lostFraction, () => Awaken(result));
    }

    /// <summary>El momento en que deja de ser un adorno: nace el Centro vivo y
    /// este objeto se borra.</summary>
    private void Awaken(EnergyDonation.Result result)
    {
        if (awakeningStarted) return;
        awakeningStarted = true;

        ArrowFx.Burst(transform.position, 30, new Color(0.4f, 0.9f, 1f), 0.22f, 0.6f, 1.2f);

        GameObject liveCenter = GameObject.FindWithTag("EnergyCenter");
        if (liveCenter != null)
        {
            GameObject awakened = Instantiate(liveCenter, transform.position, Quaternion.identity);
            awakened.name = "Centro de Energia (Luna)";

            // Y SE LE PONE SU CARA. El clon trae la Tierra del primer Centro
            // —es de donde se copio— y dos Tierras en el mismo piso no se leen
            // como dos Centros distintos, se leen como un duplicado.
            //
            // Es el MISMO dibujo que el jugador vio dormido todo el nivel (ver
            // `MoonSpriteFactory`, que ya lo usaba este objeto), asi que
            // despertar no le cambia la identidad: le cambia el estado.
            //
            // Por ahora el cambio es solo visual, como se pidio: la Luna se
            // comporta exactamente como el primer Centro hasta que tenga
            // mecanicas propias.
            EnergyCenterEffects effects = awakened.GetComponent<EnergyCenterEffects>();

            if (effects != null) effects.SetCoreSprite(MoonSpriteFactory.Build(128));
        }

        // LA PANTALLA SE CIERRA CON EL BOTON, NO CON UN RELOJ. Esto era un
        // cartel temporizado y se iba solo mientras el jugador todavía estaba
        // leyendo qué compró con su energía — ver `EnergyDonationDialog.ShowAwakening`.
        // Y DESPUES DEL DESPERTAR, EL FINAL DE LA DEMO.
        //
        // Va encadenado al cierre del cartel anterior y no en paralelo: son dos
        // pantallas de la misma escena y encimarlas dejaria al jugador leyendo
        // dos cosas a la vez. `ShowAwakening` ya acepta un callback de cierre
        // que hasta ahora nadie usaba — este es exactamente para lo que estaba.
        // ====================== Y DESPUES SE SIGUE BAJANDO ======================
        //
        // Acá el despertar de la Luna era el final del contenido: se despertaba
        // al segundo Centro y aparecía la pantalla de "hasta aquí llega el
        // viaje". Ya no — abajo hay piso (ver `FloorProgression.TowerFloors`),
        // así que lo que sigue al despertar es el pasillo y la bajada.
        //
        // La pantalla no se borra: se mueve al final de VERDAD. Mientras quede
        // torre, el cartel del despertar se cierra y el jugador sigue; en el
        // último piso, se encadena como antes.
        EnergyDonationDialog.ShowAwakening(result,
            FloorProgression.HasNextFloor ? (System.Action)null : DemoEndScreen.Show);

        Destroy(gameObject);
    }

    private static void ShowBanner(string headline, string detail)
    {
        AbilityUnlockBanner banner = Object.FindObjectOfType<AbilityUnlockBanner>();
        if (banner != null) banner.ShowAlert(headline, detail);
    }
}
