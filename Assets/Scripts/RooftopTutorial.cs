using System.Collections;
using UnityEngine;

/// <summary>
/// El tutorial del techo: el nivel 0 completo, de la caída en paracaídas hasta
/// el hueco del meteorito.
///
/// CÓMO ESTÁ ARMADO. Es una corrutina larga que va encadenando pasos, y cada
/// paso espera una de dos cosas: que el jugador cierre un diálogo, o que pase
/// algo en el juego (que recoja las monedas, que mate a los tres enemigos, que
/// cierre la tienda). Esa mezcla es lo que lo separa de la versión provisoria
/// anterior, que era solo texto: acá el tutorial no explica y después deja
/// jugar — explica *sobre* lo que el jugador acaba de hacer.
///
/// EL ORDEN IMPORTA Y ESTÁ PENSADO:
///
/// 1. Las escaleras se explican ANTES del primer enemigo, porque son un aviso y
///    no una anécdota: de esos agujeros salen enemigos y no hay que meterse.
/// 2. El primer enemigo se pelea A MANO LIMPIA. Así el jugador descubre qué le
///    hace falta antes de que se lo den.
/// 3. La caja llega DESPUÉS de ese primer combate, y trae la Sombra y las
///    Flechas de Luz. Llegan como respuesta a un problema que el jugador acaba
///    de tener, no como una lista de cosas que todavía no sabe para qué sirven.
/// 4. Los Dados se explican después de recoger la Sombra, para que la primera
///    apuesta no pueda llevarse una habilidad que todavía no es permanente.
/// 5. Quedan dos enemigos para practicar con la Sombra y la Flecha de Luz.
/// 6. El Centro de Energía aparece al final, cuando el jugador ya vio de qué se
///    trata pelear; ahí recibe el electroimán que lo atrae.
///
/// LO QUE NO HACE: no pausa el juego más de lo que ya pausa cada diálogo, no
/// bloquea el movimiento, y no obliga a nada. Si el jugador sale corriendo
/// mientras el gato habla, el gato lo espera.
/// </summary>
public class RooftopTutorial : MonoBehaviour
{
    private enum TutorialGoal
    {
        DefeatFirstEnemy,
        BreakSupplyCrate,
        CollectLightArrows,
        CollectShadow,
        ApproachEnergyCenter,
        PushCenterIntoExit,
        EnterFirstFloorWithCenter,
    }

    // NO ES EL GATO DEL JUGADOR: EL DEL JUGADOR ES EL REHEN.
    //
    // Cambio con el lore nuevo y era obligado. El objetivo de la mision pasa a
    // ser rescatar al gato del propio jugador —que salio de casa, se perdio en
    // este mundo y termino encerrado en el fondo de la torre— asi que ese gato
    // no puede estar al lado del jugador explicandole el juego: seria el
    // rescate ya resuelto antes de empezar.
    //
    // El guia es OTRO gato, uno que logro salir de la torre y volvio a buscar
    // al jugador. Es lo que menos hay que inventar y lo que mas cosas explica
    // de las que YA estaban escritas: por que conoce la torre por dentro, por
    // que sabe que ahi abajo toman gatos de rehen, y por que no quiere bajar.
    // Esa ultima linea ya existia tal cual en el cierre del tutorial.
    private const string CatName = "El gato";
    private const string CenterName = "Centro de Energía";
    private const string SkipLabel = "Saltar el tutorial";

    private Vector2Int roofCenter;
    private int boundaryWidth;
    private int boundaryHeight;

    private bool advance;
    private bool skipped;

    private BreakableCrate shadowCrate;
    private TutorialCat cat;

    /// <summary>El tutorial que esta corriendo, si hay alguno.</summary>
    private static RooftopTutorial active;

    /// <summary>El gato guia, para quien lo necesite prestado.
    ///
    /// ====================== POR QUE NO ALCANZA CON `TutorialLevel.IsActive` ======================
    ///
    /// Esa bandera dice "el tutorial esta PENDIENTE", que no es lo mismo que
    /// "el guia existe". Sigue en true si el jugador salteo el tutorial, y
    /// tambien despues de que el gato se despide en `CallTheRabbit` —ahi el
    /// objeto ya se destruyo y `cat` quedo en null—. Preguntando por el gato
    /// mismo, quien lo pida se entera de la unica verdad que le importa: si
    /// hay alguien a quien pedirselo. Y si no lo hay, el respawn de siempre
    /// funciona igual.</summary>
    internal static TutorialCat Guide => active != null ? active.cat : null;

    private GameObject energyCenter;
    private int lightAmmoBeforeCrate;
    private bool centerPushedIntoExitHole;

    /// <summary>Lo llama el generador cuando termina de armar el techo.</summary>
    public static RooftopTutorial Begin(Vector2Int center, int width, int height)
    {
        GameObject obj = new GameObject("TutorialDelTecho");

        RooftopTutorial tutorial = obj.AddComponent<RooftopTutorial>();
        tutorial.roofCenter = center;
        tutorial.boundaryWidth = width;
        tutorial.boundaryHeight = height;

        return tutorial;
    }

