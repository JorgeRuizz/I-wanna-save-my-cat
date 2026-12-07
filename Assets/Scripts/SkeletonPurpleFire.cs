using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// La bola de fuego púrpura del Esqueleto y su campo de 3×3.
///
/// ====================== QUE ES ======================
///
/// Pedido (L2-02): "una bola de fuego púrpura eléctrica, de tamaño medio, que
/// caiga con gravedad visual hacia una celda del piso. Al aterrizar crea un
/// campo de fuego púrpura de 3×3 celdas; usa el sprite, duración, animación y
/// lógica de fuego de piso existentes con una paleta morada, sin crear un
/// segundo sistema de daño de fuego. El punto de caída debe recibir un aviso
/// legible antes del impacto y coincidir exactamente con la celda donde
/// aparece el campo."
///
/// Y la otra mitad: el Esqueleto intercepta las flechas de Luz y de Vórtice
/// que entran en ese mismo 3×3 alrededor suyo, y responde soltando el ataque
/// sobre su propia celda.
///
/// ====================== LO QUE NO SE REINVENTO ======================
///
/// - El FUEGO es `FirePatch`, el mismo que la Tormenta de Fuego, con un tinte
///   y una marca (ver `FirePatch.PurpleGlow`). No hay un segundo sistema de
///   daño por llama.
/// - La CAIDA es la misma idea que `Fireball`: cae en vertical hacia una `y`
///   de aterrizaje. No se reusa esa clase porque está atada a
///   `FirestormAttack` —necesita un `storm` para colocar su llama— y el
///   Esqueleto no tiene tormenta.
/// - La DETECCION de flechas es el patrón de la Araña
///   (`SpiderAI.GuardAgainstLightArrows`): un `OverlapCircleNonAlloc`, un
///   conjunto de flechas ya respondidas y `ArrowType`, nunca el color ni el
///   nombre del objeto.
/// </summary>
public class SkeletonPurpleFire : MonoBehaviour
{
    /// <summary>El lado del campo, en celdas. Tres, que es lo pedido — y es
    /// también el alcance de la intercepción, porque son la misma figura: lo
    /// que el Esqueleto defiende es lo que después va a quemar.</summary>
    private const int FieldSide = 3;

    /// <summary>Desde qué altura cae la bola. Lo bastante alto para que se vea
    /// venir y se pueda salir de las tres celdas.</summary>
    private const float DropHeight = 6f;

    private const float FallSpeed = 9f;

    /// <summary>Cuánto dura cada llama del campo. El mismo rango que la
    /// Tormenta usa para las suyas, para que el fuego del piso dure lo mismo
    /// venga de donde venga.</summary>
    private static readonly Vector2 FlameLifeRange = new Vector2(3.5f, 5f);

    private const float TickInterval = 0.6f;
    private const float DamageRadius = 0.55f;
    private const int MinDamage = 2;
    private const int MaxDamage = 4;
    /// <summary>EL DEFECTO REPORTADO: estaba en 7, o sea POR ENCIMA del
    /// jugador (4). El fuego morado le tapaba el cuerpo mientras se quemaba.
    /// No había comentario que justificara el 7; era un número suelto.</summary>
    private const int FlameSortingOrder = GroundDepth.FlameOrder;

    /// <summary>Lo que tiene que esperar entre una respuesta y la siguiente.
    ///
    /// Existe por lo que el pedido llama "una recuperación mínima para que la
    /// misma flecha no dispare el ataque repetidamente": una ráfaga de
    /// Tridente son tres flechas en el mismo cuadro, y sin esto el Esqueleto
    /// soltaría tres campos encimados.</summary>
    private const float AnswerCooldown = 1.2f;

    private static readonly Collider2D[] guardBuffer = new Collider2D[16];

    /// <summary>Las flechas a las que este Esqueleto ya respondió. Sin esto,
    /// una flecha lenta cruzando el área dispararía una respuesta por cuadro.
    /// Mismo criterio que `SpiderAI.answeredArrows`.</summary>
    private readonly HashSet<Arrow> answered = new HashSet<Arrow>();

