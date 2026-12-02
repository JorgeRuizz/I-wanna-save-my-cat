using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Los huecos CON ESCALERA son un tercer tipo de hueco, y el único que hace
/// algo: por ahí suben refuerzos.
///
/// DE DÓNDE SALE LA IDEA. Los huecos del calabozo pueden llevar una decoración
/// asomando por el borde de arriba, y hay dos dibujos posibles en el tileset:
/// una escalera y unas vigas de madera cruzadas. Hasta ahora los dos eran
/// adorno. Pero una escalera apoyada contra la boca de un pozo está contando
/// algo distinto a unas tablas rotas: dice que ese agujero SE USA. Así que
/// ahora lo dice de verdad — cada tanto sube un enemigo por ahí.
///
/// Y lo bueno es que, sin decir una palabra, le enseña al jugador a leer el
/// mapa: los pozos con escalera no son por donde se baja, son por donde te
/// mandan gente. El resto de los huecos siguen siendo agujeros y las vigas
/// siguen siendo adorno — eso también importa, porque si TODOS los huecos
/// decorados escupieran enemigos, la escalera dejaría de significar nada.
///
/// NO SE PUEDEN DESTRUIR, y por eso acá no hay ni GameObject ni componente ni
/// vida: una escalera es una posición anotada en una lista y nada más. No hay
/// nada a lo que pegarle, que es la forma más honesta de que algo sea
/// indestructible — igual que el gato rescatado, que es invulnerable porque
/// literalmente no tiene collider.
///
/// EL RITMO LO LLEVA UN SOLO RELOJ para todo el mapa (ver
/// `LadderReinforcements`) y no una escalera cada uno. Es la decisión que
/// importa: un mapa puede tener ocho escaleras, y con un reloj por escalera la
/// cantidad de refuerzos dependería de cuántas le tocaron al nivel — ocho
/// veces más enemigos en un mapa con ocho escaleras que en uno con una. Con un
/// reloj global, el ritmo es siempre el mismo y lo que cambia es DE DÓNDE
/// salen.
/// </summary>
public static class LadderSpawns
{
    private static readonly List<Vector2> ladders = new List<Vector2>();

    /// <summary>Anota una escalera recién pintada. La llama
    /// `ProceduralLevelGenerator.PaintHole` cuando a un hueco le toca llevar
    /// escalera en vez de vigas.</summary>
    /// <param name="darkCenters">Los centros de las celdas OSCURAS del hueco,
    /// o sea su interior sin la ceja. Es sobre ellas que se reparten los ojos
    /// — ver `LadderSpawnMarker`.</param>
    public static void Register(Vector2 worldPosition, IList<Vector2> darkCenters)
    {
        ladders.Add(worldPosition);
        LadderReinforcements.Ensure();

        // Y SE LE PONE LA SEÑAL DE QUE ES PELIGROSO.
        //
        // Va acá y no en el generador a propósito: este es el ÚNICO lugar del
        // juego donde se decide que un hueco es un punto de aparición. Puesta
        // acá, la señal no puede quedar desincronizada de la regla — todo hueco
        // que mande refuerzos la tiene, y ninguno que no los mande la tiene,
        // sin que nadie se acuerde de nada.
        //
        // Tampoco toca la generación del mapa: el hueco ya estaba tallado y
        // decidido; esto solo le cuelga un dibujo encima.
        LadderSpawnMarker.Create(worldPosition, darkCenters);
    }

    /// <summary>Borra las escaleras del nivel anterior. La llama el generador
    /// antes de tallar los huecos nuevos, por el mismo motivo que
    /// `LavaPit.ClearAll` y `SnowField.ClearAll`: la lista es estática y
    /// sobrevive a recargar la escena, así que sin esto el nivel nuevo
    /// mandaría refuerzos desde coordenadas del mapa viejo.</summary>
    public static void ClearAll()
    {
        ladders.Clear();

        // Las señales son GameObjects sueltos: si no se barren, quedarían las
        // del mapa anterior brillando sobre piso liso.
        LadderSpawnMarker.ClearAll();
    }

    public static int Count { get { return ladders.Count; } }