    private void Start()
    {
        active = this;
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        // ====================== LOS CONTROLES, PRIMERO ======================
        //
        // Antes que el idioma y antes que las ranuras: de esta respuesta
        // dependen los controles con los que el jugador va a contestar los
        // otros dos carteles. Igual que el de idioma, esto vive en los DOS
        // puntos de entrada del juego (`LevelIntroSequence` y
        // `RooftopTutorial`) y el que llegue primero lo muestra.
        InputModePrompt.ShowAtRunStart();
        while (InputModePrompt.IsOpen) yield return null;

        GameLanguagePrompt.ShowAtRunStart();
        while (GameLanguagePrompt.IsOpen) yield return null;

        // LA PANTALLA DE PARTIDAS VA ANTES QUE TODO ESTO.
        //
        // Si apareciera despues, un jugador que viene a retomar su partida del
        // piso 4 tendria que mirar entero el tutorial del techo antes de poder
        // decir que no lo queria. Y al reves: elegir una ranura vacia SI
        // arranca el tutorial, porque eso es empezar de cero.
        //
        // Esa decision no hay que programarla. La partida guardada se acuerda
        // de si el tutorial ya se vio (`TutorialProgress`), asi que cargarla
        // trae la respuesta puesta — y cargar ademas recarga la escena, con lo
        // que esta corrutina ni llega a correr. Una ranura vacia no cambia
        // nada y el tutorial sigue como siempre.
        SaveSlotPanel.ShowIfNeeded();

        // SE ESPERA A QUE EL JUGADOR ELIJA, NO A QUE EL PANEL DESAPAREZCA.
        //
        // Antes esta linea miraba `SaveSlotPanel.IsOpen`, y ahi estaba el bug:
        // al apretar "PARTIDA NUEVA" aparece el campo para escribirle el
        // nombre a la partida, y cualquier cosa que cerrara el panel en ese
        // momento soltaba el tutorial — que arrancaba encima de un jugador que
        // todavia estaba escribiendo, llevandose la ventana puesta.
        //
        // `BlocksRunStart` pregunta lo correcto: si el jugador ya decidio con
        // que partida juega. Un nombre sin confirmar cuenta como que no, y si
        // la ventana se perdio la vuelve a abrir.
        while (SaveSlotPanel.BlocksRunStart()) yield return null;

        // Desde el primer momento del tutorial se ven todas sus tareas, incluso
        // las que ocurren al final. Cada una cambia de color al completarse.
        LevelObjectivesPanel.BeginTutorialObjectives(
            "Derrota al primer enemigo",
            "Rompe la caja de suministros",
            "Recoge las flechas de luz",
            "Recoge la habilidad Sombra",
            "Acércate al Centro de Energía",
            "Empuja el Centro al hueco de salida",
            "Baja al primer nivel con el Centro");

        yield return StartCoroutine(RooftopArrival.Play(PlayerTransform(), CellCenter(roofCenter)));

        // A partir de acá el gato deja de ser el muñeco que cayó en paracaídas y
        // pasa a volar alrededor del jugador toda la charla. Es lo que convierte
        // el tutorial en una conversación mientras caminan, en vez de una
        // sucesión de carteles.
        cat = TutorialCat.Spawn(PlayerTransform(), CellCenter(roofCenter) + Vector2.right * 1.4f);

        CatDialogue.SetSkip(SkipLabel, Skip);

        // EL UNICO TEXTO QUE SE AGREGO AL RECORTAR, y cubre el hueco mas grande
        // que tenia el tutorial: gastaba 920 palabras en lore y sistemas, y CERO
        // en moverse y disparar. En todo el proyecto no habia ninguna ensenanza
        // de controles.
        //
        // Va como cartel en el mundo y no como linea de dialogo porque el
        // jugador tiene que poder PROBARLO mientras lo lee — un cuadro de
        // dialogo le bloquea el disparo justo cuando le esta diciendo como
        // disparar. Se borra solo al primer disparo (ver `ControlsHint`), asi
        // que no ocupa pantalla ni un segundo de mas.
        ControlsHint.Show(CellCenter(roofCenter) + Vector2.down * 1.3f);

        // DOS CUADROS EN UNO. Eran la misión y el bucle temporal por
        // separado; son el mismo momento —"a dónde vamos y con qué actitud"—
        // y partido en dos obligaba a un clic entre una mitad y la otra.
        yield return Say(CatName, CatPortrait(),
            "Llegamos. Yo salí de esta torre; tu gato sigue adentro, encerrado hasta el fondo.\nHay que bajar limpiando, piso por piso, hasta que no les quede base. Y si caes, vuelves — sabiendo todo lo que ya sabías. Aquí morir solo cuesta tiempo.");
        if (skipped) yield break;

        // LAS ESCALERAS YA NO SE EXPLICAN. El primer enemigo TREPA en pantalla
        // por una de ellas tres segundos después (ver `EnemySpawnLaunch.SetupClimb`):
        // la frase llegaba justo antes de la demostración de sí misma.

        // --------------------------------------- el primero, para aprender
        //
        // ====================== Y SI NO LO MATA, OTRO ======================
        //
        // La leccion no se puede saltear: todo lo que viene despues —el Gato
        // seniala la energia que el enemigo solto, y la caja llega como
        // respuesta a la pelea que el jugador acaba de tener— se apoya en que
        // esa pelea HAYA OCURRIDO. Si el jugador muere o se cae al hueco, no
        // ocurrio, y seguir de largo deja al Gato hablando de algo que no
        // paso.
        //
        // Se vuelve a intentar en vez de saltear. El tope existe para que un
        // caso raro —sin prefab de goblin, por ejemplo— no deje el tutorial
        // dando vueltas para siempre: a la tercera sigue igual, que es peor
        // que la frase descolocada pero mucho mejor que quedarse trabado.
        const int IntentosPrimerEnemigo = 3;
        bool primeroVencido = false;

        for (int intento = 0; intento < IntentosPrimerEnemigo && !primeroVencido; intento++)
        {
            if (skipped) yield break;

            yield return StartCoroutine(RooftopEnemies.SpawnOneAndWait(
                CellCenter(roofCenter), 0, null,
                defeated =>
                {
                    primeroVencido = defeated;
                    if (defeated)
                        LevelObjectivesPanel.CompleteTutorialObjective((int)TutorialGoal.DefeatFirstEnemy);
                },
                // EN EL MISMO CUADRO DE LA MUERTE, no cuando la corrutina
                // devuelva el control: entre una cosa y la otra pasa el
                // colchon de `RooftopEnemies.BreathingRoom`, mas de un
                // segundo con las monedas en el piso.
                HoldAfterFirstKill));

            // Un intento que no termino en victoria no puede dejar nada
            // puesto: si el goblin se cayo al hueco o el jugador murio, el
            // candado se suelta antes de volver a intentarlo.
            if (!primeroVencido) ReleaseFirstKillHold();
        }

        // EL GATO HABLA ANTES DE QUE EL JUGADOR RECOJA NADA, señalando lo que
        // quedó en el piso.
        //
        // Antes esperaba a que lo recogiera para decir "eso que recogiste", y
        // ese orden estaba mal de raíz: el jugador ve brillar algo, va a
        // buscarlo, lo recoge — y recién SEGUNDOS DESPUÉS aparece alguien a
        // explicarle qué era. La explicación llegaba tarde a su propio tema.
        //
        // Diciéndolo con la energía todavía tirada en el suelo, la frase señala
        // algo que el jugador está mirando y le da un motivo para ir — que es
        // para lo que sirve una explicación en un tutorial.

        // ---------------------------------------- la caja: sombra y flechas
        yield return StartCoroutine(GiveCrate());
        if (skipped) yield break;
        LevelObjectivesPanel.CompleteTutorialObjective((int)TutorialGoal.BreakSupplyCrate);

        // ====================== CON SALIDA, LAS DOS ======================
        //
        // Estas dos esperas no tenian techo, y cualquiera de las tres cosas
        // las colgaba para siempre: que no hubiera caja, que la caja que
        // tocara ya estuviera rota, o —aun con todo bien— que el carcaj
        // estuviera lleno, porque entonces las flechas se quedan en el piso
        // (ver `ArrowPickup.CanCollect`) y `LightAmmo` no sube nunca.
        //
        // Al vencerse, el tutorial entrega lo que la caja tenia que dar y
        // sigue. El ejercicio de romper la caja y recoger el loot se
        // conserva entero: el techo solo existe para el caso en que no se
        // pueda.
        ArrowTypeHud.HighlightType(ArrowType.Luz, 20f);

        float arrowWait = LootWait;
        while (PlayerAmmo.LightAmmo <= lightAmmoBeforeCrate && !skipped
            && arrowWait > 0f)
        {
            arrowWait -= Time.deltaTime;
            yield return null;
        }
        if (skipped) yield break;
        if (PlayerAmmo.LightAmmo <= lightAmmoBeforeCrate) GiveCrateContents();
        LevelObjectivesPanel.CompleteTutorialObjective((int)TutorialGoal.CollectLightArrows);
        ArrowTypeHud.ClearTypeHighlight();
        yield return new WaitForSecondsRealtime(1.1f);

        // La Sombra de esta caja es una habilidad permanente, pero su pickup
        // sigue siendo loot mientras esté en el piso. La apuesta queda
        // bloqueada hasta recogerla para que el tutorial nunca permita
        // perderla antes de desbloquearla.
        float shadowWait = LootWait;
        while (!PlayerProgress.ShadowCloneUnlocked && !skipped && shadowWait > 0f)
        {
            shadowWait -= Time.deltaTime;
            yield return null;
        }
        if (skipped) yield break;
        if (!PlayerProgress.ShadowCloneUnlocked) GiveCrateContents();
        SwitchableAbilityButtons.HighlightAbilityButton(SpecialAbilityType.Sombra, 2f);
        LevelObjectivesPanel.CompleteTutorialObjective((int)TutorialGoal.CollectShadow);
        yield return new WaitForSecondsRealtime(1.1f);
        SwitchableAbilityButtons.ClearAbilityButtonHighlight();

        // LOS DADOS, QUE NO SALEN DE NINGUNA CAJA. Van justo despues del
        // inventario de la caja y de que el jugador ya recogió la Sombra. Así
        // no puede apostarla antes de tenerla para siempre.
        //
        // El botón se marca mientras se explica cómo abrir la mesa; los
        // números a la vista enseñan el resto (ver `LuckyDicePanel`).
        SwitchableAbilityButtons.HighlightDiceButton(DiceHighlightSeconds);
        yield return Say(CatName, CatPortrait(),
            "Una cosa más, que no sale de ninguna caja: los dados. Al cerrar este mensaje, ábrelos con un clic en el botón que ves brillar; ahí te juegas lo que haya tirado en el piso.\nNo regalan nada: cambian lo que tienes por lo que te falta, y a veces te dejan sin las dos cosas.");
        if (skipped) yield break;

        // ----------------------------- los que faltan, ya con las dos cosas
        yield return StartCoroutine(RemainingEnemies());

        // LA TIENDA Y LAS TRES FUENTES DE HABILIDADES SE SACARON (2026-10-17).
        //
        // La Tienda se abria a la fuerza con dos notas de 78 palabras, y su
        // propio texto admitia "ahora no te alcanza para nada" — un paso
        // obligatorio que se disculpa a si mismo es un catalogo, no una
        // leccion. Encima costaba hasta 125 segundos de espera (5 forzados mas
        // 120 de tope) y era la cuarta vez que se explicaba el bucle temporal.
        // La Tienda ya es un boton del HUD y pausa el juego: quien quiera
        // mirarla la abre.
        //
        // Y las tres lineas de estanterias, baul y cofres hablaban de objetos
        // que en el techo NO EXISTEN: `ProceduralLevelGenerator.
        // HideSceneFurnitureForRooftop` los apaga a los tres. El baul encima es
        // imposible por construccion, porque pide superar tu ronda maxima y
        // `RoundManager` no corre en el nivel 0. Las tres se anuncian solas
        // cuando ocurren de verdad, con los carteles que esos sistemas ya
        // disparan.

        // ------------------------------------------- el Centro de Energía
        yield return StartCoroutine(GiveEnergyCenter());
        if (skipped) yield break;

        // ------------------------------------------------------ el cierre
        yield return StartCoroutine(Closing());

        Finish();
    }

    // ==================================================== las escaleras

    /// <summary>Las dos cosas que una escalera significa, dichas antes de que
    /// suba el primero.
    ///
    /// Se explica ANTES y no después porque es un aviso, no una anécdota: lo
    /// que el jugador tiene que saber es que de esos agujeros salen enemigos y
    /// que no hay que meterse ahí. Contárselo después del primer enemigo sería
    /// explicarle lo que acaba de pasarle.</summary>
    // ================================================ la caja: qué sueltan

