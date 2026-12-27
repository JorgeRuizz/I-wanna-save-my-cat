using UnityEngine;

/// <summary>
/// La línea de puntitos que muestra a dónde va a salir la bola, como en un
/// billar.
///
/// ====================== POR QUÉ HACE FALTA ======================
///
/// Pedido: "que tenga ayuda visual que indique posible trayectoria si player
/// golpea al centro de ciertos ángulos, para facilitar el apuntado y que se
/// vaya acostumbrando con esta ayuda, como si fuera un billar que te dice
/// dónde va a rebotar la pelota".
///
/// El golpe de este minijuego no es "mover a la izquierda": es un taco. La
/// dirección sale de dónde está el ratón respecto de la bola, la bola sale a
/// once casillas por segundo y frena sola, y los rebotes salen del material
/// —no de ninguna cuenta— así que raspar una pared de costado casi no cuesta y
/// chocarla de frente sí. Todo eso es correcto y ninguno se ve ANTES de pegar.
/// El jugador apunta a ciegas y aprende por prueba y error.
///
/// ====================== NO ES UNA ESTIMACIÓN: ES LA MISMA FÍSICA ======================
///
/// Lo que se dibuja no es una línea recta ni una aproximación: es la misma
/// cuenta que va a correr de verdad.
///
///   - Sale a `AbilityBookBall.HitSpeed`, igual que el golpe.
///   - Frena con el rozamiento del suelo que pisa cada tramo — y si hay nieve,
///     con el de la nieve, que es cuatro veces menor (ver `SnowDrag`): la línea
///     se estira sola sobre hielo, que es justo lo que al jugador lo sorprende.
///   - Choca con `Physics2D.CircleCast` usando el MISMO radio del cuerpo de la
///     bola (`FootprintRadius`), así que roza donde la bola roza.
///   - Y rebota amortiguando la componente NORMAL con la misma `bounciness`
///     del material, dejando la tangencial intacta.
///
/// Si mañana se cambia la velocidad del golpe o el rozamiento, la línea cambia
/// con ellos: no hay un segundo juego de números que se pueda desfasar.
///
/// ====================== Y ES UNA AYUDA, NO UNA SOLUCIÓN ======================
///
/// Se dibuja con puntos espaciados y se va destiñendo con la distancia: el
/// primer tramo se ve nítido y el final apenas se insinúa. Eso es deliberado —
/// el pedido quiere que el jugador "se vaya acostumbrando", y una línea sólida
/// hasta el último rebote convierte el minijuego en seguir una guía. Lo que se
/// promete con confianza es el primer tramo, que es el que depende del ángulo
/// que el jugador está eligiendo ahora mismo.
/// </summary>
public sealed class MiniGameAimGuide : MonoBehaviour
{
    /// <summary>Cuántos puntos se dibujan como mucho. Es también el techo del
    /// costo: son los mismos objetos reusados cada cuadro, nunca se crean ni
    /// se destruyen mientras el minijuego vive.</summary>
    private const int MaxDots = 26;

    /// <summary>Cada cuántas casillas va un punto. Separados a propósito: una
    /// línea continua se lee como un riel por el que la bola va a ir sí o sí,
    /// y esto es una predicción.</summary>
    private const float DotSpacing = 0.34f;

    /// <summary>Cuántos rebotes se calculan. Tres alcanza: con el rozamiento
    /// de este mapa la bola rara vez llega al cuarto, y cada rebote extra es
    /// una promesa menos confiable.</summary>
    private const int MaxBounces = 3;

    private const float DotSize = 0.1f;

    private static readonly Color NearColor = new Color(1f, 0.92f, 0.55f, 0.95f);
    private static readonly Color FarColor = new Color(1f, 0.55f, 0.25f, 0.18f);

    private SpriteRenderer[] dots;
    private AbilityBookBall ball;
    private AbilityBookMiniMap map;
    private float bounciness = 0.75f;
    private int wallMask;

    public static MiniGameAimGuide Create(Transform parent, AbilityBookBall ball,
        AbilityBookMiniMap map, float bounciness)
    {
        GameObject obj = new GameObject("GuiaDeTiro");
        obj.transform.SetParent(parent, false);

        MiniGameAimGuide guide = obj.AddComponent<MiniGameAimGuide>();
        guide.ball = ball;
        guide.map = map;
        guide.bounciness = bounciness;
        guide.Build();

        return guide;
    }

    private void Build()
    {
        // TODOS LOS PUNTOS SE CREAN DE UNA Y SE REUSAN. Esto corre cada cuadro
        // mientras el jugador apunta; crear y destruir veintiséis objetos por
        // cuadro sería basura para el recolector en un minijuego que ya corre
        // con el mundo en cámara lenta.
        dots = new SpriteRenderer[MaxDots];

        for (int i = 0; i < MaxDots; i++)
        {
            GameObject dot = new GameObject("Punto");
            dot.transform.SetParent(transform, false);
            dot.transform.localScale = Vector3.one * DotSize;

            SpriteRenderer art = dot.AddComponent<SpriteRenderer>();
            art.sprite = ArrowFx.SquareSprite;

            // Debajo de la daga (8) y de la bola, por encima del piso: la guía
            // acompaña, no tapa.
            art.sortingOrder = 7;
            art.enabled = false;

            dots[i] = art;
        }

        // Las paredes del minijuego son las mismas con las que choca la bola.
        // Se pregunta por capas y no por nombre para que el día que el mapa
        // agregue un obstáculo nuevo, la guía lo vea sin enterarse.
        wallMask = Physics2D.DefaultRaycastLayers;
    }

