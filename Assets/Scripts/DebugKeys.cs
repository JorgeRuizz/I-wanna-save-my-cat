using UnityEngine;

/// <summary>
/// Teclas de debug para probar más rápido (subir monedas, saltar de ronda).
/// No forma parte del juego final — se puede quitar el componente de la escena
/// para builds "reales" si hace falta.
/// </summary>
public class DebugKeys : MonoBehaviour
{
    [Header("Sumar monedas")]
    [SerializeField] private KeyCode addCoinsKey = KeyCode.F1;
    [SerializeField] private int coinsPerPress = 100;

    [Header("Saltar a la siguiente ronda (mata a los goblins vivos de la ronda actual)")]
    [SerializeField] private KeyCode nextRoundKey = KeyCode.F2;
    [SerializeField] private WaveManager waveManager;

    [Header("Soltar una parvada de vampiros desde una Grieta al azar")]
    [Tooltip("CAMPO NUEVO, asi que este default SI manda aunque el componente este puesto en la escena: la escena solo guarda los campos que existian cuando se guardo. Se eligio J porque estaba libre; las tomadas son B, C, E, F, G, M, Q, R, V, X, mas WASD del movimiento.")]
    [SerializeField] private KeyCode vampireFlockKey = KeyCode.J;

    private void Update()
    {
        if (SaveSlotPanel.IsNamingRun) return;

        if (Input.GetKeyDown(addCoinsKey))
        {
            Currency.Add(coinsPerPress);
        }

        if (Input.GetKeyDown(nextRoundKey) && waveManager != null)
        {
            waveManager.ForceCompleteWave();
        }

        if (Input.GetKeyDown(vampireFlockKey)) LaunchVampireFlock();
    }

    /// <summary>Suelta una parvada desde UNA de las Grietas vivas, sorteada.
    ///
    /// PARA QUE. El ataque sale solo cada 32 a 70 segundos (ver
    /// `RiftVampireFlockSpawner`), que es el ritmo que tiene que tener en una
    /// partida de verdad pero es imposible de mirar mientras se lo ajusta:
    /// cada cambio de un numero costaba un minuto de esperar parado.
    ///
    /// SORTEA LA GRIETA en vez de usar siempre la primera, porque la mitad de
    /// lo que hay que probar es justo como se ve desde donde esta el jugador —
    /// de frente, de costado, con la parvada viniendo de atras. Siempre la
    /// misma Grieta deja ese lado sin ver.
    ///
    /// NO SE SALTEA NADA MAS. No toca el reloj del spawner ni le avisa: la
    /// parvada que sale por aca es una mas, y si justo coincide con una
    /// automatica, coinciden — que es exactamente lo que el ataque permite
    /// entre Grietas.</summary>
    private void LaunchVampireFlock()
    {
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj == null) return;

        SpawnPointObjective[] rifts = FindObjectsOfType<SpawnPointObjective>();
        if (rifts == null || rifts.Length == 0) return;

        // Solo las que siguen en pie: una Grieta rota no ataca.
        var alive = new System.Collections.Generic.List<SpawnPointObjective>();
        foreach (SpawnPointObjective rift in rifts)
        {
            if (rift != null && rift.IsAlive) alive.Add(rift);
        }

        if (alive.Count == 0) return;

        SpawnPointObjective chosen = alive[Random.Range(0, alive.Count)];

        RiftVampireFlock.Launch(chosen.transform.position, playerObj.transform.position);
    }
}
