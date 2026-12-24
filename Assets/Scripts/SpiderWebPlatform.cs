using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// La telaraña "móvil": una tela grande que te EMPUJA hacia su centro.
///
/// ====================== NO ES LA BOMBA DE TELA ======================
///
/// La Araña ya suelta telas que queman y frenan (`WebPatch`). Esta no hace
/// daño: lo que hace es tirar. Pisarla es como caer en un embudo — te vas
/// yendo al medio solo, y cuanto más adentro, más fuerte tira.
///
/// LA DIFERENCIA QUE LA HACE INTERESANTE: moverse SIRVE. Quieto, te arrastra
/// hasta el centro y te deja ahí, servido. Caminando contra el tirón, salís —
/// con mucho esfuerzo, lento, peleándola, pero salís. Es lo contrario del
/// arpón (`SpiderHarpoonWeb`, del que no hay forma de zafar) y por eso los
/// dos juntos funcionan: uno castiga quedarse quieto y el otro castiga ser
/// predecible.
///
/// ====================== CÓMO SE HACE QUE "CUESTE" SIN TRABAR ======================
///
/// Dos fuerzas sumadas, y ninguna bloquea el movimiento:
///
/// - **El tirón al centro**, más fuerte cuanto más adentro estés. Es lo que
///   arrastra al que no se mueve.
/// - **La resistencia**, que frena al que sí se mueve (una fracción de su
///   velocidad). Es lo que hace que salir se sienta pesado.
///
/// Nunca se le quita el control al jugador: en todo momento sus teclas hacen
/// algo. Un área que directamente inmoviliza se lee como un bug; una que te
/// deja avanzar a paso de tortuga se lee como barro.
///
/// ====================== Y SE VE ======================
///
/// La tela late hacia adentro —los anillos se encogen y vuelven— así que el
/// sentido del tirón se entiende mirándola, sin tener que entrar. Mientras
/// hay alguien atrapado late más rápido y más fuerte: el dibujo cuenta lo que
/// está pasando.
/// </summary>
public class SpiderWebPlatform : MonoBehaviour
{
    // ---- los knobs ----

    /// <summary>Radio de la tela, en celdas. Grande: es una plataforma, no un
    /// charco.</summary>
    private const float Radius = 2.4f;
    private const float SmallWebLifetimeBonus = 3f;
    private static readonly List<SpiderWebPlatform> activeWebs =
        new List<SpiderWebPlatform>();

    /// <summary>Cuánto vive. Larga a propósito: lo que la hace peligrosa es
    /// que esté en medio del camino, y una que se evapora en dos segundos no
    /// cambia por dónde se camina.</summary>
    private const float Lifetime = 11f;

    /// <summary>La fuerza del tirón en el BORDE y en el CENTRO, en celdas por
    /// segundo. Crece hacia adentro: el embudo.
    ///
    /// ====================== ESTOS NUMEROS SALIERON DE MEDIR ======================
    ///
    /// La primera versión tenía 1.1 / 3.4 con `Stick` 0.55, y el simulador
    /// (`Tools/sim_lote2.py`, que integra el forcejeo real) mostró que el
    /// jugador NO PODÍA SALIR ni caminando: adentro avanzaba a 1.35 celdas
    /// por segundo contra un tirón de hasta 3.4. O sea que la tela
    /// inmovilizaba — exactamente lo contrario de lo pedido, que era "si
    /// player sí se mueve podrá safarse pero con mucha resistencia".
    ///
    /// Con 0.70 / 1.40 y `Stick` 0.45, salir desde el centro cuesta unos
    /// 3.8 segundos de caminar contra la corriente, y desde el borde algo
    /// más de un segundo. Cuesta, se nota, y se puede. Si se toca cualquiera
    /// de los tres, correr el simulador: las dos condiciones (el que camina
    /// sale, el que no se mueve es arrastrado) se pisan con facilidad.</summary>
    private const float PullAtEdge = 0.7f;
    private const float PullAtCenter = 1.4f;

    /// <summary>Cuánto FRENA, en el mismo lenguaje que el resto de las telas
    /// del juego (`WebField`): 0 es piso limpio y 1 sería clavado. 0.55 deja
    /// al jugador caminando a poco menos de la mitad — "cuesta mucho pero se
    /// puede". Entre la tela de un escupitajo (0.72) y nada, porque esta no
    /// está para frenar sino para que el TIRÓN se note. El valor exacto sale
    /// de la misma medición que el tirón — ver `PullAtEdge`.
    ///
    /// SE REGISTRA EN `WebField` Y NO SE INVENTA UN CANAL NUEVO. Es el
    /// sistema por el que el jugador ya se frena con las telas de la Araña
    /// (ver `PlayerController.WebSlowdown`), así que esta tela se comporta
    /// como las que el jugador ya conoce, y de paso no frena a quien la puso
    /// — la Araña no se atrapa en su propia plataforma.</summary>
    private const float Stick = 0.45f;

