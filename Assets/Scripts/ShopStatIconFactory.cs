using UnityEngine;

/// <summary>
/// Los iconos de las mejoras de stats y de las trampas de la tienda, dibujados
/// pixel por pixel.
///
/// ====================== EL PEDIDO ======================
///
/// "Mejora diseno de todos los iconos de stats y de las trampas de la tienda
/// de habilidades, con estilo pixel grande y dedicando los tokens que
/// necesites de 1 en 1 hasta dejarlos mas bonitos y acordes a la tematica
/// dungeon magica del juego".
///
/// ====================== QUE TENIAN DE MALO ======================
///
/// Los de antes los generaba `QuickShopIconFactory`, y no estaban mal
/// dibujados: no estaban dibujados. Cada uno era una FUNCION QUE DICE SI UN
/// PUNTO ESTA ADENTRO DE UNA FORMA, pintada de un color con el borde un 50%
/// mas oscuro y una mancha blanca difusa arriba a la izquierda. Eso da una
/// silueta, y una silueta no es un icono.
///
/// Y tres cosas mas, que son las que se ven:
///
///   1. SALIAN BORROSOS. `FilterMode.Bilinear` sobre un dibujo de 28 pixeles
///      que la UI estira a 40 no deja un solo borde limpio. Estos van en
///      `Point`: en un juego de pixeles, un icono suave es el unico objeto
///      que desentona.
///   2. SE REPETIAN. El mismo rayo era la velocidad de movimiento, la
///      velocidad de daga, la trampa electrificante, el insecticida y la
///      tormenta electrica — cinco botones, un dibujo, cambiando el tinte.
///   3. NO ERAN DE ESTE JUEGO. Un reloj de arena liso y una estrella plana
///      podrian estar en cualquier aplicacion.
///
/// ====================== POR QUE SON FILAS DE TEXTO ======================
///
/// Porque es lo que se dibujo y lo que se miro. Cada uno se pinto en un
/// taller aparte, se exporto a PNG escalado doce veces y se corrigio mirando
/// —varios necesitaron tres y cuatro vueltas, y los motivos quedaron
/// anotados en el comentario de cada uno—. Portar eso a bucles seria volver a
/// dibujarlo de memoria, con la diferencia de que ya nadie lo mira.
///
/// Veinticuatro por veinticuatro: lo mas chico donde una daga sigue siendo
/// una daga, y entra tanto en el boton de 28 de la barra rapida como en la
/// fila de 40 de la tienda grande SIEMPRE AGRANDANDO. Agrandar no pierde
/// nada; achicar se come filas enteras y por ahi se va el dibujo.
///
/// La paleta arranca en el morado de `MirrorSpriteFactory` para el contorno,
/// que es lo que ata estos iconos al resto del juego, y los colores de cada
/// uno son los que la tienda YA le pasaba a `QuickShopIconFactory`: el
/// corazon rojo, el de los Centros celeste, la suerte verde. Cambiar eso
/// seria cambiar que significa cada boton.
/// </summary>
public static class ShopStatIconFactory
{
    private const int Size = 24;

