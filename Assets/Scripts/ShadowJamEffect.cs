using UnityEngine;

/// <summary>
/// Lo que se le ve a la Sombra mientras el librero la está corrompiendo.
///
/// ====================== TRES SEÑALES, UNA SOLA IDEA ======================
///
/// Todas crecen con la cercanía al mueble (ver `BookshelfJammer.AmountAt`), y
/// las tres dicen lo mismo de formas distintas para que se entienda sin
/// explicación:
///
/// - **Chispas blancas** saliendo del cuerpo. Son el "hay corriente acá".
/// - **Cuadraditos** que aparecen y se van. Son el "el dibujo se rompió" —
///   un pixel suelto es la imagen universal de un render corrupto.
/// - **El cuerpo parpadea** y se corre de su sitio a saltitos. Es el
///   "ya no se sostiene", y es lo que anticipa que va a desaparecer.
///
/// EL SALTO NUNCA SE ACUMULA: se escribe como un desplazamiento sobre la
/// posición que la Sombra ya tenía en ese cuadro, no sumándolo a la anterior.
/// Si se acumulara, la Sombra terminaría a media pantalla de donde debería
/// estar — y al dejar de temblar volvería de un tirón.
///
/// ====================== ES SOLO LO QUE SE VE ======================
///
/// No decide nada: que la Sombra deje de atacar y que desaparezca lo resuelve
/// `ShadowCloneAbility` preguntándole al mismo `BookshelfJammer`. Borrar este
/// archivo deja la mecánica funcionando igual, muda.
/// </summary>
public class ShadowJamEffect : MonoBehaviour
{
    /// <summary>Cada cuánto sale una chispa con la interferencia al máximo.
    /// Al mínimo sale casi nunca — el ritmo ES la intensidad.</summary>
    private const float MinSparkInterval = 0.04f;
    private const float MaxSparkInterval = 0.45f;

    /// <summary>Cuánto se corre el cuerpo, en celdas, con la interferencia al
    /// máximo. Chico: lo que tiene que leerse es un tic, no un teletransporte.</summary>
    private const float MaxJitter = 0.09f;

    private SpriteRenderer body;
    private float sparkTimer;
    private float amount;
    private Vector3 appliedJitter;

    /// <summary>La engancha al cuerpo de la Sombra. Idempotente.</summary>
    public static ShadowJamEffect Ensure(GameObject owner)
    {
        if (owner == null) return null;

        ShadowJamEffect effect = owner.GetComponent<ShadowJamEffect>();
        if (effect == null) effect = owner.AddComponent<ShadowJamEffect>();

        return effect;
    }

    /// <summary>Cuánta corrupción mostrar, de 0 a 1. La manda
    /// `ShadowCloneAbility`, que ya la calculó para decidir si la Sombra
    /// sigue existiendo — pedirla acá otra vez serían dos cuentas que se
    /// pueden desfasar.</summary>
    public void SetAmount(float value)
    {
        amount = Mathf.Clamp01(value);
    }

    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        if (body == null) body = GetComponentInChildren<SpriteRenderer>();
    }

    private void LateUpdate()
    {
        // ====================== EL SALTO SE DESHACE ANTES DE REHACERSE ======================
        //
        // La Sombra se reposiciona cada cuadro siguiendo al jugador, pero su
        // posición la escribe `ShadowCloneAbility` en `Update` y esto corre
        // después. Quitando el salto del cuadro anterior antes de aplicar el
        // nuevo, el temblor queda SOBRE la posición correcta en vez de
        // acumularse encima de sí mismo.
        transform.position -= appliedJitter;
        appliedJitter = Vector3.zero;

        if (amount <= 0f) return;

        Jitter();
        Sparks();
    }

    private void Jitter()
    {
        // Entrecortado y no continuo: un temblor suave se lee como miedo, uno
        // a saltos se lee como una señal que se corta.
        if (Random.value > 0.4f + amount * 0.5f) return;

        appliedJitter = new Vector3(
            Random.Range(-1f, 1f) * MaxJitter * amount,
            Random.Range(-1f, 1f) * MaxJitter * amount,
            0f);

        transform.position += appliedJitter;
    }

    // ====================== EL PARPADEO NO VIVE ACA ======================
    //
    // Lo escribe `ShadowCloneAbility` en SU `LateUpdate`, donde ya se escribe
    // el color de la Sombra todos los cuadros. Hacerlo desde este componente
    // era una carrera: dos `LateUpdate` de objetos distintos corren en un
    // orden que Unity no garantiza, asi que el parpadeo se veria o no segun
    // quien escribiera ultimo. Es la misma leccion que ya esta anotada en
    // `RespawnImmunity`, que vive en `LateUpdate` justamente para escribir
    // DESPUES de sus duenios.
    //
    // Aca quedan el temblor (que toca la posicion, no el color) y las
    // chispas (que son objetos aparte): ninguno de los dos pelea con nadie.

    private void Sparks()
    {
        sparkTimer -= Time.deltaTime;
        if (sparkTimer > 0f) return;

        sparkTimer = Mathf.Lerp(MaxSparkInterval, MinSparkInterval, amount);

        Vector2 at = (Vector2)transform.position
            + Random.insideUnitCircle * (0.25f + amount * 0.2f);

        // La estática blanca.
        ArrowFx.Burst(at, 2, BookshelfJammer.Static, 0.07f, 0.22f, 0.12f);

        // Y un cuadradito, que es la señal de "dibujo corrupto". Sale con más
        // frecuencia cuanto peor está la cosa.
        if (Random.value < 0.35f + amount * 0.5f) SpawnGlitchPixel(at);
    }

    /// <summary>Un pixel blanco que aparece, se queda quieto un instante y se
    /// va. NO se mueve a propósito: una partícula que viaja se lee como
    /// energía, y una que simplemente está mal puesta y desaparece se lee
    /// como un error de render.</summary>
    private void SpawnGlitchPixel(Vector2 at)
    {
        GameObject obj = new GameObject("PixelCorrupto");
        obj.transform.position = new Vector3(at.x, at.y, 0f);
        obj.transform.localScale = Vector3.one * Random.Range(0.09f, 0.2f);

        SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = BookshelfJammer.GlitchPixel();
        renderer.color = BookshelfJammer.Static;

        // Por encima del cuerpo: la corrupción tapa el dibujo, no al revés.
        renderer.sortingOrder = body != null ? body.sortingOrder + 1 : 6;

        Destroy(obj, Random.Range(0.05f, 0.16f));
    }

    private void OnDisable()
    {
        // Si el cuerpo se apaga a mitad del temblor, el salto no puede
        // quedarse puesto: la Sombra volvería corrida.
        transform.position -= appliedJitter;
        appliedJitter = Vector3.zero;
    }
}
