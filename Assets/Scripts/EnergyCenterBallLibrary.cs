using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Qué Centros de Energía puede usar como bola un minijuego de librero, y se
/// van ACUMULANDO piso a piso.
///
/// LA REGLA PEDIDA: en el piso 1 hay uno solo —la Tierra— y los tres
/// minijuegos de ese piso usan ése. En los pisos siguientes se suman los
/// nuevos SIN perder los anteriores, así que un minijuego del piso 4 puede
/// salir con cualquiera de los cuatro. Por eso esto es una lista acumulativa y
/// no "el centro de este piso": la acumulación es la mecánica.
///
/// EL SPRITE NO SE DIBUJA ACÁ. La Tierra ya existe y es la que usa el Centro
/// de Energía de verdad (ver `EarthSpriteFactory`, que es de donde
/// `EnergyCenterEffects` saca su núcleo). Hacer una bola aparte habría sido
/// dibujar dos veces la misma cosa, y el día que alguien retoque el planeta la
/// bola del minijuego se quedaría con el viejo.
///
/// PARA SUMAR UN PISO NUEVO alcanza con una línea en `Floors`. Nada mas sabe
/// de este orden: ni la ventana, ni los minijuegos.
/// </summary>
public static class EnergyCenterBallLibrary
{
    /// <summary>Un Centro, con su nombre y de qué piso salió.</summary>
    public class Ball
    {
        public string Name;
        public int Floor;
        public System.Func<Sprite> Make;

        private Sprite cached;

        /// <summary>El sprite, dibujado la primera vez que alguien lo pide.
        /// Dibujar los cuatro planetas al arrancar para usar uno sería
        /// trabajo tirado.</summary>
        public Sprite Sprite => cached != null ? cached : (cached = Make());
    }

    /// <summary>Los Centros por piso. Hoy hay uno; los que vengan se agregan
    /// acá abajo con su número de piso.</summary>
    private static readonly List<Ball> Floors = new List<Ball>
    {
        new Ball
        {
            Name = "Tierra",
            Floor = 1,

            // Los mismos colores y el mismo tamaño que el núcleo del Centro de
            // Energía de verdad (ver `EnergyCenterEffects.GetFallbackCoreSprite`).
            Make = () => EarthSpriteFactory.Build(128,
                new Color(0.15f, 0.45f, 0.85f),
                new Color(0.3f, 0.58f, 0.22f)),
        },

        new Ball
        {
            Name = "Luna",
            Floor = 2,

            // El mismo tamanio que la Tierra; el dibujo es de
            // `MoonSpriteFactory`, que comparte toda su geometria.
            Make = () => MoonSpriteFactory.Alive(128),
        },
    };

    /// <summary>Todos los Centros disponibles hasta ese piso, el de abajo
    /// incluido. Es lo que hace que la colección se sienta acumulada.</summary>
    public static List<Ball> UpTo(int floor)
    {
        List<Ball> found = new List<Ball>();

        for (int i = 0; i < Floors.Count; i++)
        {
            if (Floors[i].Floor <= floor) found.Add(Floors[i]);
        }

        // Nunca vacío: si alguien pide un piso 0 —el techo del tutorial— se
        // devuelve igual el primero. Un minijuego sin bola no es un minijuego.
        if (found.Count == 0 && Floors.Count > 0) found.Add(Floors[0]);

        return found;
    }

    /// <summary>El piso en el que está la partida ahora mismo. Se deriva de lo
    /// que ya lleva la cuenta (`ChakraProgress.FurthestLevelCleared`) en vez de
    /// tener un contador propio que se pueda desincronizar.</summary>
    public static int CurrentFloor => ChakraProgress.FurthestLevelCleared + 1;

    /// <summary>La bola del piso actual. Con un solo Centro disponible
    /// devuelve siempre ése, que es justo lo que el nivel 1 necesita: los tres
    /// minijuegos con la misma Tierra.</summary>
    public static Ball ForCurrentFloor()
    {
        List<Ball> available = UpTo(CurrentFloor);
        return available.Count > 0 ? available[available.Count - 1] : null;
    }
}
