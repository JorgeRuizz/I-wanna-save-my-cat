using System.Collections.Generic;
using UnityEngine;

public class Targetable : MonoBehaviour
{
    private static readonly List<Targetable> active = new List<Targetable>();

    private void Awake()
    {
        Health health = GetComponent<Health>();
        if (health != null)
        {
            health.OnDied.AddListener(HandleDied);
        }
    }

    private void OnEnable()
    {
        // El señuelo sólo es visible para los enemigos que lo investigan.
        if (GetComponent<MirageArrowDecoy>() == null) active.Add(this);
    }

    private void OnDisable()
    {
        active.Remove(this);
    }

    private void HandleDied()
    {
        enabled = false;
    }

    /// <summary>Si este objetivo esta intocable ahora mismo.
    ///
    /// Se le pregunta a `RespawnImmunity`, que es el unico lugar donde vive
    /// esa verdad: tenerla duplicada aqui seria tener dos definiciones de
    /// "inmune" que un dia dicen cosas distintas.</summary>
    private static bool IsImmuneNow(Targetable t)
    {
        Health health = t.GetComponent<Health>();

        return health != null && RespawnImmunity.IsActiveFor(health);
    }

    public static Targetable FindNearest(Vector2 fromPosition)
    {
        return FindNearest(fromPosition, melee: false);
    }

    public static Targetable FindNearest(Vector2 fromPosition, bool melee)
    {
        Targetable nearest = null;
        float nearestDist = float.MaxValue;

        foreach (Targetable t in active)
        {
            // Las Barricadas NO deben competir acá por ser "el objetivo más
            // cercano" de siempre — si no, un goblin se pondría a atacar una
            // Barricada con solo pasar cerca, aunque el camino hacia el
            // jugador/centro siguiera libre. Cuándo romper una barrera lo
            // decide aparte GoblinAI.RecomputePathTowards (comparando cuánto
            // cuesta rodearla vs romperla), no este "más cercano".
            // EL JUGADOR ADENTRO DE LA PARED SALE DE LA LISTA. No es que no lo
            // alcancen: dejan de tenerlo en cuenta y se van a los Centros de
            // Energia. Es lo que hace que el juego siga corriendo mientras el
            // jugador esta arriba, en vez de que todos se queden tildados
            // esperando a alguien inalcanzable — y de paso es la contrapartida
            // del estado, porque esa presion que el jugador no se lleva se la
            // comen sus Centros. Ver `WallWalkState`.
            if (WallWalkState.ShouldIgnoreAsTarget(t)) continue;

            // ====================== LO INMUNE TAMPOCO ES UN OBJETIVO ======================
            //
            // Durante los segundos de inmunidad tras reaparecer (ver
            // `RespawnImmunity`), el jugador y el Centro no reciben daño — pero
            // seguian siendo "el mas cercano", asi que los enemigos se juntaban
            // alrededor y se quedaban pegandole al aire hasta que se les
            // acababa. Parecia que esperaban a que terminara la inmunidad, y en
            // los hechos eso hacian.
            //
            // Peor: mientras tanto IGNORABAN a los aliados convertidos por una
            // Flecha de Luz, que estaban ahi al lado y SI se podian atacar.
            //
            // Sacandolo de la lista, el "mas cercano" pasa a ser el siguiente
            // que de verdad se pueda atacar. Es exactamente el mismo criterio
            // que la linea de arriba aplica al jugador metido en una pared: lo
            // inalcanzable sale de la lista en vez de tildar a quien lo
            // buscaba.
            if (IsImmuneNow(t)) continue;

            if (t.GetComponent<Barricade>() != null) continue;

            // La Reja de Hierro tampoco, y por el MISMO motivo que la
            // Barricada: es una barrera, no un blanco. Cuando romperla vale la
            // pena lo decide la misma comparacion de rodear-contra-romper de
            // `GoblinAI.RecomputePathTowards`, no este "mas cercano". Sin esta
            // linea, un enemigo que pasa al lado de una reja se pondria a
            // pegarle aunque el camino al jugador estuviera libre — y la reja
            // justamente se instala en los caminos de paso, asi que pasarian
            // TODOS al lado.
            if (t.GetComponent<IronGrateTrap>() != null) continue;

            // Ningún enemigo (Goblin, Serpiente, o cualquier otro que use
            // GoblinAI) debe poder salir como "el objetivo más cercano" de
            // OTRO enemigo — ni siquiera de SÍ MISMO. Nada en el juego les
            // pone un Targetable a propósito (el Goblin no tiene uno, ver
            // Goblin.prefab), pero si algún Prefab lo trae de más por error
            // (pasó con la Serpiente, ver 5.60 en PLAN.md) esto evita que ese
            // enemigo se quede "target de sí mismo" para siempre — con
            // distancia 0 a sí mismo, le ganaba a cualquier candidato de
            // verdad (jugador, centro de energía) sin que nada lo notara.
            // ...SALVO los convertidos en aliados por una Flecha de Luz. Un
            // aliado SI tiene que poder ser el objetivo mas cercano de un
            // enemigo: cambio de bando, asi que ahora se lo pelean. Sin esto
            // seria un aliado invencible, y con el triple de estadisticas eso
            // terminaria la ronda solo.
            GoblinAI asGoblin = t.GetComponent<GoblinAI>();
            if (asGoblin != null && !asGoblin.IsConvertedAlly) continue;

            // Las Grietas tampoco compiten por "el mas cercano": desde que
            // llevan Targetable (hace falta para que los aliados puedan
            // atacarlas, ver FindNearestHostile) un enemigo encontraria su
            // propio portal como objetivo y se pondria a romperlo.
            if (t.GetComponent<SpawnPointObjective>() != null) continue;

            // Y un Centro flotando sobre un pozo tampoco, para quien pega de
            // cerca. Mismo criterio que la línea de `WallWalkState` de más
            // arriba: lo inalcanzable sale de la lista en vez de tildar a
            // quien lo buscaba.
            if (melee && t.CompareTag("EnergyCenter")
                && EnergyCenterEffects.IsOutOfMeleeReach(t.transform))
            {
                continue;
            }

            // Y el camuflado, para TODOS: no es que no lo alcancen, es que lo
            // confunden con un aliado suyo.
            if (EnergyCenterCamouflage.IsDisguised(t.transform)) continue;

            float dist = Vector2.Distance(t.transform.position, fromPosition);

            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = t;
            }
        }

