using UnityEngine;

/// <summary>Coste de la reparación y gemas de progreso de cada fragmento.
/// Comparten la paleta del HUD. El cristal conserva su grieta y la moneda
/// superpuesta para distinguir el coste pendiente del saldo disponible.</summary>
public static class MirrorRepairIconFactory
{
    private static Sprite cached;
    private static Sprite paid;
    private static Sprite due;

    public static Sprite Build()
    {
        if (cached != null) return cached;
        cached = AbilityHudArt.Render("RepairGlass", new[]
        {
            ".......ooooo....",
            ".....oo7a9a7oo..",
            "....o7a3w4j397o.",
            "....oa4wj1jbb9o.",
            "....o94n1jbbB7o.",
            "....o7j1jbbBn7o.",
            "....o7bB1B1n47o.",
            "....o6bB11j4b7o.",
            "..ooooo441jbB7o.",
            ".oyaa98o4j1BB7o.",
            "oaw99898ojb1B6o.",
            "oy98589yoB1B26o.",
            "oy958998o9977o..",
            ".o89898oooooo...",
            "..ooooo.........",
            "................"
        });
        return cached;
    }

    internal static Sprite Pip(bool lit)
    {
        if (lit)
            return paid ?? (paid = AbilityHudArt.Render("RepairPaid", new[]
            {
                "...o...", "..owo..", ".owaao.", "owaa99o", ".oy98o.", "..o8o..", "...o..."
            }));
        return due ?? (due = AbilityHudArt.Render("RepairDue", new[]
        {
            "...o...", "..o4o..", ".o3L3o.", "o3LNL2o", ".o2L2o.", "..oLo..", "...o..."
        }));
    }
}
