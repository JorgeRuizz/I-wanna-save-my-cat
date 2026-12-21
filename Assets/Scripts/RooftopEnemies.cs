using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Los enemigos del tutorial: muy fáciles, **de a uno**, y subiendo por los
/// huecos con escalera del techo.
///
/// NO USA EL SISTEMA DE OLEADAS, y es la decisión de fondo. Una oleada decide
/// cuántos, cuándo y desde dónde, y lo que un tutorial necesita es exactamente
/// lo contrario: uno, después otro, después otro, con tiempo de sobra en el
/// medio. El pedido fue literal —*"uno tras de otro para darle tiempo de matarlo
/// mientras aprende"*— y eso no se consigue bajándole números a un sistema
/// pensado para presionar.
///
/// SALEN POR LAS ESCALERAS (ver `LadderSpawns`) y no de la nada. Podrían
/// aparecer en cualquier lado con un destello, pero entonces el tutorial no
/// enseñaría nada sobre el mapa. Subiendo por un hueco con escalera, el jugador
/// aprende de una las dos mitades de lo que una escalera significa: que por ahí
/// suben refuerzos, y que ese agujero NO es por donde se baja.
///
/// EL CASO DE LA FLECHA DE LUZ. Un enemigo convertido en aliado deja de ser un
/// enemigo, así que esperar a que "muera" dejaría el tutorial colgado para
/// siempre. Convertirlo cuenta como resuelto y el siguiente sube enseguida — y
/// si el jugador convierte al ÚLTIMO, sube uno extra, porque un tutorial que
/// termina su parte de combate sin que el jugador haya peleado con nadie no
/// enseñó a pelear.
/// </summary>
public static class RooftopEnemies
{
    /// <summary>Ronda del techo: lo justo para que un flechazo cargado baste y
    /// un golpe recibido no asuste de verdad.</summary>
    private static readonly EnemyStatOverride TutorialStats = new EnemyStatOverride
    {
        maxHealth = 6,
        minDamage = 1,
        maxDamage = 1,
        attackCooldown = 1.6f,
        moveSpeed = 0.85f,
    };

    /// <summary>Cuántos vienen por defecto.</summary>
    public const int DefaultCount = 3;

    /// <summary>Cuánto se espera antes del siguiente, además de que el anterior
    /// ya esté resuelto. El colchón es para respirar entre peleas, no para
    /// darle tiempo a recoger nada — la energía se puede juntar mientras el
    /// gato habla, y de hecho es lo que se espera que pase.
    ///
    /// Bajado de 1.8 a 1.1: sumado a la animación de muerte, el gato tardaba
    /// demasiado en comentar lo que acababa de pasar.</summary>
    private const float BreathingRoom = 1.1f;

    /// <summary>Techo de seguridad por enemigo. Si el jugador no logra resolver
    /// a uno (se quedó sin flechas, se fue a una esquina), el tutorial NO se
    /// puede quedar trabado para siempre esperándolo.</summary>
    private const float Timeout = 40f;

    /// <summary>Lo que se espera despues de cerrarse el ultimo dialogo antes de
    /// soltar al enemigo. Corto, pero suficiente para que el jugador deje de
    /// leer y vuelva a mirar el techo.</summary>
    private const float AfterDialogueBeat = 0.9f;

    private static readonly List<GoblinAI> spawned = new List<GoblinAI>();

