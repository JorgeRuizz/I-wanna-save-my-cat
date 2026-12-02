using UnityEngine;

/// <summary>
/// La vela de un checkpoint del minijuego: un objeto puesto en un punto
/// concreto del recorrido, al que hay que llegar caminando.
///
/// ====================== POR QUE DEJO DE SER UN BOTON ======================
///
/// El checkpoint estaba hecho como un boton "ATAJO" arriba a la derecha de la
/// pagina: se apretaba desde cualquier lado del mapa y te adelantaba hasta el
/// proximo punto. Eso no es un checkpoint, es teletransporte comprable — y
/// convertia el recorrido en algo opcional, porque la decision se podia tomar
/// sin haber caminado un paso.
///
/// Como vela, la misma mecanica cambia de significado sin cambiar de reglas: el
/// punto esta AHI, en el mapa, a la vista desde lejos y apagado. Llegar hasta
/// el es la primera mitad del precio, y la segunda —energia o flecha de luz—
/// sigue siendo exactamente la de antes.
///
/// ====================== LA LUZ CUENTA EL ESTADO ======================
///
/// DOS ESTADOS Y NO TRES, y ese recorte fue un arreglo. La version anterior
/// distinguia "llegaste" de "pagada" con la llama y el halo, y en la practica
/// nadie leyo esa diferencia: la vela encendida decia "estas a salvo", el
/// jugador le creia, y se enteraba de que no al caerse. Peor todavia cuando
/// intentaba pagarla sin energia suficiente — no podia, y la vela se quedaba
/// prendida igual.
///
/// Entonces la llama significa UNA sola cosa, la que importa:
///   - APAGADA y gris: no es tu punto de retorno. Da igual si pasaste por al
///     lado o no.
///   - ENCENDIDA Y CON HALO: pagada. Aqui vuelves si te caes.
///
/// Haber llegado sigue siendo necesario para poder comprarla, pero eso no se
/// dibuja: se cuenta solo, porque llegar es lo que abre el cartel.
///
/// Se reusan `CandelabraSpriteFactory.Unlit` y `.Lit`, que son los dibujos del
/// candelabro que el juego ya tiene en los pasillos de la torre. No es por
/// ahorro: es que el jugador ya aprendio en la torre que un candelabro apagado
/// se puede encender y que uno encendido marca un lugar: aca no tiene que
/// aprender nada nuevo.
///
/// ====================== EL ESTADO NO VIVE ACA ======================
///
/// Vive en `MiniGameCheckpoints`. El mapa se reconstruye entero en cada intento
/// —misma semilla, mismo recorrido, objetos nuevos— asi que una vela que
/// recordara su propio encendido se apagaria en cada caida, y el jugador
/// tendria que volver a caminar lo que ya camino. Lo que esta clase hace es
/// DIBUJAR ese estado, no guardarlo.
/// </summary>
public class MiniGameCandle : MonoBehaviour
{
    /// <summary>A que distancia cuenta como "llegue".
    ///
    /// Generoso a proposito: la bola de este minijuego se controla inclinando y
    /// no frena donde uno quiere. Una vela que exigiera precision de pixel
    /// convertiria el checkpoint en una segunda prueba de habilidad encima de
    /// la que ya estas jugando. Es el mismo numero con el que se levanta la
    /// llave (ver `BalanceMiniGame.TryTakeKey`).</summary>
    private const float ReachDistance = 0.75f;

    /// <summary>Y a que distancia se considera que se fue. Mas grande que la de
    /// llegada, para que la bola temblando justo en el borde no dispare el
    /// menu una y otra vez.</summary>
    private const float LeaveDistance = 1.15f;

    private static readonly Color UnlitColor = new Color(0.42f, 0.44f, 0.52f);
    private static readonly Color LitColor = new Color(1f, 0.88f, 0.55f);
    private static readonly Color HaloColor = new Color(1f, 0.82f, 0.35f, 0.33f);

    private BalanceMiniGame game;
    private Transform ball;
    private int index;

    private SpriteRenderer body;
    private SpriteRenderer halo;

    private bool ballWasNear;

    public int Index => index;

    public static MiniGameCandle Create(Transform parent, Vector2 position,
        BalanceMiniGame game, Transform ball, int index)
    {
        GameObject obj = new GameObject("VelaDeCheckpoint" + index);
        obj.transform.SetParent(parent, true);
        obj.transform.position = position;
        obj.transform.localScale = Vector3.one * 0.8f;

        MiniGameCandle candle = obj.AddComponent<MiniGameCandle>();
        candle.game = game;
        candle.ball = ball;
        candle.index = index;
        candle.Build();

        return candle;
    }

