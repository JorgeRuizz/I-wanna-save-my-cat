using UnityEngine;

public enum MovementMode
{
    Libre = 0,
    Cuadricula = 1
}

/// <summary>
/// Cómo se mueve todo el mundo en esta partida: libre en cualquier dirección,
/// como siempre, o sobre los rieles de la cuadrícula.
///
/// SE ELIGE UNA SOLA VEZ, AL EMPEZAR LA PARTIDA (ver `GridMovementPrompt`,
/// que sale justo después del cartel de dificultad). Y es a propósito que sea
/// una elección de partida y no una opción que se pueda cambiar jugando: el
/// modo cuadrícula cambia qué tan peligrosa es una turba, con qué anticipación
/// hay que girar y qué tan predecible es un enemigo. Poder alternarlo a mitad
/// de un piso convertiría cualquier apuro en "cambio de modo y salgo".
///
/// POR QUÉ ES ESTÁTICO. Mismo motivo que `GameDifficulty`: tiene que sobrevivir
/// a la tecla R, que recarga la escena pero no debe hacerte volver a elegir a
/// mitad de partida. Se borra con "Empezar de Nuevo" (`Shop.StartOver`), que es
/// justo cuando tiene sentido volver a preguntar, y viaja en el guardado (ver
/// `SaveSlots`) porque una partida retomada tiene que volver con el modo con el
/// que se jugó.
///
/// LIBRE ES EL PUNTO CERO: mientras valga `Libre`, absolutamente nada cambia
/// respecto de como se jugó siempre. Todo el código del modo cuadrícula está
/// detrás de `OnRails`, así que un save viejo (donde este campo no existía)
/// arranca en libre y se comporta exactamente igual que antes.
/// </summary>
public static class GridMovementMode
{
    /// <summary>Falso hasta que el jugador elige. Lo mira `GridMovementPrompt`
    /// para no volver a preguntar al recargar la escena con R.</summary>
    public static bool HasChosen { get; private set; }

    public static MovementMode Current { get; private set; } = MovementMode.Libre;

    /// <summary>La pregunta que hace todo el resto del juego. Una sola
    /// propiedad y en un solo lugar, para que agregar un tercer modo algún día
    /// no signifique buscar comparaciones de enum repartidas por el
    /// proyecto.</summary>
    public static bool OnRails => Current == MovementMode.Cuadricula;

    public static void Choose(MovementMode mode)
    {
        Current = mode;
        HasChosen = true;
    }

    /// <summary>Hasta dónde llega un golpe cuerpo a cuerpo en modo cuadrícula,
    /// medido POR EJE y no en línea recta.
    ///
    /// EL PROBLEMA QUE RESUELVE, Y FUE UN ERROR MÍO DE LOS FINOS. Con los
    /// cuerpos en centros de celda, un vecino recto queda a 1.0 y un vecino
    /// DIAGONAL a 1.414. El alcance del Goblin es exactamente 1.0, así que sin
    /// tocar nada solo podrían pegarte los 4 vecinos rectos. La primera solución
    /// fue subir el alcance a 1.5 — que efectivamente alcanza las diagonales,
    /// pero **se aplica en todas las direcciones por igual**: en línea recta,
    /// 1.5 es la casilla de al lado MÁS MEDIA CASILLA DE AIRE. Los enemigos
    /// pegaban desde un hueco visible, y encima desde más lejos de lo que el
    /// jugador podía contestar con la daga.
    ///
    /// LA REGLA CORRECTA ES "LA CASILLA DE AL LADO", y eso no es un radio: es la
    /// distancia de Chebyshev, o sea el mayor de los dos ejes. Con ella:
    ///
    /// - vecino recto (1.0, 0) → 1.0, entra;
    /// - vecino diagonal (1.0, 1.0) → 1.0, entra;
    /// - media casilla de aire (1.5, 0) → 1.5, NO entra.
    ///
    /// Las ocho casillas de alrededor siguen en alcance —que era todo el punto,
    /// mantener la presión de la turba— pero ni un centímetro más.
    ///
    /// EL 1.05 ES CASI UNA CASILLA EXACTA, y la holgura es chica a propósito.
    /// La tentación es dejarla grande (1.15, 1.2) para que un enemigo empujado
    /// fuera del centro igual pueda atacar — pero no hace falta: si no alcanza,
    /// **sigue caminando y alcanza un instante después**. Lo único que la
    /// holgura tiene que cubrir es el redondeo.
    ///
    /// Y de más cuesta caro, porque se nota a simple vista. Midiendo los
    /// cuerpos de verdad (el jugador ocupa 0.77 de celda y un goblin 0.64), el
    /// hueco VISIBLE entre los dos sprites queda así:
    ///
    /// - a 1.5 (el intento anterior): **0.79 de celda** de aire — el reporte fue
    ///   textualmente "casi 75% de un recuadro", o sea exacto;
    /// - a 1.05: **0.34**, que a esta escala se lee como pegados;
    /// - en diagonal (1.41, que es la diagonal real de una casilla): 0.71.
    ///
    /// La diagonal es la que es y no se puede achicar sin sacar las diagonales
    /// del alcance, que era justo lo que había que conservar.
    ///
    /// Los enemigos a DISTANCIA no se tocan: el Vampiro ya tiene 5.5 y
    /// retrocede, así que la grilla no le cambia nada.</summary>
    public const float MeleeReachPerAxisOnRails = 1.05f;