    // el contorno de todos: el morado casi negro de los espejos de pared
    private static readonly Color Outline = new Color(0.043f, 0.024f, 0.075f);
    // la sombra honda, para el fondo de la placa de piedra
    private static readonly Color Shadow = new Color(0.129f, 0.106f, 0.251f);
    // acero: daga, puas, reja
    private static readonly Color SteelDark = new Color(0.243f, 0.267f, 0.337f);
    private static readonly Color Steel = new Color(0.424f, 0.463f, 0.549f);
    private static readonly Color SteelLit = new Color(0.659f, 0.698f, 0.776f);
    private static readonly Color SteelShine = new Color(0.894f, 0.925f, 0.973f);
    // madera y cuero: varas, barricada, carcaj
    private static readonly Color WoodDark = new Color(0.259f, 0.165f, 0.094f);
    private static readonly Color Wood = new Color(0.455f, 0.298f, 0.157f);
    private static readonly Color WoodLit = new Color(0.643f, 0.455f, 0.259f);
    // oro: guardas, pomos, cheurones
    private static readonly Color GoldDark = new Color(0.557f, 0.376f, 0.071f);
    private static readonly Color Gold = new Color(0.839f, 0.627f, 0.173f);
    private static readonly Color GoldLit = new Color(0.980f, 0.839f, 0.431f);
    // rojo: la vida del jugador
    private static readonly Color RedDark = new Color(0.439f, 0.063f, 0.102f);
    private static readonly Color Red = new Color(0.769f, 0.118f, 0.157f);
    private static readonly Color RedLit = new Color(0.941f, 0.376f, 0.384f);
    // celeste: la vida de los Centros
    private static readonly Color CyanDark = new Color(0.063f, 0.282f, 0.376f);
    private static readonly Color Cyan = new Color(0.149f, 0.651f, 0.780f);
    private static readonly Color CyanLit = new Color(0.588f, 0.910f, 0.973f);
    // verde: la suerte y el alcance
    private static readonly Color GreenDark = new Color(0.078f, 0.337f, 0.165f);
    private static readonly Color Green = new Color(0.180f, 0.643f, 0.282f);
    private static readonly Color GreenLit = new Color(0.502f, 0.886f, 0.533f);
    // violeta: la carga, la trampa electrica, las piedras engarzadas
    private static readonly Color VioletDark = new Color(0.275f, 0.141f, 0.416f);
    private static readonly Color Violet = new Color(0.580f, 0.282f, 0.780f);
    private static readonly Color VioletLit = new Color(0.816f, 0.604f, 1.000f);
    // azul: el insecticida
    private static readonly Color BlueDark = new Color(0.078f, 0.275f, 0.486f);
    private static readonly Color Blue = new Color(0.220f, 0.588f, 0.902f);
    private static readonly Color BlueLit = new Color(0.596f, 0.847f, 1.000f);
    // fuego: los rastros de la daga rapida
    private static readonly Color FireDark = new Color(0.518f, 0.188f, 0.039f);
    private static readonly Color Fire = new Color(0.894f, 0.431f, 0.094f);
    private static readonly Color FireLit = new Color(0.988f, 0.737f, 0.353f);
    // ambar: las estelas de la bota
    private static readonly Color AmberDark = new Color(0.667f, 0.486f, 0.055f);
    private static readonly Color Amber = new Color(0.973f, 0.808f, 0.180f);
    // el unico blanco: los destellos de filo
    private static readonly Color White = new Color(0.949f, 0.941f, 0.988f);

    /// <summary>De la letra de una fila al color que pinta. El punto es
    /// transparente.</summary>
    private static Color Ink(char c)
    {
        switch (c)
        {
            case 'o': return Outline;
            case 's': return Shadow;
            case '1': return SteelDark;
            case '2': return Steel;
            case '3': return SteelLit;
            case '4': return SteelShine;
            case '5': return WoodDark;
            case '6': return Wood;
            case '7': return WoodLit;
            case '8': return GoldDark;
            case '9': return Gold;
            case 'a': return GoldLit;
            case 'R': return RedDark;
            case 'r': return Red;
            case 't': return RedLit;
            case 'C': return CyanDark;
            case 'c': return Cyan;
            case 'n': return CyanLit;
            case 'G': return GreenDark;
            case 'g': return Green;
            case 'h': return GreenLit;
            case 'P': return VioletDark;
            case 'p': return Violet;
            case 'q': return VioletLit;
            case 'B': return BlueDark;
            case 'b': return Blue;
            case 'j': return BlueLit;
            case 'F': return FireDark;
            case 'f': return Fire;
            case 'k': return FireLit;
            case 'Y': return AmberDark;
            case 'y': return Amber;
            case 'w': return White;
            default: return new Color(0f, 0f, 0f, 0f);
        }
    }

    /// <summary>Vida del jugador: el corazon de siempre, pero dibujado.

    /// Lo que habia era `HeartSpriteFactory.Build` tintado de rojo — una
    /// silueta plana con un halo claro encima. Este tiene las tres cosas que
    /// hacen que un corazon de 8 bits se vea de 8 bits: el canto oscuro
    /// abajo y a la derecha, el cuerpo, y un reflejo de cuatro pixeles arriba
    /// a la izquierda.</summary>
    public static Sprite Heart => Get(ref heart, HeartArt);

    private static Sprite heart;

    private static readonly string[] HeartArt =
    {
        "........................",
        "........................",
        ".....ooooo....ooooo.....",
        "....orrrrRo..orrrrRo....",
        "...ortrrrrRoortrrrrRo...",
        "..ortrrrwrRoortrrrrrRo..",
        "..ortrwwrrrrrrrrrrrrRo..",
        "..ortrwrrrrrrrrrrrrrRo..",
        "..oRrtrrrrrrrrrrrrrrRo..",
        "...ortrrrrrrrrrrrrrRo...",
        "...oRrtrrrrrrrrrrrrRo...",
        "....oRrtrrrrrrrrrrRo....",
        ".....oRrtrrrrrrrrRo.....",
        "......oRrtrrrrrrRo......",
        ".......oRrtrrrrRo.......",
        "........oRrtrrRo........",
        ".........oRrtRo.........",
        "..........oRRo..........",
        "...........oo...........",
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
    };

