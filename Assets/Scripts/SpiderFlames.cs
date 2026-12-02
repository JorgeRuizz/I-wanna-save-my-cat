using UnityEngine;

/// <summary>
/// El fuego de la Araña de Lava: el cuerpo al rojo y llamas saliendo de las
/// patas.
///
/// POR QUE LAS PATAS Y NO SOLO EL CUERPO. Porque la Araña SON las patas — el
/// núcleo es un punto chico del que salen (ver `SpiderSpawner`), y casi todo
/// lo que ocupa en pantalla es el alcance de las ocho. Un fuego que sale solo
/// del centro deja ardiendo justamente la parte que menos se ve, y la silueta
/// —que es lo que el jugador reconoce de lejos— queda igual que la de la araña
/// normal. Encendiendo los pies, lo que arde es la forma.
///
/// VAN DE A UNA, POR TURNO, Y NO LAS OCHO JUNTAS. Dos motivos y los dos
/// importan:
///
///  - Se ve mejor. Ocho llamas pulsando al mismo tiempo son un parpadeo; una
///    llama que va saltando de pata en pata se lee como fuego recorriéndola, y
///    de paso delata hacia dónde está caminando.
///  - Y cuesta lo mismo siempre. Si cada pata tirara sus propias partículas, el
///    costo de la Araña se multiplicaría por ocho justo cuando más cosas pasan
///    en pantalla. Por turnos, agregar patas no cambiaría nada.
///
/// NO HACE DANIO. Esto es puramente el dibujo; lo que quema es la tela (ver
/// `WebPatch`) y el golpe (ver `GoblinAI.appliesBurnOnHit`). Separados a
/// propósito: un efecto visual que además lastima es imposible de balancear
/// sin romper cómo se ve, y uno que lastima sin verse es peor todavía.
/// </summary>
[DisallowMultipleComponent]
public class SpiderFlames : MonoBehaviour
{
    private static readonly Color BodyHot = new Color(1f, 0.38f, 0.08f);
    private static readonly Color BodyCool = new Color(0.78f, 0.13f, 0.04f);

    private static readonly Color LegHip = new Color(1f, 0.45f, 0.1f);
    private static readonly Color LegFoot = new Color(1f, 0.82f, 0.3f);

    private static readonly Color FlameColor = new Color(1f, 0.55f, 0.12f);

    /// <summary>Cada cuánto salta la llama de una pata a la siguiente, de
    /// apagada a encendida del todo.
    ///
    /// Rápido incluso en lo más bajo: con ocho patas, un salto cada medio
    /// segundo daría una vuelta completa cada cuatro — demasiado lento para
    /// leerse como fuego, se vería como luces de navidad.</summary>
    private static readonly Vector2 FootIntervalRange = new Vector2(0.14f, 0.05f);

    private static readonly Vector2 BodyIntervalRange = new Vector2(0.3f, 0.12f);

    /// <summary>Lo arma encima de una Araña. `intensity` va de 0 a 1 y la
    /// escribe quien la viste, ya escalada por la ronda (ver
    /// `SpiderAI.MakeLavaVariant`): así el fuego que se VE y el que QUEMA
    /// crecen juntos, que es lo que permite que mirarla alcance para saber
    /// cuánto duele.</summary>
    public static SpiderFlames Ensure(GameObject spider, float intensity)
    {
        if (spider == null) return null;

        SpiderFlames flames = spider.GetComponent<SpiderFlames>();
        if (flames == null) flames = spider.AddComponent<SpiderFlames>();

        flames.intensity = Mathf.Clamp01(intensity);
        flames.ApplyTint();

        return flames;
    }

    private float intensity = 1f;

    private SpiderLegs legs;
    private SpriteRenderer body;

    private float footTimer;
    private float bodyTimer;
    private int nextFoot;

    private void Awake()
    {
        legs = GetComponent<SpiderLegs>();
        body = GetComponent<SpriteRenderer>();
    }

    private void ApplyTint()
    {
        if (legs == null) legs = GetComponent<SpiderLegs>();
        if (body == null) body = GetComponent<SpriteRenderer>();

        // Las patas van de naranja en la cadera a amarillo en la punta: el
        // mismo degradado que tiene una brasa de verdad, y además hace que las
        // puntas —lo más fino del dibujo— no se pierdan contra el piso.
        if (legs != null) legs.Tint(LegHip, LegFoot);
    }

    private void Update()
    {
        // EL CUERPO LATE ENTRE DOS ROJOS en vez de quedarse fijo. Un color
        // plano se lee como "está pintada de rojo"; uno que respira, como algo
        // que está CALIENTE. Es la diferencia entre un tinte y un estado.
        if (body != null)
        {
            float pulse = Mathf.Sin(Time.time * 4.5f) * 0.5f + 0.5f;
            body.color = Color.Lerp(BodyCool, BodyHot, pulse * intensity);
        }

        UpdateFootFlames();
        UpdateBodyFlames();
    }

    private void UpdateFootFlames()
    {
        if (legs == null || legs.FootCount == 0) return;

        footTimer -= Time.deltaTime;
        if (footTimer > 0f) return;

        footTimer = Mathf.Lerp(FootIntervalRange.x, FootIntervalRange.y, intensity);

        // Por turno, dando la vuelta. Ver el comentario de la clase.
        nextFoot = (nextFoot + 1) % legs.FootCount;

        ArrowFx.Burst(legs.FootPosition(nextFoot),
            Mathf.Max(1, Mathf.RoundToInt(2f + intensity * 2f)),
            FlameColor, 0.09f, 0.3f, 0.12f);
    }

    private void UpdateBodyFlames()
    {
        bodyTimer -= Time.deltaTime;
        if (bodyTimer > 0f) return;

        bodyTimer = Mathf.Lerp(BodyIntervalRange.x, BodyIntervalRange.y, intensity);

        // Las del cuerpo suben un poco más y duran más que las de las patas:
        // así se lee una columna de calor saliendo del bulto, y no ocho
        // chispazos sueltos a la misma altura.
        ArrowFx.Burst((Vector2)transform.position + Vector2.up * 0.1f,
            Mathf.Max(2, Mathf.RoundToInt(3f + intensity * 4f)),
            FlameColor, 0.12f, 0.45f, 0.18f);
    }
}
