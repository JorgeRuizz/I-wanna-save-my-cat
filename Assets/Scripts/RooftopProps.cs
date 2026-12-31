using System.Collections;
using UnityEngine;

/// <summary>
/// Las cosas que el tutorial del techo pone en el mundo: la caja de la Sombra,
/// el Centro de Energía que regala el gato, el meteorito sonriente y la caída
/// por el hueco.
///
/// Está aparte de `RooftopTutorial` porque ese archivo es el GUION —qué se dice
/// y en qué orden— y esto es la utilería. Mezclarlos haría que para cambiar una
/// línea de diálogo haya que leer código de partículas.
/// </summary>
public static class RooftopProps
{
    /// <summary>Busca un componente en la escena AUNQUE SU OBJETO ESTE APAGADO.
    ///
    /// Hace falta porque el generador del techo apaga todo el mobiliario de la
    /// escena (ver `HideSceneFurnitureForRooftop`) y el tutorial despues tiene
    /// que volver a prender dos cosas: la caja y el Centro. `FindObjectOfType`
    /// NO ve objetos desactivados, y el overload con `includeInactive` recien
    /// existe en Unity 2020 — este proyecto es 2019.2.
    ///
    /// `FindObjectsOfTypeAll` si los ve, pero tambien devuelve los que viven en
    /// prefabs del disco y en objetos ocultos del Editor; de ahi los dos
    /// filtros: `hideFlags` descarta lo oculto y `scene.IsValid()` descarta lo
    /// que no esta en la escena cargada.</summary>
    /// <summary>La caja GUARDADA del techo: la que esta apagada esperando
    /// que el tutorial la preste.
    ///
    /// ====================== EL SORTEO QUE COLGABA EL TUTORIAL ======================
    ///
    /// Reporte: "despues tampoco aparecio la caja de suministros ni subio el
    /// siguiente goblin".
    ///
    /// `FindInactiveInScene` dice "inactive" en el nombre y nunca lo miraba:
    /// devolvia la PRIMERA `BreakableCrate` que apareciera en
    /// `Resources.FindObjectsOfTypeAll`, en un orden que Unity no promete, y
    /// en la escena hay dos. El comentario de `CapTutorialCrateHealth` ya
    /// documenta ese sorteo —de ahi venia el "a veces tocan cajas asi"— pero
    /// se habia parcheado la consecuencia (la vida) y no la eleccion.
    ///
    /// Cuando le tocaba una caja YA ACTIVA —escenografia, o una que el
    /// jugador ya rompio— pasaba esto: `SetActive(true)` no hace nada,
    /// `Health` ya esta en cero, la espera de "que desaparezca" agota sus
    /// veinte segundos, `ForceOpenCrate` mata algo que ya estaba muerto y no
    /// cae ningun loot. El tutorial daba el objetivo por cumplido y despues
    /// se quedaba esperando para siempre unas flechas que nunca se generaron.
    ///
    /// Estar apagada es justamente lo que separa la caja de repuesto de la
    /// escenografia, asi que alcanza con mirarlo.
    ///
    /// SE DEJA `FindInactiveInScene` COMO ESTA para el Centro de Energia: no
    /// puedo probar en que estado lo guarda la escena, y cambiarselo a ciegas
    /// seria arreglar un reporte rompiendo otra cosa. Queda anotado.</summary>
    private static BreakableCrate FindStoredCrate()
    {
        foreach (BreakableCrate candidate in
            Resources.FindObjectsOfTypeAll<BreakableCrate>())
        {
            if (candidate == null || candidate.hideFlags != HideFlags.None) continue;
            if (!candidate.gameObject.scene.IsValid()) continue;
            if (candidate.gameObject.activeInHierarchy) continue;

            return candidate;
        }

        return null;
    }

    private static T FindInactiveInScene<T>() where T : Component
    {
        foreach (T candidate in Resources.FindObjectsOfTypeAll<T>())
        {
            if (candidate == null || candidate.hideFlags != HideFlags.None) continue;
            if (!candidate.gameObject.scene.IsValid()) continue;

            return candidate;
        }

        return null;
    }