    /// <summary>El gato hace aparecer la caja y explica qué sale de ellas.
    ///
    /// VA DESPUÉS DEL PRIMER ENEMIGO, no al principio. El jugador ya peleó una
    /// vez a mano limpia, así que ahora entiende qué le hace falta — y lo que
    /// la caja le da (la Sombra que le cubre la espalda, y una flecha que
    /// convierte enemigos) llega como respuesta a un problema que acaba de
    /// tener, no como una lista de cosas que todavía no sabe para qué sirven.
    ///
    /// Y quedan dos enemigos para practicar con las dos. Ese es el motivo real
    /// del orden: la Sombra y la Flecha de Luz no se explican, se usan.</summary>
    private IEnumerator GiveCrate()
    {
        // LA ENERGÍA Y LAS CAJAS, EN UN SOLO CUADRO. Eran dos seguidos y
        // pegados en el tiempo: el gato señalaba lo que el enemigo acababa de
        // soltar, el jugador cerraba, y el gato volvía a hablar sin que hubiera
        // pasado nada en el medio. Dicho de un tirón, además, la segunda mitad
        // se apoya en la primera: lo que guardan las cajas es ESTO.
        //
        // Y se dice con la energía todavía tirada en el piso, no después de
        // que la levante: así la frase señala algo que el jugador está mirando
        // y le da un motivo para ir.
        // CON EL JUGADOR QUIETO: la frase señala la energía tirada en el
        // piso, así que no puede salir mientras él corre a recogerla. Ver
        // `SayStill`.
        // EL CANDADO LO SUELTA ESTA LINEA, no `SayStill`.
        //
        // `SayStill` tomaria un SEGUNDO candado encima del que ya tiene el
        // tutorial desde la muerte, y lo soltaria al terminar la corrutina
        // —dejando el de la muerte puesto para siempre—. Con uno solo, que
        // se toma al morir el goblin y se suelta al avanzar de verdad esta
        // frase, no hay hueco en el medio ni candado colgado.
        yield return StartCoroutine(SayAndRelease(CatName, CatPortrait(),
            "¿Ves lo que soltó? No son monedas: es energía, y la energía no se pierde nunca.\nAllá abajo todo lo que se rompe guarda algo así. Te dejo una caja de muestra."));
        if (skipped) yield break;

        // Arriba del jugador y no al costado: los dos huecos con escalera estan
        // a tres celdas a izquierda y derecha del centro (ver
        // `CarveRooftopLadderHoles`), asi que colocarla en horizontal era
        // ponerla justo encima de uno. `SummonShadowCrate` igual la corre a
        // piso firme si hiciera falta, pero conviene no depender de eso.
        lightAmmoBeforeCrate = PlayerAmmo.LightAmmo;
        shadowCrate = RooftopProps.SummonShadowCrate(PlayerTransform(), CellCenter(roofCenter) + Vector2.up * 2.5f);

        // Se espera a que la caja desaparezca (al romperse se destruye) en vez
        // de a que la habilidad quede desbloqueada: así el diálogo sale en el
        // momento del golpe, y no recién cuando el jugador camina hasta lo que
        // soltó.
        //
        // CON TECHO DE TIEMPO, porque esta era la espera que podía colgar el
        // tutorial para siempre: si la caja quedara donde el jugador no puede
        // pegarle, o si decidiera no romperla, acá se quedaba. Al vencerse, el
        // tutorial se da el loot a sí mismo y sigue — lo que NO se puede hacer
        // es saltear el paso, porque las dos líneas que vienen hablan de la
        // Sombra y de las Flechas de Luz por su nombre.
        // ====================== SIN CAJA NO SE ESPERA NADA ======================
        //
        // `SummonShadowCrate` puede devolver null —si no quedo ninguna caja
        // guardada en la escena— y antes eso se leia como "la caja ya se
        // rompio": la espera de abajo salia en el primer cuadro,
        // `ForceOpenCrate` se saltaba por el `null`, el objetivo se daba por
        // cumplido y los dos `while` que vienen despues se quedaban
        // esperando un loot que nunca se genero. Ese era el cuelgue.
        //
        // Ahora el tutorial se da el contenido a si mismo y sigue. Lo que NO
        // se puede hacer es saltear el paso: las dos lineas que vienen
        // hablan de la Sombra y de las Flechas de Luz por su nombre.
        if (shadowCrate == null)
        {
            GiveCrateContents();
        }
        else
        {
            float crateTimeout = CrateWait;

            while (shadowCrate != null && crateTimeout > 0f)
            {
                crateTimeout -= Time.deltaTime;
                yield return null;
            }

            if (shadowCrate != null) RooftopProps.ForceOpenCrate(shadowCrate);

            yield return new WaitForSeconds(0.6f);
        }

        yield return StartCoroutine(ExplainLightArrows());
    }

    /// <summary>La Flecha de Luz: qué hace y, sobre todo, CUÁNDO conviene.
    ///
    /// Lo importante de este diálogo no es el efecto, es la última frase. Una
    /// flecha que convierte enemigos se entiende sola al verla una vez; lo que
    /// no se entiende solo es que **no conviene usarla siempre**: llegan
    /// contadas, y convertir a un enemigo suelto vale muchísimo menos que
    /// convertir al que está rodeado de los demás. Eso es lo que el jugador
    /// tiene que llevarse.
    ///
    /// Lo que NO se dice acá, a propósito: que la carga del arco no la afecta.
    /// Eso se deja para que lo intuya solo (ver `PlayerAttack.Fire`).</summary>
    /// <summary>Bajado de 45 a 20 (2026-10-17). Son segundos de TOPE, no de
    /// espera esperada: pasado ese tiempo la caja se abre sola. 45 era de mas —
    /// un jugador que no entiende que hay que romperla no lo va a entender mejor
    /// en el segundo 44.</summary>
    private const float CrateWait = 20f;

    /// <summary>Lo que se espera el loot de la caja antes de entregarlo a
    /// mano. Generoso: el jugador tiene que poder caminar hasta las flechas
    /// sin apuro, y romper la caja es parte del ejercicio.</summary>
    private const float LootWait = 25f;

    // ====================== EL CANDADO DE LA PRIMERA MUERTE ======================
    //
    // Reporte: "el jugador mata al primer goblin y recoge sus monedas antes
    // de que el gato las explique; el dialogo aparece con el piso ya vacio".
    //
    // Son dos cosas y las dos se toman en el mismo instante: el jugador deja
    // de caminar y el loot deja de poder recogerse. Las monedas SIGUEN
    // cayendo y siguen a la vista — lo unico que se suspende es levantarlas.
    //
    // UNA SOLA BANDERA, Y LAS DOS OPERACIONES JUNTAS. Separadas, cualquier
    // camino que suelte una y no la otra deja al jugador sin controles o al
    // loot intocable para el resto de la partida, que son los dos peores
    // finales posibles de este arreglo.

    private bool firstKillHold;

    /// <summary>Frena al jugador y guarda el loot. Idempotente: la muerte
    /// avisa una vez, pero los reintentos del primer combate pueden llamar
    /// de nuevo.</summary>
    private void HoldAfterFirstKill()
    {
        if (firstKillHold) return;

        firstKillHold = true;
        PlayerInputLock.Acquire();
        PickupBase.SuspendCollection();
    }

    /// <summary>Devuelve las dos cosas. Idempotente por el mismo motivo: la
    /// llaman el avance del dialogo, el salteo, el final y la destruccion
    /// del componente, y cualquiera de las cuatro puede ser la primera.
    ///
    /// SUELTA SOLO LO SUYO: `ResumeCollection` baja el contador compartido en
    /// uno, nunca `ResumeAllCollection`, que destrabaria tambien la
    /// suspension del respawn si estuviera puesta.</summary>
    private void ReleaseFirstKillHold()
    {
        if (!firstKillHold) return;

        firstKillHold = false;
        PlayerInputLock.Release();
        PickupBase.ResumeCollection();
    }

    /// <summary>Muestra una linea y suelta el candado de la primera muerte
    /// cuando el jugador la AVANZA DE VERDAD.
    ///
    /// Terminar de escribirla no cuenta: el primer clic completa el texto y
    /// recien el segundo dispara este callback (ver `CatDialogue`). Y como
    /// `CatDialogue.Close` destruye el cuadro SIN llamarlo —cerrar por otro
    /// camino, cambiar de escena—, al salir se suelta igual.</summary>
    private IEnumerator SayAndRelease(string speaker, Sprite portrait, string body)
    {
        advance = false;

        CatDialogue.Show(speaker, portrait, body, () =>
        {
            advance = true;
            ReleaseFirstKillHold();
        });

        while (!advance && !skipped) yield return null;

        ReleaseFirstKillHold();
    }

    /// <summary>Red de seguridad: pase lo que pase con la escena, el jugador
    /// no se queda sin controles ni el loot intocable.</summary>
    private void OnDestroy()
    {
        // El guia deja de estar disponible junto con el tutorial que lo tenia.
        if (active == this) active = null;

        ReleaseFirstKillHold();
    }