    /// <summary>Vida de los Centros: el mismo corazon, pero de CRISTAL.

    /// Antes los dos botones de vida eran el mismo dibujo con otro tinte, y
    /// en una fila de once botones eso es un boton que no se encuentra.
    ///
    /// Se probo rodearlo de arquitectura —una loza abajo, dos columnas al
    /// costado— y las dos veces salieron dos objetos peleandose: la loza se
    /// leia como un banco y las columnas como una horca. En veinticuatro
    /// pixeles el segundo objeto siempre pierde.
    ///
    /// La solucion fue cambiar el MATERIAL y no agregar nada: caras planas,
    /// una arista de luz al medio y chispas. El rojo es carne, el celeste es
    /// la piedra viva del Centro.</summary>
    public static Sprite CenterHeart => Get(ref centerHeart, CenterHeartArt);

    private static Sprite centerHeart;

    private static readonly string[] CenterHeartArt =
    {
        "........................",
        "........................",
        ".....ooooo....ooooo.....",
        "..n.onnnnCo..occccCo....",
        "...onnnnnnCooccccccCon..",
        "..onnnwwnnCCccccccccCo..",
        "..onnnwnnnnCcccccCccCo..",
        "..onnwnnnnnCccccCcccCo..",
        "..oCnnnnnnnCcccCccccCo..",
        "...onnnnnnnCccCccccCo...",
        "...oCnnnnnnCcCcccccCo...",
        "....oCnnnnnCccccccCo....",
        ".....oCnnnnCcccccCo.....",
        "......oCnnnCccccCo......",
        ".......oCnnCcccCo.......",
        "........oCnCccCo........",
        ".........oCCcCo....n....",
        "..........oCco..........",
        "...........oo...........",
        "........................",
        "............n...........",
        "........................",
        "........................",
        "........................",
    };

    /// <summary>Flechas sueltas: una flecha entera.

    /// Se probo con tres chiquitas y no entran: a este tamanio una punta
    /// necesita cinco escalones de pendiente para leerse como punta, y tres
    /// puntas de dos escalones salen como sombreros de hongo.
    ///
    /// El emplumado tambien costo tres vueltas. Macizo se leia como una pala;
    /// en forma de hoja, como la punta de una lanza al reves. Son dos pares
    /// de trazos en angulo pegados a la vara, que es lo que son de verdad.</summary>
    public static Sprite Arrow => Get(ref arrow, ArrowArt);

    private static Sprite arrow;

    private static readonly string[] ArrowArt =
    {
        "..........o41o..........",
        "..........o31o..........",
        ".........o4221o.........",
        "........o322221o........",
        ".......oo322221oo.......",
        "......o2322762212o......",
        "......o1ooo76ooo1o......",
        ".......o..o76o..o.......",
        "..........o76o..........",
        "..........o76o..........",
        "..........o76o..........",
        "..........o76o..........",
        "..........o76o..........",
        ".......o..o76o..o.......",
        "......o7o.o76o.o6o......",
        "......oo7oo76oo6oo......",
        ".....o5oo7o76o6oo5o.....",
        ".....o75oo7766oo56o.....",
        "......o75oo76oo56o......",
        ".......o75o76o56o.......",
        "........o757656o........",
        ".........o7766o.........",
        "..........o76o..........",
        "...........oo...........",
    };

    /// <summary>Capacidad de flechas: el abanico que asoma del carcaj.

    /// Tres intentos de tubo de cuero y los tres salieron baldes: un tubo
    /// visto de frente es un rectangulo, y un rectangulo con palos adentro es
    /// un balde con palos adentro.
    ///
    /// Lo que se reconoce de un carcaj no es el tubo, es el ABANICO de
    /// flechas que le sale. Y ademas dice lo que el boton mejora: cuantas
    /// entran.</summary>
    public static Sprite Quiver => Get(ref quiver, QuiverArt);

    private static Sprite quiver;

