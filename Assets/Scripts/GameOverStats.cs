using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Llena los textos/íconos del panel de estadísticas. Se usa en dos modos:
/// - RefreshLive(): el jugador sigue vivo, abrió el menú/pausa.
/// - RefreshDeathSnapshot(): el jugador acaba de morir.
///
/// A diferencia de antes, la mayoría de estos números YA NO necesitan un
/// modo "congelado" distinto del modo "en vivo": el loot de monedas se lee
/// del suelo y enemigos eliminados, tiempo de partida y ronda máxima se leen
/// de sus contadores de partida. Así se muestran los mismos datos en ambos
/// modos. Lo único que sigue siendo
/// distinto entre vivo/muerto es "rondas sobrevividas" (si seguís jugando
/// ese número cambia; al morir se congela, ver `RunStats`) y, obviamente,
/// el ícono de "cómo perdiste".</summary>
public class GameOverStats : MonoBehaviour
{
    [Header("Textos (dejá en None el que no uses)")]
    [SerializeField] private Text coinsText;
    [SerializeField] private Text roundsText;
    [SerializeField] private Text goblinsKilledText;
    [SerializeField] private Text survivalTimeText;

    [Header("Cómo perdiste — ícono del enemigo/trampa que dio el último golpe")]
    [SerializeField] private Image causeImage;

    [Header("Encabezado — es el MISMO del panel, no un cartel aparte (ver MenuPanelUI.SetHeader)")]
    [Tooltip("Lo que dice el encabezado del panel cuando solo lo abriste estando vivo.")]
    [SerializeField] private string liveTitle = "MENU";
    [Tooltip("Lo que dice el encabezado cuando la partida se terminó.")]
    [SerializeField] private string deathTitle = "GAME OVER";
    [SerializeField] private Color titleColor = new Color(0.95f, 0.3f, 0.28f);

    private MenuPanelUI menuPanel;

    public void RefreshLive(int currentRound)
    {
        RefreshGlobalStats();
        if (roundsText != null) roundsText.text = Mathf.Max(0, currentRound - 1).ToString();

        // Estando vivo el encabezado vuelve a ser el de siempre: este panel es
        // el menú de pausa tanto como el resumen de la partida.
        ResolveMenuPanel()?.SetHeader(liveTitle, new Color(0.9f, 0.9f, 0.95f));

        // Todavía no perdiste, así que no hay "cómo perdiste" que mostrar.
        SetCauseSprites(null, null);
    }

    public void RefreshDeathSnapshot()
    {
        RefreshGlobalStats();
        if (roundsText != null) roundsText.text = RunStats.RoundsSurvivedAtDeath.ToString();

        ResolveMenuPanel()?.SetHeader(deathTitle, titleColor);

        // El segundo ícono solo existe en la muerte por Centro de Energía: es
        // el Centro que cayó. En cualquier otra muerte no hay víctima aparte
        // del jugador, y dibujarlo sería contar algo que no pasó.
        SetCauseSprites(RunStats.LastDeathCauseSprite,
            RunStats.LastDeathWasEnergyCenter ? RunStats.LastDeathEnergyCenterSprite : null);
    }

    /// <summary>El panel que manda en el encabezado. Se busca una sola vez:
    /// `MenuPanelUI` se agrega por código al arrancar, así que no se puede
    /// cablear desde el Inspector.</summary>
    private MenuPanelUI ResolveMenuPanel()
    {
        if (menuPanel == null) menuPanel = FindObjectOfType<MenuPanelUI>();
        return menuPanel;
    }

    /// <summary>Monedas que siguen disponibles en el loot del piso —el saldo
    /// llevado por el jugador ya se convirtió en monedas al morir—, enemigos
    /// eliminados en toda la partida, y el tiempo total jugado. Las tres
    /// son fuentes GLOBALES que no cambian entre estar vivo o recién
    /// muerto, por eso los dos modos llaman a esto mismo.</summary>
    private void RefreshGlobalStats()
    {
        if (coinsText != null) coinsText.text = CoinPickup.GroundLootValue.ToString();
        if (goblinsKilledText != null) goblinsKilledText.text = PlayerProgress.EnemiesKilled.ToString();
        // ====================== EL TOTAL, NO EL DEL PISO ======================
        //
        // La etiqueta de esta fila dice "Tiempo de partida" y su propio
        // comentario en `MenuPanelUI` aclara que es "cuanto lleva la partida
        // entera, no lo sobrevivido en este intento". Mostraba
        // `ElapsedSeconds`, que es el cronometro del PISO y se reinicia al
        // cruzar la puerta: en el piso cuatro decia dos minutos.
        if (survivalTimeText != null)
            survivalTimeText.text = FormatTime(LevelTimer.TotalPlayedSeconds);
    }

    /// <summary>Los íconos de la fila "Cómo perdiste".
    ///
    /// Se delega en `MenuPanelUI` porque es quien arma y acomoda esa fila: el
    /// segundo ícono (el Centro que cayó) lo crea él, y los dos se reacomodan
    /// según sean uno o dos. Acá solo se decide QUÉ mostrar.
    ///
    /// Si el panel no apareció, se escribe al menos el primer ícono con la
    /// referencia directa de la escena: es mejor mostrar quién pegó que no
    /// mostrar nada.</summary>
    private void SetCauseSprites(Sprite killer, Sprite victim)
    {
        MenuPanelUI panel = ResolveMenuPanel();
        if (panel != null)
        {
            panel.SetCauseIcons(killer, victim);
            return;
        }

        if (causeImage == null) return;

        causeImage.sprite = killer;
        causeImage.enabled = killer != null;
    }

    private static string FormatTime(float seconds)
    {
        int totalSeconds = Mathf.FloorToInt(seconds);
        int minutes = totalSeconds / 60;
        int secs = totalSeconds % 60;
        return $"{minutes:00}:{secs:00}";
    }
}
