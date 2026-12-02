using UnityEngine;

/// <summary>
/// El rastro de chispas que deja el Centro de Energía cuando lo golpea la
/// daga: la línea de lo que acaba de recorrer.
///
/// PARA QUÉ SIRVE, APARTE DE VERSE LINDO. En un juego de impulsos, el dato que
/// el jugador necesita para mejorar no es dónde está la bola: es POR DÓNDE
/// PASÓ. Un golpe que sale desviado se corrige la próxima vez solo si se
/// puede ver la curva que hizo — y en un pasillo con rebotes, ver el ángulo
/// con el que salió de la pared vale más que cualquier número.
///
/// LAS CHISPAS SE QUEDAN DONDE CAEN, no siguen a la bola. Un rastro que se
/// arrastra detrás es una cola; uno que se deposita es un CAMINO. La
/// diferencia es justo la que se pidió: tiene que verse la trayectoria, no un
/// adorno pegado al objeto.
///
/// ====================== POR QUÉ NO ESTORBA LA VISTA ======================
///
/// Se pidió expresamente que no tapen los obstáculos, y eso se consigue con
/// tres frenos y no con bajar el brillo a ciegas:
///
/// 1. **Se cuentan por DISTANCIA, no por tiempo.** Una chispa cada 0.22
///    casillas: una bola lenta deja pocas y una rápida deja la misma cantidad
///    por metro. Por tiempo, una bola casi parada escupiría un montón de
///    chispas apiladas en el mismo lugar — que es exactamente la mancha que
///    taparía un hueco.
/// 2. **Se apagan en 0.38 segundos**, menos de lo que tarda un golpe en
///    gastarse (0.69). Así el rastro siempre muestra el impulso ACTUAL y
///    nunca se acumula con el anterior.
/// 3. **Son chicas y nunca opacas.** Nacen al 70% de alpha y se encogen
///    mientras se apagan, así que lo que haya debajo se sigue leyendo incluso
///    en el instante más brillante.
///
/// Y SOLO DIBUJAN MIENTRAS LA BOLA SE MUEVE DE VERDAD. Por debajo de una
/// velocidad mínima deja de soltar chispas: una bola detenida no tiene
/// trayectoria que mostrar, y un charco de chispas quietas sobre el Centro es
/// la peor forma de tapar lo que está pisando.
///
/// SIN BASURA PARA EL RECOLECTOR. Las chispas son un anillo de objetos que se
/// crean una vez y se reciclan. Crear y destruir cuarenta sprites por segundo
/// durante cinco minutos es la clase de cosa que no se nota hasta que el juego
/// tironea.
/// </summary>
public class AbilityBookSparkTrail : MonoBehaviour
{
    /// <summary>Cada cuántas casillas recorridas cae una chispa.</summary>
    private const float StepDistance = 0.22f;

    /// <summary>Lo que tarda una chispa en apagarse del todo.</summary>
    private const float Life = 0.38f;

    /// <summary>Cuántas chispas puede haber a la vez. Con una cada 0.22
    /// casillas y 0.38 segundos de vida, una bola a tope (11 casillas por
    /// segundo) tiene unas 19 encendidas; cuarenta es el doble, que alcanza de
    /// sobra y hace que el anillo nunca pise una chispa viva.</summary>
    private const int Capacity = 40;

    /// <summary>Por debajo de esto no se dibuja nada: no hay trayectoria que
    /// mostrar.</summary>
    private const float MinSpeed = 0.6f;

    /// <summary>El azul eléctrico del Centro. Es el mismo del estallido que ya
    /// sale al golpear (ver `AbilityBookBall.Hit`), así que el golpe y su
    /// rastro se leen como una sola cosa.</summary>
    private static readonly Color SparkColor = new Color(0.78f, 0.90f, 1f);

    private Transform target;
    private Rigidbody2D body;

    private SpriteRenderer[] sparks;
    private float[] born;
    private int next;