    /// <summary>Suelta UN enemigo y espera a que quede resuelto: muerto o
    /// convertido en aliado.
    ///
    /// Devuelve true si lo que pasó fue una CONVERSIÓN. Quien la llama lo usa
    /// para decidir si hace falta uno más: convertir al último dejaría la parte
    /// de combate sin combate.</summary>
    /// <param name="defeatedNow">Se llama EN EL MISMO CUADRO en que el
    /// jugador lo mata, desde el propio `OnDied`.
    ///
    /// ====================== POR QUE NO ALCANZA `defeated` ======================
    ///
    /// Reporte: "el jugador mata al primer goblin y recoge sus monedas antes
    /// de que el gato las explique; el dialogo aparece con el piso ya vacio".
    ///
    /// Y sobra tiempo para eso: `defeated` sale despues del bucle de espera
    /// —un cuadro mas tarde— y, sobre todo, esta corrutina todavia se toma
    /// `BreathingRoom` ANTES de devolver el control al tutorial. O sea que
    /// entre la muerte y la primera linea del gato pasa mas de un segundo
    /// entero con las monedas en el piso y el jugador corriendo.
    ///
    /// Esto avisa en el instante exacto de la muerte, que es el unico momento
    /// anterior a que exista el primer pickup. La cadencia de los demas no
    /// cambia: `defeated` y el colchon siguen igual.</param>
    public static IEnumerator SpawnOneAndWait(Vector2 roofCenter, int index,
        System.Action<bool> converted, System.Action<bool> defeated = null,
        System.Action defeatedNow = null)
    {
        // NUNCA SALE UN ENEMIGO A MEDIA FRASE.
        //
        // Es la regla de ritmo de todo el tutorial. Un enemigo que aparece
        // mientras el gato esta hablando llega en el peor momento posible: el
        // jugador esta leyendo, y encima durante el dialogo no puede disparar
        // (ver `PlayerAttack`), asi que lo unico que puede hacer es mirarlo
        // acercarse. Fue exactamente lo que paso con el primero.
        //
        // Se espera a que no haya linea en pantalla, y recien ahi sube.
        while (CatDialogue.IsActive) yield return null;

        // Y un respiro despues de la ultima frase, para que el jugador levante
        // la vista del texto antes de que aparezca nada.
        yield return new WaitForSeconds(AfterDialogueBeat);

        GoblinAI prefab = WaveManager.FindPrefabForType("goblin");
        if (prefab == null)
        {
            converted?.Invoke(false);
            defeated?.Invoke(false);
            yield break;
        }

        bool fromLadder;
        Vector2 spawnPoint = PickSpawnPoint(roofCenter, index, out fromLadder);

        GoblinAI enemy = Spawn(prefab, spawnPoint, fromLadder);
        if (enemy == null)
        {
            converted?.Invoke(false);
            defeated?.Invoke(false);
            yield break;
        }

        spawned.Add(enemy);

        Health enemyHealth = enemy.GetComponent<Health>();

        bool wasConverted = false;

        // ====================== MURIO DE VERDAD, NO DESAPARECIO ======================
        //
        // EL DEFECTO: `wasDefeated` se deducia de `enemy == null`, y un
        // enemigo puede quedar en null por motivos que no son "el jugador lo
        // mato": el jugador murio y la limpieza se lo llevo, o el goblin se
        // cayo a un hueco. En los dos casos el tutorial daba la pelea por
        // ganada y el Gato decia "¿Ves lo que solto?" senialando un piso
        // vacio — que es justo lo reportado.
        //
        // Ahora se anota la muerte CUANDO PASA, escuchando al propio enemigo.
        // Un dato que llega del hecho no se puede confundir con una ausencia.
        // ============ Y QUE LO HAYA MATADO EL JUGADOR ============
        //
        // Escuchar la muerte no alcanzo, y el reporte volvio: "si player
        // muere por el primer goblin o se cae al hueco, el gato se adelanta".
        //
        // Porque CAERSE A UN HUECO TAMBIEN ES MORIR. `EnemyHoleFall` termina
        // en `health.Kill(cause)`, que dispara `OnDied` igual que un
        // flechazo. Cambiar "desaparecio" por "murio" quito la mitad de los
        // casos falsos y dejo la otra mitad.
        //
        // Lo que el tutorial necesita saber no es si el goblin murio: es si
        // LO MATO EL JUGADOR. Eso ya lo sabe contestar
        // `PlayerMelee.IsManualPlayerAttack` —daga y flechas—, que es el
        // mismo embudo que usan `EnemyHoleFall` y la coneja para la misma
        // pregunta.
        //
        // La causa se guarda EN EL MOMENTO de morir y no se lee despues:
        // `LastDamageSourceName` se queda pegado y el cadaver puede
        // destruirse antes de que lleguemos a leerlo.
        bool reallyDied = false;
        string deathSource = null;
        if (enemyHealth != null)
        {
            enemyHealth.OnDied.AddListener(() =>
            {
                reallyDied = true;
                deathSource = enemyHealth.LastDamageSourceName;

                // El mismo criterio que decide `wasDefeated` mas abajo, para
                // que no haya dos definiciones de "lo mato el jugador":
                // caerse a un hueco o desaparecer en la limpieza no avisan.
                if (PlayerMelee.IsManualPlayerAttack(deathSource))
                    defeatedNow?.Invoke();
            });
        }

        float timeout = Timeout;

        while (enemy != null && timeout > 0f)
        {
            if (enemy.IsConvertedAlly)
            {
                wasConverted = true;
                break;
            }

            // CORTA AL MORIR, no al desaparecer. El cadáver se queda un segundo
            // entero en pantalla antes de destruirse (`Destroy(gameObject, 1f)`
            // en `GoblinAI`), y esperar a eso le sumaba un segundo de silencio
            // a cada muerte — justo cuando el gato tiene algo que comentar.
            //
            // La energía cae en el momento de morir, así que este es también el
            // instante exacto en que hay algo que señalar.
            if (enemyHealth != null && enemyHealth.CurrentHealth <= 0) break;

            timeout -= Time.deltaTime;
            yield return null;
        }

        bool wasDefeated = reallyDied
            && PlayerMelee.IsManualPlayerAttack(deathSource);
        defeated?.Invoke(wasDefeated);
        converted?.Invoke(wasConverted);

        // Convertido: el siguiente sube ENSEGUIDA, sin el colchón. El jugador
        // acaba de ganar una unidad propia — hacerlo esperar ahí parado sería
        // quitarle el momento justo en que quiere ver a su aliado pelear.
        if (!wasConverted) yield return new WaitForSeconds(BreathingRoom);
    }