    /// <summary>Tan cerca del centro ya no tira más: si no, el atrapado
    /// vibraría cruzando el punto exacto una y otra vez.</summary>
    private const float DeadZone = 0.22f;

    // ====================== LA MISMA SEDA QUE EL RESTO ======================
    //
    // Esta tela se dibujaba con un blanco crema y con el sprite de
    // la tela de la Flecha, mientras que todo lo demás que teje la Araña —el
    // escupitajo, la bomba, el arpón— sale de `WebSpriteFactory` en rojo. Al
    // lado de las otras se veía como de otro juego.
    //
    // Ahora usa la tela grande de esa fábrica tal cual: el rojo y el dibujo
    // vienen del sprite, y el color del renderer solo aporta la
    // transparencia de piso.
    private static Color Silk => WebSpriteFactory.Strand;
    private static Color SilkTip => WebSpriteFactory.Bead;

    /// <summary>Lo transparente que va, por ser piso y no un objeto.</summary>
    private const float FloorAlpha = 0.55f;

    /// <summary>El diámetro con el que se DIBUJA, en unidades.
    ///
    /// Son 6 y no `Radius * 2` (4.8): el sprite blanco anterior medía 1.25
    /// unidades y se escalaba por 4.8, así que la tela siempre se dibujó un
    /// 25% más grande que el área que de verdad tira. Se conserva igual
    /// —emparejarla con `Radius` la encogería a la vista, y acá solo se vino
    /// a cambiar el color y el dibujo— pero queda anotado.</summary>
    private const float DrawnDiameter = 6f;

    /// <summary>Cuánto hay que escalar el sprite para medir `DrawnDiameter`.
    /// Se calcula del sprite y no a mano, así cambiar de tela no la
    /// redimensiona por accidente.</summary>
    private float baseScale = 1f;

    private SpriteRenderer art;
    private Transform player;
    private GameObject ownerObject;

    private float remaining;
    private float pulse;
    private float absorbFlash;
    private bool holding;
    private bool registered;

    public static SpiderWebPlatform Spawn(Vector2 at, GameObject owner)
    {
        if (owner != null && HasActiveFor(owner)) return null;

        GameObject obj = new GameObject("TelaranaMovil");
        obj.transform.position = at;

        SpiderWebPlatform web = obj.AddComponent<SpiderWebPlatform>();
        web.Build(owner);

        return web;
    }

    private void Build(GameObject owner)
    {
        ownerObject = owner;
        art = gameObject.AddComponent<SpriteRenderer>();
        art.sprite = WebSpriteFactory.Big;
        art.color = new Color(1f, 1f, 1f, FloorAlpha);

        // Debajo de los cuerpos: es piso, no un objeto. La banda 2 es la de
        // las trampas y las auras (ver `GroundDepth`).
        art.sortingOrder = 2;

        float spriteUnits = art.sprite != null ? art.sprite.bounds.size.x : 1f;
        baseScale = spriteUnits > 0.0001f ? DrawnDiameter / spriteUnits : 1f;
        transform.localScale = Vector3.one * baseScale;

        remaining = Lifetime;
        activeWebs.Add(this);

        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null) player = playerObject.transform;

        // La resistencia entra por el mismo canal que el resto de las telas.
        WebField.Register(transform.position, Radius, Stick, owner);
        registered = true;