    // ===================================================== la caja

    /// <summary>La caja del techo: siempre energía y siempre la Sombra.
    ///
    /// Reusa una `BreakableCrate` DE LA ESCENA en vez de instanciar una nueva,
    /// por la misma razón por la que el generador reubica las Grietas en vez de
    /// recrearlas: la de la escena ya viene con sus prefabs de moneda y de
    /// pickup cableados, y una creada por código habría que cablearla a mano
    /// adivinando cuáles eran.</summary>
    public static BreakableCrate SummonShadowCrate(Transform from, Vector2 position)
    {
        BreakableCrate crate = FindStoredCrate();
        if (crate == null) return null;

        // La APARECE el gato, igual que al Centro de Energia: sale de el con el
        // mismo destello con el que las Grietas escupen cosas. Que la regale
        // alguien, en vez de encontrarla tirada, es lo que la convierte en una
        // muestra ("te dejo una para que veas") y no en mobiliario.
        Vector2 origin = from != null ? (Vector2)from.position : position;
        ArrowFx.Burst(origin, 18, new Color(0.75f, 0.45f, 1f), 0.15f, 0.4f, 0.45f);
        ArrowFx.Burst(position, 20, new Color(0.9f, 0.75f, 0.35f), 0.16f, 0.45f, 0.5f);

        crate.gameObject.SetActive(true);

        CapTutorialCrateHealth(crate);

        // AL CENTRO DE SU CELDA. Le llega una posicion calculada a mano
        // (`centro del techo + 2.5 hacia arriba`), que no cae en el centro de
        // ninguna celda: la caja quedaba a caballo entre dos baldosas y se
        // notaba enseguida al lado de un piso que es todo cuadricula.
        Vector2 snapped = LavaTerrain.CellCenter(LavaTerrain.ToCell(position));
        crate.transform.position = new Vector3(snapped.x, snapped.y, crate.transform.position.z);

        // El techo tiene dos huecos cerca del centro, y la caja se coloca a la
        // derecha del jugador: si cae justo encima de uno, el jugador no puede
        // romperla y el tutorial se queda esperando algo imposible. Se corre a
        // la primera celda firme que haya cerca.
        crate.transform.position = NearestSolidGround(crate.transform.position);

        // RECIEN AHORA SE ANOTA SU CELDA, y por eso hace falta decirlo: la caja
        // venia DESACTIVADA de la escena, asi que su `Awake` corrio en el
        // `SetActive` de arriba y anoto el rincon donde estaba guardada, no este
        // lugar. Sin esto, los enemigos del techo trazan camino derecho a traves
        // de la caja y esquivan un pedazo de piso vacio
        // (ver `LootDropperBase.RefreshObstacleCell`).
        crate.RefreshObstacleCell();

        // Siempre lo mismo: energia, la Sombra y Flechas de Luz. El dialogo que
        // sigue habla de esas dos por su nombre, asi que no puede depender de
        // una tirada de dados.
        crate.ForceAbilityDrop(SpecialAbilityType.Sombra);
        crate.ForceArrowDrop(ArrowType.Luz, TutorialLightArrowCount);

        return crate;
    }

    /// <summary>Cuantas Flechas de Luz trae la caja del tutorial.
    ///
    /// Es una constante con nombre y no un 4 suelto porque hay DOS lugares que
    /// tienen que decir el mismo numero: esta caja, y lo que repone
    /// `RooftopTutorial.GiveWhatTheTutorialWouldHaveGiven` a quien se saltea el
    /// tutorial. Con el numero escrito dos veces, cambiarlo en uno solo deja al
    /// que salta con una cantidad distinta y nadie se entera.</summary>
    public const int TutorialLightArrowCount = 4;

    /// <summary>Lo maximo que aguanta la caja del tutorial. Pedido: 20.</summary>
    public const int TutorialCrateMaxHealth = 20;