    /// <summary>De dónde sube cada uno.
    ///
    /// Alterna entre las escaleras del techo para que el jugador tenga que
    /// girarse: con todos saliendo del mismo lado, pelear mirando a un solo
    /// lugar alcanzaría y la lección de "vienen de los agujeros" se perdería.
    ///
    /// Si por lo que sea no hay escaleras anotadas, cae a un punto al costado
    /// del centro: el tutorial no se puede quedar sin enemigos por un detalle
    /// de generación.</summary>
    private static Vector2 PickSpawnPoint(Vector2 roofCenter, int index, out bool fromLadder)
    {
        List<Vector2> ladders = LadderSpawns.All;

        if (ladders != null && ladders.Count > 0)
        {
            fromLadder = true;
            return ladders[index % ladders.Count];
        }

        fromLadder = false;

        float side = index % 2 == 0 ? 6.5f : -6.5f;
        return roofCenter + new Vector2(side, index % 3 == 2 ? -4f : 2.5f);
    }

    /// <summary>Cuantas celdas sube el enemigo desde la escalera antes de
    /// pararse. Una: la escalera esta dibujada en la ceja del hueco, o sea su
    /// borde de arriba, asi que el primer piso firme es la celda de encima.
    /// Mismo numero que usa `WaveManager.LadderClimbHeight` para los refuerzos
    /// de la partida de verdad.</summary>
    private const float LadderClimbHeight = 1f;

