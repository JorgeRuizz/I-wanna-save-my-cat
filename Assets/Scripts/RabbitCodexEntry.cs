using UnityEngine;
using static CatManualText;

/// <summary>
/// La página de la coneja en el libro del Gato: su carta, su explicación, y la
/// lista de prioridades que el jugador reordena.
///
/// ====================== EL PEDIDO ======================
///
/// "Agregar un acceso al libro de ayuda del gato con la página de explicación
/// de la coneja: una card dibujada de la coneja como si fuera una
/// habilidad con título, sprite y pequeño texto poético, y afuera del card
/// todo ya detallado. El player podrá seleccionar el orden del tipo de ayuda
/// que quiere recibir, que por defecto debe estar en perseguir los huevos de
/// pascua, con fallback como una lista ordenable con clics."
///
/// ====================== POR QUE VIVE EN SU PROPIO ARCHIVO ======================
///
/// Porque es contenido, no interfaz. `CatCodexWindow` sabe dibujar páginas y
/// no tiene por qué saber de conejas; `CatCodex` guarda entradas de texto y no
/// tiene por qué saber de cartas ni de botones. Lo que las une es el hueco
/// `Entry.ExtraContent`, y esto es lo que se mete ahí.
///
/// ====================== LA LISTA SE ORDENA CON UN CLIC POR RENGLON ======================
///
/// "Una lista ordenable con clics", y la forma más corta de eso es: clic en
/// un renglón, sube un lugar. No hace falta arrastrar —que es más difícil de
/// usar y mucho más de implementar— ni dos botones por fila: con cuatro
/// elementos, tocar el que quieres arriba funciona en tres clics como máximo.
/// </summary>
public static class RabbitCodexEntry
{
    public const string Id = "mec.coneja";

    /// <summary>El color de la carta. El rosa del lazo de la coneja, el mismo
    /// que ya usa su dibujo (`RabbitSpriteFactory`): la carta tiene que
    /// leerse como ELLA antes de que se lea el nombre.</summary>

    /// <summary>La entrada, lista para registrar en `CatCodex`.</summary>
    public static CatCodex.Entry Build()
    {
        return new CatCodex.Entry
        {
            Id = Id,
            Category = CatCodex.Category.Mecanicas,
            Title = L("La coneja", "The rabbit"),

            // Se conoce en cuanto el jugador la tiene de compañera. Es la
            // misma pregunta que decide si la coneja aparece en el piso (ver
            // `EasterRabbit.SpawnForFloor`), así que la página existe
            // exactamente cuando hay coneja a la que hacerle clic.
            IsKnown = () => PlayerProgress.RabbitGuideUnlocked,

            ExtraContent = Draw,
        };
    }

    private static void Draw(Transform page)
    {
        CatCodexWindow.IllustratedRow(page, RabbitSpriteFactory.Idle,
            L("La coneja", "The rabbit"), L("Sabe dónde está. Síguela.", "She knows the way. Follow her."), null, true);
        CatCodexWindow.Line(page, L("La coneja busca lo primero de la lista. Si no lo encuentra, pasa a lo siguiente.",
            "She searches for the first item on the list. If she cannot find it, she tries the next one."),
            14, FontStyle.Normal, AbilityBookWindow.Ink);
        if (MirrorShatterEffect.Active)
            CatCodexWindow.Line(page, L("Mientras el espejo siga roto, primero te guiará a las monedas.",
                "While the mirror is broken, she leads you to coins first."), 13, FontStyle.Bold, AbilityBookWindow.Heading);
        CatCodexWindow.Rule(page);
        CatCodexWindow.Line(page, L("Toca una fila para subirla un lugar.", "Tap a row to move it up one place."),
            13, FontStyle.Bold, AbilityBookWindow.Heading);
        for (int i = 0; i < RabbitHelpOrder.Count; i++)
        {
            int index = i;
            RabbitHelpKind kind = RabbitHelpOrder.At(i);
            Sprite sprite;
            string english;
            switch (kind)
            {
                case RabbitHelpKind.Huevos:
                    sprite = EggSpriteFactory.Get(0); english = "Easter eggs"; break;
                case RabbitHelpKind.Candelabros:
                    sprite = BalanceRelics.Candle(false, false); english = "Unlit candelabras"; break;
                case RabbitHelpKind.GatitosYCofres:
                    sprite = ArcaneChestSpriteFactory.Frames[0]; english = "Kittens and chests"; break;
                default:
                    sprite = CatManualArt.Crate; english = "Loot crates"; break;
            }
            string label = (i + 1) + ".  " + L(RabbitHelpOrder.NameOf(kind), english);
            if (i == 0)
            {
                CatCodexWindow.IllustratedRow(page, sprite, label, null, null, true);
                continue;
            }
            CatCodexWindow.IllustratedRow(page, sprite, label, null,
                () =>
                {
                    RabbitHelpOrder.MoveUp(index);
                    CatCodexWindow.RefreshCurrent();
                }, moveUp: true);
        }
    }
}
