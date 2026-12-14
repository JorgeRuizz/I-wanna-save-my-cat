using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El contador de huevos que faltan. No existe hasta que el jugador rompe el
/// primero.
///
/// ====================== LO QUE NO DICE ES EL DISEÑO ======================
///
/// Se pidió que antes del primer huevo no haya "ningún contador, pista, texto
/// ni indicador que revele la existencia de este secreto", y eso se cumple de
/// la forma más literal posible: mientras no se rompa uno, este objeto NO SE
/// CREA. No está apagado ni transparente ni en cero — no está. Un contador
/// escondido es algo que alguien puede destapar sin querer; uno que no existe,
/// no.
///
/// Y DESPUÉS TAMPOCO DICE MUCHO. Un número y un huevito, nada más: sin
/// "Huevos secretos", sin "3 de 7", sin porcentaje y sin nombrar el premio.
/// Lo único que el jugador se lleva es cuántos le faltan, que es exactamente
/// lo que se pidió revelar.
///
/// EL ICONITO NO ES UN MENSAJE. Es el mismo sprite del huevo que acaba de
/// romper, a tamaño de interfaz: sin él, un número suelto en una esquina no
/// significa nada y el jugador no sabría de qué le están hablando. Con él, no
/// hace falta una sola palabra — que era el punto.
///
/// SE ACTUALIZA SOLO. Lee `EggHuntProgress` en vez de llevar su propia cuenta:
/// el número que muestra es el mismo que decide cuándo llega el premio, así
/// que no pueden discrepar.
/// </summary>
public class SecretEggCounter : MonoBehaviour
{
    private static SecretEggCounter current;

    private Text label;

    /// <summary>Lo llama un huevo al romperse. La primera vez lo crea; las
    /// siguientes solo le cambia el número.</summary>
    public static void Refresh()
    {
        if (!EggHuntProgress.CounterRevealed) return;

        if (current == null) Create();

        if (current != null) current.Write();
    }

    private static void Create()
    {
        GameObject canvasObj = GameObject.Find("Canvas");
        if (canvasObj == null) return;

        GameObject host = new GameObject("HuevosRestantes", typeof(RectTransform));
        host.transform.SetParent(canvasObj.transform, false);

        current = host.AddComponent<SecretEggCounter>();
        current.Build(host);
    }

    private void Build(GameObject host)
    {
        RectTransform rect = host.GetComponent<RectTransform>();

        // ABAJO A LA DERECHA: es la esquina más tranquila del HUD de este
        // juego — la vida va arriba a la izquierda, el minimapa abajo a la
        // izquierda y las habilidades abajo al centro. Un secreto no se anuncia
        // en el medio de la pantalla.
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        // La fila entera sube por encima del boton de daga cuando se juega
        // con la pantalla; el numero sale de un solo lado para que los tres
        // contadores suban LO MISMO (ver `MobileHudSpace`).
        rect.anchoredPosition = new Vector2(-14f, 14f + MobileHudSpace.ColumnLift);
        rect.sizeDelta = new Vector2(70f, 26f);

        GameObject iconObj = new GameObject("Huevo", typeof(RectTransform));
        iconObj.transform.SetParent(host.transform, false);

        RectTransform iconRect = iconObj.GetComponent<RectTransform>();
        iconRect.anchorMin = new Vector2(0f, 0.5f);
        iconRect.anchorMax = new Vector2(0f, 0.5f);
        iconRect.pivot = new Vector2(0f, 0.5f);
        iconRect.anchoredPosition = Vector2.zero;
        iconRect.sizeDelta = new Vector2(20f, 24f);

        Image icon = iconObj.AddComponent<Image>();
        icon.sprite = EggSpriteFactory.Get(0);
        icon.raycastTarget = false;
        icon.preserveAspect = true;

        GameObject labelObj = new GameObject("Numero", typeof(RectTransform));
        labelObj.transform.SetParent(host.transform, false);

        RectTransform labelRect = labelObj.GetComponent<RectTransform>();
        labelRect.anchorMin = new Vector2(0f, 0f);
        labelRect.anchorMax = new Vector2(1f, 1f);
        labelRect.offsetMin = new Vector2(24f, 0f);
        labelRect.offsetMax = Vector2.zero;

        label = labelObj.AddComponent<Text>();
        label.font = UiFont.Pixel;
        label.fontSize = 17;
        label.fontStyle = FontStyle.Bold;
        label.color = new Color(0.96f, 0.92f, 0.72f);
        label.alignment = TextAnchor.MiddleLeft;
        label.raycastTarget = false;

        // Por encima del mundo, como el resto de la interfaz armada por código
        // (ver `UiAboveWorld`): si no, en una zona oscura la penumbra lo tapa.
        UiAboveWorld.Ensure();
    }

    private void Write()
    {
        if (label == null) return;

        label.text = EggHuntProgress.Remaining.ToString();
    }
}
