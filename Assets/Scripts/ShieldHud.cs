using UnityEngine;

/// <summary>
/// Prende y apaga el ícono del Escudo en la tira de habilidades del HUD.
///
/// ====================== POR QUE HACE FALTA ESTO ======================
///
/// Porque el Escudo no tiene ningún componente con `Update` donde colgar el
/// `SetActive`: la habilidad entera es la tabla de porcentajes de
/// `ShieldAbility`, preguntada desde `Health.TakeDamage`. Es el mismo caso de
/// Golpe Congelante, Trampas al Morir y el Imán de Loot, que por eso tienen
/// cada uno su `*Hud` de tres líneas (ver `FreezeOnHitHud`).
///
/// LA DIFERENCIA con esos tres es de dónde sale la fila. La de ellos existe
/// en la escena y está arrastrada en el Inspector; la del Escudo no existe
/// —la habilidad es nueva— así que la clona `AbilitiesHudIconStyler` y acá se
/// la busca por nombre, igual que hace el Látigo (ver `WhipAbility`).
/// </summary>
public class ShieldHud : MonoBehaviour
{
    private GameObject hudRow;

    public static void Ensure(GameObject player)
    {
        if (player == null || player.GetComponent<ShieldHud>() != null) return;

        player.AddComponent<ShieldHud>();
    }

    private void Update()
    {
        // SE REINTENTA CADA CUADRO HASTA QUE LA FILA EXISTA, y no se busca una
        // sola vez en `Start`. La tira la arma `AbilitiesHudIconStyler`, que a
        // su vez lo agrega `Shop.Start()`: cuando este componente arranca, la
        // fila todavía puede no estar clonada. Buscarla una vez y rendirse
        // dejaba al Escudo sin ícono para toda la partida.
        if (hudRow == null)
        {
            GameObject canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            Transform row = canvas.transform.Find(AbilitiesHudIconStyler.EscudoRowName);
            if (row == null) return;

            hudRow = row.gameObject;
        }

        if (hudRow.activeSelf != PlayerProgress.ShieldUnlocked)
            hudRow.SetActive(PlayerProgress.ShieldUnlocked);
    }
}
