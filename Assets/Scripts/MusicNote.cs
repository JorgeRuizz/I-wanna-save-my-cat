using UnityEngine;

/// <summary>
/// Una nota musical del encantamiento de la Cobra: sale del jugador y vuela
/// hasta la serpiente elegida.
///
/// EL RECORRIDO ES LA MITAD DEL EFECTO. Una nota que viaja en línea recta se lee
/// como un proyectil, y lo que esto tiene que contar es música. Por eso va
/// ondulando —y además girando de lado a lado— sobre la línea que la une con su
/// destino: la onda es perpendicular al avance, así que no importa desde dónde
/// toque el jugador, siempre serpentea.
///
/// Cada nota lleva su propia fase, así que las N no viajan en fila india sino
/// como una bandada desordenada, que es como se vería un trino.
/// </summary>
public class MusicNote : MonoBehaviour
{
    private const float WaveAmplitude = 0.45f;
    private const float WaveFrequency = 3.2f;
    private const float SpinDegreesPerSecond = 220f;

    private Transform target;
    private Vector2 origin;
    private float duration;
    private float elapsed;
    private float phase;

    private System.Action onArrived;

    public static MusicNote Spawn(Vector2 from, Transform target, float duration, float phase, System.Action onArrived)
    {
        GameObject obj = new GameObject("NotaMusical");
        obj.transform.position = new Vector3(from.x, from.y, 0f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = MusicNoteSpriteFactory.Note;
        renderer.sortingOrder = 8;

        MusicNote note = obj.AddComponent<MusicNote>();
        note.origin = from;
        note.target = target;
        note.duration = Mathf.Max(0.1f, duration);
        note.phase = phase;
        note.onArrived = onArrived;

        return note;
    }

    private void Update()
    {
        if (target == null)
        {
            Destroy(gameObject);
            return;
        }

        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / duration);

        Vector2 destination = target.position;
        Vector2 straight = Vector2.Lerp(origin, destination, t);

        // La onda, perpendicular al avance. Se apaga al llegar para que la nota
        // termine EN la serpiente y no al costado.
        Vector2 forward = (destination - origin).normalized;
        Vector2 side = new Vector2(-forward.y, forward.x);

        float wave = Mathf.Sin(t * Mathf.PI * WaveFrequency + phase) * WaveAmplitude * (1f - t);

        transform.position = straight + side * wave;
        transform.Rotate(0f, 0f, SpinDegreesPerSecond * Time.deltaTime);

        if (t < 1f) return;

        ArrowFx.Burst(transform.position, 8, new Color(1f, 0.9f, 0.5f), 0.1f, 0.3f, 0.25f);

        onArrived?.Invoke();
        Destroy(gameObject);
    }
}
