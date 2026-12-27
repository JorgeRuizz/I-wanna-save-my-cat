using UnityEngine;

/// <summary>Medallón de la Sombra compartido por el interruptor y el inventario.
/// Cada mitad lleva un fragmento de la otra, incluso con el tinte de apagado.</summary>
public static class YinYangSpriteFactory
{
    private static Sprite icon;
    public static Sprite Icon => icon != null ? icon : (icon = AbilityHudArt.Render("Sombra", Medallion));

    // Dibujado al tamaño del interruptor de 30 px (su glifo ocupa 20).
    private static readonly string[] Medallion =
    {
        ".......oooooo.......",
        ".....oo9aa997oo.....",
        "...ooaaoooooo77oo...",
        "..oo9ooPpqqppoo7oo..",
        "..o9owopPssPPppo7o..",
        ".oao4wpPs44sPPPoo7o.",
        ".o9o4wpso44ssPPpo6o.",
        "o9ow4wPssossssPPpo7o",
        "oaow4wwPsssssssPpo7o",
        "o9ow4wwwPPsssssPpo6o",
        "o7o44wwwww44sssPpo6o",
        "o7o34wwwww44jssPpo7o",
        "o7o344wwwPP44jsPpo9o",
        ".o6o34wwwoP44jPpoao.",
        ".o6oo344ww443jPo69o.",
        "..o6o33444433po67o..",
        "..oo7oo33333jo69oo..",
        "...oo67oooooo67oo...",
        ".....oo677776oo.....",
        ".......oooooo.......",
    };
}