    /// <summary>Las escaleras anotadas, para quien necesite elegir una a dedo.
    ///
    /// La usa el tutorial del techo, que hace subir a sus enemigos por una
    /// escalera CONCRETA y alternando entre ellas, en vez de pedirle una al
    /// azar como hace `TryPickNear`: en un tutorial, de donde sale cada enemigo
    /// es parte de lo que se esta enseñando.</summary>
    public static List<Vector2> All { get { return ladders; } }

    /// <summary>Elige una escalera a una distancia razonable del jugador.
    ///
    /// NI MUY CERCA NI MUY LEJOS, y las dos puntas importan. Muy cerca, el
    /// enemigo aparecería encima del jugador y se leería como una emboscada
    /// tramposa en vez de como un refuerzo. Muy lejos, el enemigo sube, no lo
    /// ve nadie, y camina medio mapa hasta llegar — todo el efecto de "están
    /// subiendo por ahí" se pierde y queda un goblin apareciendo de la nada a
    /// lo lejos.
    ///
    /// Se sortea entre TODAS las que califican en vez de agarrar la más
    /// cercana: si no, en una zona con dos escaleras siempre usaría la misma.</summary>
    public static bool TryPickNear(Vector2 player, float minDistance, float maxDistance, out Vector2 picked)
    {
        picked = Vector2.zero;
        if (ladders.Count == 0) return false;

        List<Vector2> eligible = new List<Vector2>();

        foreach (Vector2 ladder in ladders)
        {
            float distance = Vector2.Distance(ladder, player);
            if (distance < minDistance || distance > maxDistance) continue;

            eligible.Add(ladder);
        }

        if (eligible.Count == 0) return false;

        picked = eligible[Random.Range(0, eligible.Count)];
        return true;
    }
}

/// <summary>
/// El reloj único de los refuerzos por escalera. Se crea solo la primera vez
/// que se anota una escalera y vive colgado de su propio GameObject.
///
/// Dispara cada tanto, y en cada disparo busca UNA escalera que sirva. Si no
/// encuentra ninguna (el jugador está lejos de todas, o no quedan Grietas
/// vivas) no pasa nada y vuelve a intentar en el siguiente ciclo — nunca se
/// fuerza un refuerzo, porque un refuerzo que aparece donde no se puede ver no
/// aporta nada y sí cuesta rendimiento.
/// </summary>
public class LadderReinforcements : MonoBehaviour
{
    /// <summary>Cada cuánto se intenta mandar refuerzos. Largo a propósito:
    /// el pedido era "de vez en cuando, que no sea muy común". Con esto sale
    /// como mucho un par de enemigos por minuto, repartidos por todo el mapa.</summary>
    private static readonly Vector2 IntervalRange = new Vector2(16f, 38f);

    /// <summary>Más cerca que esto no se usa una escalera: sería una emboscada
    /// encima del jugador.</summary>
    private const float MinPlayerDistance = 4f;

    /// <summary>Más lejos que esto tampoco: el enemigo subiría sin que nadie
    /// lo vea.</summary>
    private const float MaxPlayerDistance = 16f;

    private static LadderReinforcements instance;

    private Transform player;
    private WaveManager waveManager;
    private float timer;

    public static void Ensure()
    {
        if (instance != null) return;

        GameObject obj = new GameObject("RefuerzosPorEscalera");
        instance = obj.AddComponent<LadderReinforcements>();
    }

    private void Awake()
    {
        instance = this;
        timer = Random.Range(IntervalRange.x, IntervalRange.y);
    }

    private void Update()
    {
        if (LadderSpawns.Count == 0) return;

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = Random.Range(IntervalRange.x, IntervalRange.y);

        TrySendReinforcement();
    }

    private void TrySendReinforcement()
    {
        if (waveManager == null) waveManager = FindObjectOfType<WaveManager>();
        if (waveManager == null) return;

        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null) return;

            player = playerObj.transform;
        }

        if (!LadderSpawns.TryPickNear(player.position, MinPlayerDistance, MaxPlayerDistance, out Vector2 ladder)) return;

        // De a uno casi siempre, y de a dos de vez en cuando. El par es lo que
        // evita que el jugador aprenda que una escalera siempre significa
        // exactamente un enemigo y la despache sin pensar.
        int count = Random.value < 0.25f ? 2 : 1;

        for (int i = 0; i < count; i++)
        {
            if (!waveManager.TrySpawnLadderReinforcement(ladder)) return;
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