    private static readonly string[] QuiverArt =
    {
        "............o...........",
        ".......o...o3o...o......",
        "......o3o.o232o.o3o.....",
        ".....o232o.o6o.o232o....",
        "....o3o6o..o6o..o6o3o...",
        "...o232o6o.o6o.o6o232o..",
        "....oo6o6o.o6o.o6o6oo...",
        ".....o6oo6oo6oo6oo6o....",
        "......o6o6oo6oo6o6o.....",
        ".......o6o6o6o6o6o......",
        "........o66o6o66o.......",
        "........o66o6o66o.......",
        ".........o66666o........",
        "..........o666o.........",
        ".......oooo666oooo......",
        "......o77777777777o.....",
        "......o66666666666o.....",
        "......o66555555555o.....",
        ".......o665555555o......",
        ".......o665555555o......",
        ".......o675757575o......",
        ".......o665555555o......",
        ".......o665555555o......",
        ".......o665555555o......",
    };

    /// <summary>Velocidad de movimiento: una bota con su estela.

    /// El rayo que habia antes sirve para cualquier cosa rapida —de hecho el
    /// mismo rayo estaba en tres botones distintos—; la bota dice que lo que
    /// se mejora es CAMINAR.
    ///
    /// Las tres rayas de atras nacieron como un ala de tres plumas y en tres
    /// vueltas nunca dejaron de parecer tres barras. Son estelas: el idioma
    /// de toda la vida para "esto va rapido", y a diferencia del ala no
    /// compiten con la bota por ser el dibujo.</summary>
    public static Sprite WingedBoot => Get(ref wingedBoot, WingedBootArt);

    private static Sprite wingedBoot;

    private static readonly string[] WingedBootArt =
    {
        "........................",
        "........................",
        ".....ooooooooo..........",
        "....o666666666o.........",
        "....o777777777o.........",
        "ooooo777777777o.........",
        "yyyyoo7666665o..........",
        "yyyyoo7666665o..........",
        "oooo.o7655555o..........",
        "oooo.o7666665o..........",
        "yyyyoo7666665o..........",
        "yyyyoo7655555o..........",
        "oooo.o7666665ooooooo....",
        "oooo.o76666657777777o...",
        "yyyyoo76666656666666o...",
        "yyyyoo76666655555555o...",
        "oooooo76666655555555o...",
        "...o77777777777777777o..",
        "...o55555555555555555o..",
        "...o66666555555555555o..",
        "...o55555oooooooooooo...",
        "...o55555o..............",
        "....ooooo...............",
        "........................",
    };

    /// <summary>Danio de disparo: la punta sola, grande y con barbas.

    /// Se probo ponerle fuego dos veces. Suelto alrededor era confeti
    /// naranja; pegado a las barbas, dos antorchas. Y con el acero pintado al
    /// rojo la punta dejaba de leerse como punta y pasaba a ser una vela.
    ///
    /// Al final no hace falta: al lado dice "Danio de Disparo". El icono solo
    /// tiene que verse de acero y verse filoso, y para eso alcanzan el nervio
    /// claro del medio y los dos pixeles blancos del filo.</summary>
    public static Sprite Broadhead => Get(ref broadhead, BroadheadArt);

    private static Sprite broadhead;

    private static readonly string[] BroadheadArt =
    {
        "..........o41o..........",
        ".........o4311o.........",
        ".........o4311o.........",
        "........o323211o........",
        "........o323211o........",
        ".......o3w232211o.......",
        ".......o3w232211o.......",
        "......o3222322211o......",
        "......o3222322211o......",
        "......o3223221211o......",
        ".....o32oo3221oo21o.....",
        "....o32o.o3221o.o21o....",
        "...o32o..o3221o..o21o...",
        "..o32o...o3221o...o21o..",
        "...oo....o3221o....oo...",
        ".........o9999o.........",
        ".........o7666o.........",
        ".........o7666o.........",
        ".........o7666o.........",
        ".........o7666o.........",
        ".........o7666o.........",
        ".........o7666o.........",
        ".........o7666o.........",
        "..........oooo..........",
    };

    /// <summary>Velocidad de carga: el reloj de arena con un rayo.

    /// La arena es morada, que es el color de la magia en este juego, y el
    /// rayo dorado la cruza: el reloj dice "tiempo" y el rayo dice "menos".</summary>
    public static Sprite Hourglass => Get(ref hourglass, HourglassArt);

    private static Sprite hourglass;