    public void Hide()
    {
        if (dots == null) return;

        for (int i = 0; i < dots.Length; i++)
        {
            if (dots[i] != null && dots[i].enabled) dots[i].enabled = false;
        }
    }

    /// <summary>Dibuja la trayectoria que dejaría un golpe en esa dirección.
    /// La llama la daga cada cuadro mientras el golpe sea posible.</summary>
    public void Show(Vector2 direction)
    {
        if (ball == null || dots == null || direction.sqrMagnitude < 0.0001f)
        {
            Hide();
            return;
        }

        Vector2 at = ball.transform.position;
        Vector2 heading = direction.normalized;

        float speed = AbilityBookBall.HitSpeed;
        int drawn = 0;
        int bounces = 0;
        float sinceLastDot = 0f;

        // ====================== LA SEPARACION SE ESTIRA CON EL TIRO ======================
        //
        // Con una separacion fija, los veintiseis puntos cubren 8.8 casillas —
        // y sobre NIEVE la bola recorre 17.3, porque ahi el rozamiento es
        // cuatro veces menor. O sea que la guia se cortaba a mitad de camino
        // justo donde mas falta hace: el tiro sobre hielo es el que sorprende.
        //
        // Separandolos segun lo que el tiro vaya a durar, los mismos puntos
        // llegan siempre hasta el final. Y que queden mas ralos sobre nieve no
        // es un defecto: un tiro largo ES menos preciso, y la linea rala lo
        // dice sin escribirlo.
        float totalRunway = speed * speed / (2f * DragAt(at));
        float spacing = Mathf.Max(DotSpacing, totalRunway / MaxDots);

        while (drawn < MaxDots && bounces <= MaxBounces && speed > 0.2f)
        {
            // LO QUE LE QUEDA DE RECORRIDO A ESTA VELOCIDAD. Con rozamiento
            // lineal —que es el que usa la bola— la distancia hasta frenar es
            // v al cuadrado sobre dos por el rozamiento. No es una constante:
            // sobre nieve el rozamiento es cuatro veces menor y la bola llega
            // cuatro veces más lejos.
            float drag = DragAt(at);
            float runway = speed * speed / (2f * drag);
            if (runway < 0.01f) break;

            RaycastHit2D hit = Physics2D.CircleCast(at, AbilityBookBall.FootprintRadius,
                heading, runway, wallMask);

            float travelled = hit.collider != null ? hit.distance : runway;

            // Los puntos de este tramo.
            float walked = 0f;
            while (walked < travelled && drawn < MaxDots)
            {
                float step = spacing - sinceLastDot;
                if (walked + step > travelled) break;

                walked += step;
                sinceLastDot = 0f;

                Vector2 point = at + heading * walked;
                PlaceDot(drawn, point, drawn / (float)MaxDots);
                drawn++;
            }

            sinceLastDot += travelled - walked;

            if (hit.collider == null) break;

            // ====================== EL REBOTE, COMO EL DEL MATERIAL ======================
            //
            // La componente NORMAL se amortigua con la `bounciness` del
            // material de la bola y la TANGENCIAL queda intacta (rozamiento
            // cero). Por eso un roce de costado casi no cuesta y un choque de
            // frente sí — y por eso el ángulo sale correcto sin ninguna regla
            // aparte. Es la misma cuenta que hace Unity, escrita acá para
            // poder adelantarla.
            at = at + heading * travelled;

            Vector2 normal = hit.normal;
            float into = Vector2.Dot(heading, normal);

            Vector2 tangent = heading - normal * into;
            Vector2 bounced = tangent - normal * (into * bounciness);

            if (bounced.sqrMagnitude < 0.0001f) break;

            // La velocidad que sobrevive al choque es la del vector que queda:
            // de frente se pierde casi todo, de costado casi nada.
            speed *= bounced.magnitude;
            heading = bounced.normalized;

            // Y se despega un pelo de la pared, que si no el siguiente
            // `CircleCast` arranca tocándola y devuelve distancia cero para
            // siempre.
            at += normal * 0.02f;

            bounces++;
        }

        for (int i = drawn; i < MaxDots; i++)
        {
            if (dots[i] != null && dots[i].enabled) dots[i].enabled = false;
        }
    }

    private void PlaceDot(int index, Vector2 at, float fade)
    {
        SpriteRenderer dot = dots[index];
        if (dot == null) return;

        dot.transform.position = new Vector3(at.x, at.y, 0f);
        dot.color = Color.Lerp(NearColor, FarColor, fade);

        if (!dot.enabled) dot.enabled = true;
    }

    /// <summary>El rozamiento del suelo que se pisa en ese punto. Es el mismo
    /// que la bola consulta cada cuadro (ver `AbilityBookBall.FixedUpdate`):
    /// si hay nieve, frena cuatro veces menos.</summary>
    private float DragAt(Vector2 point)
    {
        bool snow = map != null && map.HasSnow(point);

        return snow ? AbilityBookBall.SnowDragValue : AbilityBookBall.GroundDragValue;
    }
}
