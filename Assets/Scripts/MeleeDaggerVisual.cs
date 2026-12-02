using System.Collections;
using UnityEngine;

/// <summary>
/// La daga que se ve dando el dagazo del clic derecho.
///
/// ====================== POR QUÉ HACÍA FALTA ======================
///
/// El golpe cuerpo a cuerpo del jugador era SOLO partículas barriendo un
/// arco. Funcionaba como señal —algo pasó en esa dirección— pero no se leía
/// como un ataque con un arma: lo mismo podría haber sido una ráfaga de
/// viento o un destello. Y es raro, porque el juego ya dibuja una daga de
/// verdad en el minijuego del libro (`AbilityBookDagger`), así que el jugador
/// YA sabe cómo es el arma del mago: solo no la veía cuando la usaba.
///
/// Acá se dibuja esa misma daga —literalmente el mismo sprite, ver
/// `ThrowingDaggersAbility.DaggerSprite`— barriendo el arco del golpe. Las
/// partículas se quedan: son el brillo del filo, y ahora acompañan a algo en
/// vez de ser todo lo que hay.
///
/// ====================== CÓMO SE LEE COMO UN TAJO ======================
///
/// Tres cosas, y ninguna es el dibujo:
///
/// - **Barre el mismo arco que el golpe**, de un extremo al otro, en el mismo
///   tiempo. Si la daga fuera por su lado, el arma y el daño contarían cosas
///   distintas.
/// - **La punta va adelante.** El sprite apunta hacia arriba, así que se la
///   gira 90° menos para que la punta mire hacia donde barre — una daga
///   cruzando de lado se lee como que la tiraron, no como un tajo.
/// - **Entra y sale.** Aparece chica, crece en el medio del barrido y se
///   apaga al final. Un arma que aparece y desaparece de golpe se lee como un
///   error de dibujo.
///
/// NO TIENE COLLIDER NI DAÑO: el golpe ya lo resuelve `PlayerMelee` con su
/// cono. Esto es exclusivamente lo que se ve — borrar este archivo deja el
/// combate igual, solo que invisible otra vez.
/// </summary>
public class MeleeDaggerVisual : MonoBehaviour
{
    /// <summary>Qué tan lejos del cuerpo pasa la hoja, en celdas. Un poco por
    /// dentro del alcance real: el daño llega más lejos que el dibujo, y es
    /// mejor eso que una daga que parece tocar a alguien sin herirlo.</summary>
    private const float RadiusFactor = 0.62f;

    private const float Scale = 0.58f;

    private static Sprite shared;

    /// <summary>Dibuja un tajo. `aim` es el centro del cono, `angle` su
    /// abertura total y `seconds` lo que dura el barrido — los mismos que
    /// recibe el golpe, para que el arma y el daño no se despeguen.</summary>
    public static void Slash(Vector2 origin, Vector2 aim, float range, float angle,
        float seconds, bool shadow)
    {
        GameObject obj = new GameObject(shadow ? "DagaDeLaSombra" : "DagaDelMago");
        obj.transform.position = origin;

        MeleeDaggerVisual visual = obj.AddComponent<MeleeDaggerVisual>();
        visual.StartCoroutine(visual.Run(origin, aim, range, angle, seconds, shadow));
    }

    private IEnumerator Run(Vector2 origin, Vector2 aim, float range, float angle,
        float seconds, bool shadow)
    {
        SpriteRenderer art = gameObject.AddComponent<SpriteRenderer>();
        art.sprite = Blade();

        // Por encima del jugador y de los enemigos (banda del suelo, 4), igual
        // que el arco: es el arma que estás usando y no puede quedar tapada
        // por aquello a lo que le estás pegando.
        art.sortingOrder = 13;

        if (shadow) ShadowClone.Tint(gameObject);

        float baseAngle = Mathf.Atan2(aim.y, aim.x);
        float halfAngle = angle * 0.5f * Mathf.Deg2Rad;

        // Un cono de 360° (la Daga Automática) no se puede "barrer" de punta a
        // punta: daría una vuelta entera y se vería como un molinete. En ese
        // caso se hace un tajo corto centrado en la dirección del golpe.
        if (angle >= 359f) halfAngle = 55f * Mathf.Deg2Rad;

        float radius = range * RadiusFactor;
        float duration = Mathf.Max(0.05f, seconds);
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);

            float current = baseAngle + Mathf.Lerp(halfAngle, -halfAngle, t);
            Vector2 at = origin + new Vector2(Mathf.Cos(current), Mathf.Sin(current)) * radius;

            transform.position = new Vector3(at.x, at.y, 0f);

            // La punta mira hacia donde barre: el sprite apunta hacia arriba,
            // de ahí el -90.
            transform.rotation = Quaternion.Euler(0f, 0f,
                current * Mathf.Rad2Deg - 90f);

            // Entra creciendo y sale encogiendo, con el pico en el medio del
            // barrido: es lo que convierte un sprite que se mueve en un tajo.
            float swell = Mathf.Sin(t * Mathf.PI);
            transform.localScale = Vector3.one * (Scale * Mathf.Lerp(0.55f, 1f, swell));

            Color tint = art.color;
            tint.a = Mathf.Lerp(0.35f, 1f, swell);
            art.color = tint;

            yield return null;
        }

        Destroy(gameObject);
    }

    /// <summary>El MISMO dibujo que la daga del minijuego y que las dagas
    /// arrojadizas. Que salga de un solo lado es lo que hace que el jugador
    /// reconozca su arma en los tres sitios — y que retocarla las retoque
    /// todas.</summary>
    private static Sprite Blade()
    {
        if (shared == null) shared = ThrowingDaggersAbility.DaggerSprite;
        return shared;
    }
}
