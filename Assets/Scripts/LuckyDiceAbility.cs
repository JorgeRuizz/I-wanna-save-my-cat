using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// «Dados de la Suerte» (botón del HUD) y el interruptor del Imán de Loot
/// (tecla M).
///
/// VIENE DE FÁBRICA. No se compra, no sale de una caja y no hay que
/// encontrarla: está desde el primer piso, como la daga. Es a propósito —
/// una habilidad que existe para tomar riesgos no sirve de nada si aparece
/// cuando ya sabes jugar.
///
/// SE APUESTA LO QUE ESTÁ TIRADO EN EL PISO (ver `LuckyDiceStake`), y de ahí
/// sale el vínculo con el Imán de Loot, que hasta ahora estaba siempre
/// encendido: con el imán funcionando no queda NADA en el piso, porque todo se
/// te viene encima solo. O sea que la habilidad más cómoda del juego apagaba
/// por completo a la más arriesgada.
///
/// Por eso el imán ahora se prende y se apaga con la M. No se le quitó nada a
/// nadie —sigue desbloqueándose igual y sigue arrancando encendido— pero ahora
/// es una decisión: dejar el piso limpio, o dejar cosas tiradas para jugárselas.
///
/// En el tutorial la mesa permanece cerrada hasta recoger la Sombra. Así el
/// primer objeto de progresión no puede entrar en la apuesta.
/// </summary>
public class LuckyDiceAbility : MonoBehaviour
{
    [Tooltip("Prende y apaga el Imán de Loot. Apagado, las cosas se quedan en el piso y se pueden apostar.")]
    [SerializeField] private KeyCode magnetToggleKey = KeyCode.M;

    [Tooltip("Cuánta energía propia se suma a la apuesta además de lo que haya en el piso. Es una parte del total, no la apuesta entera: los Dados son para jugarse el loot, y la energía propia va de acompañante.")]
    [SerializeField] private int energyStake = 40;

    /// <summary>La apuesta se habilita durante el tutorial después de que el
    /// jugador ya recogió la Sombra que sale de la caja.</summary>
    public static bool CanOpenTable => !TutorialLevel.IsActive || PlayerProgress.ShadowCloneUnlocked;

    private void Update()
    {
        // `Update` corre igual con el tiempo en cero, asi que las teclas hay
        // que apagarlas a mano: ni con la mesa ya abierta, ni con el juego
        // detenido por cualquier otro panel, ni mientras hay algo que leer o
        // una cinematica corriendo.
        // El interruptor del Imán es del mago: con el libro abierto, las
        // teclas no son suyas (ver `PlayerInputLock`).
        if (InputBlocked()) return;

        if (Input.GetKeyDown(magnetToggleKey)) ToggleMagnet();
    }

    /// <summary>Entrada del botón de HUD. Reusa la misma mesa y sus guardas de
    /// disponibilidad.</summary>
    public void OpenFromHud()
    {
        if (InputBlocked()) return;
        SwitchableAbilityButtons.ClearDiceButtonHighlight();
        TryOpenTable();
    }

    private static bool InputBlocked()
    {
        return PlayerInputLock.IsLocked
            || LuckyDicePanel.IsOpen
            || Time.timeScale <= 0.01f
            || CatDialogue.IsActive
            || DialogueBox.IsOpen
            || RespawnCatCinematic.IsPlaying;
    }

    /// <summary>Prende y apaga el Iman. Lo llaman la tecla de siempre y el
    /// boton de interruptor del HUD (ver `SwitchableAbilities`), que son dos
    /// puertas a lo mismo — de ahi que sea estatico y publico.</summary>
    public static void ToggleMagnet()
    {
        if (!PlayerProgress.LootMagnetUnlocked)
        {
            AbilityUnlockBanner.Alert("TODAVÍA NO TIENES IMÁN",
                "Cuando lo encuentres, esta tecla lo apaga y lo prende.");
            return;
        }

        PlayerProgress.LootMagnetEnabled = !PlayerProgress.LootMagnetEnabled;

        if (PlayerProgress.LootMagnetEnabled)
        {
            AbilityUnlockBanner.Alert("EL IMÁN VUELVE A TIRAR",
                "Todo lo que caiga se te viene encima.");
        }
        else
        {
            AbilityUnlockBanner.Alert("EL IMÁN SE DUERME",
                "Lo que caiga se queda en el piso. Ahí es donde se apuesta.");
        }
    }

    private void TryOpenTable()
    {
        // La Sombra aparece como loot de progresión en la caja del tutorial.
        // No dejamos abrir la mesa antes de recogerla, aunque otro llamador
        // intente saltarse el estado visual del botón.
        if (!CanOpenTable) return;

        // EL IMAN ENCENDIDO CIERRA LA MESA, HAYA LOOT O NO.
        //
        // Antes la mesa se abria igual si por casualidad quedaba algo tirado, y
        // eso es una trampa: el iman lo iba a recoger de todas formas a mitad
        // de la apuesta, asi que el jugador habria apostado objetos que
        // desaparecen solos mientras gira la ruleta. Preguntando primero por el
        // iman, la apuesta nunca empieza sobre un piso que se esta vaciando.
        //
        // NO SE APAGA SOLO. Es una habilidad suya y la decision es suya: el
        // juego explica como apagarlo y espera.
        if (PlayerProgress.LootMagnetUnlocked && PlayerProgress.LootMagnetEnabled)
        {
            AbilityUnlockBanner.Alert("EL IMAN ESTA TIRANDO",
                "Mientras recoja cosas no hay nada que apostar. Apagalo con M y "
                + "deja que el loot se quede en el piso.");
            return;
        }

        List<LuckyDiceStake.Item> stake = LuckyDiceStake.Gather(transform.position);

        if (stake.Count == 0)
        {
            Explain();
            return;
        }

        // La energía propia solo entra si de verdad la tiene. NUNCA se apuesta
        // lo que no existe: si el jugador está en cero, la apuesta es
        // únicamente lo del piso y la mesa se abre igual.
        int energy = Mathf.Min(energyStake, Currency.Amount);

        LuckyDicePanel.Open(stake, energy);
    }

    /// <summary>Por qué no se pudo abrir la mesa — y, si la culpa es del imán,
    /// cómo arreglarlo. Son dos mensajes distintos porque son dos problemas
    /// distintos: uno se arregla apretando una tecla y el otro, peleando.</summary>
    private void Explain()
    {
        if (PlayerProgress.LootMagnetUnlocked && PlayerProgress.LootMagnetEnabled)
        {
            AbilityUnlockBanner.Alert("NO HAY NADA QUE JUGARSE",
                "Tu imán ya se llevó todo. Apágalo con M y deja que las cosas se queden en el piso.");
            return;
        }

        AbilityUnlockBanner.Alert("EL PISO ESTÁ LIMPIO",
            "Los dados necesitan algo tirado alrededor. Rompe algo y vuelve.");
    }
}
