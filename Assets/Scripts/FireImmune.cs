using UnityEngine;

/// <summary>
/// Marca un cuerpo al que el fuego no le hace nada.
///
/// POR QUE HACE FALTA, Y POR QUE ES UN COMPONENTE VACIO. La Arania de Lava
/// deja telaranias ardiendo y pega quemando: sin esto se mata sola con su
/// propio fuego, y ni siquiera hace falta que se pare encima de su tela — a
/// `BurningEffect` le alcanza con que el jugador en llamas le pase cerca,
/// porque el fuego de este juego SE CONTAGIA entre cuerpos.
///
/// Es la misma leccion que la telarania (ver `WebField`): el que hace la
/// trampa no cae en ella. Lo que cambia es que la tela pregunta "quien la
/// puso?" —una tela ajena si la frena— y el fuego pregunta "a quien le toca?",
/// porque una criatura de lava no se quema con NINGUN fuego, sea suyo o no.
/// Dos preguntas distintas, dos mecanismos distintos, y cada uno dice cual es
/// la suya.
///
/// VACIO A PROPOSITO. No tiene estado ni comportamiento: existir ya es toda la
/// informacion. Lo pregunta `BurningEffect`, que es por donde pasa TODO el
/// fuego del juego —la flecha de fuego, las explosiones, las llamas del
/// asalto, el contagio— asi que basta con ponerlo una vez para quedar afuera
/// de los cuatro.
/// </summary>
[DisallowMultipleComponent]
public class FireImmune : MonoBehaviour
{
}
