using UnityEngine;

/// <summary>
/// Si hay alguna ventana grande tapando la pantalla: el Menú (que es también
/// el resumen y el Game Over), la Tienda, la tienda del Centro o el panel de
/// trampas.
///
/// ====================== PARA QUÉ HACE FALTA SABERLO ======================
///
/// Porque hay cosas que se dibujan ENCIMA de esas ventanas sin querer. Hoy lo
/// pregunta el tablero de emergencia del espejo roto (`MirrorRepairHud`), que
/// vive en un Canvas propio con orden 5000 — por encima de TODO, que es
/// justamente lo que necesita para escaparle al desenfoque. Sin esta
/// pregunta, morir con el espejo roto dejaba la barrita de monedas flotando
/// arriba del menú de Game Over.
///
/// Es el mismo bug que ya tuvieron los botones colgados del mundo. Vuelve
/// cada vez que algo se pone deliberadamente al frente, y por eso la
/// respuesta vive en un solo lado.
///
/// ====================== Y POR QUÉ UNA LISTA Y NO SOLO EL GAME OVER ======================
///
/// El reporte fue sobre el Game Over, pero el problema no es del Game Over:
/// es de cualquier ventana que ocupe la pantalla. Arreglar nada más la que
/// se reportó dejaba el mismo botón encima de la Tienda, que se abre mucho
/// más seguido. Son las mismas cuatro que ya recorre `EscapeCloser` para
/// decidir qué cierra la tecla ESC.
///
/// ====================== LAS BÚSQUEDAS SE CACHEAN ======================
///
/// Esto lo pregunta cada botón en cada cuadro. Dos de los cuatro paneles no
/// tienen un estático al que preguntarle y hay que buscarlos en la escena,
/// así que la referencia se guarda y solo se vuelve a buscar cuando se
/// perdió — al cambiar de nivel, básicamente.
/// </summary>
public static class FullScreenPanels
{
    private static Shop shop;
    private static EnergyCenterShop centerShop;
    private static GameObject menuPanel;

    /// <summary>Si el Menú está abierto. Es también el resumen y el Game
    /// Over: los tres son el mismo panel.
    ///
    /// ====================== FALTABA, Y SE NOTABA EN OTRO LADO ======================
    ///
    /// El comentario de esta clase lo nombraba primero en la lista desde el
    /// día uno, pero `AnyOpen` nunca lo preguntaba: miraba las dos tiendas y
    /// el panel de trampas y nada más. El síntoma estaba lejos del error —
    /// `MenuScreenLayout` pregunta por `AnyOpen` para sacar el menú de
    /// adentro del cristal roto, así que esa mudanza solo ocurría si además
    /// había una tienda abierta, que es casi nunca.
    ///
    /// Va aparte de `AnyOpen` porque no todo el que esconde cosas bajo una
    /// ventana quiere esconderlas bajo las cuatro: el HUD y los objetivos se
    /// van con el Menú, no con la Tienda.</summary>
    public static bool MenuOpen
    {
        get
        {
            if (menuPanel == null) menuPanel = UiFind.InCanvas("MenuPanel");

            return menuPanel != null && menuPanel.activeInHierarchy;
        }
    }

    public static bool TrapOpen => TrapPanelUI.IsOpen
        || ElectrifyingTrapPanelUI.IsOpen || InsecticidePanelUI.IsOpen;

    public static bool AnyOpen
    {
        get
        {
            if (MenuOpen) return true;

            if (TrapOpen) return true;

            if (shop == null) shop = Object.FindObjectOfType<Shop>();
            if (shop != null && shop.AnyPanelOpen) return true;

            if (centerShop == null) centerShop = Object.FindObjectOfType<EnergyCenterShop>();
            if (centerShop != null && centerShop.IsOpen) return true;

            return false;
        }
    }

    /// <summary>Si hay una VENTANA DE CONTENIDO abierta encima del juego: el
    /// libro de habilidades, el archivo del librero, la mesa de dados o la
    /// ruleta de huevos.
    ///
    /// ====================== POR QUE ES OTRA LISTA Y NO `AnyOpen` ======================
    ///
    /// `AnyOpen` son las ventanas del SISTEMA —menú, tiendas, trampas— y lo
    /// pregunta quien se dibuja deliberadamente al frente para no quedar
    /// encima de ellas. Estas cuatro son otra cosa: son contenido que ocupa
    /// la pantalla mientras el juego sigue abajo, y lo que preguntan por
    /// ellas son las piezas del HUD que tienen que apartarse.
    ///
    /// ====================== Y POR QUE HACIA FALTA JUNTARLAS ======================
    ///
    /// Porque la lista estaba escrita tres veces, a mano, y las tres se
    /// habían separado:
    ///
    ///   - `AbilitiesHudIconStyler` preguntaba por libro + archivo + dados.
    ///   - `Minimap` preguntaba por libro + archivo.
    ///   - `QuickShopBar` preguntaba por libro + archivo.
    ///
    /// O sea que con los dados abiertos la tira de habilidades se apartaba
    /// pero el minimapa y la barra de tienda se quedaban en pantalla, que es
    /// exactamente lo que se reportó. Y la ruleta de huevos no estaba en
    /// NINGUNA de las tres.
    ///
    /// Con una sola lista, la quinta ventana que se agregue la heredan los
    /// tres sin que nadie se acuerde de nada.</summary>
    public static bool ContentWindowOpen
    {
        get
        {
            // Y LAS DOS PREGUNTAS DE APERTURA. No son "ventanas de
            // contenido" en el sentido literal, pero piden exactamente lo
            // mismo que ellas: que el HUD que decide solo —el minimapa, la
            // torre, la barra rápida, la hoja de objetivos, la tira de
            // habilidades, el walkie— se aparte. Entran acá en vez de
            // repetirse en cada uno por el motivo de siempre: la lista vive
            // en un solo lado. Ver `OpeningChoiceHud`.
            return AbilityBookWindow.IsOpen
                || BookshelfArchiveWindow.IsOpen
                || LuckyDicePanel.IsOpen
                || EggRouletteReward.IsOpen
                || EnergyCenterBankPanel.IsOpen
                || OpeningChoiceHud.Active;
        }
    }

    /// <summary>Se llama al armar un nivel nuevo: las referencias viejas
    /// apuntan a objetos destruidos y hay que volver a buscarlas.</summary>
    public static void Forget()
    {
        shop = null;
        centerShop = null;
        menuPanel = null;
        OpeningChoiceHud.Forget();
    }
}