    private void Build()
    {
        // El halo va PRIMERO y por debajo: es el que dice "esta activo", y
        // tiene que quedar detras de la vela y no taparla.
        GameObject haloObj = new GameObject("Halo");
        haloObj.transform.SetParent(transform, false);
        haloObj.transform.localScale = Vector3.one * 2.2f;

        halo = haloObj.AddComponent<SpriteRenderer>();
        halo.sprite = GlowSpriteFactory.Halo;
        halo.color = HaloColor;
        halo.sortingOrder = 3;

        GameObject bodyObj = new GameObject("Vela");
        bodyObj.transform.SetParent(transform, false);

        body = bodyObj.AddComponent<SpriteRenderer>();
        body.sprite = CandelabraSpriteFactory.Unlit;
        body.color = UnlitColor;

        // Un escalon por encima de la llave y el candado del minijuego, que
        // estan en 4: la vela marca un lugar del camino y no puede quedar
        // tapada por lo que pase por encima.
        body.sortingOrder = 5;

        Refresh();
    }

    private void Update()
    {
        if (game == null || ball == null) return;

        Refresh();

        // Si el camino que se hundio se la llevo, deja de existir para el
        // jugador: no se la puede alcanzar ni tocar.
        if (game.IsCandleSwallowed(index)) return;

        // CONGELADO NO SE MIDE NADA, y la prueba va ACA ARRIBA y no adentro de
        // `Arrive`. Con un cartel abierto la bola esta quieta; si se siguiera
        // midiendo la distancia, `ballWasNear` se marcaria sin que el cartel
        // llegue a abrirse, y despues de cerrarlo el jugador tendria que
        // alejarse y volver para poder reintentar la compra.
        if (!game.CanUseCandles()) return;

        float distance = Vector2.Distance(ball.position, transform.position);

        // HISTERESIS: se entra a 0.75 y se sale a 1.15. Con un solo numero, una
        // bola detenida justo en el borde entraba y salia varias veces por
        // segundo, y cada entrada vuelve a abrir el menu.
        if (ballWasNear)
        {
            if (distance > LeaveDistance) ballWasNear = false;
            return;
        }

        if (distance > ReachDistance) return;

        ballWasNear = true;
        Arrive();
    }

    /// <summary>El jugador llego hasta la vela.</summary>
    private void Arrive()
    {
        // SIN FANFARRIA DE FUEGO AL LLEGAR. Antes aca salia un estallido de
        // chispas doradas, y decia lo que no era: que la vela se habia
        // encendido. Llegar solo abre la pregunta; la respuesta —y el fuego—
        // vienen despues, si se paga.
        bool firstTime = game.MarkCandleReached(index);

        // LA FRASE SOLO LA PRIMERA VEZ que se llega a esta vela. Pasar por al
        // lado diez veces no son diez conversaciones: el Centro comentaria lo
        // mismo una y otra vez y el jugador aprenderia a no leerlo.
        if (firstTime) game.SayAbout(MiniGamePhrases.Situation.CandleReached);

        // Y SE ABRE EL MENU DE PAGO AL LLEGAR, en vez de pedir una tecla.
        //
        // Una tecla nueva habria que enseñarla, y este minijuego se juega
        // inclinando: no tiene teclas de accion que el jugador ya conozca.
        // Llegar ES la accion, asi que llegar abre la pregunta. Si contesta
        // "seguir jugando", la vela queda encendida y vuelve a preguntar la
        // proxima vez que pase — por eso la histeresis de arriba importa.
        game.ShowCheckpointMenu(index);
    }

    /// <summary>Pone el dibujo al dia con lo que digan las reglas.</summary>
    private void Refresh()
    {
        bool swallowed = game.IsCandleSwallowed(index);

        if (swallowed)
        {
            if (body != null) body.enabled = false;
            if (halo != null) halo.enabled = false;
            return;
        }

        // LA LLAMA ES EL PAGO Y NADA MAS.
        //
        // Antes la encendia el simple hecho de llegar, y eso producia
        // exactamente el bug reportado: el jugador llegaba a la vela, intentaba
        // comprarla sin energia suficiente, no podia — y la vela se quedaba
        // encendida igual. Un checkpoint apagado que parece encendido es peor
        // que no tener checkpoint: el jugador cuenta con el, se cae, y vuelve a
        // la largada sin entender nada.
        //
        // Haber llegado sigue importando (es lo que permite abrir el cartel),
        // pero no se dibuja como fuego. Ver `MiniGameCheckpoints.WasReached`.
        bool active = game.IsCandleActive(index);
        bool lit = active;

        if (body != null) body.enabled = true;

        if (body != null)
        {
            body.sprite = lit ? CandelabraSpriteFactory.Lit : CandelabraSpriteFactory.Unlit;
            body.color = lit ? LitColor : UnlitColor;
        }

        if (halo == null) return;

        // El halo solo con el checkpoint PAGADO: es lo que distingue "llegue
        // hasta aca" de "este es mi punto de retorno". Sin esa diferencia, el
        // jugador que encendio la vela y no la pago creeria que ya esta a salvo
        // — y se enteraria de que no al caerse.
        halo.enabled = active;

        if (!active) return;

        float pulse = 0.26f + 0.12f * Mathf.Sin(Time.time * 2.6f);
        halo.color = new Color(HaloColor.r, HaloColor.g, HaloColor.b, pulse);
    }
}