    /// <summary>Tope del ejercicio de empujar el Centro al hueco. Ver donde se
    /// usa: era la unica espera del tutorial sin reloj.</summary>
    private const float CenterExerciseTimeout = 90f;

    /// <summary>Cuanto late el boton de las Flechas de Luz en el HUD mientras
    /// el gato las explica. Cubre las cuatro lineas con holgura: si se cortara
    /// antes, el jugador volveria la vista al HUD y ya no habria nada
    /// senialado.</summary>
    /// <summary>Bajado de 26 a 10 (2026-10-17). Los 26 venian de cubrir cinco
    /// lineas de explicacion —el comentario decia "las cuatro" y eran cinco, 156
    /// palabras, unos 62 segundos de lectura— asi que el boton dejaba de latir a
    /// mitad de la linea 3 de 5: el jugador terminaba de leer y volvia la vista
    /// a un HUD donde ya no habia nada marcado, que es exactamente el problema
    /// que este latido existe para resolver. Con una sola linea, 10 segundos la
    /// cubren entera y sobran.</summary>
    private const float LightArrowHighlightSeconds = 10f;

    /// <summary>El botón de los dados late durante el aviso completo para que
    /// el jugador alcance a encontrarlo y abrir la mesa.</summary>
    private const float DiceHighlightSeconds = 20f;

    private IEnumerator ExplainLightArrows()
    {
        // SE EQUIPAN Y SE SENIALAN ANTES DE LA PRIMERA PALABRA.
        //
        // El gato explica las Flechas de Luz mientras el jugador mira el cuadro
        // de dialogo, abajo en la pantalla. La tira donde se eligen las flechas
        // esta en otro lado y no pasaba nada ahi, asi que la explicacion y la
        // cosa explicada nunca se tocaban: el jugador terminaba de leer sabiendo
        // QUE hacen las flechas de luz y sin haber mirado nunca DONDE se eligen.
        //
        // Ahora el boton se enciende, late, y queda equipado — asi la primera
        // vez que el jugador dispare despues de la explicacion va a salir
        // justamente lo que le acaban de explicar.
        ArrowTypeHud.HighlightType(ArrowType.Luz, LightArrowHighlightSeconds);

        // UNA SOLA LINEA, Y LAS OTRAS CUATRO SE MUDARON AL NIVEL 1
        // (2026-10-17). Dos hablaban de GRIETAS y dos de pelear contra un
        // GRUPO, y en el techo no hay ni una grieta ni un grupo: los enemigos
        // suben de a uno (`RooftopEnemies`, y es una decision de diseno, no un
        // limite). La de las grietas era la linea mas larga del juego —50
        // palabras— sobre la interaccion entre dos cosas que el jugador no ha
        // visto ninguna de las dos.
        //
        // Lo que decian no se perdio, cambio de lugar: le toca al Centro
        // decirlo en el nivel 1, la primera vez que el jugador tenga delante
        // una Grieta o una oleada con varios juntos. Ahi la misma frase es un
        // consejo util; aca era un dato sobre el futuro.
        // LAS DOS COSAS DE LA CAJA EN UN SOLO CUADRO. Salieron del MISMO golpe,
        // así que separarlas en dos cuadros partía un solo acontecimiento en
        // dos avisos. Juntas se leen como lo que son: el inventario de lo que
        // acaba de aparecer en el piso.
        // QUIETO TAMBIEN ACA, y por lo mismo que en la energía: esto es el
        // inventario de lo que la caja acaba de dejar EN EL PISO. Si el
        // jugador sale corriendo a recogerlo mientras el Gato lo enumera,
        // termina de leer con las manos llenas y el piso vacío. Ver
        // `SayStill`.
        yield return StartCoroutine(SayStill(CatName, CatPortrait(),
            "La Sombra es un segundo tú, espalda con espalda: cuida lo que no estás mirando, y ya es tuya para siempre.\nLas flechas doradas no matan: cambian de bando al que tocan. Llegan contadas."));
    }

    // ===================================================== la Sombra

    // ===================================================== los enemigos

    /// <summary>Los que faltan después de la caja, de a uno.
    ///
    /// EL CASO EXCEPCIONAL DE LA FLECHA DE LUZ. Si el jugador convierte al
    /// último, la parte de combate terminaría sin que haya peleado con las
    /// herramientas que le acaban de dar — así que sube uno más. Es el único
    /// momento del tutorial donde la cantidad de enemigos no está fijada de
    /// antemano, y está bien que así sea: la causa es una jugada del jugador,
    /// no un número.
    ///
    /// El extra se concede UNA sola vez. Si el jugador también convierte a ese,
    /// que se quede con los dos aliados y siga: en ese punto ya demostró de
    /// sobra que entendió la flecha, que era todo lo que esto queria
    /// comprobar.</summary>
    /// <summary>Los que faltan despues de la caja: el segundo solo, y despues
    /// **los dos ultimos JUNTOS**.
    ///
    /// ESE "JUNTOS" ES UNA LECCION, NO UN AUMENTO DE DIFICULTAD. Reemplaza a 38
    /// palabras que se borraron del tutorial ("no las gastes en el primero que se
    /// te cruce: espera al que esta en medio de todos"), y las reemplaza bien:
    /// con dos enemigos a la vez y cuatro Flechas de Luz en la mochila, el
    /// jugador convierte a uno y **ve** al converso pelear contra el otro. Eso es
    /// la leccion entera, vivida en cuatro segundos.
    ///
    /// Antes era imposible darla: los tres subian de a uno, asi que nunca habia
    /// un "medio" al que apuntar — se le estaba dando un consejo que no se podia
    /// practicar donde se daba.
    ///
    /// Y de paso desaparecio el enemigo extra. Existia para el caso de "convirtio
    /// al ultimo y se quedo sin con quien probarlo", que con dos juntos ya no
    /// puede pasar: el converso siempre tiene a quien pegarle.
    ///
    /// Sigue sin ser peligroso: los enemigos del techo traen
    /// `RooftopEnemies.TutorialStats` (6 de vida, 1 de dano, lentos), asi que dos
    /// a la vez siguen siendo menos que un goblin normal del nivel 1.</summary>
    private IEnumerator RemainingEnemies()
    {
        int total = RooftopEnemies.DefaultCount;

        // El segundo, solo: es el primero que el jugador pelea ya con la Sombra,
        // y conviene que lo vea actuar sin nada mas en pantalla.
        yield return StartCoroutine(RooftopEnemies.SpawnOneAndWait(
            CellCenter(roofCenter), 1, null));

        if (skipped) yield break;

        // Y los dos ultimos a la vez. El primero se lanza sin esperarlo (se
        // arranca la corrutina y se sigue), asi que cuando el segundo termina de
        // subir ya hay dos arriba.
        for (int index = 2; index < total - 1; index++)
        {
            StartCoroutine(RooftopEnemies.SpawnOneAndWait(CellCenter(roofCenter), index, null));
        }

        yield return StartCoroutine(RooftopEnemies.SpawnOneAndWait(
            CellCenter(roofCenter), total - 1, null));
    }

    // Acá vivía `WaitForFirstCoin`, que paraba el tutorial hasta que el jugador
    // recogiera su primera moneda. Se eliminó entero: la explicación ahora va
    // ANTES de recoger nada, así que no hay nada que esperar — y de paso
    // desaparece la espera que mas veces freno el tutorial.

    // ===================================================== la Tienda
    //
    // BORRADA ENTERA (2026-10-17). Era `ShowShop()`: abria la Tienda a la
    // fuerza con dos notas laterales de 78 palabras, esperaba 5 segundos
    // forzados en la primera y hasta 120 a que el jugador la cerrara.
    //
    // Su propio texto admitia "ahora no te alcanza para nada, y esta bien".
    // Un paso obligatorio que se disculpa a si mismo es un catalogo, no una
    // leccion — y la Tienda ya es un boton del HUD que pausa el juego, asi
    // que quien quiera mirarla la abre.
    //
    // `ShopPanelUI.ShowSideNote` se conserva: lo va a usar el Centro en el
    // nivel 1 (ver PLAN 7.6).

    // ============================================== el Centro de Energía

