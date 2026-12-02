using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Arbitra la velocidad global con solicitudes identificadas por propietario.
/// Las pausas siempre prevalecen; los modificadores de velocidad se combinan
/// multiplicativamente y liberar un dueño solo quita su propia solicitud.
/// </summary>
public sealed class GameplayTimeScale : MonoBehaviour
{
    private struct Request
    {
        public Object owner;
        public float multiplier;
    }

    private static readonly Dictionary<int, Request> requests = new Dictionary<int, Request>();
    private static GameplayTimeScale driver;
    private static float lastApplied = 1f;

    /// <summary>Escala efectiva aplicada al gameplay por las solicitudes
    /// activas. Es de solo lectura para que la interfaz pueda representar el
    /// estado real sin escribir directamente en Time.timeScale.</summary>
    public static float EffectiveMultiplier => lastApplied;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        requests.Clear();
        driver = null;
        lastApplied = 1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        EnsureDriver();
        Apply();
    }

    public static void RequestPause(Object owner)
    {
        Set(owner, 0f);
    }

    public static void RequestMultiplier(Object owner, float multiplier)
    {
        Set(owner, Mathf.Clamp(multiplier, 0.01f, 4f));
    }

    public static void Release(Object owner)
    {
        if (ReferenceEquals(owner, null)) return;
        requests.Remove(owner.GetInstanceID());
        Apply();
    }

    private static void Set(Object owner, float multiplier)
    {
        if (owner == null) return;
        EnsureDriver();
        requests[owner.GetInstanceID()] = new Request { owner = owner, multiplier = multiplier };
        Apply();
    }

    private static void EnsureDriver()
    {
        if (driver != null) return;

        GameObject host = new GameObject("GameplayTimeScale");
        host.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(host);
        driver = host.AddComponent<GameplayTimeScale>();
    }

    private static void Apply()
    {
        bool paused = false;
        float multiplier = 1f;
        foreach (Request request in requests.Values)
        {
            if (request.owner == null) continue;
            if (request.multiplier <= 0f)
            {
                paused = true;
                break;
            }
            multiplier *= request.multiplier;
        }

        lastApplied = paused ? 0f : Mathf.Clamp(multiplier, 0.01f, 4f);
        if (!Mathf.Approximately(Time.timeScale, lastApplied))
            Time.timeScale = lastApplied;
    }

    private void LateUpdate()
    {
        bool removed = false;
        List<int> stale = null;

        foreach (KeyValuePair<int, Request> pair in requests)
        {
            if (pair.Value.owner != null) continue;
            if (stale == null) stale = new List<int>();
            stale.Add(pair.Key);
        }

        if (stale != null)
        {
            for (int i = 0; i < stale.Count; i++) requests.Remove(stale[i]);
            removed = true;
        }

        if (removed || !Mathf.Approximately(Time.timeScale, lastApplied)) Apply();
    }

    private void OnDestroy()
    {
        if (driver == this) driver = null;
    }
}
