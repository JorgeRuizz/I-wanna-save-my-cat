using UnityEngine;

/// <summary>
/// La inclinación de la composición hacia la derecha: cuánto se corre el mago
/// del centro de la pantalla, y cuánto lo acompaña el HUD.
///
/// ====================== EL PEDIDO ======================
///
/// "Hay que ajustar la perspectiva de la cam para que player no esté 100%
/// centrado (...) se puede apreciar cierta inclinación hacia la derecha de la
/// cam lo que hace que el hud de tienda de habilidades queda casi a la orilla
/// derecha pegado, mientras que a la izquierda sí tiene más margen, este mismo
/// recorrimiento debe aplicar en todo el hud."
///
/// La referencia la dio una captura: viewport de 480 px con el mago a 360, o
/// sea 60 px a la derecha del centro — 12,5% del ancho. De ahí sale `Fraction`
/// y de ahí sale todo lo demás.
///
/// ====================== POR QUE SON DOS NUMEROS Y NO UNO ======================
///
/// Porque la cámara y el HUD no miden en lo mismo, y confundirlos rompe uno de
/// los dos.
///
/// LA CAMARA es composición de MUNDO: lo que importa es qué fracción de lo que
/// se ve queda de cada lado del mago. Esa fracción tiene que ser la misma en
/// cualquier pantalla, así que se mide en porcentaje (ver `WorldLead`).
///
/// EL HUD NO SE ESCALA CON LA RESOLUCION. Su Canvas es `ConstantPixelSize` con
/// factor 1: un corazón mide los mismos píxeles en 800 que en 1920. Entonces
/// correrlo un porcentaje sería correrlo 100 px en una pantalla y 240 en otra —
/// y 240 px de margen izquierdo con la barra de vida clavada en el medio de la
/// pantalla no es "inclinado", es roto.
///
/// Por eso el HUD se corre una cantidad FIJA de píxeles, que es como está hecho
/// todo el resto del HUD. El tope solo baja en pantallas angostas, donde 96 px
/// ya serían más del 12,5% y el corrimiento se comería la pantalla.
///
/// ====================== LO QUE NO SE MUEVE ======================
///
/// Lo que ya está pegado al borde DERECHO: la hoja de objetivos (a 14 px del
/// borde) y el banco del Centro. No es un olvido — es que de ese lado no hay
/// margen que ceder: correrlas las saca de la pantalla. Lo que se inclina es
/// todo lo demás, que es de donde sale la sensación de la referencia.
/// </summary>
public static class HudLean
{
    /// <summary>Qué fracción del ANCHO de pantalla se corre el mago hacia la
    /// derecha del centro. Sale de medir la captura de referencia.</summary>
    public const float Fraction = 0.125f;

    /// <summary>Lo que se corre el HUD, en píxeles de pantalla. Ver arriba por
    /// qué es fijo y no un porcentaje.
    ///
    /// NOVENTA Y SEIS: es el 12,5% de 768, que es la pantalla más angosta donde
    /// este juego se ve cómodo. De ahí para arriba el HUD se corre siempre lo
    /// mismo y la cámara sigue inclinándose sola, que es la que de verdad tiene
    /// que escalar.</summary>
    public const float MaxHudPixels = 96f;

    /// <summary>El corrimiento del HUD para un ancho de pantalla dado.</summary>
    public static float HudPixels(float screenWidth)
    {
        return Mathf.Min(MaxHudPixels, Mathf.Max(0f, screenWidth) * Fraction);
    }

    /// <summary>El corrimiento del HUD, en píxeles de ESTA pantalla.</summary>
    public static float Pixels
    {
        get { return HudPixels(Screen.width); }
    }

    /// <summary>El corrimiento en unidades de un Canvas.
    ///
    /// HACE FALTA LA CONVERSION porque el juego tiene dos Canvas con escalas
    /// distintas: el del juego es `ConstantPixelSize` con factor 1 (sus
    /// unidades SON píxeles) y los de arriba —el pulso, los carteles— son
    /// `ScaleWithScreenSize`. Es el mismo problema que ya tenía
    /// `BannerStack.PulseDropPixels`, y se resuelve igual: el número viaja en
    /// píxeles y cada quien lo pasa a lo suyo.</summary>
    public static float InCanvas(Canvas canvas)
    {
        if (canvas == null) return Pixels;

        float scale = canvas.scaleFactor;

        return scale > 0.0001f ? Pixels / scale : Pixels;
    }

    /// <summary>Lo mismo, para quien tiene un objeto de UI y no su Canvas.</summary>
    public static float For(Component inCanvas)
    {
        if (inCanvas == null) return Pixels;

        return InCanvas(inCanvas.GetComponentInParent<Canvas>());
    }

    /// <summary>El corrimiento que de verdad le cabe a algo CENTRADO de ese
    /// ancho, sin que se salga por el borde derecho.
    ///
    /// ====================== EL PEDIDO LO PIDE EXPLICITO ======================
    ///
    /// "Asegurándote bien según las medidas que no choquen por el
    /// recorrimiento que vas a hacer".
    ///
    /// Y hace falta de verdad en un sitio concreto: la tira de habilidades
    /// mide lo que suman los botones desbloqueados, así que con la partida
    /// avanzada llega a ocupar casi toda la pantalla. Correrla 96 px a ciegas
    /// la sacaría por la derecha justo en las partidas donde más botones hay —
    /// o sea justo en las que el jugador los está usando.
    ///
    /// Devuelve lo que entre: los 96 si sobran, menos si no, y cero si el
    /// elemento ya ocupa todo el ancho. Encogerse de a poco es lo correcto
    /// acá: la inclinación es estética y caber no lo es.</summary>
    public static float CenteredFit(float canvasWidth, float elementWidth, float margin)
    {
        float room = canvasWidth * 0.5f - margin - elementWidth * 0.5f;

        return Mathf.Clamp(Pixels, 0f, Mathf.Max(0f, room));
    }

    /// <summary>Cuánto se corre la cámara hacia la IZQUIERDA del mago, en
    /// unidades de mundo, para que el mago quede a la derecha del centro.
    ///
    /// `halfWidth` es la mitad de lo que la cámara ve a lo ancho. El mago queda
    /// a `Fraction` del ancho completo del centro, que es `Fraction * 2` de la
    /// mitad — de ahí el dos.</summary>
    public static float WorldLead(float halfWidth)
    {
        return halfWidth * Fraction * 2f;
    }
}