    /// <summary>El gato REGALA el Centro: lo hace aparecer de sí mismo con el
    /// mismo efecto con el que las Grietas escupen enemigos, ya flotando y
    /// encendido.
    ///
    /// Que salga del gato y no que estuviera ahí desde el principio cambia qué
    /// significa el objeto: no es parte del escenario que te encontraste, es
    /// algo que alguien te dio. Lo que viene después —cuidarlo, moverlo,
    /// cargarlo todo el juego— se lee como un encargo y no como una
    /// tarea.</summary>
    private IEnumerator GiveEnergyCenter()
    {
        // EL GATO YA NO ANUNCIA AL CENTRO. Decía "hay candados que no puedes
        // romper, por eso no bajas solo" y acto seguido el Centro apareciía y se
        // presentaba diciendo casi lo mismo. Presentarse es trabajo del que
        // llega: ahora lo dice él, en su primera frase, y se ahorra un cuadro
        // entero sin perder una sola idea.

        StaticPullAbility.GrantFromTutorial();
        energyCenter = RooftopProps.SummonEnergyCenter(PlayerTransform(), CellCenter(roofCenter) + Vector2.left * 2.5f);

        yield return new WaitForSeconds(0.9f);

        // DE SIETE LINEAS A DOS (2026-10-17). Lo que se fue y por que:
        //
        // - "ninguno muere de verdad / al ultimo lugar seguro": TERCERA vez que
        //   se explicaba el bucle temporal en el mismo tutorial.
        // - "puedo aprender mas si me donas energia" y "a ti te libera": la
        //   tienda del Centro se abria en el cuadro siguiente y el Centro lleva
        //   su propio cartel en el mundo ("Tienda del Centro (E)"). La cosa
        //   explicada se presenta sola, y encima el jugador tiene 0 de energia.
        // - "tambien ire explicandote las cosas por el camino": habla del
        //   tutorial, no del juego, y se demuestra sola diez segundos despues
        //   cuando arranca el nivel 1.
        // - las trampas de pinchos: el Centro las clava en pantalla en la
        //   primera pelea del nivel 1.
        //
        // Lo que SI se queda es lo unico que el jugador tiene que saber: que
        // este objeto abre los candados, que estan atados a vida o muerte, y
        // que hay que empujarlo. Lo del vinculo vital es ademas la unica regla
        // del juego que puede matarte sin aviso en pantalla, y el techo es el
        // unico lugar donde se puede contar sin que cueste la vida
        // (`EnergyCenterGuard` esta apagada en el tutorial).
        yield return Say(CenterName, CenterPortrait(),
            "Abajo hay sellos que no ceden a la fuerza. Ceden a la paciencia, y la paciencia soy yo.\nDesde ahora vamos atados: si uno cae, cae el otro.");
        if (skipped) yield break;

        // Y ACA SE DICE LO DEL CLIC DERECHO, que antes solo aparecia si el
        // jugador se equivocaba en el ejercicio del final: quien lo hacia bien a
        // la primera no se enteraba nunca de para que sirve el clic derecho — y
        // es el ataque cuerpo a cuerpo del juego entero, que no se explica en
        // ningun otro lado.
        yield return Say(CenterName, CenterPortrait(),
            "El electroimán junto a tu retrato está encendido: cuando te acerques, vendré contigo. Puedes apagarlo o encenderlo desde ese botón o con N.\nNo sé seguirte. Empújame con tu daga —clic derecho— y bájame piso por piso.");
        if (skipped) yield break;

        float approachTimeout = 30f;
        while (energyCenter != null && PlayerTransform() != null
            && Vector2.Distance(energyCenter.transform.position, PlayerTransform().position) > 1.35f
            && approachTimeout > 0f && !skipped)
        {
            approachTimeout -= Time.deltaTime;
            yield return null;
        }

        if (energyCenter != null && PlayerTransform() != null
            && Vector2.Distance(energyCenter.transform.position, PlayerTransform().position) <= 1.35f)
        {
            LevelObjectivesPanel.CompleteTutorialObjective((int)TutorialGoal.ApproachEnergyCenter);
            ArrowFx.Burst(energyCenter.transform.position, 16,
                new Color(0.35f, 0.85f, 1f), 0.12f, 0.4f, 0.45f);
            yield return new WaitForSecondsRealtime(1.1f);
        }
    }

    // ====================================================== la pregunta
    //
    // BORRADA ENTERA (2026-10-17). Era `AskTheQuestion()`: un cuadro modal
    // que pausaba el juego con una pregunta de tres opciones.
    //
    // No tenia consecuencia — el comentario que estaba aca decia que "el
    // castigo es que el gato te mire mal" — y su opcion correcta repetia el
    // dialogo inmediatamente anterior. Pero lo que la condeno es otra cosa:
    // el tutorial YA TIENE la version jugable de la misma pregunta tres
    // beats despues, cuando hay que empujar el Centro al hueco. Existiendo
    // el ejercicio, el examen escrito es la version peor de la misma prueba.

    // ========================================================= el cierre

    private IEnumerator Closing()
    {
        // LA ESQUINA DE ABAJO A LA IZQUIERDA DEL HUECO DE 2x2, SORTEADA.
        //
        // Antes era una resta fija (`roofCenter.y - 3`) y tenia dos problemas:
        // el cierre del tutorial era identico todas las veces, y nadie
        // comprobaba que en esa celda no hubiera nadie parado — a tres pasos de
        // donde transcurre la charla entera. Ahora lo elige `TutorialHoleSite`,
        // que ademas lo vuelve a comprobar pegado al impacto.
        Vector2Int holeCell;

        if (!TutorialHoleSite.TryPick(roofCenter, out holeCell))
        {
            // Sin sitio seguro no se tira el meteorito. Ver el comentario del
            // mismo caso en `RooftopProps.DropSmilingMeteor`: en la practica no
            // pasa —el techo tiene decenas de celdas validas y los cuerpos que
            // lo estorban son cuatro— y si pasara es preferible un aviso a un
            // agujero abierto debajo del gato.
            //
            // Y NO DEJA AL JUGADOR ENCERRADO: `Run` llama a `Finish()` apenas
            // esta corrutina termina, salga por donde salga, asi que el peor
            // caso posible es pasar al piso 1 sin haber visto la escena del
            // meteorito. Un tutorial sin su ultima animacion es feo; un
            // tutorial del que no se puede salir seria otra cosa.
            Debug.LogWarning("TUTORIAL: no hay ningun sitio seguro para el "
                + "agujero de salida.");
            yield break;
        }

        Vector2 holeCenter = TutorialHoleSite.CenterOf(holeCell);

        yield return StartCoroutine(RooftopProps.DropSmilingMeteor(holeCenter, holeCell));

        if (!RooftopProps.LastHoleCarved) yield break;

        // EL AGUJERO PUEDE HABER QUEDADO EN OTRO LADO. Si al momento del
        // impacto el sitio elegido dejo de estar libre, el meteorito buscó
        // otro; lo que sigue —mandar el Centro, esperar al jugador, tirarlo—
        // tiene que apuntar al agujero que EXISTE y no al que se habia
        // elegido. Esto era un bug esperando a pasar.
        holeCell = RooftopProps.LastHoleCell;

        // Adonde se cae: la fila de ABAJO del hueco, que es el agujero de
        // verdad. La de arriba es la ceja, o sea pared.
        Vector2 fallPoint = CellCenter(holeCell) + new Vector2(0.5f, 0f);

        // EL CIERRE, DE DOS CUADROS A UNO. Es el punto de máxima impaciencia
        // del nivel: el meteorito acaba de abrir un agujero y el jugador lo
        // tiene a la vista. Todo lo que se ponga entre él y ese agujero se lee
        // como demora, así que va lo mínimo y de un tirón.
        // ====================== EL GATO NO BAJA: MANDA A SU CONEJA ======================
        //
        // Antes esto era un DISFRAZ: el Gato se volvía coneja porque los
        // enemigos solo apresan gatos. Se cambió, y no por gusto — el disfraz
        // servía para explicar por qué el Gato seguía en pantalla, y a cambio
        // dejaba sin explicar lo único que al jugador le sirve saber.
        //
        // La coneja es una MASCOTA, y eso la vuelve un personaje con un
        // trabajo: acompaña al jugador en todos los pisos y se va caminando a
        // donde hay algo que vale la pena (ver `EasterRabbit`, modo
        // acompañante). Un disfraz no se puede seguir; una guía sí.
        //
        // Y ese es el único dato que hace falta dejar puesto antes de bajar:
        // SEGUIR A LA CONEJA ES BUENA IDEA. Lo demás lo cuenta ella sola la
        // primera vez que el jugador la vea irse para un lado y le haga caso.
        //
        // Se presenta ANTES de que aparezca, y la aparición ocurre MIENTRAS
        // el jugador lee el segundo cartel — así ya está dando vueltas cuando
        // levanta la vista, en vez de salir de la nada al cerrar el texto.
        yield return Say(CatName, CatPortrait(),
            "Ahí está tu entrada. Ahí abajo toman gatos de rehén — el tuyo está hasta el fondo, y si ves a otro preso en el camino, suéltalo.");
        if (skipped) yield break;

        yield return Say(CatName, CatPortrait(),
            "Yo no bajo: ahí abajo se llevan gatos, y no les voy a regalar otro. Pero no vas sin compañía.");
        if (skipped) yield break;

        CallTheRabbit();

        yield return Say(CatName, CatPortrait(),
            "Ella es mi coneja. Cuando la veas irse para algún lado, síguela: va a donde hay algo que vale la pena, aquí y en todos los pisos que sigan.\nEl Centro baja primero. Empújalo tú.");
        if (skipped) yield break;

        centerPushedIntoExitHole = false;

        // ====================== EL LAZO NO DEJA CAER EL CENTRO ======================
        //
        // El ejercicio es empujar el Centro al agujero que abrió el
        // meteorito. Con el Lazo puesto eso es imposible: la cuerda lo trae
        // de vuelta al jugador apenas se aleja, así que el Centro nunca
        // llega al borde y el paso no termina — el tutorial se queda
        // esperando algo que no puede pasar.
        //
        // Se SUSPENDE y no se apaga: apagarlo escribiría la preferencia del
        // jugador en disco y sacaría el cartel de "LAZO ELÉCTRICO APAGADO"
        // en mitad de la escena. Ver `StaticPullAbility.Suspend`.
        //
        // Y el `finally` no es decoración: si el jugador salta el tutorial o
        // muere en este paso, la corrutina se corta en cualquier `yield` y
        // sin él el Lazo quedaría suspendido para el resto de la partida.
        StaticPullAbility.Suspend();

        try
        {
            yield return StartCoroutine(SendTheCenterDown(holeCell, fallPoint));
        }
        finally
        {
            StaticPullAbility.Resume();
        }
        if (skipped) yield break;
        if (centerPushedIntoExitHole)
            LevelObjectivesPanel.CompleteTutorialObjective((int)TutorialGoal.PushCenterIntoExit);

        yield return Say(CatName, CatPortrait(),
            "Con el walkie-talkie de tu cinturón podré guiarte aunque no me veas. Al cerrar este mensaje verás el botón de la radio y empezará a sonar música tranquila. Puedes probarlo aquí antes de bajar.");
        if (skipped) yield break;
        PlayerHeadphoneMusic.UnlockFromTutorial();

        yield return StartCoroutine(WaitForPlayerAtHole(fallPoint));
        if (skipped) yield break;

        Transform player = PlayerTransform();
        yield return StartCoroutine(RooftopProps.FallThroughHole(player, fallPoint));
        if (!skipped && player != null)
        {
            LevelObjectivesPanel.CompleteTutorialObjective((int)TutorialGoal.EnterFirstFloorWithCenter);
            yield return new WaitForSecondsRealtime(0.75f);
        }
    }