    /// <summary>La distancia en línea recta equivalente al alcance de arriba
    /// (la diagonal de una casilla, con la misma holgura). No decide ningún
    /// ataque de enemigo: la usan el vigilante de atascos y los gizmos, que
    /// necesitan un radio y no una caja.
    ///
    /// Y es TAMBIÉN el alcance mínimo de la daga del jugador — ver
    /// `PlayerMeleeReachOnRails`, que explica por qué los dos números tienen
    /// que salir de la misma cuenta.</summary>
    public static float MeleeRadiusOnRails => MeleeReachPerAxisOnRails * 1.4142f;

    /// <summary>Cuanta imprecision tiene un enemigo al plantarse en la casilla
    /// que reservo. Es `GoblinAI.waypointReachedDistance`: el cuerpo frena en
    /// cuanto entra en esa tolerancia del punto, no exactamente encima.</summary>
    public const float SlotArrivalSlackOnRails = 0.15f;

    /// <summary>La caja con la que un enemigo cuerpo a cuerpo DECIDE SI PEGA
    /// sobre rieles. No es la misma que la de arriba, y la diferencia era un
    /// bug.
    ///
    /// ====================== POR QUE SON DOS CAJAS ======================
    ///
    /// `MeleeReachPerAxisOnRails` (1.05) es la caja de la CASILLA: lo que
    /// `GridCrowding.ClampToReach` usa para garantizar que el lugar reservado
    /// este en alcance. Y lo garantiza — el punto queda a 1.00 por eje.
    ///
    /// Pero el enemigo no llega EXACTAMENTE a ese punto: frena cuando entra en
    /// su tolerancia de llegada, o sea hasta 0.15 mas afuera. Con la caja de la
    /// casilla midiendo tambien el ataque, un enemigo que habia llegado bien a
    /// su lugar podia quedar a Chebyshev 1.15 contra una caja de 1.05: quieto,
    /// a un paso del jugador, sin pegar nunca.
    ///
    /// EN DIAGONAL PASABA SIEMPRE Y EN LAS RECTAS NUNCA, que es exactamente la
    /// asimetria que se reporto. En una casilla recta el eje transversal tiene
    /// toda la holgura del mundo y al longitudinal le sobra; en una diagonal
    /// los DOS ejes estan al limite a la vez, asi que cualquier holgura de
    /// llegada se sale de la caja por los dos lados.
    ///
    /// ====================== Y POR QUE 1.20 NO AFLOJA NADA ======================
    ///
    /// Lo que el 1.05 protegia sigue protegido: un objetivo a dos casillas esta
    /// a 2.00 y queda afuera, y una casilla mas media de aire son 1.50 y
    /// tambien. Lo unico que entra ahora es la propia imprecision de frenado
    /// del enemigo, que es justo lo que tenia que entrar.
    ///
    /// NO SE ARREGLO APRETANDO LA OTRA PUNTA, y las dos alternativas estan
    /// medidas en `Tools/sim_diagonales.py`:
    ///   - Meter la casilla mas adentro (subir `GridCrowding.ReachMargin` a
    ///     0.20) derrumba la separacion del amontonamiento de 0.36 a 0.15, por
    ///     debajo de medio cuerpo de goblin. En las casillas diagonales el
    ///     centro ya esta en la esquina de la caja, asi que apretar la caja se
    ///     come el corrimiento entero: seria cambiar este bug por el de los
    ///     cuerpos encimados.
    ///   - Apretar la tolerancia de llegada a 0.05 rompe a los enemigos
    ///     rapidos: a velocidad 7 el paso por cuadro es 0.117, mas grande que
    ///     la tolerancia, y el cuerpo orbita el punto sin asentarse nunca
    ///     (medido: 26 de 500 no llegaban).</summary>
    public static float MeleeAttackReachPerAxisOnRails =>
        MeleeReachPerAxisOnRails + SlotArrivalSlackOnRails;

