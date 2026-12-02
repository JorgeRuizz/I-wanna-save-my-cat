using System.Collections;
using UnityEngine;

/// <summary>
/// Los meteoritos que las Grietas tiran sin parar mientras el espejo siga
/// roto, y que NO caen donde estás: caen donde vas a estar.
///
/// ====================== NO TE APUNTAN, TE ADIVINAN ======================
///
/// Un meteorito que cae donde el jugador está ahora es trivial: el anillo
/// aparece a tus pies, te corrés un paso y listo. Uno que cae donde vas a
/// estar invierte el problema — para esquivarlo tenés que DEJAR DE HACER lo
/// que estabas haciendo, y eso es mucho más molesto que moverse.
///
/// La cuenta es la más simple que existe: se toma tu velocidad de este
/// instante y se la estira hasta que el meteorito aterriza. Si seguís igual,
/// te pega. Si doblás, frenás o arrancás al ver el aviso, cae donde ibas a
/// estar y vos ya no estás ahí.
///
/// ====================== Y FALLA LO JUSTO ======================
///
/// El error está MEDIDO, no elegido (el barrido está en
/// `Tools/sim_meteoro_predictivo.py`). Lo que se buscaba era "muy molesto con
/// altas probabilidades de acertar, pero sin ser tan preciso":
///
///     error            sigue  quieto  reacciona
///     0.6 + 0.10*v      100%   100%       0%      ← infalible, no sirve
///     0.8 + 0.15*v       92%   100%      0-2%     ← este
///     1.0 + 0.20*v       56%   100%      0-7%     ← ya se puede ignorar
///
/// Con menos error acierta SIEMPRE, y un ataque que no falla nunca deja de
/// leerse como una predicción y pasa a leerse como un teledirigido. Con más,
/// el jugador aprende que puede ignorarlo. El 92% es el número que hace que
/// valga la pena mirar el anillo.
///
/// EL ERROR CRECE CON LA VELOCIDAD porque adivinar a alguien que corre es más
/// difícil que adivinar a alguien que camina. Y nunca llega a cero: quedarse
/// quieto es la única forma de comérselo seguro, que es exactamente la
/// lección.
///
/// ====================== MISMO ARTE QUE SIEMPRE ======================
///
/// El anillo y la roca salen de `MeteorVisualFactory`, igual que la Lluvia de
/// Meteoros del jugador y que el ataque de las Grietas. La gracia es el
/// reconocimiento: "esto ya lo conozco, pero ahora me adivina".
/// </summary>
public class PredictiveMeteorBarrage : MonoBehaviour
{
    // ====================== CADA CUÁNTO ======================
    //
    // "Constantemente", pero sorteado: con un intervalo fijo el jugador lleva
    // el ritmo de memoria y el ataque deja de interrumpirlo.
    private const float MinInterval = 1.7f;
    private const float MaxInterval = 3.1f;

    /// <summary>Cuántos pueden estar cayendo a la vez. El tope existe porque
    /// con dos Grietas y el intervalo corto se podían encimar hasta volver
    /// la pantalla ilegible — y un ataque que no se puede leer no se puede
    /// esquivar, así que deja de ser un ataque.</summary>
    private const int MaxInFlight = 3;

    // ====================== LOS TIEMPOS DE LA CAÍDA ======================
    //
    // Los mismos que `MeteorStormAttack`, y no por copiar: el jugador ya
    // aprendió cuánto dura ese anillo. Cambiarlos acá le rompería el
    // aprendizaje justo en el ataque que más atención pide.
    private const float WarningSeconds = 0.65f;
    private const float FallSeconds = 0.3f;
    private const float FallHeight = 5f;
    private const float MeteorScale = 0.7f;
    private const float ImpactRadius = 1.2f;

    private const int MinDamage = 4;
    private const int MaxDamage = 8;

    /// <summary>Cuánto se adelanta la predicción: lo que tarda desde que
    /// aparece el anillo hasta que la roca toca el piso.</summary>
    private const float Lead = WarningSeconds + FallSeconds;

    /// <summary>El error de la predicción, en celdas. Ver la tabla de arriba.</summary>
    private const float ErrorBase = 0.8f;
    private const float ErrorPerSpeed = 0.15f;

    /// <summary>Sobre cuánto tiempo se mide la velocidad del jugador.
    ///
    /// NO SE LE PREGUNTA AL `Rigidbody2D`: su velocidad es la del último paso
    /// de física y salta cuando el jugador rebota contra una pared, lo
    /// empujan o lo frena una telaraña. Promediando un quinto de segundo de
    /// posiciones sale la dirección en la que de verdad viene yendo, que es
    /// lo que un enemigo "vería".</summary>
    private const float VelocityWindow = 0.2f;

    private static PredictiveMeteorBarrage instance;

    private Transform player;
    private Vector2 lastSample;
    private float sampleAge;
    private Vector2 velocity;

    private float timer;
    private int inFlight;