    /// <summary>EL CENTRO BAJA PRIMERO. Esta es la ultima leccion del tutorial
    /// y la unica que no se puede aprender leyendo.
    ///
    /// Todo el nivel 0 viene diciendo lo mismo con palabras —no vayas solo,
    /// lleva el Centro contigo— y el jugador puede asentir sin haber entendido
    /// nada. Aca tiene que HACERLO: empujar el Centro al agujero con la daga
    /// antes de tirarse el. Si se tira primero, o si manda el Centro a
    /// cualquier otro agujero, la parte se repite.
    ///
    /// REPETIR NO ES CASTIGAR. No se pierde vida ni progreso ni hay que rehacer
    /// el tutorial: vuelve el Centro, el gato explica QUE salio mal, y se
    /// intenta de nuevo. Lo unico que cuesta equivocarse es volver a intentar,
    /// que es exactamente lo que un tutorial deberia costar.
    ///
    /// Y el reintento es el momento donde se explica la daga. No antes: antes
    /// seria una instruccion mas entre otras, y el jugador la olvidaria junto
    /// con el resto. Justo despues de equivocarse es cuando la pregunta "y
    /// entonces como lo muevo" ya esta en su cabeza, y la respuesta se
    /// queda.</summary>
    /// <summary>El Gato llama a su coneja: estalla en caritas de colores y,
    /// en ese mismo instante, ella ya está ahí.
    ///
    /// ====================== LAS PARTICULAS TAPAN EL RELEVO ======================
    ///
    /// Y ese es todo el truco. El Gato no se desvanece ni la coneja llega
    /// corriendo: los dos se cambian en el MISMO cuadro, debajo de una
    /// explosión que ocupa la pantalla. El ojo no ve el reemplazo, ve magia.
    ///
    /// Que el Gato se borre no se nota nunca, porque lo siguiente que hace el
    /// jugador es tirarse por el agujero: no vuelve a esta azotea.
    ///
    /// Las caritas son las de `EggConfetti`, que ya son de gato (ver su
    /// comentario): no hacía falta un segundo estallido, y que sean caritas
    /// de gato justo cuando el Gato manda a alguien en su lugar es lo que lo
    /// cuenta.</summary>
    private void CallTheRabbit()
    {
        Transform player = PlayerTransform();
        if (cat == null) return;

        Vector2 where = cat.transform.position;

        // Primero el estallido: tiene que estar en pantalla ANTES de que el
        // Gato desaparezca, o se ve el hueco.
        EggConfetti.Burst(where);
        ArrowFx.Burst(where, 24, new Color(1f, 0.82f, 0.45f), 0.14f, 0.6f, 0.7f);

        Destroy(cat.gameObject);
        cat = null;

        EasterRabbit.SpawnAsCompanion(where, player);

        GrantTutorialRewards();
    }

    /// <summary>Lo que el tutorial deja ganado para siempre.
    ///
    /// ====================== POR QUE ESTA EN UN METODO ======================
    ///
    /// Reporte: "cuando salto el tutorial no me sale el botón de la coneja en
    /// el hud arriba ni el botón para respawn automático sin que aparezca el
    /// menú game over".
    ///
    /// Y era cierto: los premios estaban escritos DOS VECES —acá, al
    /// despedirse el Gato, y de nuevo en `GiveWhatTheTutorialWouldHaveGiven`
    /// para el que se lo saltea— y las dos listas se habían separado. Ya
    /// había pasado antes con las cuatro Flechas de Luz, que también faltaban
    /// del lado del salteo; esta vez faltaba la Coneja.
    ///
    /// Dos listas que tienen que decir lo mismo terminan diciendo cosas
    /// distintas. Ahora es una sola y las dos puertas pasan por acá.
    ///
    /// ====================== Y EL RENACER AUTOMATICO ======================
    ///
    /// Que no lo daba ninguna de las dos: era solo botín sorteado. Entra
    /// porque el Gato ya lo promete en la primera frase del tutorial —"y si
    /// caes, vuelves, sabiendo todo lo que ya sabías; aquí morir solo cuesta
    /// tiempo"— y ese interruptor ES esa frase: volver sin pasar por la
    /// pantalla de derrota (ver `PlayerDeathHandler`). Prometida en el
    /// tutorial y entregada por sorteo, la frase quedaba a deber.</summary>
    private static void GrantTutorialRewards()
    {
        // La coneja queda ganada para toda la partida: desde aca aparece en
        // cada piso (ver `EasterRabbit.SpawnForFloor`). Sin esto la promesa
        // del Gato — "aquí y en todos los pisos que sigan" — se rompia al
        // primer cambio de escena.
        PlayerProgress.RabbitGuideUnlocked = true;

        AbilityPickup.SetUnlocked(SpecialAbilityType.RenacerAutomatico);
    }

    private IEnumerator SendTheCenterDown(Vector2Int holeCell, Vector2 fallPoint)
    {
        GameObject prompt = BuildCenterPrompt(fallPoint);

        // UN TOPE, PORQUE ERA LA UNICA ESPERA DEL TUTORIAL SIN RELOJ. Todas las
        // demas tienen techo; esta era un `while (!skipped)` pelado, asi que un
        // jugador que no lograra empujar el Centro solo podia salir saltando el
        // tutorial — y asi se perdia justamente lo unico que este ejercicio
        // ensena.
        //
        // Es generoso a proposito: equivocarse y reintentar es parte del
        // ejercicio, y el reintento no cuesta nada (no se pierde vida ni
        // progreso). Lo que el tope corta es quedarse trabado, no insistir.
        float attemptsTimeout = CenterExerciseTimeout;

        while (!skipped && attemptsTimeout > 0f)
        {
            EnergyCenterEffects.ClearHoleFallReport();

            EnsureEnergyCenterAlive(holeCell);

            Outcome outcome = Outcome.None;

            while (!skipped && outcome == Outcome.None && attemptsTimeout > 0f)
            {
                // Por CUADRO, no por intento: el bucle de afuera da una vuelta
                // por cada intento fallido, asi que descontar alla tardaria
                // noventa intentos en vencer.
                attemptsTimeout -= Time.unscaledDeltaTime;

                if (EnergyCenterEffects.ReportedHoleFall)
                {
                    outcome = IsExitHole(EnergyCenterEffects.ReportedHoleFallCell, holeCell)
                        ? Outcome.CenterWentDown
                        : Outcome.CenterWentIntoTheWrongHole;
                }
                else if (PlayerIsAtHole(fallPoint))
                {
                    outcome = Outcome.PlayerWentFirst;
                }

                yield return null;
            }

            if (skipped) break;

            // SE ACABO LA PACIENCIA: LO BAJA EL GATO. Mejor seguir el tutorial
            // con la leccion a medias que dejar al jugador trabado sin salida.
            //
            // Y lo baja de verdad, no se saltea el paso: seguir al "bajate tu"
            // con el Centro todavia arriba del techo contradiria lo unico que
            // este ejercicio acaba de ensenar.
            if (outcome == Outcome.None)
            {
                if (energyCenter != null)
                {
                    energyCenter.transform.position = new Vector3(fallPoint.x, fallPoint.y, 0f);
                }

                yield return Say(CatName, CatPortrait(),
                    "Déjame a mí.\nYa está abajo esperándote. Ahora sí: bájate tú.");

                break;
            }

            if (outcome == Outcome.CenterWentDown)
            {
                centerPushedIntoExitHole = true;
                yield return Say(CatName, CatPortrait(),
                    "Eso es. Ya está abajo esperándote.\nAhora sí: bájate tú.");
                break;
            }

            // Las dos formas de equivocarse dicen cosas distintas, y conviene
            // que las digan: una es haberse olvidado del Centro y la otra es
            // haberlo mandado a donde no era.
            if (outcome == Outcome.PlayerWentFirst)
            {
                yield return Say(CatName, CatPortrait(),
                    "¡Espera! Se te olvidó lo que te dije de no ir solo.\nEl Centro baja contigo o no bajas: es tu compañero de viaje, no un mueble que dejas atrás.");
                if (skipped) break;
            }
            else
            {
                yield return Say(CatName, CatPortrait(),
                    "A ese hueco no.\nEse da a cualquier parte; el que abrió el meteorito es el que lleva al primer piso.");
                if (skipped) break;
            }

            yield return Say(CatName, CatPortrait(),
                "Con la daga: clic derecho, y se mueve.\nPruébalo otra vez.");
            if (skipped) break;
        }

        if (prompt != null) Destroy(prompt);
    }