    private static readonly string[] HourglassArt =
    {
        "....oooooooooooooooo....",
        "...o7777777777777777o...",
        "...o6666666666666666o...",
        "...o6566666666666656o...",
        "....o5o2222222222o5o....",
        "....o5ooqqqqqqaqoo5o....",
        "....o5o.opppppyo.o5o....",
        "....o5o..opppyY..o5o....",
        "....o5o...opyY...o5o....",
        "....o5o...oyYo...o5o....",
        "....o5o..o2YPyo..o5o....",
        "....o5o.o22pyY2o.o5o....",
        "....o5o.o22yY22o.o5o....",
        "....o5o..oyY22o..o5o....",
        "....o5o..yY22o...o5o....",
        "....o5o..Yo22o...o5o....",
        "....o5o..o2222o..o5o....",
        "....o5o.o22pp22o.o5o....",
        "....o5oo22pppp22oo5o....",
        "....o5o2qqqqqqqq2o5o....",
        "...o7577777777777757o...",
        "...o6666666666666666o...",
        "...o6555555555555556o...",
        "....oooooooooooooooo....",
    };

    /// <summary>Danio de daga: hoja, guarda, puno y pomo.

    /// Lo que habia era una hoja sola, y una hoja sola es un cuchillo de
    /// cocina. Lo que vuelve daga a una hoja son la guarda y el pomo.
    ///
    /// Las proporciones costaron: con la hoja de siete de ancho salia un
    /// proyectil, con tres salia un clavo con una cruz encima. Cinco de ancho
    /// por catorce de alto, y la guarda apenas mas ancha que la hoja.</summary>
    public static Sprite Dagger => Get(ref dagger, DaggerArt);

    private static Sprite dagger;

    private static readonly string[] DaggerArt =
    {
        "...........o4o..........",
        "..........o421o.........",
        "..........o331o.........",
        ".........o32321o........",
        ".........o32321o........",
        ".........o32321o........",
        ".........o32321o........",
        ".........o32321o........",
        ".........o32321o........",
        ".........o32321o........",
        ".........o32321o........",
        ".........o32321o........",
        ".........o32321o........",
        ".........o32321o........",
        "........oo32221oo.......",
        ".......oaaa999999o......",
        ".......o999999999o......",
        "........o8655558o.......",
        ".........o66666o........",
        ".........o6a955o........",
        ".........oaaa99o........",
        "........oaaqpa9o........",
        "........o9appp99o.......",
        ".........o9ap99o........",
    };

    /// <summary>Alcance de daga: la misma daga, con el barrido de su golpe.

    /// Los tres botones de daga son la misma daga a proposito: lo que cambia
    /// entre ellos es lo que la daga HACE.
    ///
    /// El arco entero por encima tapaba la hoja y salia un paraguas. Partido
    /// al medio, con la hoja asomando por el hueco, se lee lo que tiene que
    /// leerse: la daga en el centro de su propio barrido.</summary>
    public static Sprite DaggerReach => Get(ref daggerReach, DaggerReachArt);

    private static Sprite daggerReach;

    private static readonly string[] DaggerReachArt =
    {
        "........................",
        "...........o............",
        "..........o4o...........",
        ".........o321o..........",
        ".........o331o..........",
        "........o32321o.........",
        ".....G..o32321o..G......",
        "....GGg.o32321o.gGG.....",
        "...Gggg.o32321o.gggG....",
        "..GGgg..o32321o..ggGG...",
        "..Ggg...o32321o...ggG...",
        ".Gggg...o32321o...gggG..",
        ".Ggg...oo32221oo...ggG..",
        ".Ggg..oaaa999999o..ggG..",
        ".Ggg..o999655999o..ggG..",
        "GGgg...ooo655ooo...ggGG.",
        "..gg.....o695o.....gg...",
        ".........oa99o..........",
        "........o99p99o.........",
        ".........o999o..........",
        "..........o9o...........",
        "...........o............",
        "........................",
        "........................",
    };

    /// <summary>Velocidad de daga: la misma daga, con rastros.

    /// Las mismas estelas de la bota, para que "mas rapido" se diga igual en
    /// los dos botones. Cortas y rectas, que es lo que las separa del arco
    /// largo y curvo del alcance.</summary>
    public static Sprite DaggerSpeed => Get(ref daggerSpeed, DaggerSpeedArt);

    private static Sprite daggerSpeed;

    private static readonly string[] DaggerSpeedArt =
    {
        "........................",
        "...............o........",
        "..............o4o.......",
        "....kfffffff.o321o......",
        "...kFFFFFFFF.o331o......",
        "............o32321o.....",
        "............o32321o.....",
        "......kfffffo32321o.....",
        ".....kFFFFFFo32321o.....",
        "............o32321o.....",
        "............o32321o.....",
        ".....kffffffo32321o.....",
        "....kFFFFFFFo32221oo....",
        "..........oaaa999999o...",
        "..........o999655999o...",
        "...........ooo655ooo....",
        ".............o695o......",
        ".............oa99o......",
        "............o99p99o.....",
        ".............o999o......",
        "..............o9o.......",
        "...............o........",
        "........................",
        "........................",
    };

