using UnityEngine;

/// <summary>Bronce martillado y una pequeña gema violeta. La campana del
/// panel y las que salen disparadas al pulsarla comparten los 16×16 píxeles.</summary>
public static class BellSpriteFactory
{
    private static Sprite icon;
    public static Sprite Icon => icon != null ? icon : (icon = AbilityHudArt.Render("Campana", Art));

    private static readonly string[] Art =
    {
        "......oooo......",
        "......oako......",
        ".....oo66oo.....",
        "....oiaa997o....",
        "...oia999887o...",
        "...oia99a987o...",
        "...oaa9opo87o...",
        "...oaa9oPo87o...",
        "..oia99998876o..",
        "..o9988887766o..",
        ".oiaaaaa999877o.",
        "oia999999888776o",
        "o76666555555666o",
        ".oooooo77oooooo.",
        "......o98o......",
        ".......oo......."
    };
}