    /// <summary>Le pone techo a la vida de la caja del tutorial.
    ///
    /// ====================== POR QUE "A VECES" SALIA DURISIMA ======================
    ///
    /// La caja no se crea: se agarra una de las que ya hay en la escena, con
    /// `FindInactiveInScene`. Y ese metodo devuelve LA PRIMERA que aparezca en
    /// `Resources.FindObjectsOfTypeAll`, cuyo orden Unity no promete.
    ///
    /// En la escena hay dos: `BreakableCrate (1)`, que usa el 10 del Prefab, y
    /// `BreakableCrate (2)`, que tiene 50 puesto a mano. O sea que al tutorial
    /// le tocaba una u otra segun el dia — de ahi el "a veces tocan cajas asi
    /// en el tutorial" del reporte. No era una caja mal configurada: eran dos
    /// cajas distintas y un sorteo involuntario.
    ///
    /// ====================== TECHO, NO VALOR FIJO ======================
    ///
    /// Se pidio "limitarle el maximo a 20", y eso es un techo: la de 10 se
    /// queda en 10. Ponerle 20 a todas seria DUPLICARLE la vida a la caja
    /// mansa, que es lo contrario de lo que se pidio.
    ///
    /// ====================== Y NO SE TOCA EL PREFAB ======================
    ///
    /// Bajar el 50 en la escena o el 10 en el Prefab arreglaria el tutorial y
    /// rompería el nivel 1, que usa las mismas dos cajas y donde 50 esta bien
    /// puesto. El techo se aplica ACA, al prestarsela al tutorial, y se va con
    /// ella cuando el tutorial la destruye.
    ///
    /// `SetMaxHealth` ya deja la vida actual llena y avisa a la barra, asi que
    /// no hace falta nada mas. Va despues del `SetActive`: es ese el que
    /// dispara el `Awake` de `Health`, y ese `Awake` pisa la vida actual con
    /// el maximo.</summary>
    private static void CapTutorialCrateHealth(BreakableCrate crate)
    {
        if (crate == null) return;

        Health health = crate.GetComponent<Health>();
        if (health == null) return;

        if (health.MaxHealth <= TutorialCrateMaxHealth) return;

        health.SetMaxHealth(TutorialCrateMaxHealth);
    }

    /// <summary>Abre la caja a la fuerza.
    ///
    /// La usa el tutorial si el jugador no la rompe en un buen rato. No es un
    /// atajo cosmetico: las dos lineas de dialogo que vienen despues hablan de
    /// la Sombra y de las Flechas de Luz por su nombre, asi que el tutorial
    /// puede perdonar que no la rompas pero NO puede seguir sin darte lo que
    /// hay adentro.
    ///
    /// Se la mata por la via normal (`Health.Kill`) en vez de destruirla: asi
    /// pasa por el mismo camino de siempre —suelta el loot, hace su efecto, se
    /// limpia sola— y no hay un segundo camino de "abrir caja" que mantener.</summary>
    public static void ForceOpenCrate(BreakableCrate crate)
    {
        if (crate == null) return;

        Health health = crate.GetComponent<Health>();
        // Guion del tutorial: la caja se abre si o si.
        if (health != null) health.Kill(null, true);
    }

    /// <summary>La celda firme mas cercana a un punto: ni pared, ni hueco, ni
    /// objeto. Si el punto ya sirve, lo devuelve tal cual.</summary>
    private static Vector2 NearestSolidGround(Vector2 point)
    {
        if (LavaTerrain.IsLandable(point)) return point;

        for (int radius = 1; radius <= 4; radius++)
        {
            for (int dx = -radius; dx <= radius; dx++)
            {
                for (int dy = -radius; dy <= radius; dy++)
                {
                    if (Mathf.Max(Mathf.Abs(dx), Mathf.Abs(dy)) != radius) continue;

                    Vector2 candidate = point + new Vector2(dx, dy);
                    if (LavaTerrain.IsLandable(candidate)) return candidate;
                }
            }
        }

        return point;
    }

    // ============================================ el Centro de Energía