    /// <summary>Las tres capas que el pathfinding considera intransitables.
    ///
    /// Se buscan cada vez en vez de guardarlas en un estatico: en un estatico
    /// sobrevivirian a recargar el nivel apuntando a objetos ya destruidos, y
    /// esto corre tres o cuatro veces en todo el tutorial.</summary>
    private static Tilemap[] ObstacleTilemaps()
    {
        GameObject walls = GameObject.Find("Tilemap");
        GameObject objects = GameObject.Find("Objects");
        GameObject holes = GameObject.Find("Tilemap - Holes");

        return new[]
        {
            walls != null ? walls.GetComponent<Tilemap>() : null,
            objects != null ? objects.GetComponent<Tilemap>() : null,
            holes != null ? holes.GetComponent<Tilemap>() : null,
        };
    }

    private static GoblinAI Spawn(GoblinAI prefab, Vector2 position, bool fromLadder)
    {
        GoblinAI enemy = Object.Instantiate(prefab, position, Quaternion.identity);

        enemy.ApplyStatOverride(TutorialStats);

        // SIEMPRE suelta energia. Un enemigo normal la suelta el 45% de las
        // veces, y el tutorial explica que es la energia justo despues de que el
        // jugador recoja la primera: con la probabilidad normal, mas de la mitad
        // de las partidas arrancaban esperando una moneda que nunca iba a
        // existir. Una leccion no puede depender de una tirada de dados.
        enemy.GuaranteeLootDrop();

        // SUBE POR LA ESCALERA, no nace parado en ella.
        //
        // Este era un bug de verdad y no un detalle de presentacion. La celda
        // de la escalera es la ceja del hueco: esta pintada en
        // `Tilemap - Holes`, o sea que para el pathfinding NO es caminable. Un
        // enemigo instanciado ahi arrancaba parado adentro del agujero, y de
        // ahi salian las dos cosas raras que se veian:
        //
        // - `GridPathfinder.FindPath` rescata el origen a la celda caminable
        //   mas cercana cuando quien pide esta en una celda bloqueada, asi que
        //   el camino le quedaba empezando del otro lado del hueco y el enemigo
        //   lo cruzaba derecho por el vacio en vez de rodearlo.
        // - Y como NACIO adentro del disparador del hueco, nunca entro en el,
        //   asi que `HoleFall` tampoco se enteraba: ni caia ni rodeaba, se
        //   quedaba temblando ahi en el medio.
        //
        // `SetupClimb` es lo que ya usaban los refuerzos de la partida de
        // verdad (`WaveManager.TrySpawnLadderReinforcement`): lo deja chiquito,
        // sin collider y sin IA, lo sube derecho una celda y lo apoya en la
        // primera celda caminable. Ademas de arreglar el camino, es la lectura
        // que el tutorial necesita — se ve TREPAR, que es justo lo que la
        // escalera esta contando.
        if (fromLadder)
        {
            enemy.gameObject.AddComponent<EnemySpawnLaunch>()
                .SetupClimb(ObstacleTilemaps(), LadderClimbHeight);
        }

        // Las mismas chispas con las que las Grietas escupen enemigos: el
        // jugador va a asociar ese destello con "apareció algo" toda la
        // partida, y vale la pena que la primera vez que lo ve sea en un sitio
        // seguro.
        ArrowFx.Burst(position, 16, new Color(0.75f, 0.45f, 1f), 0.15f, 0.4f, 0.4f);

        return enemy;
    }

    /// <summary>Se lleva por delante a los que queden. La llama el botón de
    /// saltar: si el tutorial se corta a la mitad, el nivel 1 no puede arrancar
    /// con los enemigos de práctica dando vueltas.
    ///
    /// A los convertidos en aliados NO los toca: el jugador se los ganó, y
    /// llevárselos por saltar el tutorial sería cobrarle el atajo.</summary>
    public static void ClearAll()
    {
        foreach (GoblinAI enemy in spawned)
        {
            if (enemy == null || enemy.IsConvertedAlly) continue;

            Object.Destroy(enemy.gameObject);
        }

        spawned.Clear();
    }
}