        ArrowFx.Burst(transform.position, 22, Silk, 0.14f, 0.6f, Radius * 0.7f);
    }

    private void Update()
    {
        remaining -= Time.deltaTime;
        absorbFlash = Mathf.Max(0f, absorbFlash - Time.deltaTime);

        if (remaining <= 0f)
        {
            Release();
            Unregister();
            Destroy(gameObject);
            return;
        }

        Pull();
        Animate();
    }

    private void Pull()
    {
        if (player == null) return;

        Vector2 toCenter = (Vector2)transform.position - (Vector2)player.position;
        float distance = toCenter.magnitude;

        if (distance > Radius)
        {
            Release();
            return;
        }

        // La resistencia ya la aplica `WebField` sola; acá solo queda el
        // tirón, que es lo propio de esta tela.
        holding = true;

        if (distance <= DeadZone) return;

        // ---- el tirón: más fuerte cuanto más adentro ----
        float inward = 1f - Mathf.Clamp01(distance / Radius);
        float pull = Mathf.Lerp(PullAtEdge, PullAtCenter, inward);

        Vector2 step = toCenter.normalized * pull * Time.deltaTime;
        Vector2 next = (Vector2)player.position + step;

        player.position = new Vector3(next.x, next.y, player.position.z);
    }

    private void Release()
    {
        holding = false;
    }

    /// <summary>Saca la tela del registro de frenado. Si no se llamara, el
    /// piso seguiría pegajoso para siempre en ese círculo — con la tela ya
    /// borrada y nada en pantalla que lo explique.</summary>
    private void Unregister()
    {
        if (!registered) return;

        registered = false;
        WebField.Unregister(transform.position, Radius);
    }

    /// <summary>El latido hacia adentro: los anillos se encogen y vuelven, así
    /// que hacia dónde tira se entiende sin entrar. Con alguien adentro late
    /// más rápido y más marcado.</summary>
    private void Animate()
    {
        if (art == null) return;

        pulse += Time.deltaTime * (holding ? 5.2f : 2.1f);

        float wave = Mathf.Sin(pulse) * 0.5f + 0.5f;
        float depth = holding ? 0.14f : 0.06f;

        transform.localScale = Vector3.one * (baseScale * Mathf.Lerp(1f - depth, 1f, wave));
        transform.Rotate(0f, 0f, (holding ? 26f : 11f) * Time.deltaTime);

        // Se desvanece en su último segundo para que el final se vea venir.
        // El rojo lo pone el sprite; acá solo se baja la transparencia.
        float flash = Mathf.Clamp01(absorbFlash / 0.42f);
        Color tint = Color.Lerp(Color.white, SilkTip, flash);
        float baseAlpha = Mathf.Max(FloorAlpha, FloorAlpha * Mathf.Clamp01(remaining));
        tint.a = Mathf.Lerp(baseAlpha, 0.95f, flash);
        art.color = tint;
    }

    /// <summary>Evita crear una segunda telaraña grande para el mismo dueño.</summary>
    public static bool HasActiveFor(GameObject owner)
    {
        if (owner == null) return false;
        for (int i = activeWebs.Count - 1; i >= 0; i--)
        {
            SpiderWebPlatform web = activeWebs[i];
            if (web == null)
            {
                activeWebs.RemoveAt(i);
                continue;
            }
            if (web.ownerObject == owner) return true;
        }
        return false;
    }

    /// <summary>True si un disparo pequeño cruzaría la zona de cualquier red
    /// grande; la Araña usa esto para no apuntar deliberadamente sobre ella.</summary>
    public static bool SmallWebPathCrossesAny(Vector2 from, Vector2 to,
        float smallWebRadius)
    {
        float reach = Radius + smallWebRadius;
        float reachSq = reach * reach;
        for (int i = activeWebs.Count - 1; i >= 0; i--)
        {
            SpiderWebPlatform web = activeWebs[i];
            if (web == null)
            {
                activeWebs.RemoveAt(i);
                continue;
            }
            if (DistanceSquaredToSegment(web.transform.position, from, to) <= reachSq)
                return true;
        }
        return false;
    }

    /// <summary>Consume un ovillo pequeño al cruzar una telaraña grande.
    /// Se consulta el segmento recorrido para que un proyectil rápido no
    /// atraviese la red entre dos cuadros.</summary>
    public static bool TryAbsorbSmallWeb(Vector2 from, Vector2 to,
        float smallWebRadius)
    {
        float reach = Radius + smallWebRadius;
        float reachSq = reach * reach;
        SpiderWebPlatform nearest = null;
        float nearestDistanceSq = float.MaxValue;

        for (int i = activeWebs.Count - 1; i >= 0; i--)
        {
            SpiderWebPlatform web = activeWebs[i];
            if (web == null)
            {
                activeWebs.RemoveAt(i);
                continue;
            }

            float distanceSq = DistanceSquaredToSegment(web.transform.position, from, to);
            if (distanceSq > reachSq || distanceSq >= nearestDistanceSq) continue;
            nearest = web;
            nearestDistanceSq = distanceSq;
        }

        if (nearest == null) return false;
        nearest.AbsorbSmallWeb();
        return true;
    }

    private void AbsorbSmallWeb()
    {
        remaining += SmallWebLifetimeBonus;
        absorbFlash = 0.42f;
        ArrowFx.Burst(transform.position, 14, SilkTip, 0.1f, 0.32f, Radius * 0.55f);
    }

    private static float DistanceSquaredToSegment(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        float lengthSq = segment.sqrMagnitude;
        if (lengthSq <= 0.000001f) return (point - start).sqrMagnitude;
        float t = Mathf.Clamp01(Vector2.Dot(point - start, segment) / lengthSq);
        return (point - (start + segment * t)).sqrMagnitude;
    }

    private void OnDestroy()
    {
        activeWebs.Remove(this);
        // Si algo la borra con alguien adentro, el frenado no puede quedarse
        // puesto: ese círculo del mapa quedaría pegajoso para siempre.
        Release();
        Unregister();
    }
}
