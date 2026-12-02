using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Lo vuelve INVISIBLE mientras esté adentro de una zona de niebla sin
/// encender. Nada más que eso.
///
/// ES SOLO VISUAL, Y ESA ES LA REGLA QUE ORDENA TODO EL ARCHIVO. Acá se apagan
/// `SpriteRenderer` y se vuelven a prender; no se toca la IA, ni los
/// colliders, ni la vida, ni el daño, ni los temporizadores de ataque. Un
/// goblin invisible te sigue viendo, te sigue persiguiendo y te sigue pegando
/// — que es exactamente lo que se pidió, y lo que convierte la niebla en algo
/// que da miedo en vez de en un filtro de color.
///
/// SE APAGA EL RENDERER, NO SE BAJA EL ALFA. Un alfa en cero también sería
/// invisible, pero deja la puerta abierta a que algo lo suba a 0.1 y aparezca
/// una silueta fantasma; se pidió explícitamente que no haya siluetas,
/// contornos ni transparencias. Un renderer apagado no se puede ver de
/// ninguna manera, y encima no cuesta un draw call.
///
/// ===================== LAS EXCEPCIONES SON UNA AUSENCIA =====================
///
/// Las Grietas y la Araña de Lava se ven a través de la niebla porque tienen
/// luz propia. Eso NO está programado como una lista de excepciones acá
/// adentro: está programado como que esos objetos no llevan este componente.
///
/// La diferencia importa. Con una lista, cada enemigo nuevo del juego
/// aparecería en la niebla hasta que alguien se acordara de agregarlo a la
/// lista, y "todos los demás enemigos deben ser completamente invisibles" se
/// iría rompiendo solo. Al revés —el manto es lo normal y la excepción es
/// quitarlo— un enemigo nuevo nace invisible en la niebla sin que nadie haga
/// nada, que es el lado correcto para equivocarse.
///
/// LA NIEBLA ES DE ZONA, NO DE LUZ. Se pregunta `DarkZone.ZoneAt`, que ya
/// devuelve null para las zonas encendidas: adentro de la niebla sin encender
/// no se ve, y afuera —o una vez comprada la luz del candelabro— se ve. La
/// antorcha del jugador NO revela enemigos a propósito: si los revelara, la
/// niebla no cambiaría nada, porque el jugador siempre lleva su luz encima.
///
/// LO QUE ESTE MÉTODO NO PUEDE SABER, dicho para que no sorprenda: si algo
/// apaga un renderer MIENTRAS el objeto está escondido, al salir de la niebla
/// se lo vuelve a prender igual, porque desde acá "estaba prendido cuando lo
/// tomé" es todo lo que se puede recordar. En la práctica el único caso que
/// apaga renderers de un enemigo es morirse, y un enemigo muerto no sale
/// caminando de la niebla — pero el día que algo más los apague, es acá donde
/// hay que mirar.
///
/// SE VUELVEN A BUSCAR LOS RENDERERS EN CADA REVISIÓN. No alcanza con mirarlos
/// una vez al nacer: la barra de vida de un goblin se arma recién cuando hace
/// falta (ver `GoblinAI.EnsureHealthBar`), y una barra flotando sola en la
/// niebla sería justo el indicador de posición que se pidió evitar. La
/// búsqueda usa la versión que escribe en una lista reutilizada, así que
/// revisar no genera basura.
/// </summary>
public class FogCloak : MonoBehaviour
{
    /// <summary>Cada cuánto se revisa. Diez veces por segundo: un enemigo
    /// corriendo tarda bastante más que eso en cruzar el borde de la niebla,
    /// así que no se llega a ver el salto, y es una décima parte del costo de
    /// hacerlo por cuadro.</summary>
    private const float Interval = 0.1f;

    /// <summary>Lista compartida para buscar renderers sin generar basura.
    /// Es estática porque la búsqueda y el uso pasan en la misma llamada: no
    /// hay dos mantos revisando a la vez.</summary>
    private static readonly List<SpriteRenderer> buffer = new List<SpriteRenderer>();

    /// <summary>Los que apagó ESTE componente. Se restauran solo estos.
    ///
    /// NO SE PRENDE TODO AL SALIR DE LA NIEBLA, y la distinción evita un bug
    /// feo: un renderer puede estar apagado por otro motivo —un enemigo
    /// muerto, una parte del dibujo que no corresponde a esa variante— y
    /// prenderlo al salir lo haría aparecer de la nada. Solo se devuelve lo
    /// que uno mismo se llevó.</summary>
    private readonly List<SpriteRenderer> taken = new List<SpriteRenderer>();

    private float timer;
    private bool hidden;

    /// <summary>Condición extra que lo vuelve visible aunque esté en la
    /// niebla. La usa el candelabro: se ve cuando el jugador está lo bastante
    /// cerca como para comprarle la luz (ver `Candelabra`).</summary>
    private System.Func<bool> revealWhen;

    public static FogCloak Ensure(GameObject owner)
    {
        if (owner == null) return null;

        FogCloak cloak = owner.GetComponent<FogCloak>();
        if (cloak == null) cloak = owner.AddComponent<FogCloak>();

        return cloak;
    }

    /// <summary>Le saca el manto y devuelve lo que hubiera escondido.
    ///
    /// ES COMO SE DECLARA UNA EXCEPCIÓN: la Araña de Lava lo llama cuando se
    /// convierte (ver `SpiderAI.MakeLavaVariant`), porque recién ahí sabe que
    /// el fuego que la rodea la va a delatar igual. Hacerlo así y no con un
    /// `if` adentro del manto mantiene la regla en un solo lado: quien tiene
    /// luz propia, se la quita.</summary>
    public static void Reveal(GameObject owner)
    {
        if (owner == null) return;

        FogCloak cloak = owner.GetComponent<FogCloak>();
        if (cloak == null) return;

        cloak.Show();
        Destroy(cloak);
    }

    public FogCloak RevealWhen(System.Func<bool> condition)
    {
        revealWhen = condition;

        return this;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = Interval;

        // `ZoneAt` ya descarta las zonas encendidas, así que esto es
        // literalmente "está en niebla que todavía no se compró".
        bool inFog = DarkZone.ZoneAt(transform.position) != null;
        bool exempt = revealWhen != null && revealWhen();

        if (inFog && !exempt) Hide();
        else Show();
    }

    private void Hide()
    {
        GetComponentsInChildren(true, buffer);

        for (int i = 0; i < buffer.Count; i++)
        {
            SpriteRenderer renderer = buffer[i];
            if (renderer == null || !renderer.enabled) continue;

            renderer.enabled = false;

            if (!taken.Contains(renderer)) taken.Add(renderer);
        }

        hidden = true;
    }

    private void Show()
    {
        if (!hidden) return;

        for (int i = 0; i < taken.Count; i++)
        {
            if (taken[i] != null) taken[i].enabled = true;
        }

        taken.Clear();
        hidden = false;
    }

    /// <summary>Si el objeto se destruye mientras está escondido no hay nada
    /// que devolver —se va con él— pero si lo que se destruye es solo el
    /// componente, lo escondido tiene que volver. `Reveal` ya llama a `Show`
    /// antes de destruirlo; esto cubre cualquier otro camino.</summary>
    private void OnDisable()
    {
        Show();
    }
}