    private enum Outcome
    {
        None,
        CenterWentDown,
        CenterWentIntoTheWrongHole,
        PlayerWentFirst,
    }

    /// <summary>Si esa celda es parte del agujero de salida — el que abrio el
    /// meteorito— y no de alguno de los dos con escalera.
    ///
    /// El agujero es de 2x2 desde su esquina de abajo a la izquierda, y las
    /// cuatro celdas cuentan: la fila de arriba es la ceja, pero el Centro
    /// empujado contra ella se cae igual, y para el jugador eso fue
    /// acertar.</summary>
    private static bool IsExitHole(Vector3Int cell, Vector2Int holeCell)
    {
        // SE LE PREGUNTA AL REGISTRO, que es el mismo que mira el Centro para
        // saber que por ahi se baja y no se muere (ver `TutorialHoleSite`).
        // Antes esta cuenta vivia solo aca; con dos sitios decidiendo lo mismo
        // por su cuenta, el dia que el agujero cambie de tamanio uno de los dos
        // se entera y el otro no.
        if (TutorialHoleSite.IsTheWayDown(cell)) return true;

        // El respaldo de siempre, para el caso en que no haya generador y el
        // agujero sea el dibujo viejo (ver `RooftopProps.BuildHole`): ahi nadie
        // anoto nada, pero la esquina y la huella se saben igual.
        int dx = cell.x - holeCell.x;
        int dy = cell.y - holeCell.y;

        return dx >= 0 && dx < TutorialHoleSite.FootprintWidth
            && dy >= 0 && dy < TutorialHoleSite.FootprintHeight;
    }

    /// <summary>Trae el Centro de vuelta si el intento anterior lo perdio.
    ///
    /// Se lo deja LEJOS del agujero a proposito, del lado opuesto: reaparecer
    /// al borde haria que el siguiente intento saliera bien de casualidad, y
    /// entonces el jugador no habria aprendido a empujarlo — que es todo el
    /// punto del ejercicio.</summary>
    private void EnsureEnergyCenterAlive(Vector2Int holeCell)
    {
        // SEIS CELDAS ARRIBA DEL HUECO, no cuatro.
        //
        // A cuatro el jugador tenia que meterse en el hueco que quedaba ENTRE
        // el Centro y el agujero para poder empujarlo hacia alla, y ahi no
        // entraba: se caia por el agujero varias veces antes de lograrlo. Con
        // seis hay sitio de sobra para pararse del lado correcto y tomar
        // impulso, que es todo lo que el ejercicio pide.
        Vector2 awayFromHole = CellCenter(new Vector2Int(roofCenter.x, roofCenter.y + 3));

        // SE MIRA LA VIDA, NO SI ESTA PRENDIDO. Un Centro que se cayo por un
        // hueco queda con el objeto vivo pero con la vida en cero (ver
        // `EnergyCenterEffects.UpdateHoleFall`, que termina en `Health.Kill`),
        // asi que preguntar por `activeInHierarchy` daba que si y el reintento
        // se quedaba esperando para siempre a un Centro muerto.
        Health health = energyCenter != null ? energyCenter.GetComponent<Health>() : null;

        bool needsOne = energyCenter == null
            || !energyCenter.activeInHierarchy
            || health == null
            || health.CurrentHealth <= 0;

        if (!needsOne) return;

        energyCenter = RooftopProps.SummonEnergyCenter(cat != null ? cat.transform : PlayerTransform(), awayFromHole);

        if (energyCenter == null) return;

        energyCenter.transform.position = new Vector3(awayFromHole.x, awayFromHole.y, energyCenter.transform.position.z);

        // Y vuelve entero. Sin esto reaparece con la vida en cero y se vuelve a
        // morir en el cuadro siguiente.
        Health revived = energyCenter.GetComponent<Health>();
        if (revived != null) revived.ReviveFull();
    }

    private bool PlayerIsAtHole(Vector2 fallPoint)
    {
        Transform player = PlayerTransform();

        return player != null && Vector2.Distance(player.position, fallPoint) <= HoleEnterRange;
    }

    /// <summary>El cartel de esta parte. Dice lo que falta HACER, no lo que
    /// falta leer.</summary>
    /// <summary>El cartel de esta parte. Dice lo que falta HACER, no lo que
    /// falta leer.
    ///
    /// VA ENCIMA DEL AGUJERO Y NO FLOTANDO ARRIBA, que es donde estaba. El
    /// agujero es lo unico negro del techo, asi que es el unico lugar de la
    /// pantalla donde un texto claro tiene contraste de verdad; sobre el piso
    /// gris azulado se perdia y apenas se alcanzaba a leer.
    ///
    /// Y por eso tambien cambia de color: dorado en vez de celeste. El celeste
    /// sobre el piso del techo son dos azules discutiendo; el dorado sobre
    /// negro se lee de lejos, y de paso es el color que el juego ya usa para
    /// todo lo que importa.</summary>
    private GameObject BuildCenterPrompt(Vector2 position)
    {
        GameObject obj = new GameObject("CartelDelCentro");

        // Apenas por encima del centro del agujero: las dos lineas quedan
        // repartidas sobre la parte negra.
        obj.transform.position = new Vector3(position.x, position.y + 0.35f, 0f);
        obj.transform.localScale = Vector3.one * 0.115f;

        TextMesh text = obj.AddComponent<TextMesh>();

        // En dos renglones: en uno solo el texto es mas ancho que el agujero y
        // las puntas se salen a la zona clara, que es justo donde no se lee.
        text.text = "Empuja el Centro al hueco\n(clic derecho)";
        text.font = UiFont.Pixel;
        text.color = new Color(1f, 0.86f, 0.35f);
        text.fontSize = 32;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = text.font.material;
            renderer.sortingOrder = 10;
        }

