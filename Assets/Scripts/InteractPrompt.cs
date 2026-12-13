using UnityEngine;

/// <summary>
/// El cartel de "podés hacer algo acá", convertido en un botón.
///
/// ====================== EL PEDIDO ======================
///
/// "Al tener proximidad (igual que ya funciona para aparecer textos de costo)
/// en vez de textos deberán aparecer botones que visualmente sin texto den a
/// entender que es un botón de acción especifico, y además hay que remplazar
/// esos textos también en la versión PC por botones estéticos con sprite
/// bonito dibujado por ti que represente la acción del botón."
///
/// ====================== UN SOLO BOTON, NO UNO POR COSA ======================
///
/// Y eso ya estaba decidido en el juego: `EnergyCenterShopButton` es UN botón
/// para todos los Centros, que se reposiciona sobre el más cercano en vez de
/// crear y destruir uno por Centro. Acá se hace lo mismo para todo lo demás —
/// el cofre, el estante, las puertas y los libros— porque el jugador nunca
/// está en rango de dos cosas a la vez con la intención de usar las dos: lo
/// que quiere es la que tiene más cerca.
///
/// ====================== POR QUE UN EMBUDO Y NO UN BOTON POR SCRIPT ======================
///
/// Siete scripts repetían la misma forma: `interactRange`, `interactKey`, un
/// `TextMesh` propio y un `prompt.text = cerca ? "..." : ""`. Darle un botón a
/// cada uno sería repetir la forma una octava vez, y encima con el riesgo de
/// que dos aparezcan juntos y se tapen.
///
/// Acá cada cosa OFRECE su acción mientras el jugador está en rango, y el
/// botón —uno— muestra la mejor oferta. La tecla E no se toca: sigue siendo
/// el camino de la computadora, y esto es el de la pantalla (y también el
/// bonito de la computadora, que es lo que se pidió).
///
/// ====================== LO QUE NO REEMPLAZA ======================
///
/// Los textos que EXPLICAN en vez de ofrecer: "Cubierto de nieve", "Se
/// necesita el Centro de energía", "Libros desbloqueados: 2/3". Un ícono sin
/// palabras no puede decir por qué algo no se puede todavía, así que esos
/// siguen escritos. Lo que se fue son los que decían qué apretar.
/// </summary>
public static class InteractPrompt
{
    /// <summary>Una acción ofrecida por algo que está en rango.</summary>
    public struct Pending
    {
        public Transform Owner;
        public Sprite Icon;
        public System.Action Run;

        /// <summary>Monedas que cuesta, o 0 si es gratis. Un precio es
        /// información que un dibujo no puede dar, así que el botón lo
        /// muestra como número al lado del ícono.</summary>
        public int Cost;

        /// <summary>Cuánto se corre del objeto, en pixeles de pantalla. Cada
        /// cosa sabe dónde tiene su barra de vida y sus otros adornos.</summary>
        public Vector2 ScreenOffset;

        public bool Valid => Owner != null && Icon != null && Run != null;
    }

    private static Pending best;
    private static float bestDistance;
    private static int bestFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        best = default(Pending);
        bestDistance = float.MaxValue;
        bestFrame = -1;
    }

    /// <summary>Ofrece una acción para este cuadro. Gana la más cercana.
    ///
    /// Se llama TODOS LOS CUADROS mientras el jugador esté en rango, igual que
    /// el `prompt.text` de antes: así nadie tiene que acordarse de retirar su
    /// oferta al alejarse, al morir, al abrirse un menú o al destruirse.</summary>
    public static void Offer(Transform owner, Sprite icon, float distance,
        System.Action run, int cost = 0, Vector2 screenOffset = default(Vector2))
    {
        if (owner == null || icon == null || run == null) return;

        // ====================== LAS MISMAS PUERTAS QUE LA TECLA ======================
        //
        // Con un panel modal encima no se toca el mundo, ni con la tecla ni
        // con el botón: escribiendo el nombre de una ranura, con el archivo
        // del estante abierto o con una tienda abierta. Los cuatro scripts
        // que ofrecen repetían estas tres guardas antes de leer la E; acá se
        // escriben una vez.
        if (SaveSlotPanel.IsNamingRun
            || BookshelfArchive.BlocksOtherInteractKeyActions
            || EnergyCenterShop.AnyOpen) return;

        // Un cuadro nuevo arranca sin ofertas: la de ayer no vale.
        if (bestFrame != Time.frameCount)
        {
            bestFrame = Time.frameCount;
            bestDistance = float.MaxValue;
            best = default(Pending);
        }

        if (distance >= bestDistance) return;

        bestDistance = distance;
        best = new Pending
        {
            Owner = owner,
            Icon = icon,
            Run = run,
            Cost = cost,
            ScreenOffset = screenOffset,
        };
    }

    /// <summary>La mejor oferta de este cuadro o del anterior, si hay.
    ///
    /// SE ACEPTA LA DEL CUADRO ANTERIOR a propósito: el botón se dibuja en
    /// `LateUpdate` y las ofertas llegan en `Update`, pero el orden entre
    /// componentes no está garantizado y un cuadro de más no se ve. Pedir solo
    /// la de este cuadro hacía que el botón parpadeara.</summary>
    public static bool TryTake(out Pending pending)
    {
        pending = best;

        if (!best.Valid || Time.frameCount - bestFrame > 1)
        {
            pending = default(Pending);
            return false;
        }

        return true;
    }
}
