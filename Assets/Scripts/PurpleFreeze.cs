using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Lo que se apaga mientras al mago lo tiene agarrado el fuego morado del
/// Esqueleto.
///
/// ====================== EL PEDIDO ======================
///
/// "(...) además esto último que también a player sin poder atacar con
/// flechas ni daga ni usar el hud de cambio de flechas o el de habilidades ni
/// el de la tienda que sale durante gameplay sin pausa; debe añadir algún
/// efecto de partículas moradas o alguna alusión que no se pueden usar dichos
/// controles del hud porque player está inmovilizado."
///
/// ====================== CAMBIA UNA REGLA ANTERIOR ======================
///
/// Hasta ahora el atrapamiento le sacaba las piernas y nada más: el pedido
/// L2-22 decía textualmente "pero sigue apuntando y disparando, que es lo
/// único que le queda". Esta regla la reemplaza — ahora no le queda nada, y
/// de eso se trata estar inmovilizado.
///
/// Las flechas y la daga se caen solas al pasar el candado de movimiento a
/// candado entero: `PlayerAttack` y `PlayerMelee` ya preguntan por
/// `PlayerInputLock`. Lo que no preguntaba nadie es el HUD, que son botones
/// de interfaz y no teclas — y de eso se encarga esto.
///
/// ====================== Y SE TIENE QUE VER ======================
///
/// Un botón que no responde y se ve igual que siempre se lee como un juego
/// roto. Apagado y teñido de morado se lee como "ahora no", y el morado dice
/// por qué: es el color del fuego que lo tiene agarrado.
/// </summary>
public static class PurpleFreeze
{
    /// <summary>El morado del Esqueleto, apagado. Multiplica al color que
    /// cada botón ya tenía, así que no borra el dibujo: lo apaga.</summary>
    private static readonly Color Frozen = new Color(0.62f, 0.38f, 0.78f, 0.75f);

    /// <summary>True mientras el fuego morado lo tenga agarrado.</summary>
    public static bool On
    {
        get { return PurpleFireTrap.Holding; }
    }

    /// <summary>Apaga o enciende un trozo de HUD entero.
    ///
    /// SE LLAMA POR CUADRO Y ES BARATO CUANDO NO PASA NADA: con el mago
    /// suelto y el HUD ya encendido, la comparación de color corta antes de
    /// tocar nada.
    ///
    /// SE TIÑE EL `CanvasGroup` Y NO CADA IMAGEN, por dos motivos: así el
    /// color propio de cada ícono se conserva —lo que se pierde es el brillo,
    /// no el dibujo— y así también deja de recibir clics, que es la mitad del
    /// pedido. Un botón teñido que igual se puede apretar sería peor que no
    /// teñir nada.</summary>
    public static void Apply(GameObject hudRoot)
    {
        if (hudRoot == null) return;

        CanvasGroup group = hudRoot.GetComponent<CanvasGroup>();
        if (group == null) group = hudRoot.AddComponent<CanvasGroup>();

        bool frozen = On;

        float wanted = frozen ? 0.55f : 1f;
        if (!Mathf.Approximately(group.alpha, wanted)) group.alpha = wanted;
        if (group.interactable == frozen) group.interactable = !frozen;
        if (group.blocksRaycasts == frozen) group.blocksRaycasts = !frozen;
    }

    /// <summary>El tinte morado, para quien dibuje su propio fondo.</summary>
    public static Color Tint(Color original)
    {
        return On
            ? new Color(original.r * Frozen.r, original.g * Frozen.g,
                original.b * Frozen.b, original.a * Frozen.a)
            : original;
    }
}