        return nearest;
    }

    /// <summary>El objetivo mas cercano PARA UN ALIADO: enemigos vivos y
    /// Grietas.
    ///
    /// Es el espejo de `FindNearest`, que busca cosas del lado del jugador. La
    /// usan los enemigos convertidos por la Flecha de Luz, que pelean del otro
    /// lado: para ellos el "enemigo mas cercano" es un goblin sin convertir o un
    /// portal abierto.
    ///
    /// LAS GRIETAS CUENTAN a pedido explicito — un aliado convertido ataca todo
    /// enemigo "incluyendo las grietas". Es lo que hace que la Flecha de Luz sea
    /// algo mas que un enemigo menos: convierte al enemigo en progreso hacia
    /// cerrar el portal del que salio.</summary>
    public static Targetable FindNearestHostile(Vector2 fromPosition, Transform asking)
    {
        Targetable nearest = null;
        float nearestDist = float.MaxValue;

        foreach (Targetable t in active)
        {
            if (t == null || t.transform == asking) continue;

            GoblinAI asGoblin = t.GetComponent<GoblinAI>();
            SpawnPointObjective asRift = t.GetComponent<SpawnPointObjective>();

            bool hostile = (asGoblin != null && !asGoblin.IsConvertedAlly)
                || (asRift != null && asRift.IsAlive);

            if (!hostile) continue;

            float dist = Vector2.Distance(t.transform.position, fromPosition);

            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = t;
            }
        }

        return nearest;
    }

    /// <summary>El aliado que este enemigo deberia ir a sacar de encima de una
    /// Grieta, o null si ninguna de las suyas esta siendo atacada.
    ///
    /// EL AGUJERO QUE TAPA. Un enemigo elegia blanco por DISTANCIA
    /// (`FindNearest`), y un aliado convertido entraba en esa cuenta como uno
    /// mas. O sea que si el jugador quedaba un metro mas cerca, el enemigo iba
    /// por el jugador — mientras, atras, el aliado desarmaba tranquilo el portal
    /// del que habian salido todos. Nadie defendia nada, porque nadie tenia
    /// forma de saber que habia algo que defender.
    ///
    /// SE PREGUNTA POR LA GRIETA, NO POR EL GOLPE. Lo evidente seria avisar
    /// desde el dano ("me pegaron, vengan"), pero eso solo avisa DESPUES del
    /// primer golpe y se pierde si el aliado hace una pausa. Un aliado pegado a
    /// una Grieta esta ahi por un solo motivo, asi que la cercania ya es la
    /// senial — y llega a tiempo, antes del primer golpe.
    ///
    /// DOS RADIOS, QUE SON DOS PREGUNTAS DISTINTAS:
    ///
    ///  - `defendRadius` es QUIEN se siente aludido. Se mide desde el enemigo
    ///    Y TAMBIEN desde donde nacio: un enemigo que salio de esa Grieta sigue
    ///    siendo su defensor aunque ahora este lejos persiguiendo a alguien.
    ///  - `threatRadius` es QUE cuenta como amenaza. Chico: un aliado que
    ///    simplemente pasa cerca de un portal no esta atacandolo.
    ///
    /// Devuelve el aliado mas cercano AL ENEMIGO y no a la Grieta, porque lo que
    /// se decide aca es a quien va a ir a buscar el que pregunta.</summary>
    public static Targetable FindAllyAttackingRift(Vector2 defenderPosition,
        Vector2 defenderSpawnPoint, float defendRadius, float threatRadius)
    {
        riftScratch.Clear();
        allyScratch.Clear();

        // Una sola pasada para las dos listas: `active` se recorre entero una
        // vez y no dos.
        foreach (Targetable t in active)
        {
            if (t == null) continue;

            SpawnPointObjective asRift = t.GetComponent<SpawnPointObjective>();

            if (asRift != null)
            {
                if (asRift.IsAlive) riftScratch.Add(t.transform.position);
                continue;
            }

            GoblinAI asGoblin = t.GetComponent<GoblinAI>();
            if (asGoblin != null && asGoblin.IsConvertedAlly) allyScratch.Add(t);
        }

        // Lo normal es que no haya ni un aliado convertido: la Flecha de Luz es
        // la mas rara del juego. Cortar aca evita el cruce entero.
        if (riftScratch.Count == 0 || allyScratch.Count == 0) return null;

        // Las Grietas que ESTE enemigo considera propias.
        float defendSqr = defendRadius * defendRadius;
        int mine = 0;

        for (int i = 0; i < riftScratch.Count; i++)
        {
            bool isMine = ((Vector2)riftScratch[i] - defenderPosition).sqrMagnitude <= defendSqr
                || ((Vector2)riftScratch[i] - defenderSpawnPoint).sqrMagnitude <= defendSqr;

            if (isMine) riftScratch[mine++] = riftScratch[i];
        }

        riftScratch.RemoveRange(mine, riftScratch.Count - mine);
        if (riftScratch.Count == 0) return null;

        float threatSqr = threatRadius * threatRadius;

        Targetable nearest = null;
        float nearestDist = float.MaxValue;

        for (int i = 0; i < allyScratch.Count; i++)
        {
            Vector2 allyPos = allyScratch[i].transform.position;

            bool threatening = false;

            for (int r = 0; r < riftScratch.Count; r++)
            {
                if ((allyPos - (Vector2)riftScratch[r]).sqrMagnitude > threatSqr) continue;

                threatening = true;
                break;
            }

            if (!threatening) continue;

            float dist = (allyPos - defenderPosition).sqrMagnitude;

            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = allyScratch[i];
            }
        }

        return nearest;
    }

    // Listas de trabajo reusadas: esto corre una vez por recalculo de camino
    // POR ENEMIGO, y reservar dos listas cada vez seria basura para el
    // recolector a cambio de nada.
    private static readonly List<Vector3> riftScratch = new List<Vector3>();
    private static readonly List<Targetable> allyScratch = new List<Targetable>();

    /// <summary>Si esto esta del lado de los ENEMIGOS ahora mismo: un enemigo
    /// sin convertir, o una Grieta todavia abierta.
    ///
    /// Esta aca, y no suelto en cada lugar que lo necesita, porque "de que lado
    /// esta esto" dejo de ser una pregunta de una linea el dia que existieron
    /// los aliados convertidos: un mismo `GoblinAI` puede estar de los dos
    /// lados segun `IsConvertedAlly`, y una Grieta cuenta como enemigo solo
    /// mientras siga viva. Cada copia de esa cuenta es una copia que se puede
    /// quedar vieja — y la que faltaba (`EnemyProjectile`) es justo la que hacia
    /// que los proyectiles de un aliado siguieran buscando al jugador.</summary>
    public static bool IsHostileToPlayer(GameObject obj)
    {
        if (obj == null) return false;

        GoblinAI goblin = obj.GetComponent<GoblinAI>();
        if (goblin != null) return !goblin.IsConvertedAlly;

        SpawnPointObjective rift = obj.GetComponent<SpawnPointObjective>();
        return rift != null && rift.IsAlive;
    }

    /// <summary>Le pone un `Targetable` a un objeto que no lo tenga.
    ///
    /// Los enemigos y las Grietas no traian uno: hasta que existieron los
    /// aliados convertidos, nada necesitaba poder apuntarles. Se agrega en el
    /// `Awake` de cada uno en vez de solo cuando aparece el primer aliado,
    /// porque un enemigo que nace a mitad de ronda tambien tiene que ser
    /// atacable — y porque estar en la lista no cuesta nada: los dos buscadores
    /// de arriba los descartan explicitamente del lado que no corresponde.</summary>
    public static void Ensure(GameObject target)
    {
        if (target == null) return;
        if (target.GetComponent<Targetable>() != null) return;

        target.AddComponent<Targetable>();
    }

    /// <summary>Igual que FindNearest, pero solo considera los Targetable con
    /// tag "EnergyCenter" — usado por la Ronda de Asalto, donde los goblins
    /// deben ignorar al jugador por completo y ir derecho a un centro.</summary>
    public static Targetable FindNearestEnergyCenter(Vector2 fromPosition)
    {
        return FindNearestEnergyCenter(fromPosition, melee: false);
    }

    /// <summary>El Centro más cercano. Con `melee` en true se saltean los que
    /// estén flotando sobre un pozo sin piso alrededor: no se les puede pegar
    /// de cerca, y tenerlos en la lista deja al enemigo empujando contra el
    /// aire en el borde del agujero (ver
    /// `EnergyCenterEffects.IsOutOfMeleeReach`).</summary>
    public static Targetable FindNearestEnergyCenter(Vector2 fromPosition, bool melee)
    {
        Targetable nearest = null;
        float nearestDist = float.MaxValue;

        foreach (Targetable t in active)
        {
            if (!t.CompareTag("EnergyCenter")) continue;

            if (melee && EnergyCenterEffects.IsOutOfMeleeReach(t.transform)) continue;

            // Y un Centro recien revivido, mientras dure su inmunidad: ver
            // `IsImmuneNow`.
            if (IsImmuneNow(t)) continue;

            // Y un Centro camuflado tampoco: para los enemigos es uno de los
            // suyos (ver `EnergyCenterCamouflage`).
            if (EnergyCenterCamouflage.IsDisguised(t.transform)) continue;

            float dist = Vector2.Distance(t.transform.position, fromPosition);

            if (dist < nearestDist)
            {
                nearestDist = dist;
                nearest = t;
            }
        }

        return nearest;
    }
}
