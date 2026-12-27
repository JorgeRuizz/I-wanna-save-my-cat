using UnityEngine;

/// <summary>
/// La ficha de un minijuego de librero: todo lo que la ventana necesita saber
/// para dibujarse, SIN saber nada de cómo se juega.
///
/// ES EL CONTRATO QUE HACE REUSABLE A LA VENTANA. Los tres minijuegos del
/// nivel 1 —y los de los pisos siguientes— no van a compartir ni física ni
/// controles ni reglas, pero sí comparten exactamente esto: un título, unas
/// instrucciones, un objetivo, una dificultad, una lista de habilidades que
/// pueden salir, unos intentos y una bola. Mientras un minijuego nuevo pueda
/// llenar esta ficha, entra en el libro sin tocar una línea de la ventana.
///
/// NO TIENE LÓGICA A PROPÓSITO. Es una bolsa de datos y un hueco
/// (`BuildPlayArea`) donde el minijuego arma lo suyo cuando le toque. La
/// ventana llama a ese hueco con el rectángulo de la página izquierda ya
/// medido y no se mete en lo que pase adentro — igual que `EnergyCenterShop`
/// le pasa filas a su interfaz sin que la interfaz sepa qué compra cada una.
///
/// EN ESTA ETAPA `BuildPlayArea` puede venir en null: la ventana dibuja el
/// vista de muestra con una marca de no disponible. Así se puede revisar la
/// ficha sin dar a entender que existe una partida.
/// </summary>
public class AbilityBookGameInfo
{
    /// <summary>El nombre del minijuego, arriba de la página.</summary>
    // Las fichas informativas y los libros sellados no tienen índice.
    public int GameIndex = -1;
    public string Title = "Minijuego";

    /// <summary>Carátula pixel art propia del desafío. Se muestra junto al
    /// título de la ficha; null conserva el libro cerrado genérico.</summary>
    public Sprite Cover;

    /// <summary>True cuando la ficha contiene datos de muestra que todavía no
    /// describen un minijuego implementado.</summary>
    public bool IsProvisional;

    /// <summary>Ficha de solo lectura para libros informativos que reutilizan
    /// el estilo del archivo sin mostrar intentos, recompensa ni estado de
    /// minijuego.</summary>
    public bool IsInformationalOnly;

    /// <summary>Qué hay que hacer, en una o dos frases.</summary>
    public string Instructions = "";

    /// <summary>Qué teclas o clics se usan.</summary>
    public string Controls = "";

    /// <summary>Cuándo se gana.</summary>
    public string Goal = "";

    /// <summary>Qué tan difícil es, en palabras del juego.</summary>
    public string Difficulty = "Normal";

    /// <summary>Cualquier cosa que convenga avisar y no entre en lo de
    /// arriba: una advertencia, una excepción, un truco.</summary>
    public string Notes = "";

    /// <summary>La habilidad que este librero enseña. Se dibuja con su ícono
    /// y su nombre, reusando `AbilityIconRegistry` — los mismos íconos que el
    /// jugador ya ve en la tienda y en el HUD.
    ///
    /// UNA Y NO TRES, y el cambio no es cosmético. Antes era una lista de
    /// "puede salir cualquiera de estas", que es lo que hace un cofre. Un
    /// librero no sortea al abrirse: tiene UNA habilidad asignada desde que
    /// empezó la partida (ver `AbilityBookProgress.Assignments`), y poder
    /// verla antes de jugar es justamente lo que convierte el desafío en una
    /// decisión — vale la pena pelearse con este librero, o no.
    ///
    /// Null significa "este minijuego no enseña nada", que hoy no pasa pero
    /// deja la ficha utilizable para un desafío que solo dé monedas.</summary>
    public SpecialAbilityType? TaughtAbility;

    /// <summary>Todo lo que este desafio entrega, con cuantas unidades de
    /// mejora cada uno (ver `MiniGameRewards`). Si viene con algo, el libro
    /// muestra esta lista en vez de `TaughtAbility`.
    ///
    /// SALE DEL MISMO LUGAR QUE LA ENTREGA. El libro no vuelve a sortear nada
    /// — le pregunta a `MiniGameRewards` exactamente lo mismo que le va a
    /// preguntar `GrantReward` al ganar, asi que lo prometido y lo entregado
    /// no se pueden separar.</summary>
    public MiniGameRewards.Entry[] TaughtAbilities;

    /// <summary>Cuántos intentos trae. La ventana solo lo MUESTRA; quién los
    /// descuenta y qué pasa al quedarse sin ellos es de la etapa siguiente.</summary>
    public int Attempts = 3;

    /// <summary>La bola del minijuego: el núcleo de un Centro de Energía (ver
    /// `EnergyCenterBallLibrary`). En el nivel 1 es la Tierra, y los tres
    /// minijuegos de ese piso usan la misma.</summary>
    public Sprite Ball;

    /// <summary>Lo llama la ventana con la página izquierda ya armada y
    /// medida. Acá es donde cada minijuego construye lo suyo.
    ///
    /// Null significa "todavía no hay minijuego": la ventana dibuja el área
    /// vacía y sigue andando. Es lo que hace que esta etapa se pueda probar.</summary>
    public System.Action<RectTransform> BuildPlayArea;
}