    private float answerCooldownLeft;

    private Health health;
    private GoblinAI body;
    private Tilemap grid;

    private void Awake()
    {
        health = GetComponent<Health>();
        body = GetComponent<GoblinAI>();

        Tilemap[] maps = GridPathfinder.SceneObstacles();
        grid = maps != null && maps.Length > 0 ? maps[0] : null;
    }

    private void Update()
    {
        if (answerCooldownLeft > 0f) answerCooldownLeft -= Time.deltaTime;

        if (!CanAct()) return;

        GuardAgainstLightArrows();
    }

    /// <summary>Si puede hacer algo ahora mismo.
    ///
    /// "Si el esqueleto está muerto, retirándose o deshabilitado, no debe
    /// interceptar" — textual del pedido. Un Esqueleto convertido tampoco: un
    /// aliado no se defiende de las flechas del jugador, que es el mismo
    /// criterio que ya usa la Araña.</summary>
    private bool CanAct()
    {
        if (health == null || health.CurrentHealth <= 0) return false;
        if (body != null && (body.IsConvertedAlly || body.IsBeingTamed)) return false;

        return !PeacefulMode.Active;
    }

    private void GuardAgainstLightArrows()
    {
        if (answerCooldownLeft > 0f) return;

        // El radio que cubre las tres celdas: una y media desde el centro.
        float reach = FieldSide * 0.5f;

        int count = Physics2D.OverlapCircleNonAlloc(transform.position, reach, guardBuffer);

        for (int i = 0; i < count; i++)
        {
            Collider2D hit = guardBuffer[i];
            guardBuffer[i] = null;
            if (hit == null) continue;

            Arrow arrow = hit.GetComponent<Arrow>();
            if (arrow == null) continue;

            // POR TIPO, nunca por color ni por nombre: es lo que el pedido
            // pide con todas las letras.
            if (arrow.Type != ArrowType.Luz && arrow.Type != ArrowType.Vortice) continue;

            // Una sola respuesta por flecha, aunque pase varios cuadros
            // adentro del área.
            if (!answered.Add(arrow)) continue;

            PruneAnswered();

            // Se la traga sin que ejecute nada de lo suyo: ni conversión, ni
            // vórtice, ni explosión.
            if (!arrow.ConsumeWithoutImpact()) continue;

            answerCooldownLeft = AnswerCooldown;

            // Y responde sobre su propia celda, que es el área que estaba
            // defendiendo.
            DropOn(transform.position);
            return;
        }
    }

    /// <summary>Saca del conjunto las flechas que ya no existen.
    ///
    /// Sin esto el conjunto crece toda la partida con referencias a objetos
    /// destruidos. Se limpia al responder y no cada cuadro: responder es raro
    /// y recorrer el conjunto no lo es.</summary>
    private void PruneAnswered()
    {
        answered.RemoveWhere(a => a == null);
    }

    /// <summary>Tira la bola sobre la celda que contiene ese punto.</summary>
    public void DropOn(Vector2 worldPoint)
    {
        if (!CanAct()) return;

        Vector2 target = grid != null
            ? (Vector2)grid.GetCellCenterWorld(grid.WorldToCell(worldPoint))
            : worldPoint;

        PurpleFireball.Create(target, DropHeight, FallSpeed, this);
    }

    /// <summary>El aviso: el cuadrado de tres por tres que va a arder.
    ///
    /// Se dibuja en las MISMAS celdas donde después nacen las llamas —las dos
    /// cosas salen de `CellsAround`— así que el aviso no puede mentir sobre
    /// dónde cae, que es lo que el pedido exige ("coincidir exactamente con la
    /// celda donde aparece el campo").</summary>
    public void ShowWarning(Vector2 center, float seconds)
    {
        foreach (Vector2 cell in CellsAround(center))
        {
            FireWarningMark.Show(cell, seconds, FirePatch.PurpleGlow);
        }
    }