    /// <summary>El gato hace aparecer el Centro: sale de él, ya flotando y
    /// encendido.
    ///
    /// REVELA EL CENTRO QUE YA ESTÁ EN LA ESCENA en vez de instanciar uno
    /// nuevo. El del nivel 0 tiene que ser exactamente el mismo objeto que el
    /// jugador va a cuidar en el nivel 1 —con su `Health`, su tienda, su
    /// habilidad base de pinchos y su barra azul— y clonarlo significaría
    /// mantener dos versiones del objeto más importante del juego.
    ///
    /// El efecto es el mismo destello con el que las Grietas escupen enemigos.
    /// Que sea el MISMO efecto es deliberado: el jugador va a ver ese destello
    /// toda la partida asociado a "apareció algo del otro lado", y acá aprende
    /// esa asociación con algo que está de su lado.</summary>
    public static GameObject SummonEnergyCenter(Transform from, Vector2 position)
    {
        EnergyCenterEffects center = FindInactiveInScene<EnergyCenterEffects>();
        if (center == null) return null;

        Vector2 origin = from != null ? (Vector2)from.position : position;

        ArrowFx.Burst(origin, 22, new Color(0.75f, 0.45f, 1f), 0.16f, 0.45f, 0.5f);
        ArrowFx.Burst(position, 26, new Color(0.3f, 0.85f, 0.95f), 0.18f, 0.5f, 0.55f);

        center.transform.position = new Vector3(position.x, position.y, center.transform.position.z);
        center.gameObject.SetActive(true);

        return center.gameObject;
    }

    // =================================================== el meteorito

    /// <summary>El meteorito sonriente que abre el hueco del techo.
    ///
    /// Sonriente a pedido, y no es un chiste suelto: el tutorial entero está
    /// contado por un gato con cara feliz que cae en paracaídas, y el meteorito
    /// cierra ese tono justo antes de que el juego se ponga serio. Es lo último
    /// amable que el jugador ve antes de bajar.</summary>
    /// <param name="holeCell">La celda elegida. Se REVALIDA pegada al impacto
    /// y puede cambiar: ver `ReconfirmSite`.</param>
    public static IEnumerator DropSmilingMeteor(Vector2 target, Vector2Int holeCell)
    {
        CameraFollow camera = Object.FindObjectOfType<CameraFollow>();

        // LA CAMARA SE VA AL METEORITO ANTES DE QUE CAIGA.
        //
        // Sin esto la escena pasaba fuera de cuadro: el jugador estaba mirando
        // a su gato o a donde fuera que lo hubiera dejado, el meteorito caia en
        // otro lado de la pantalla y lo unico que llegaba era el sacudon. O sea
        // que se animaba el momento mas importante del cierre —de donde sale la
        // salida del nivel— y el jugador no lo veia.
        //
        // Se enfoca ANTES del aviso y no en el impacto: la idea es que llegue a
        // ver el circulo rojo y entienda que ahi va a pasar algo, no que la
        // camara salte cuando ya paso.
        GameObject focus = new GameObject("FocoDelMeteorito");
        focus.transform.position = new Vector3(target.x, target.y, 0f);

        if (camera != null) camera.FocusOn(focus.transform, 0.22f, false);

        // Un respiro para que el viaje de camara termine antes del aviso.
        yield return new WaitForSeconds(0.45f);

        // EL AVISO Y LA CAIDA SE PUEDEN REPETIR, y por eso estan en un bucle.
        //
        // Entre elegir el sitio y abrir el agujero pasan casi dos segundos en
        // los que el jugador, el gato, el Centro y el goblin aliado se pueden
        // mover — y el aviso rojo es justamente una invitacion a acercarse a
        // mirar. Si al llegar el momento el sitio dejo de estar libre, no se
        // abre el agujero ahi: se busca otro y se vuelve a avisar.
        //
        // SE REPITE EL AVISO ENTERO Y NO SE MUEVE EL METEORITO EN EL AIRE. Un
        // meteorito que cambia de rumbo a mitad de la caida se lee como un
        // error de fisica, y ademas dejaria el circulo rojo marcando un lugar
        // donde no paso nada: el aviso tiene que seguir significando "aca va a
        // caer".
        bool carved = false;

        for (int attempt = 0; attempt < SiteAttempts && !carved; attempt++)
        {
            GameObject warning = BuildWarningRing(target);

            yield return new WaitForSeconds(0.8f);

            GameObject meteor = BuildSmilingMeteor(target + Vector2.up * 12f);

            float duration = 0.55f;
            float elapsed = 0f;
            Vector2 start = meteor.transform.position;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Acelerando: una piedra que cae no baja a velocidad constante.
                meteor.transform.position = Vector2.Lerp(start, target, t * t);
                meteor.transform.Rotate(0f, 0f, -220f * Time.deltaTime);

                yield return null;
            }

            Object.Destroy(meteor);
            if (warning != null) Object.Destroy(warning);

            // LA SEGUNDA PREGUNTA, pegada al impacto. Misma funcion que al
            // elegir (`TutorialHoleSite.IsSafe`), asi que no puede haber una
            // condicion que se compruebe al elegir y no al abrir.
            if (!TutorialHoleSite.IsSafe(holeCell))
            {
                Vector2Int replacement;
                if (!TutorialHoleSite.TryPick(holeCell, out replacement))
                {
                    // No hay NINGUN sitio seguro en todo el techo. No se abre
                    // el agujero: el encargo lo pide expresamente, y abrirlo
                    // igual significaria abrirlo debajo de alguien.
                    //
                    // En la practica no pasa — el techo tiene decenas de
                    // celdas validas y los cuerpos que lo estorban son cuatro —
                    // pero si pasara, el aviso dice por que en vez de dejar un
                    // tutorial sin salida y sin explicacion.
                    Debug.LogWarning("METEORITO: no quedo ningun sitio seguro "
                        + "en el techo, asi que no se abrio el agujero.");
                    break;
                }

                holeCell = replacement;
                target = TutorialHoleSite.CenterOf(holeCell);

                if (focus != null)
                {
                    focus.transform.position = new Vector3(target.x, target.y, 0f);
                }

                continue;
            }

            ArrowFx.Burst(target, 34, new Color(0.9f, 0.6f, 0.3f), 0.2f, 0.6f, 0.8f);
            ArrowFx.Burst(target, 18, new Color(0.35f, 0.3f, 0.3f), 0.16f, 0.7f, 0.9f);

            if (camera != null) camera.Shake(0.45f);

            BuildHole(target, holeCell);
            carved = true;
        }