        return obj;
    }

    /// <summary>Espera a que el jugador se acerque al hueco POR SU CUENTA.
    ///
    /// Antes la caida arrancaba sola apenas el gato terminaba de hablar, y eso
    /// le cerraba el nivel 0 en la cara a alguien que todavia podia estar
    /// probando cosas: pegarle al Centro de Energia, gastar las flechas de luz,
    /// mirar que hace la tienda. Un tutorial que termina cuando el tutorial
    /// quiere y no cuando el jugador quiere le quita justo lo unico que un
    /// tutorial deberia dar, que es un lugar sin apuro para probar.
    ///
    /// Asi que el hueco pasa a ser una PUERTA: esta ahi, se ve, y se usa cuando
    /// uno decide. Mientras tanto el jugador tiene el techo entero para el.</summary>
    private IEnumerator WaitForPlayerAtHole(Vector2 fallPoint)
    {
        GameObject prompt = BuildHolePrompt(fallPoint);

        while (!skipped)
        {
            Transform player = PlayerTransform();

            if (player != null && Vector2.Distance(player.position, fallPoint) <= HoleEnterRange) break;

            yield return null;
        }

        if (prompt != null) Destroy(prompt);
    }

    /// <summary>A que distancia del centro del agujero se dispara la caida.
    ///
    /// Generosa a proposito: tiene que saltar ANTES de que el jugador llegue a
    /// pisar la celda del hueco. El techo tiene huecos de verdad en el tilemap
    /// y pisar uno es caerse; la caida del final es una escena guionada que
    /// termina el nivel, y las dos no pueden pelearse por el mismo paso. Al
    /// ganar siempre esta, el jugador ve siempre el final que corresponde.</summary>
    private const float HoleEnterRange = 1.35f;

    /// <summary>El cartelito flotante sobre el hueco. Mismo formato que el del
    /// Cofre y la Puerta de Paga (ver `PaidRoomDoor`), porque es lo mismo: algo
    /// del mundo que se usa cuando uno quiere.
    ///
    /// Hace falta justamente PORQUE ya no baja solo. Sin el, alguien que se
    /// queda probando un rato podria no acordarse de como se seguia.</summary>
    private GameObject BuildHolePrompt(Vector2 position)
    {
        GameObject obj = new GameObject("CartelDelHueco");

        // Mismo tratamiento que el cartel del Centro: encima del negro del
        // agujero, grande y dorado. Son dos carteles del mismo sitio y tienen
        // que verse igual de bien.
        obj.transform.position = new Vector3(position.x, position.y + 0.35f, 0f);
        obj.transform.localScale = Vector3.one * 0.115f;

        TextMesh text = obj.AddComponent<TextMesh>();
        text.text = "Baja cuando\nestés listo";
        text.font = UiFont.Pixel;
        text.color = new Color(1f, 0.86f, 0.35f);
        text.fontSize = 32;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;

        MeshRenderer renderer = obj.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.material = text.font.material;
            renderer.sortingOrder = 10;
        }

        return obj;
    }

    /// <summary>Cierra el nivel 0 y arranca el 1. Recargar la escena es el mismo
    /// camino que ya usa `LevelExitDoor` para pasar de nivel: con el tutorial ya
    /// marcado como visto, `TutorialLevel.IsActive` da false y el generador arma
    /// un nivel de verdad.</summary>
    private void Finish()
    {
        ReleaseFirstKillHold();
        LevelObjectivesPanel.ClearTutorialObjectives();
        ArrowTypeHud.ClearTypeHighlight();
        SwitchableAbilityButtons.ClearAbilityButtonHighlight();
        SwitchableAbilityButtons.ClearDiceButtonHighlight();
        CatDialogue.Close();
        if (cat != null) Destroy(cat.gameObject);

        TutorialLevel.Finish();
        PlayerHeadphoneMusic.StartAfterTutorial();
        LevelIntroState.Request();

        UnityEngine.SceneManagement.SceneManager.LoadScene(
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
    }

    // ======================================================== utilería

    /// <summary>Muestra un diálogo y espera a que lo cierren.
    ///
    /// El botón de saltar va en TODOS los cuadros y no solo en el primero:
    /// quien se quiere saltar una explicación casi nunca lo decide antes de
    /// leerla, lo decide a la mitad. Saltar prende `skipped`, y cada paso de la
    /// corrutina lo mira para cortar el resto.</summary>
    private Coroutine Say(string speaker, Sprite portrait, string body)
    {
        return StartCoroutine(SayRoutine(speaker, portrait, body));
    }

    /// <summary>Lo mismo, pero con el jugador quieto mientras dura.
    ///
    /// ====================== POR QUE HACE FALTA FRENARLO ======================
    ///
    /// Hay dos frases del Gato que señalan algo TIRADO EN EL PISO: la de la
    /// energía que soltó el primer enemigo y la de lo que dejó la primera
    /// caja. Las dos están escritas para salir con la cosa todavía ahí —
    /// "¿Ves lo que soltó?"— y el comentario de cada una explica por qué ese
    /// orden importa: la frase señala algo que el jugador está mirando.
    ///
    /// Pero `Say` no frena a nadie. Un jugador rápido sale corriendo, lo
    /// recoge, y el Gato termina explicando algo que ya no está en el piso.
    /// La frase pierde a su propio tema, que es exactamente lo que ese orden
    /// vino a evitar.
    ///
    /// ====================== EL FRENO ES EL QUE YA EXISTIA ======================
    ///
    /// `PlayerInputLock`, el mismo del libro de minijuegos y del jugador
    /// electrocutado. Todas las lecturas de tecla del juego ya lo consultan
    /// (ver `PlayerController`), así que frenar movimiento y acciones es una
    /// línea y no doce.
    ///
    /// Y EL `finally` NO ES DECORACION: el tutorial se puede saltar en
    /// cualquier `yield`, y sin él el jugador quedaría sin controles para el
    /// resto de la partida — el peor error posible de este candado.</summary>
    private IEnumerator SayStill(string speaker, Sprite portrait, string body)
    {
        PlayerInputLock.Acquire();

        try
        {
            yield return SayRoutine(speaker, portrait, body);
        }
        finally
        {
            PlayerInputLock.Release();
        }
    }

    private IEnumerator SayRoutine(string speaker, Sprite portrait, string body)
    {
        advance = false;

        CatDialogue.Show(speaker, portrait, body, () => advance = true);

        while (!advance && !skipped) yield return null;
    }

    /// <summary>Lo llama el botón de saltar de la barra de charla (ver
    /// `CatDialogue.SetSkip`). Vive en la barra y no en cada línea porque la
    /// barra es un lugar fijo de la pantalla: el botón está siempre disponible
    /// sin repetirse once veces.</summary>
    public void Skip()
    {
        skipped = true;
        ReleaseFirstKillHold();
        LevelObjectivesPanel.ClearTutorialObjectives();
        ArrowTypeHud.ClearTypeHighlight();
        SwitchableAbilityButtons.ClearAbilityButtonHighlight();
        SwitchableAbilityButtons.ClearDiceButtonHighlight();
        StopAllCoroutines();

        RooftopEnemies.ClearAll();
        if (shadowCrate != null) Destroy(shadowCrate.gameObject);

        GiveWhatTheTutorialWouldHaveGiven();

        Finish();
    }

    /// <summary>Lo que el tutorial regala igual, aunque te lo saltes.
    ///
    /// La Sombra sale de la caja que aparece el gato, y saltarse el tutorial
    /// destruye esa caja sin abrirla. También se entrega Energía Estática con
    /// el Centro, así que saltar no deja ninguna de las dos habilidades fuera
    /// de la partida.
    ///
    /// Eso convierte el boton de saltar en un castigo escondido, que es
    /// exactamente lo que un boton de saltar no puede ser: el jugador que lo
    /// aprieta esta diciendo "ya se jugar", no "no quiero mis cosas". La Sombra
    /// acompania al jugador siempre, se haya visto la explicacion o no.</summary>
    private void GiveWhatTheTutorialWouldHaveGiven()
    {
        GiveCrateContents();
        StaticPullAbility.GrantFromTutorial();

        // Y LAS CUATRO FLECHAS DE LUZ, que faltaban. Era un defecto de verdad:
        // la caja del tutorial suelta la Sombra Y cuatro Flechas de Luz (ver
        // `RooftopProps`, `ForceArrowDrop(ArrowType.Luz, 4)`), pero aca solo se
        // reponia la Sombra. O sea que saltarse el tutorial te dejaba sin las
        // flechas, en silencio — exactamente el castigo escondido que el
        // comentario de arriba dice que no debe existir.
        // Y lo que se gana al final del tutorial, por el mismo motivo: el que
        // se lo saltea tiene que quedar donde quedaria el que lo juega.
        GrantTutorialRewards();
    }

    /// <summary>Lo que guarda la caja de muestra: la Sombra y las cuatro
    /// Flechas de Luz.
    ///
    /// ====================== UN SOLO LADO ======================
    ///
    /// Lo piden tres caminos distintos —saltarse el tutorial, que no haya
    /// caja, y que la caja no llegue a soltar su loot a tiempo— y los tres
    /// tienen que entregar exactamente lo mismo que `SummonShadowCrate` le
    /// carga a la caja. Escrito en cada uno, el dia que la caja cambie de
    /// contenido habria que acordarse de tres sitios.
    ///
    /// ES IDEMPOTENTE EN LO QUE IMPORTA: desbloquear algo ya desbloqueado no
    /// hace nada. Las flechas si se suman, asi que los llamadores preguntan
    /// antes (ver las esperas de `Run`).</summary>
    private void GiveCrateContents()
    {
        AbilityPickup.SetUnlocked(SpecialAbilityType.Sombra);
        PlayerProgress.LightArrowUnlocked = true;
        PlayerAmmo.LightAmmo += RooftopProps.TutorialLightArrowCount;
    }

    private Vector2 CellCenter(Vector2Int cell)
    {
        return LavaTerrain.CellCenter(new Vector3Int(cell.x, cell.y, 0));
    }

    private static Transform PlayerTransform()
    {
        GameObject player = GameObject.FindWithTag("Player");
        return player != null ? player.transform : null;
    }

    private static Sprite CatPortrait()
    {
        return CatSpriteFactory.PlayerCat;
    }

    /// <summary>El retrato del Centro sale de su núcleo dibujado por código y no
    /// del `SpriteRenderer` de la raíz: ese conserva el sprite viejo del prefab
    /// y queda APAGADO (ver `EnergyCenterEffects.CoreSprite`).</summary>
    private static Sprite CenterPortrait()
    {
        EnergyCenterEffects center = FindObjectOfType<EnergyCenterEffects>();
        return center != null ? center.CoreSprite : null;
    }
}