    /// <summary>Prende el campo. Lo llama la bola al tocar el piso.</summary>
    public void Land(Vector2 center)
    {
        foreach (Vector2 cell in CellsAround(center))
        {
            float life = Random.Range(FlameLifeRange.x, FlameLifeRange.y);

            FirePatch.Create(cell, life, TickInterval, DamageRadius,
                MinDamage, MaxDamage, FlameSortingOrder,
                StormSpriteFactory.PurpleFlameFrames, FirePatch.PurpleGlow, true);
        }

        ArrowFx.Burst(center, 26, FirePatch.PurpleGlow, 0.14f, 0.5f, 1.2f);
    }

    /// <summary>Las nueve celdas, saltando las que no pueden arder.
    ///
    /// El juez es `GridPathfinder.IsWalkableWorld`, el mismo embudo de "acá se
    /// puede estar" de todo el proyecto: una llama adentro de un muro se ve
    /// como un error y no quema a nadie.</summary>
    private IEnumerable<Vector2> CellsAround(Vector2 center)
    {
        if (grid == null)
        {
            yield return center;
            yield break;
        }

        Vector3Int middle = grid.WorldToCell(center);
        int half = FieldSide / 2;

        Tilemap[] maps = GridPathfinder.SceneObstacles();

        for (int x = -half; x <= half; x++)
        {
            for (int y = -half; y <= half; y++)
            {
                Vector3 at = grid.GetCellCenterWorld(
                    new Vector3Int(middle.x + x, middle.y + y, middle.z));

                if (!GridPathfinder.IsWalkableWorld(at, maps)) continue;

                yield return at;
            }
        }
    }
}

/// <summary>La bola púrpura cayendo.
///
/// Calcada de `Fireball` —misma caída vertical, mismo chequeo de aterrizaje—
/// con dos diferencias: su dueño es el Esqueleto y no una tormenta, y pinta
/// el aviso del 3×3 apenas nace, para que el jugador tenga todo el vuelo para
/// salirse.</summary>
public class PurpleFireball : MonoBehaviour
{
    private float landingY;
    private float fallSpeed;
    private float spin;
    private SkeletonPurpleFire owner;
    private Vector2 target;

    public static PurpleFireball Create(Vector2 landing, float height,
        float speed, SkeletonPurpleFire owner)
    {
        GameObject obj = new GameObject("BolaDeFuegoPurpura");
        obj.transform.position = new Vector3(landing.x, landing.y + height, 0f);

        SpriteRenderer art = obj.AddComponent<SpriteRenderer>();
        // LA BOLA MORADA ES OTRO SPRITE, no la naranja teñida: ver el porqué
        // en `FirePatch` ("cuadros propios, no un tinte encima").
        art.sprite = StormSpriteFactory.PurpleFireball;
        art.color = Color.white;
        art.sortingOrder = FirestormAttack.FireballSortingOrder;

        // De tamaño medio, que es lo pedido: una vez y media la bola de la
        // Tormenta, para que se lea como "la grande" sin tapar las tres
        // celdas que va a quemar.
        obj.transform.localScale = Vector3.one * 1.5f;

        PurpleFireball ball = obj.AddComponent<PurpleFireball>();
        ball.landingY = landing.y;
        ball.target = landing;
        ball.fallSpeed = speed;
        ball.owner = owner;
        ball.spin = Random.Range(-120f, 120f);

        // EL AVISO SALE CON LA BOLA, no antes ni después: el tiempo de aviso
        // ES el tiempo de caída, así que no hay forma de que uno dure más que
        // el otro ni de que la bola caiga sobre celdas que nadie marcó.
        if (owner != null) owner.ShowWarning(landing, height / Mathf.Max(0.1f, speed));

        return ball;
    }

