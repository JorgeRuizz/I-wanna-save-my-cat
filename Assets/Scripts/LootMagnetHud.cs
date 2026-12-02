using UnityEngine;

/// <summary>
/// Apaga la fila del Imán de Loot en la tira de la DERECHA.
///
/// ====================== DE PRENDERLA A APAGARLA ======================
///
/// Antes hacía lo contrario: mostraba esa fila cuando el Imán estaba
/// desbloqueado. Era el único icono que el Imán tenía, y estaba en el grupo
/// equivocado.
///
/// Esa tira es de un solo tipo de habilidad: las que se invocan y entran en
/// enfriamiento. Lo que cada fila tiene que decir ahí es "ya se puede otra
/// vez", y eso lo cuentan el brillo y el latido de
/// `AbilitiesHudIconStyler.AddClickGlow`. El Imán no es de esas: se prende y
/// se queda, y lo que necesita decir es en cuál de los dos estados está.
///
/// Así que se mudó a `SwitchableAbilities` — arriba a la izquierda, con la
/// Sombra y el Lazo, donde el tilde verde significa algo y donde además se
/// lo puede apagar con el mouse y no solo con la tecla.
///
/// Esta fila sigue existiendo en la escena, y por eso hace falta esto: si
/// nadie la apaga, el Imán queda con dos iconos en dos grupos distintos —
/// que es exactamente lo que se acaba de sacar del Lazo.
/// </summary>
public class LootMagnetHud : MonoBehaviour
{
    [SerializeField] private GameObject magnetHudRow;

    private void Update()
    {
        if (magnetHudRow == null) return;

        // Se mira por cuadro y no una sola vez: `AbilitiesHudIconStyler`
        // recorre las filas y las prende según lo desbloqueado, así que la
        // puede volver a encender después de que esto corra.
        if (magnetHudRow.activeSelf) magnetHudRow.SetActive(false);
    }
}