    private CameraFollow cameraFollow;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        InstallNow();

        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene,
        UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        InstallNow();
    }

    private static void InstallNow()
    {
        if (instance != null) return;

        instance = new GameObject("LluviaQueAdivina")
            .AddComponent<PredictiveMeteorBarrage>();
    }

    private void Update()
    {
        if (player == null)
        {
            GameObject found = GameObject.FindWithTag("Player");
            if (found == null) return;

            player = found.transform;
            lastSample = player.position;
        }

        TrackVelocity();

        // Solo con el cristal roto. Al repararlo para de inmediato: es parte
        // de la recompensa, y el jugador tiene que poder sentir que la
        // reparación le sacó algo de encima.
        if (!ShatteredMirrorRage.Active)
        {
            timer = Random.Range(MinInterval, MaxInterval);
            return;
        }

        timer -= Time.deltaTime;
        if (timer > 0f) return;

        timer = Random.Range(MinInterval, MaxInterval);

        if (inFlight >= MaxInFlight) return;

        // Sin Grietas vivas no hay quien tire: el castigo es de ellas, no
        // del espejo. Un piso ya limpio no te sigue bombardeando porque te
        // falte pagar un vidrio.
        if (!AnyRiftAlive()) return;

        inFlight++;
        StartCoroutine(DropOne(Predict()));
    }

    /// <summary>La velocidad del jugador, medida de sus posiciones.</summary>
    private void TrackVelocity()
    {
        sampleAge += Time.deltaTime;
        if (sampleAge < VelocityWindow) return;

        Vector2 now = player.position;
        velocity = (now - lastSample) / sampleAge;

        lastSample = now;
        sampleAge = 0f;
    }

    /// <summary>Dónde va a estar el jugador cuando la roca toque el piso, con
    /// el error que corresponde.</summary>
    public static Vector2 PredictFrom(Vector2 position, Vector2 speed)
    {
        Vector2 guess = position + speed * Lead;
        float error = ErrorBase + speed.magnitude * ErrorPerSpeed;

        return guess + Random.insideUnitCircle * error;
    }

    private Vector2 Predict()
    {
        return PredictFrom(player.position, velocity);
    }

    private static bool AnyRiftAlive()
    {
        foreach (SpawnPointObjective rift in FindObjectsOfType<SpawnPointObjective>())
        {
            if (rift != null && rift.IsAlive) return true;
        }

        return false;
    }

    // ================================================== la caída

    private IEnumerator DropOne(Vector2 landing)
    {
        GameObject warning = BuildWarning(landing);

        float t = 0f;
        while (t < WarningSeconds)
        {
            t += Time.deltaTime;

            // El anillo se cierra: es un reloj, no un adorno. Lo que tiene
            // que comunicar es cuánto falta, no dónde.
            float frac = Mathf.Clamp01(t / WarningSeconds);
            // Mismo radio visual que el telegraph de MeteorStormAttack.
            warning.transform.localScale = Vector3.one * Mathf.Lerp(ImpactRadius * 0.7f, ImpactRadius * 2f, frac);

            SpriteRenderer ring = warning.GetComponent<SpriteRenderer>();
            if (ring != null)
            {
                Color tint = ring.color;
                float pulse = Mathf.PingPong(frac * Mathf.Lerp(4f, 10f, frac), 1f);
                tint.a = Mathf.Lerp(0.25f, 0.9f, pulse) * Mathf.Lerp(0.6f, 1f, frac);
                ring.color = tint;
            }

            yield return null;
        }

        Destroy(warning);

        GameObject rock = BuildRock();
        float f = 0f;

        while (f < FallSeconds)
        {
            f += Time.deltaTime;
            float frac = Mathf.Clamp01(f / FallSeconds);

            rock.transform.position = landing + Vector2.up * Mathf.Lerp(FallHeight, 0f, frac * frac);
            rock.transform.localScale = Vector3.one * Mathf.Lerp(MeteorScale * 0.5f, MeteorScale, frac);
            rock.transform.Rotate(0f, 0f, 520f * Time.deltaTime);

            yield return null;
        }

        Destroy(rock);
        Impact(landing);

        inFlight--;
    }

    private GameObject BuildWarning(Vector2 at)
    {
        GameObject obj = new GameObject("AvisoDeMeteorito");
        obj.transform.position = at;

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = MeteorVisualFactory.Ring;
        renderer.color = new Color(1f, 0.45f, 0.2f, 0.35f);
        renderer.sortingOrder = 4;
        obj.transform.localScale = Vector3.one * ImpactRadius * 0.7f;

        return obj;
    }

    private GameObject BuildRock()
    {
        GameObject obj = new GameObject("MeteoritoQueAdivina");

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = MeteorVisualFactory.Rock;
        renderer.sortingOrder = 15;

        return obj;
    }

    private void Impact(Vector2 point)
    {
        ArrowFx.Burst(point, 16, new Color(1f, 0.5f, 0.05f), 0.22f, 0.4f, ImpactRadius * 0.8f);
        ArrowFx.Burst(point, 8, new Color(1f, 0.85f, 0.3f), 0.14f, 0.25f, ImpactRadius * 0.5f);

        if (cameraFollow == null) cameraFollow = FindObjectOfType<CameraFollow>();
        if (cameraFollow != null) cameraFollow.Shake(0.12f);

        // DAÑA A TODO lo que tenga `Health`, igual que el ataque de las
        // Grietas: al jugador, a las cajas y a los propios goblins. Al otro
        // lado no le importa aplastar a los suyos.
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(point, ImpactRadius))
        {
            if (hit == null) continue;

            Health health = hit.GetComponent<Health>();
            if (health == null) health = hit.GetComponentInParent<Health>();
            if (health == null) continue;

            // Igual que la lluvia de la Grieta: flotando, la onda le pasa por
            // debajo al Centro.
            if (EnergyCenterEffects.FloatsOverGroundImpacts(health)) continue;

            health.TakeDamage(Random.Range(MinDamage, MaxDamage + 1), point,
                "Un meteorito que te adivinó", MeteorVisualFactory.Rock);
        }
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }
}