        LastHoleCell = holeCell;
        LastHoleCarved = carved;

        // Se queda mirando el agujero un momento antes de devolver la camara.
        // Ese segundo es el que convierte el sacudon en "mira lo que acaba de
        // quedar ahi": sin el, la camara se iria justo cuando hay algo nuevo
        // que ver.
        yield return new WaitForSeconds(1.1f);

        if (camera != null) camera.ReleaseFocus();
        Object.Destroy(focus);

        yield return new WaitForSeconds(0.3f);
    }

    /// <summary>Cuantas veces se reintenta avisar y caer antes de rendirse.
    /// Tres: con una sola, cualquiera parado encima en el momento justo dejaba
    /// el tutorial sin salida; con muchas, un jugador que persigue el circulo
    /// rojo podria alargar el cierre indefinidamente.</summary>
    private const int SiteAttempts = 3;

    /// <summary>Donde quedo el agujero y si se llego a abrir. Lo lee
    /// `RooftopTutorial`, que necesita saberlo para mandar al Centro y al
    /// jugador al agujero de verdad y no al que se habia elegido al
    /// principio.</summary>
    public static Vector2Int LastHoleCell { get; private set; }

    public static bool LastHoleCarved { get; private set; }

    private static GameObject BuildWarningRing(Vector2 position)
    {
        GameObject obj = new GameObject("AvisoDelMeteorito");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = MeteorVisualFactory.Ring;
        renderer.color = new Color(1f, 0.5f, 0.3f, 0.75f);
        renderer.sortingOrder = 4;

        return obj;
    }

    private static GameObject BuildSmilingMeteor(Vector2 position)
    {
        GameObject obj = new GameObject("MeteoritoSonriente");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = SmilingMeteorSpriteFactory.Meteor;
        renderer.sortingOrder = 15;

        return obj;
    }

    /// <summary>El agujero que queda, pintado CON LOS TILES DEL JUEGO.
    ///
    /// Antes era un ovalo marron dibujado por codigo encima del piso. El techo
    /// ya tiene dos huecos con escalera hechos con el tileset y el jugador los
    /// tiene a la vista todo el tutorial, asi que el ovalo se leia como una
    /// calcomania pegada al lado de ellos: otro color, otra forma, otro estilo.
    /// Ahora es un hueco de la misma familia que los otros dos — ver
    /// `ProceduralLevelGenerator.CarveTutorialExitHole`.
    ///
    /// Si por lo que sea no hay generador a mano se vuelve al dibujo viejo. Es
    /// feo, pero el tutorial sin agujero no tiene final.</summary>
    private static void BuildHole(Vector2 position, Vector2Int cell)
    {
        ProceduralLevelGenerator generator = Object.FindObjectOfType<ProceduralLevelGenerator>();

        if (generator != null)
        {
            generator.CarveTutorialExitHole(cell);

            // Y se anota cuales son sus celdas: por este hueco se BAJA, y el
            // Centro empujado adentro no se muere. Ver `TutorialHoleSite`.
            TutorialHoleSite.Opened(cell);
            return;
        }

        GameObject obj = new GameObject("HuecoDelTecho");
        obj.transform.position = new Vector3(position.x, position.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = SmilingMeteorSpriteFactory.Hole;
        renderer.sortingOrder = 1;
    }

    // ====================================================== la caída

    /// <summary>El jugador se tira por el hueco: camina hasta el borde, se
    /// encoge como si se alejara hacia abajo y desaparece.
    ///
    /// Se encoge en vez de bajar en Y porque es un juego visto desde arriba:
    /// algo que se aleja de la cámara se achica, y moverlo hacia abajo se vería
    /// como que camina, no como que cae. Es el mismo criterio con el que se
    /// arregló la caída a los pozos de lava.</summary>
    public static IEnumerator FallThroughHole(Transform player, Vector2 hole)
    {
        if (player == null) yield break;

        // SE LE APAGA EL CONTROL ANTES DE MOVERLO, y esto no es cosmetico: era
        // la causa de que entrar al nivel 1 pasara por la pantalla de Game
        // Over. Ahora el hueco del final es un hueco DE VERDAD en el tilemap, y
        // `HoleFallHazard` vigila al jugador para matarlo si cae en uno —
        // justamente lo que esta animacion hace, llevarlo hasta el agujero.
        //
        // El guardia que ese vigilante ya tenia es `playerController.enabled`
        // (ver `HoleFallHazard`, que se saltea su trabajo cuando el control
        // esta apagado porque entonces hay otra cosa manejando al jugador). Con
        // eso alcanza: apagarlo aca dice exactamente eso, que esta caida la
        // maneja el guion.
        PlayerController controller = player.GetComponent<PlayerController>();
        if (controller != null) controller.enabled = false;

        HoleFallHazard holeFall = player.GetComponent<HoleFallHazard>();
        Rigidbody2D body = player.GetComponent<Rigidbody2D>();
        if (body != null) body.velocity = Vector2.zero;

        Vector3 startScale = player.localScale;
        Vector2 start = player.position;

        float duration = 1.1f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            // Primera mitad: caminar al hueco. Segunda mitad: caer.
            float walk = Mathf.Clamp01(t / 0.45f);
            float fall = Mathf.Clamp01((t - 0.45f) / 0.55f);

            // La bajada guionada se encarga de ocultarlas porque el controlador
            // apagado impide que HoleFallHazard arranque su propia caída.
            if (fall > 0f && holeFall != null) holeFall.HideBothShadows();

            player.position = Vector2.Lerp(start, hole, walk);
            player.localScale = startScale * (1f - fall);
            player.Rotate(0f, 0f, 180f * Time.deltaTime * fall);

            yield return null;
        }

        ArrowFx.Burst(hole, 14, new Color(0.3f, 0.3f, 0.4f), 0.14f, 0.5f, 0.6f);

        yield return new WaitForSeconds(0.4f);
    }
}