    private void Update()
    {
        Vector3 at = transform.position;
        at.y -= fallSpeed * Time.deltaTime;
        transform.position = at;
        transform.Rotate(0f, 0f, spin * Time.deltaTime);

        if (Random.value < 0.6f)
        {
            ArrowFx.Burst(at, 1, FirePatch.PurpleGlow, 0.1f, 0.25f, 0.08f);
        }

        if (at.y > landingY) return;

        // Si al Esqueleto lo mataron durante la caída, la bola igual aterriza:
        // ya estaba en el aire y el aviso ya se mostró. Lo que no puede es
        // crear el campo sin dueño, así que se usa el aviso que ya se pintó.
        if (owner != null) owner.Land(target);

        Destroy(gameObject);
    }
}

/// <summary>La marca que avisa que esa celda va a arder.
///
/// ====================== POR QUE UNA CELDA Y NO UN ANILLO ======================
///
/// El aviso del Meteoro es un anillo que crece (`MeteorRainAbility`), y para
/// un impacto redondo esta bien. Este campo es un CUADRADO de celdas, y un
/// anillo sobre un cuadrado deja esquinas afuera: el jugador se para en una
/// esquina que el aviso no cubria y se quema igual. Una marca por celda dice
/// exactamente lo que va a pasar.
///
/// Vive en este archivo y no en uno propio por lo mismo que `Fireball` vive
/// adentro de `FirestormAttack`: es una pieza de ESTE ataque y no una cosa
/// que alguien mas vaya a usar.
public class FireWarningMark : MonoBehaviour
{
    private float remaining;
    private float total;
    private SpriteRenderer art;

    public static void Show(Vector2 cellCenter, float seconds, Color tint)
    {
        GameObject obj = new GameObject("AvisoDeFuego");
        obj.transform.position = new Vector3(cellCenter.x, cellCenter.y, 0f);

        SpriteRenderer art = obj.AddComponent<SpriteRenderer>();
        art.sprite = CellSprite;
        art.color = new Color(tint.r, tint.g, tint.b, 0.25f);

        // Debajo de todo lo que camina: es una marca en el piso.
        art.sortingOrder = GroundDepth.GroundOrder - 2;

        FireWarningMark mark = obj.AddComponent<FireWarningMark>();
        mark.art = art;
        mark.total = Mathf.Max(0.05f, seconds);
        mark.remaining = mark.total;
    }

    private void Update()
    {
        remaining -= Time.deltaTime;

        if (remaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        if (art == null) return;

        // Parpadea cada vez mas rapido, igual que el aviso del Meteoro: es la
        // forma en que este juego dice "ya viene".
        float frac = 1f - Mathf.Clamp01(remaining / total);
        float pulse = Mathf.PingPong(frac * Mathf.Lerp(4f, 10f, frac), 1f);

        Color c = art.color;
        c.a = Mathf.Lerp(0.18f, 0.6f, pulse);
        art.color = c;
    }

    private static Sprite cell;

    /// <summary>Un cuadrado hueco de una celda: el borde marcado y el centro
    /// vacio, para que se vea lo que hay debajo.</summary>
    private static Sprite CellSprite
    {
        get
        {
            if (cell != null) return cell;

            const int side = 16;
            Texture2D tex = ProceduralSpriteUtils.NewTransparentTexture(side);

            for (int i = 0; i < side; i++)
            {
                for (int borde = 0; borde < 2; borde++)
                {
                    ProceduralSpriteUtils.SetPixelSafe(tex, side, i, borde, Color.white);
                    ProceduralSpriteUtils.SetPixelSafe(tex, side, i, side - 1 - borde, Color.white);
                    ProceduralSpriteUtils.SetPixelSafe(tex, side, borde, i, Color.white);
                    ProceduralSpriteUtils.SetPixelSafe(tex, side, side - 1 - borde, i, Color.white);
                }
            }

            tex.filterMode = FilterMode.Point;
            tex.Apply();

            cell = Sprite.Create(tex, new Rect(0, 0, side, side),
                new Vector2(0.5f, 0.5f), side);

            return cell;
        }
    }
}