    /// <summary>Suerte: el trebol de cuatro hojas.

    /// Era el unico de la tanda que ya estaba bien elegido; lo que le faltaba
    /// era ser un dibujo y no una silueta.
    ///
    /// Y lo que hace que un trebol se CUENTE son los huecos entre las hojas:
    /// dibujadas pegadas salio un octagono verde.</summary>
    public static Sprite Clover => Get(ref clover, CloverArt);

    private static Sprite clover;

    private static readonly string[] CloverArt =
    {
        "........................",
        "........................",
        ".......o........o.......",
        ".....oogoo....oogoo.....",
        "....oghgggo..oghgggo....",
        "...oghhhgggooghhhgggo...",
        "...ohhhhhggoohhhhhggo...",
        "..ogghhGgggggghhGggggo..",
        "...ogghgGggooggGggggo...",
        "...ogggggGgGogGgggggo...",
        "....oGgggGGhGGGgggGo....",
        ".....ooGoGGhGGooGoo.....",
        ".....oogGGGGGGGogoo.....",
        "....oghggGGGGgghgggo....",
        "...oghhhgGGGGgGhhgggo...",
        "...ohhhhGggGGghGhhggo...",
        "..ogghhGggggGghhGggggo..",
        "...ogghggggoGgghggggo...",
        "...ogggggggoGgggggggo...",
        "....oGgggGooGoGgggGo....",
        ".....ooGoo..oGooGoo.....",
        ".......o.....oGoo.......",
        "..............oGo.......",
        "...............o........",
    };

    /// <summary>Probabilidad critica: la estrella del golpe.

    /// No es la estrella de "favorito" —esa es de cinco puntas y va
    /// rellena— sino la de cuatro puntas largas que el juego ya dibuja cuando
    /// algo revienta. Los tres pixeles rojos son los que la terminan de
    /// empujar de "premio" a "golpe".</summary>
    public static Sprite CritStar => Get(ref critStar, CritStarArt);

    private static Sprite critStar;

    private static readonly string[] CritStarArt =
    {
        "........................",
        "...........o............",
        "..........o9o...........",
        "..........o9o...........",
        "..........o9o...........",
        "..........o9o.....r.....",
        "..........o9o....r......",
        ".......o.o999o.o........",
        "......o8oo999oo8o.......",
        ".......o8999998o........",
        "......oo899a998oo.......",
        ".ooooo9999awa9999ooooo..",
        "o99999999awwwa99999999o.",
        ".ooooo9999awa9999ooooo..",
        "......oo899a998oo.......",
        ".......o8999998o........",
        "......o8oo999oo8o.......",
        ".....r.o.o999o.o........",
        "..........o9o...........",
        "..........o9o...........",
        "..........o9o...........",
        "..........o9o...........",
        "..........o9o...........",
        "...........o............",
    };

    /// <summary>Barricada: tablones clavados sobre dos postes.

    /// Lo que la hace barricada y no pared es que se vean las tablas sueltas
    /// con sus clavos: una pared es lisa, una barricada esta hecha con lo que
    /// habia a mano.</summary>
    public static Sprite Barricade => Get(ref barricade, BarricadeArt);

    private static Sprite barricade;

    private static readonly string[] BarricadeArt =
    {
        "........................",
        "....ooo..........ooo....",
        ".ooo665oooooooooo665ooo.",
        "o7777777777777777777777o",
        "o6666635555555556663666o",
        "o6666266666666666626666o",
        "o5555555555555555555555o",
        ".ooo655oooooooooo655ooo.",
        "...o655o........o655o...",
        ".ooo655oooooooooo655ooo.",
        "o7777777777777777777777o",
        "o6666635555555556663666o",
        "o6666266666666666626666o",
        "o5555555555555555555555o",
        ".ooo655oooooooooo655ooo.",
        "...o655o........o655o...",
        ".ooo655oooooooooo655ooo.",
        "o7777777777777777777777o",
        "o6666635555555556663666o",
        "o6666266666666666626666o",
        "o5555555555555555555555o",
        ".ooo655oooooooooo655ooo.",
        "...o655o........o655o...",
        "....ooo..........ooo....",
    };

