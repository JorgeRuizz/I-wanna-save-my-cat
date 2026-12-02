using UnityEngine;

/// <summary>El rojo de los ojos de los enemigos, UNA SOLA VEZ.
///
/// ====================== POR QUE EXISTE ESTE ARCHIVO ======================
///
/// Los ojos que miran desde los agujeros por donde salen los enemigos
/// (`LadderSpawnMarker`) y los ojos del enemigo que sale del agujero son la
/// misma criatura contada dos veces. Cuando cada presentacion elegia su rojo
/// por su cuenta el tono no coincidia: el agujero tiraba a naranja, la Cobra
/// y el Vampiro a rojo sangre, y los goblins de las hojas importadas tenian
/// un cuarto rojo propio. Mirados juntos parecian bichos distintos.
///
/// Ahora hay un solo color y todos lo leen de aca. El valor es el del
/// agujero, que era el que ya estaba bien y el que el jugador ve primero.
///
/// ====================== QUIENES LO USAN ======================
///
/// TODOS los enemigos. Los ocho que se dibujan por codigo —la lista esta en
/// `ProceduralEnemyKind`: Serpiente, Rata, Vampiro, Tortuga, Aranya, Slime,
/// Esqueleto y Escarabajo— mas los ojos del agujero. Los goblins usan hojas
/// importadas y lo tienen pintado encima (ver mas abajo).
///
/// Un enemigo que cambia de bando NO deja de usarlo: la Aranya curada y el
/// Escarabajo convertido siguen con su dibujo de enemigo, y de que estan de
/// tu lado avisa el COLOR DE LA BARRA DE VIDA
/// (`GoblinAI.ApplyAllyHealthBarColor`), que es como el juego ya lo decia
/// antes de que este archivo existiera.
///
/// ====================== LO QUE **NO** ENTRA ACA ======================
///
/// Los que son tuyos de nacimiento, que no son enemigos convertidos sino
/// compañeros:
///
///   - El Gato (`CatSpriteFactory`), verde: el verde es como se distingue de
///     un golpe quien esta de tu lado.
///   - La Cobra (`CobraSpriteFactory`), que la dibuja `CobraCompanion`: es la
///     serpiente que encantaste con musica. Tiene un rojo propio, tirando a
///     sangre, porque sigue siendo una serpiente — pero no el de los
///     enemigos, que es justo lo que no tiene que decir.
///   - El platillo del compañero (`UfoSpriteFactory`) y la Coneja
///     (`RabbitSpriteFactory`).
///
/// Si dudas si un bicho nuevo es "de los rojos", mira si esta en
/// `ProceduralEnemyKind` o si sale de un agujero.
///
/// ====================== LAS HOJAS IMPORTADAS ======================
///
/// Los tres goblins no se dibujan por codigo: usan las hojas de
/// `Assets/3 Dungeon Enemies/2|3|4/`. Sus ojos estan pintados en el PNG con
/// este mismo color, y quien los pinto es `Tools/pintar_ojos_goblin.py`, que
/// se puede volver a correr si el color cambia. Si tocas la constante de aca,
/// corre ese script para que las hojas la sigan.</summary>
public static class EnemyEyeColor
{
    /// <summary>El rojo de los ojos: SANGRE, no naranja.
    ///
    /// Empezo siendo el (1, 0.45, 0.2) que el agujero ya usaba, y en pantalla
    /// se leia casi anaranjado: no daba el feeling de algo que viene a
    /// matarte. Ahora es oscuro y saturado, bien rojo.
    ///
    /// ====================== POR QUE ESTOS DECIMALES FEOS ======================
    ///
    /// Porque el que manda es el BYTE. Los ojos de los goblins estan pintados
    /// pixel por pixel en las hojas importadas, y Unity convierte `Color` a
    /// bytes TRUNCANDO, no redondeando. Estos tres numeros son los que caen
    /// exactamente en (166, 26, 23), que es lo que esta pintado: asi el ojo
    /// dibujado por codigo y el ojo pintado en la hoja son el mismo color y
    /// no uno que se le parece.
    ///
    /// ====================== Y POR QUE NO MAS OSCURO ======================
    ///
    /// Porque el ojo tiene que VERSE sobre el cuerpo de cada bicho, y los
    /// ocho tienen cuerpos distintos. Mas oscuro desaparece en la cuenca del
    /// Esqueleto y sobre la placa del Escarabajo; mas claro desaparece sobre
    /// el caparazon rojo de la Aranya. Este es el que deja mejor parado al
    /// peor caso — lo mide `Tools/sim_ojos_rojos.py`, que falla si alguno
    /// baja del piso.
    ///
    /// De paso arreglo al Slime, que con el naranja estaba en 1.26:1 contra
    /// su propio cuerpo verde y ahora esta en 3.8:1.</summary>
    public static readonly Color Red = new Color(0.651f, 0.102f, 0.0902f);

    /// <summary>El mismo color en bytes, que es como quedo pintado en las
    /// hojas de los goblins. Esta escrito para que el simulador pueda
    /// comparar las dos cosas y avisar si alguna vez se separan.</summary>
    public static readonly Color32 Red32 = new Color32(166, 26, 23, 255);

    /// <summary>Los ojos de un enemigo CONVERTIDO, que ya pelea de tu lado.
    ///
    /// El rojo significa "esto viene por vos"; un bicho que acaba de cambiar
    /// de bando no es eso, y dejarselo le hace decir al dibujo lo contrario
    /// de lo que pasa. Se le apagan: es el mismo oscuro con el que las hojas
    /// de los goblins ya dibujaban sus ojos antes de todo esto, asi que un
    /// goblin convertido vuelve exactamente al dibujo original.
    ///
    /// El cambio lo hace `AllyEyeRecolor`, que es quien sabe como cambiarle
    /// los ojos a UN bicho sin tocar a los demas de su especie.</summary>
    public static readonly Color32 Tamed32 = new Color32(24, 20, 37, 255);
}
