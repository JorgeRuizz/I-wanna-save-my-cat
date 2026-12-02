using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// La tipografía del juego: Pixelify Sans Regular.
///
/// ================== POR QUÉ SE CAMBIÓ LA FUENTE ==================
///
/// La anterior (`4 GUI/TinyFontCraftpixPixel.otf`) tiene 102 glifos y NO
/// INCLUYE NINGUNA VOCAL ACENTUADA, ni la eñe, ni la diéresis, ni los signos
/// de apertura. Medido contra los 26 caracteres que este juego usa de verdad:
/// le faltan 18.
///
///     á é í ó ú   Á É Í Ó Ú   ñ Ñ   ü Ü   ¿   « »   ·
///
/// O sea que cada "¿sí?", cada "cañón", cada "está" y cada separador "·" del
/// HUD se estaba dibujando con el cuadrito de glifo faltante. No era un
/// problema de legibilidad: era texto que directamente no se podía leer.
/// Pixelify Sans tiene los 26.
///
/// =============== POR QUÉ SE VEÍA GRUESA, QUE ERA LO OTRO ===============
///
/// La fuente vieja se importaba con `fontRenderingMode: 0`, que es SMOOTH:
/// Unity le aplica suavizado. A una tipografía de píxeles, cuyos trazos miden
/// un píxel de ancho por diseño, el suavizado le reparte cada trazo entre dos
/// o tres píxeles con grises en los bordes — y eso es exactamente lo que se ve
/// como "más gruesa y más borrosa" cuando el tamaño es chico.
///
/// La nueva se importa con `fontRenderingMode: 2` (HintedRaster): sin
/// suavizado, píxeles duros. Es la diferencia entre un trazo de un píxel negro
/// y uno de tres píxeles grises. Ver `Assets/Resources/PixelifySans-Regular.ttf.meta`.
///
/// Y POR ESO NO HIZO FALTA TOCAR NINGÚN `FontStyle.Bold`. Lo que hacía que los
/// textos "parecieran bold" no era el estilo —los 108 textos de la escena están
/// todos en Normal— sino el suavizado engordando los trazos. Quitado eso, la
/// Regular se ve como una Regular.
///
/// ================== POR QUÉ ESTÁ EN `Resources` ==================
///
/// Un panel construido en runtime no puede arrastrar nada desde el Inspector,
/// así que la única forma de que el código consiga una fuente es
/// `Resources.Load` — y eso solo funciona desde una carpeta `Resources`. El
/// archivo que subiste sigue intacto en `Assets/fonts/Pixelify_Sans/`; lo que
/// hay en `Resources` es una copia del estático Regular.
///
/// SE USA EL ESTÁTICO Y NO LA VARIABLE. El paquete trae
/// `PixelifySans-VariableFont_wght.ttf`, y Unity (en el flujo de UI clásico de
/// este proyecto) no sabe instanciar un eje de peso: cargaría la variable en su
/// peso por defecto, sin forma de pedirle el 400. La carpeta `static/` ya trae
/// el Regular como archivo propio, así que la solución compatible más simple
/// era usar ése y no pelearse con el eje.
///
/// SI NO ESTÁ, NO SE ROMPE NADA. Si la carga falla —porque Unity todavía no
/// importó el archivo— se vuelve al truco de antes: tomarle la fuente prestada
/// a un texto de la escena. Y si tampoco hay, Arial. Nunca devuelve null: un
/// `Text` sin fuente no dibuja nada, y un menú invisible es peor que uno feo.
/// </summary>
public static class UiFont
{
    /// <summary>El nombre dentro de `Resources`, sin extensión.</summary>
    private const string ResourceName = "PixelifySans-Regular";

    private static Font cached;

    public static Font Pixel => cached != null ? cached : (cached = Find());

    private static Font Find()
    {
        Font pixelify = Resources.Load<Font>(ResourceName);
        if (pixelify != null) return pixelify;

        return BorrowFromScene();
    }

    /// <summary>El método viejo, ahora solo como red de seguridad: buscar un
    /// texto de la escena que no esté en Arial y quedarse con su fuente.</summary>
    private static Font BorrowFromScene()
    {
        Font fallback = Resources.GetBuiltinResource<Font>("Arial.ttf");

        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return fallback;

        // Incluye los inactivos: los paneles del menú arrancan apagados, y son
        // justamente los que tienen una fuente puesta.
        foreach (Text text in canvasObj.GetComponentsInChildren<Text>(true))
        {
            if (text == null || text.font == null) continue;
            if (text.font == fallback) continue;

            return text.font;
        }

        return fallback;
    }
}