    /// <summary>Trampa de pinchos: cuatro puas saliendo de una placa.

    /// De alturas distintas a proposito: cuatro iguales se leen como un
    /// peine, y desparejas se leen como algo que acaba de saltar del piso.</summary>
    public static Sprite SpikeTrap => Get(ref spikeTrap, SpikeTrapArt);

    private static Sprite spikeTrap;

    private static readonly string[] SpikeTrapArt =
    {
        ".........o..............",
        "........o4o.............",
        "........o1o....o........",
        "........o1o...o4o.......",
        "........o1o...o1o.......",
        "....o...o1o...o1o.......",
        "...o4o.o321o..o1o.......",
        "...o1o.o321o.o321o..o...",
        "...o1o.o321o.o321o.o4o..",
        "..o321oo321o.o321o.o1o..",
        "..o321oo321o.o321o.o1o..",
        "..o321oo321o.o321oo321o.",
        "..o321oo321o.o321oo321o.",
        "..o321o32221oo321oo321o.",
        "..o321o32221o32221o321o.",
        ".o3222132221o3222132221o",
        ".o3222132221o3222132221o",
        ".o3222132221o3222132221o",
        "o2222222222222222222222o",
        "o1111111111111111111111o",
        "o1121112111211121112111o",
        "o1111111111111111111111o",
        "o1oooooooooooooooooooo1o",
        ".o....................o.",
    };

    /// <summary>Trampa electrificante: la placa y el arco entre sus bornes.

    /// El rayo suelto que habia antes era el mismo de la velocidad de daga y
    /// el de la tormenta electrica. Lo que vuelve a esto una TRAMPA es la
    /// placa en el piso.
    ///
    /// Y el arco tuvo que rehacerse: curvo salia como una guirnalda colgada
    /// entre dos columnas. Un arco electrico es quebrado y salta entre dos
    /// bornes bajos.</summary>
    public static Sprite ElectricTrap => Get(ref electricTrap, ElectricTrapArt);

    private static Sprite electricTrap;

    private static readonly string[] ElectricTrapArt =
    {
        "........................",
        "............q....q......",
        ".......q................",
        "............q...........",
        "............pq...q......",
        "........q..qpp..qp......",
        ".......qpq.p.pq.ppq.....",
        ".......p.pqp..pqp.p.....",
        "......qp.pp....p..p.....",
        "......p...p.......pq....",
        "....oqp............p....",
        "...o3p............opo...",
        "..o343o..........o343o..",
        "..o332o..........o332o..",
        "..o322o..........o322o..",
        ".oo322oooooooooooo322oo.",
        "o2222222222222222222222o",
        "o1112111211121112111211o",
        "o1112111211121112111211o",
        "o1222222222222222222221o",
        "o1112111211121112111211o",
        "o1112111211121112111211o",
        "o1oooooooooooooooooooo1o",
        ".o....................o.",
    };

    /// <summary>Reja de hierro: un rastrillo de castillo.

    /// Barrotes con punta abajo y dos travesanios remachados. Es la unica de
    /// las trampas que no se pone en el piso sino que TAPA un paso, y las
    /// puntas de abajo son lo que lo dice.</summary>
    public static Sprite IronGrate => Get(ref ironGrate, IronGrateArt);

    private static Sprite ironGrate;

    private static readonly string[] IronGrateArt =
    {
        "..o321o..o321o..o321o...",
        "..o321o..o321o..o321o...",
        ".oo321oooo321oooo321oo..",
        "o333333333333333333333o.",
        "o222422222242222224222o.",
        "o111111111111111111111o.",
        ".oo321oooo321oooo321oo..",
        "..o321o..o321o..o321o...",
        "..o321o..o321o..o321o...",
        "..o321o..o321o..o321o...",
        "..o321o..o321o..o321o...",
        ".oo321oooo321oooo321oo..",
        "o333333333333333333333o.",
        "o222422222242222224222o.",
        "o111111111111111111111o.",
        ".oo321oooo321oooo321oo..",
        "..o321o..o321o..o321o...",
        "..o321o..o321o..o321o...",
        "..o321o..o321o..o321o...",
        "..o321o..o321o..o321o...",
        "..o222o..o222o..o222o...",
        "...o2o....o2o....o2o....",
        "...o3o....o3o....o3o....",
        "....o......o......o.....",
    };

    /// <summary>Insecticida azul: el frasco y las nueve casillas.

