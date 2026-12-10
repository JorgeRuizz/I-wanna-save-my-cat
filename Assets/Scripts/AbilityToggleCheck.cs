using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// El tilde verde que dice que una habilidad de interruptor está PRENDIDA.
///
/// ====================== ES EL TILDE DE LA TELE, NO UNA COPIA ======================
///
/// El de `TopHud.BuildCrtButton` — el botón que prende y apaga el efecto CRT,
/// unos renglones más abajo en esa misma barra. Ese comentario explica por qué
/// existe: un botón que se aprieta dos veces tiene que decir en cuál de los
/// dos estados está, o el jugador lo aprieta a ciegas.
///
/// Y es el MISMO, no uno parecido: `Mark` es la única función del proyecto
/// que arma ese tilde, y la llaman los dos. Antes había dos copias y ya se
/// habían separado — la de acá se medía sola leyendo `sizeDelta` de la fila,
/// que todavía no había pasado por el `HorizontalLayoutGroup`, así que salía
/// de un tamaño que no era el de ningún botón. Con una sola función no hay
/// de dónde separarse.
///
/// Las habilidades de interruptor tenían el mismo problema que la tele y
/// ninguna señal: la Sombra se prende con X y el Imán se puede apagar, y el
/// ícono se veía idéntico de las dos formas. Reusar el tilde de la tele hace
/// que el jugador ya sepa leerlo la primera vez, porque ya lo vio arriba.
///
/// ====================== SOLO LOS INTERRUPTORES ======================
///
/// El tilde dice "prendida", y eso solo significa algo en una habilidad que
/// tiene dos estados. Las de la tira derecha no los tienen: se invocan y
/// entran en enfriamiento, y lo que necesitan decir es "ya se puede otra
/// vez", que se cuenta con brillo y movimiento y no con una marca fija.
/// Ponerles el tilde era decirles "prendida" a cosas que nunca están
/// apagadas.
///
/// ====================== POR QUE UN COMPONENTE Y NO UNA LINEA EN CADA HABILIDAD ======================
///
/// Porque son tres (Sombra, Imán, Lazo) y van a ser más — el plan ya tiene
/// anotado el tipo "se enciende y se queda" como una familia (PLAN 10.8). Con
/// una copia por habilidad, la cuarta se vería distinta y nadie se daría
/// cuenta.
///
/// Cada habilidad dice UNA cosa: cómo saber si está prendida. El dibujo, el
/// tamaño y el lugar los pone esto.
/// </summary>
public class AbilityToggleCheck : MonoBehaviour
{
    /// <summary>El verde del tilde. Es el valor con el que arranca
    /// `TopHud.crtCheckColor`, y de acá lo saca.</summary>
    public static readonly Color Green = new Color(0.35f, 0.95f, 0.4f);

    /// <summary>Cuánto del botón ocupa el tilde. Es una marca sobre el ícono,
    /// no un segundo ícono al lado: más grande taparía el dibujo y el botón
    /// dejaría de leerse de un vistazo.</summary>
    public const float Share = 0.42f;

    /// <summary>El lado del botón cuando quien llama no lo sabe. No debería
    /// pasar: el tamaño se PIDE justamente porque medirlo era el error.</summary>
    private const float FallbackSide = 30f;

    private Func<bool> isOn;
    private Image check;

    /// <summary>Arma el tilde sobre el contenedor recibido. La única del proyecto que
    /// lo dibuja — ver el comentario de la clase.
    ///
    /// `side` es el lado del contenedor recibido, no el del tilde: el tilde
    /// sale de ahí. Puede ser el botón o, en la tira superior derecha, el
    /// rectángulo exacto del ícono para respetar su posición dentro de la fila.
    /// Se pide y no se mide porque medirlo depende de que el layout ya haya
    /// corrido, y no siempre corrió.</summary>
    public static Image Mark(Transform parent, float side, Color color)
    {
        if (parent == null) return null;

        GameObject obj = new GameObject("Check", typeof(RectTransform));
        obj.transform.SetParent(parent, false);

        // Abajo a la derecha, un píxel adentro.
        RectTransform rect = (RectTransform)obj.transform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-1f, 1f);
        rect.sizeDelta = new Vector2(side * Share, side * Share);

        Image art = obj.AddComponent<Image>();
        art.sprite = QuickShopIconFactory.Check(20, color);
        art.preserveAspect = true;
        art.raycastTarget = false;

        // Encima del ícono de la habilidad, no debajo.
        obj.transform.SetAsLastSibling();

        return art;
    }

    /// <summary>Le cuelga el tilde a un botón de interruptor. Idempotente: si
    /// ya lo tiene, solo actualiza de dónde lee el estado.
    ///
    /// SE LLAMA CADA CUADRO SIN MIEDO. Las habilidades buscan su fila en el
    /// `Update` hasta encontrarla (la tira se arma después que ellas), así
    /// que esto tiene que aguantar que lo llamen de más.</summary>
    public static void Attach(GameObject row, Func<bool> isOn, float side)
    {
        if (row == null || isOn == null) return;

        AbilityToggleCheck existing = row.GetComponent<AbilityToggleCheck>();
        if (existing != null)
        {
            existing.isOn = isOn;
            return;
        }

        AbilityToggleCheck mark = row.AddComponent<AbilityToggleCheck>();
        mark.isOn = isOn;
        mark.check = Mark(row.transform, side > 1f ? side : FallbackSide, Green);
    }

    /// <summary>Se mira por cuadro y no solo al apretar: el estado puede
    /// cambiar por otro lado — el atajo de teclado, la muerte del jugador, o
    /// el valor que venía guardado de la partida anterior. Es el mismo
    /// motivo que explica `TopHud.crtCheck`.</summary>
    private void Update()
    {
        if (check == null || isOn == null) return;

        bool on = isOn();
        if (check.enabled != on) check.enabled = on;
    }
}
