using System.Collections;
using UnityEngine;

/// <summary>
/// Una vez que se rompieron TODAS las Grietas del nivel (ver
/// SpawnPointObjective) ya no queda ningún punto de spawn vivo — WaveManager
/// deja de poder sacar enemigos nuevos, así que no tiene sentido que
/// RoundManager siga arrancando rondas nuevas una tras otra. Este
/// componente nada más escucha cuándo muere cada Grieta y, apenas no queda
/// ninguna viva, pausa el loop (RoundManager.PauseRounds) — todo lo demás
/// (los candados, la puerta, las llaves) lo maneja LevelExitDoor por su
/// cuenta mirando directamente el estado de las Grietas.
///
/// Además, ahora que `RoundManager` tiene un tope real de rondas (ya no
/// repite la última para siempre), apenas se limpia la ÚLTIMA ronda
/// configurada arranca la "ronda de jefes": las Grietas que sigan vivas se
/// autodestruyen una por una (nunca todas de golpe), con un estallido de
/// fuego/partículas y un minuto de diferencia entre cada una — a pedido del
/// usuario, para obligar a pelear contra todos los jefes una vez que ya no
/// quedan más enemigos de ronda viniendo. Si el jugador ya rompió alguna
/// Grieta a mano antes de llegar acá, esa se saltea sola (ya no está viva).
/// </summary>
public class LevelExitController : MonoBehaviour
{
    [Header("Referencias (se autocompleta sola si la dejás en None)")]
    [SerializeField] private RoundManager roundManager;
    [SerializeField] private CameraFollow cameraFollow;

    [Header("Grietas de este nivel — mismo array que WaveManager.Spawn Points")]
    [SerializeField] private SpawnPointObjective[] rifts;

    [Header("Ronda de jefes — al agotarse las rondas, las Grietas vivas se autodestruyen una por una")]
    [SerializeField] private float bossIntervalSeconds = 60f;
    [SerializeField] private Color explosionColorA = new Color(1f, 0.45f, 0.1f);
    [SerializeField] private Color explosionColorB = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private int explosionParticleCount = 36;
    [SerializeField] private float explosionParticleSize = 0.22f;
    [SerializeField] private float explosionParticleLifetime = 0.6f;
    [SerializeField] private float explosionSpread = 1.8f;
    [SerializeField] private float explosionShakeMagnitude = 0.35f;

    private bool bossSequenceStarted;

    private void Start()
    {
        if (roundManager == null) roundManager = FindObjectOfType<RoundManager>();
        if (cameraFollow == null) cameraFollow = FindObjectOfType<CameraFollow>();

        if (roundManager != null) roundManager.OnRoundCleared.AddListener(HandleRoundCleared);

        if (rifts == null) return;

        foreach (SpawnPointObjective rift in rifts)
        {
            if (rift == null) continue;

            Health health = rift.GetComponent<Health>();
            if (health != null) health.OnDied.AddListener(CheckAllRiftsBroken);
        }
    }

    /// <summary>Lee `roundManager.RoundsPaused` en vivo en vez de guardar su
    /// propia copia — ANTES había un `bool paused` acá que se ponía en
    /// `true` y nunca se volvía a poner en `false`. Eso era un bug real: si
    /// el jugador perdía contra el jefe de la ÚLTIMA Grieta que faltaba
    /// romper, esta ya había pausado el loop de rondas; cuando
    /// `SpawnPointObjective.ResetForPunishment` revivía esa Grieta y llamaba
    /// a `RoundManager.ResumeRounds()`, esta clase seguía creyendo "ya
    /// pausé" (su copia vieja seguía en true) — así que si esa MISMA Grieta
    /// se volvía a romper de verdad más adelante, este chequeo se saltaba
    /// entero y nunca se volvía a pausar nada. Leyendo el valor de
    /// `RoundManager` directamente, los dos lados siempre están de
    /// acuerdo.</summary>
    private void CheckAllRiftsBroken()
    {
        if (roundManager == null || roundManager.RoundsPaused) return;

        foreach (SpawnPointObjective rift in rifts)
        {
            if (rift != null && rift.IsAlive) return;
        }

        roundManager.PauseRounds();
    }

    /// <summary>"clearedRound" es la ronda que se acaba de limpiar — si es
    /// la última configurada (`RoundManager.TotalRounds`, que ahora SÍ es
    /// un tope real) y todavía queda alguna Grieta viva, arranca la
    /// secuencia de jefes. `bossSequenceStarted` evita arrancarla dos
    /// veces si este evento se dispara más de una vez (no debería pasar
    /// con el tope nuevo, pero es gratis cuidarlo).</summary>
    private void HandleRoundCleared(int clearedRound)
    {
        if (roundManager == null || rifts == null || bossSequenceStarted) return;
        if (clearedRound < roundManager.TotalRounds) return;

        bool anyAlive = false;
        foreach (SpawnPointObjective rift in rifts)
        {
            if (rift != null && rift.IsAlive)
            {
                anyAlive = true;
                break;
            }
        }
        if (!anyAlive) return;

        bossSequenceStarted = true;
        StartCoroutine(BossRushSequence());
    }

    /// <summary>Revienta la primera Grieta viva YA, y después una más cada
    /// `bossIntervalSeconds` — sigue corriendo aunque el jugador muera en el
    /// medio (vive en este GameObject, no en el del jugador), a propósito:
    /// el reloj de la ronda de jefes no espera a nadie.</summary>
    private IEnumerator BossRushSequence()
    {
        foreach (SpawnPointObjective rift in rifts)
        {
            if (rift == null || !rift.IsAlive) continue;

            ExplodeRift(rift);
            yield return new WaitForSeconds(bossIntervalSeconds);
        }
    }

    private void ExplodeRift(SpawnPointObjective rift)
    {
        Vector2 pos = rift.transform.position;
        ArrowFx.Burst(pos, explosionParticleCount, explosionColorA, explosionParticleSize, explosionParticleLifetime, explosionSpread);
        ArrowFx.Burst(pos, explosionParticleCount / 2, explosionColorB, explosionParticleSize * 0.7f, explosionParticleLifetime * 0.7f, explosionSpread * 0.6f);
        if (cameraFollow != null) cameraFollow.Shake(explosionShakeMagnitude);

        Health health = rift.GetComponent<Health>();
        // Regla de la Ronda de Jefes: la Grieta se va si o si.
        if (health != null) health.Kill("Ronda de Jefes", true);
    }
}