    /// <summary>Alcance MÍNIMO de la daga del jugador en modo cuadrícula.
    ///
    /// LA REGLA ES "SI ME PUEDE PEGAR, LE PUEDO PEGAR", y no se cumplía. Las
    /// cuentas de por qué, que son el reporte entero:
    ///
    /// - Un enemigo puede atacar desde su caja de Chebyshev, así que **el punto
    ///   más lejano desde el que te pega es la ESQUINA de esa caja**: 1.05 en
    ///   los dos ejes, o sea **1.48 en línea recta y a 45° del eje**.
    /// - La daga del jugador tiene alcance **1.1** (el valor de la escena, no el
    ///   1.7 que dice el código) en un cono de **55°**, o sea ±27.5° desde donde
    ///   apunta el mouse.
    ///
    /// Resultado: un enemigo en diagonal estaba **fuera por las dos cosas a la
    /// vez** — más lejos de lo que la daga llega (1.48 contra ~1.42 contando el
    /// cuerpo del goblin) y fuera del cono (45° contra 27.5°). Por eso el
    /// reporte decía que en vertical parecía arreglado y en horizontal no: en
    /// cruz la distancia alcanza, y apenas el enemigo se corre a la diagonal
    /// deja de alcanzar.
    ///
    /// Sale de `MeleeRadiusOnRails` y no es un número suelto A PROPÓSITO: es
    /// exactamente el alcance del enemigo. Si alguien ajusta el de ellos, el del
    /// jugador lo sigue solo y la simetría no se puede romper por descuido.
    ///
    /// Es un MÍNIMO: las mejoras de "Alcance de Daga" siguen sumando encima, y
    /// en modo libre no cambia absolutamente nada.</summary>
    public static float PlayerMeleeReachOnRails => MeleeRadiusOnRails;

    /// <summary>Apertura MÍNIMA del cono de la daga en modo cuadrícula, en
    /// grados.
    ///
    /// Apuntando en cruz, la casilla diagonal está a 45°, así que para cubrir
    /// las ocho casillas vecinas hace falta ±45 — o sea 90 de apertura. Los 100
    /// son esos 90 más holgura, porque los cuerpos no están nunca exactamente en
    /// el centro de su casilla.
    ///
    /// Es un cono ancho y eso es intencional: en modo cuadrícula el jugador
    /// puede tener hasta ocho enemigos pegados (no hay ocupación exclusiva), así
    /// que una daga que solo contesta a uno por vez es la mitad de un arma. El
    /// juego ya habla este idioma: la mejora de la Daga Automática llega a 360°
    /// en su nivel 5.</summary>
    public const float PlayerMeleeAngleOnRails = 100f;


    // ------------------------------------------------- guardado de partidas
    //
    // Misma puerta chica que `GameDifficulty`: el estado es privado y lo único
    // que se abre es sacarlo y volverlo a poner entero (ver `SaveSlots`).

    public static void Import(MovementMode mode, bool chosen)
    {
        Current = mode;
        HasChosen = chosen;
    }

    public static void ResetAll()
    {
        Current = MovementMode.Libre;
        HasChosen = false;
    }

    public static string GetLabel(MovementMode mode)
    {
        return mode == MovementMode.Cuadricula ? "Cuadrícula" : "Libre";
    }
}