    /// La nube es literal: la trampa cubre tres por tres, y nueve cuadrados
    /// en cuadricula lo dicen sin numeros. Dibujada como nueve nubecitas
    /// redondas salian nueve copos de nieve.</summary>
    public static Sprite Insecticide => Get(ref insecticide, InsecticideArt);

    private static Sprite insecticide;

    private static readonly string[] InsecticideArt =
    {
        "........................",
        "........................",
        "........................",
        "........................",
        "........................",
        ".............jbb.jbb.jbb",
        "............jjbb.bbb.bbb",
        "....oooooooj.bbB.bbB.bbB",
        "...o7777777o............",
        "...o6666666o.jbb.jbb.jbb",
        "...o6666666o.bbb.bbb.bbb",
        "....oBbbbBo..bbB.bbB.bbB",
        "..oooBbbbBooo...........",
        ".oBBBBBBBBBBBjbb.jbb.jbb",
        ".oBjjjjjjjjjBbbb.bbb.bbb",
        ".oBjbbbbbbbbBbbB.bbB.bbB",
        ".oBjjjjjjjjjBo..........",
        ".oBbbbbbbbbbBo..........",
        ".oBbbbbbbbbbBo..........",
        ".oBbbbbbbbbbBo..........",
        ".oBbbbbbbbbbBo..........",
        ".oBbbbbbbbbbBo..........",
        ".oBBBBBBBBBBBo..........",
        "..ooooooooooo...........",
    };

    /// <summary>El boton de la casilla once: lleva a la Tienda grande.

    /// No es una compra, asi que no lleva ni precio ni nivel.
    ///
    /// Se probo con una bolsa y un mas dorado encima, y salio un botiquin:
    /// una cruz adentro de una bolsa dice primeros auxilios y no hay forma de
    /// que diga otra cosa. Dos cheurones hacia la derecha sobre una placa de
    /// piedra dicen lo que el boton hace: seguir, hay mas.</summary>
    public static Sprite MoreInShop => Get(ref moreInShop, MoreInShopArt);

    private static Sprite moreInShop;

    private static readonly string[] MoreInShopArt =
    {
        "........................",
        "..oooooooooooooooooooo..",
        ".oPPPPPPPPPPPPPPPPPPPPo.",
        ".oPPPPPPPPPPPPPPPPPPPPo.",
        ".oPPpsssssssssssssspsPo.",
        ".oPPsssssssssssssssssPo.",
        ".oPPs999ssss999ssssssPo.",
        ".oPPs99a9sss99a9sssssPo.",
        ".oPPs999a9ss999a9ssssPo.",
        ".oPPss999a9ss999a9sssPo.",
        ".oPPsss999a9ss999a9ssPo.",
        ".oPPssss999asss999assPo.",
        ".oPPsss999a9ss999a9ssPo.",
        ".oPPss999a9ss999a9sssPo.",
        ".oPPs999a9ss999a9ssssPo.",
        ".oPPs99a9sss99a9sssssPo.",
        ".oPPs999ssss999ssssssPo.",
        ".oPPsssssssssssssssssPo.",
        ".oPPsssssssssssssssssPo.",
        ".oPPpsssssssssssssspsPo.",
        ".oPPoooooooooooooooosPo.",
        ".oPPPPPPPPPPPPPPPPPPPPo.",
        "..oooooooooooooooooooo..",
        "........................",
    };

    /// <summary>Arma el sprite la primera vez que se lo pide alguien y lo
    /// guarda: son texturas, y la tienda rehace sus filas cada vez que se
    /// abre.</summary>
    private static Sprite Get(ref Sprite cache, string[] art)
    {
        if (cache != null) return cache;

        Texture2D tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false);

        for (int y = 0; y < Size; y++)
        {
            // La primera fila del arte es la de ARRIBA, y en una textura de
            // Unity la fila cero es la de abajo.
            string row = art[Size - 1 - y];

            for (int x = 0; x < Size; x++)
            {
                tex.SetPixel(x, y, x < row.Length ? Ink(row[x]) : Clear);
            }
        }

        // PUNTO Y NO BILINEAL, que es la mitad del arreglo. Con filtrado
        // suave, la UI estira estos 24 pixeles a 28 o a 40 difuminando cada
        // borde, y el icono termina siendo una mancha de colores correctos.
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.Apply();

        cache = Sprite.Create(tex, new Rect(0f, 0f, Size, Size),
            new Vector2(0.5f, 0.5f), Size);

        return cache;
    }

    private static readonly Color Clear = new Color(0f, 0f, 0f, 0f);
}
