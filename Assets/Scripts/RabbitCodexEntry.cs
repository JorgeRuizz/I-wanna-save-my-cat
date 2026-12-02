using UnityEngine;
using UnityEngine.UI;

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
/// "Una lista ordenable con clics", y la forma más corta de eso con tres
/// elementos es: clic en un renglón, sube un lugar. No hace falta arrastrar
/// —que es más difícil de usar y mucho más de implementar— ni dos botones por
/// fila: con tres elementos, tocar el que quieres arriba hasta que esté
/// arriba son dos clics como máximo.
/// </summary>
public static class RabbitCodexEntry
{
    public const string Id = "mec.coneja";

    /// <summary>El color de la carta. El rosa del lazo de la coneja, el mismo
    /// que ya usa su dibujo (`RabbitSpriteFactory`): la carta tiene que
    /// leerse como ELLA antes de que se lea el nombre.</summary>
    private static readonly Color Pink = new Color(0.95f, 0.62f, 0.74f);

    /// <summary>La entrada, lista para registrar en `CatCodex`.</summary>
    public static CatCodex.Entry Build()
    {
        return new CatCodex.Entry
        {
            Id = Id,
            Category = CatCodex.Category.Mecanicas,
            Title = "La coneja",

            // Se conoce en cuanto el jugador la tiene de compañera. Es la
            // misma pregunta que decide si la coneja aparece en el piso (ver
            // `EasterRabbit.SpawnForFloor`), así que la página existe
            // exactamente cuando hay coneja a la que hacerle clic.
            IsKnown = () => PlayerProgress.RabbitGuideUnlocked,

            Body = new[]
            {
                "No pelea, no carga nada y no te obedece. Lo único que hace es "
                + "saber dónde están las cosas antes que tú.",

                "Va un paso adelante y mira hacia lo que vale la pena. Si la "
                + "ves doblar, dobla.",
            },

            ExtraContent = Draw,
        };
    }

    private static void Draw(Transform page)
    {
        DrawCard(page);

        CatCodexWindow.Line(page, "Lo que busca, en orden", 12,
            FontStyle.Bold, AbilityBookWindow.Heading);

        CatCodexWindow.Line(page,
            "Toca un renglón para subirlo. Lo de arriba es lo que mira "
            + "primero.", 11, FontStyle.Italic, AbilityBookWindow.InkSoft);

        for (int i = 0; i < RabbitHelpOrder.Count; i++)
        {
            int index = i;
            RabbitHelpKind kind = RabbitHelpOrder.At(i);

            string label = string.Format("{0}.  {1}", i + 1,
                RabbitHelpOrder.NameOf(kind));

            // El primero no tiene a dónde subir, así que no es un botón: un
            // renglón que se puede tocar y no hace nada enseña que la lista
            // no responde.
            if (index == 0)
            {
                CatCodexWindow.Line(page, label, 12, FontStyle.Bold,
                    CatCodexWindow.GoldOnPage);
                continue;
            }

            CatCodexWindow.TextButton(page, label, 12, FontStyle.Normal,
                AbilityBookWindow.Ink,
                () =>
                {
                    RabbitHelpOrder.MoveUp(index);
                    CatCodexWindow.RefreshCurrent();
                });
        }
    }

    private static void DrawCard(Transform page)
    {
        // ====================== LA CARTA NO LA MANEJA EL LAYOUT ======================
        //
        // La página es un `VerticalLayoutGroup` con `childControlWidth` y
        // `childForceExpandWidth`: cualquier hijo directo sale estirado al
        // ancho de la página y con el alto que diga su `LayoutElement`. Una
        // carta estirada deja de ser una carta.
        //
        // Así que va adentro de una FILA. La fila sí la maneja el layout —se
        // estira a lo ancho y pide el alto de la carta— y la carta vive
        // adentro de la fila, que no tiene layout, así que conserva sus
        // medidas.
        GameObject row = new GameObject("FilaDeLaCarta", typeof(RectTransform));
        row.transform.SetParent(page, false);

        LayoutElement size = row.AddComponent<LayoutElement>();
        size.minHeight = AbilityCardFactory.CardHeight;
        size.preferredHeight = AbilityCardFactory.CardHeight;

        AbilityCardFactory.Card card = AbilityCardFactory.Build(row.transform);
        if (card == null || card.Root == null) return;

        card.Root.anchorMin = new Vector2(0.5f, 0.5f);
        card.Root.anchorMax = new Vector2(0.5f, 0.5f);
        card.Root.pivot = new Vector2(0.5f, 0.5f);
        card.Root.anchoredPosition = Vector2.zero;
        card.Root.sizeDelta = new Vector2(AbilityCardFactory.CardWidth,
            AbilityCardFactory.CardHeight);

        // `FillPlain` y no `Fill`: `Fill` toma una `SpecialAbilityType` y la
        // coneja no es una habilidad. Esta sobrecarga existe justamente para
        // los premios que traen su propio nombre y su propio color.
        AbilityCardFactory.FillPlain(card, "COMPAÑERA", "La coneja",
            "Sabe dónde están las cosas. No te lo dice: va.",
            RabbitSpriteFactory.Idle, Pink);
    }
}