    private Vector2 lastDrop;
    private bool dropped;

    public static AbilityBookSparkTrail Attach(Transform target, Transform parent)
    {
        if (target == null) return null;

        GameObject obj = new GameObject("RastroDeChispas");
        obj.transform.SetParent(parent, true);

        AbilityBookSparkTrail trail = obj.AddComponent<AbilityBookSparkTrail>();
        trail.target = target;
        trail.body = target.GetComponent<Rigidbody2D>();
        trail.Build();

        return trail;
    }

    private void Build()
    {
        sparks = new SpriteRenderer[Capacity];
        born = new float[Capacity];

        for (int i = 0; i < Capacity; i++)
        {
            GameObject obj = new GameObject("Chispa");
            obj.transform.SetParent(transform, false);

            SpriteRenderer renderer = obj.AddComponent<SpriteRenderer>();

            // La misma chispa que usa el resto del juego: no hay arte nuevo.
            renderer.sprite = GlowSpriteFactory.Spark;

            // DEBAJO DE LA BOLA (orden 5) Y ENCIMA DEL PISO. Por encima de la
            // bola, el rastro le taparía la cara al Centro justo cuando el
            // jugador lo está siguiendo.
            renderer.sortingOrder = 3;
            renderer.enabled = false;

            sparks[i] = renderer;
            born[i] = -999f;
        }
    }

    private void Update()
    {
        Fade();

        if (target == null) return;

        Vector2 at = target.position;

        if (!dropped)
        {
            lastDrop = at;
            dropped = true;
            return;
        }

        // Quieta no deja rastro.
        if (body != null && body.velocity.magnitude < MinSpeed)
        {
            lastDrop = at;
            return;
        }

        // UNA CHISPA POR TRAMO RECORRIDO. El `while` cubre el caso de un
        // cuadro largo en el que la bola avanzó varios tramos de una: sin él,
        // una bola rápida dejaría el rastro cortado en pedazos.
        while ((at - lastDrop).sqrMagnitude >= StepDistance * StepDistance)
        {
            lastDrop = Vector2.MoveTowards(lastDrop, at, StepDistance);
            Drop(lastDrop);
        }
    }

    private void Drop(Vector2 at)
    {
        SpriteRenderer spark = sparks[next];

        // Un temblor chico: un rastro de puntos perfectamente alineados se ve
        // como una regla, y lo que esto representa es electricidad.
        spark.transform.position = at + Random.insideUnitCircle * 0.08f;
        spark.transform.localScale = Vector3.one * Random.Range(0.1f, 0.16f);
        spark.enabled = true;

        born[next] = BalanceMiniGame.ChallengeTime;
        next = (next + 1) % Capacity;
    }

    private void Fade()
    {
        float now = BalanceMiniGame.ChallengeTime;

        for (int i = 0; i < Capacity; i++)
        {
            SpriteRenderer spark = sparks[i];
            if (spark == null || !spark.enabled) continue;

            float age = (now - born[i]) / Life;

            if (age >= 1f)
            {
                spark.enabled = false;
                continue;
            }

            float left = 1f - age;

            // Se apaga y se encoge a la vez. Solo apagándose, la chispa se
            // queda del mismo tamaño hasta desaparecer de golpe; encogiendo
            // también, se consume.
            spark.color = new Color(SparkColor.r, SparkColor.g, SparkColor.b, left * 0.7f);
            spark.transform.localScale = Vector3.one * (0.16f * left + 0.04f);
        }
    }

    /// <summary>Corta el rastro de un saque. Lo usa la reaparición: la bola
    /// vuelve al principio del recorrido y una línea de chispas cruzando medio
    /// mapa hasta donde se cayó no es una trayectoria, es un error de
    /// dibujo.</summary>
    public void Cut()
    {
        dropped = false;

        for (int i = 0; i < Capacity; i++)
        {
            if (sparks[i] != null) sparks[i].enabled = false;
        }
    }
}
