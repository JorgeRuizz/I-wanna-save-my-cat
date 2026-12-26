using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Punto único de consulta de la habilidad especial "Sombra" (el clon en sí
/// lo mantiene vivo `ShadowCloneAbility`) para TODAS las habilidades y
/// ataques del jugador que la sombra copia.
///
/// La idea es que cada habilidad no tenga que saber nada de cómo funciona la
/// sombra: al final de su propio lanzamiento de siempre agrega un bloque de
/// tres líneas que dice "si la Sombra está activa, repetí exactamente esto
/// mismo pero saliendo de `Position` y hacia `Mirror(dir)`" — misma habilidad,
/// mismos niveles de mejora comprados, mismas tiradas al azar propias (cada
/// copia tira las suyas, así la ráfaga de la sombra no es un calco exacto de
/// la tuya), pero apuntando al lado contrario y en versión oscura.
///
/// El oscurecido NO usa un shader propio: todo el juego dibuja con
/// "Sprites/Default", que MULTIPLICA el color del SpriteRenderer por el del
/// sprite, así que bajarle los tres canales a ~22% ya deja el item casi negro
/// con apenas un rastro de su color original — exactamente el efecto pedido, y
/// sin material nuevo que mantener. Ver `Darken` y `ShadowTint`.
/// </summary>
public static class ShadowClone
{
    /// <summary>Cuánto le queda a cada canal de color al oscurecerlo (0.22 =
    /// 22%, o sea "se ve apenas de qué color era"). El alfa no se toca: hay
    /// habilidades que desvanecen sus partículas/proyectiles bajándolo, y eso
    /// tiene que seguir funcionando igual.</summary>
    public const float DarkenFactor = 0.22f;

    /// <summary>Por debajo de esta luminancia un color ya se considera
    /// "oscuro" y se deja como está. Es lo que hace que `ShadowTint` pueda
    /// correr todos los frames sin apagar de a poco el color hasta el negro
    /// absoluto: como el resultado de `Darken` siempre queda por debajo de
    /// este umbral (el máximo posible es 1 × DarkenFactor = 0.22), cada color
    /// se oscurece UNA sola vez y después se queda quieto, incluso si la
    /// habilidad lo vuelve a escribir (ej. al desvanecerse).</summary>
    private const float AlreadyDarkLuminance = 0.25f;

    /// <summary>Qué fracción del daño del jugador pega la copia de la sombra
    /// sin ninguna mejora comprada, y cuánto sube por nivel de la mejora
    /// propia "Sombra" en la Tienda de Habilidades — 50% de base, +10% por
    /// nivel, o sea exactamente el 100% (golpe por golpe igual que vos) al
    /// llegar al nivel 5. Es el único eje de la mejora a propósito: lo que la
    /// sombra hace, cuándo lo hace y hacia dónde ya está fijado por lo que
    /// hagas vos, así que lo único que queda para subir es cuánto pega.</summary>
    public const float BaseDamageFraction = 0.5f;
    public const float DamageFractionPerUpgradeLevel = 0.1f;

    private static ShadowCloneAbility instance;
    private static int specialAttackStartedFrame = -1;

    /// <summary>La registra `ShadowCloneAbility.Awake` y la borra su
    /// `OnDestroy` — esto último importa para la tecla R (recarga de escena
    /// completa): sin eso, quedaría apuntando a un componente ya destruido.</summary>
    public static void Register(ShadowCloneAbility ability)
    {
        instance = ability;
    }

    public static void Unregister(ShadowCloneAbility ability)
    {
        if (instance == ability) instance = null;
    }

    /// <summary>True solo si la habilidad está desbloqueada Y el clon está
    /// vivo y visible ahora mismo (ver `ShadowCloneAbility.IsActive`: se
    /// apaga solo mientras el jugador está muerto, porque `PlayerDeathHandler`
    /// deshabilita el componente igual que el resto de las habilidades).</summary>
    public static bool Active => instance != null && instance.IsActive;

    /// <summary>En el modo defensor la copia de flechas especiales queda
    /// reservada al jugador; la Sombra usa flechas normales propias.</summary>
    public static bool DefensiveMode => Active && instance.DefensiveModeActive;

    /// <summary>Las flechas normales tienen prioridad. Las habilidades
    /// existentes omiten su copia cuando hay una flecha normal lista.</summary>
    public static bool DefensiveShouldPreferArrow => DefensiveMode
        && instance.HasNormalArrowForDefense;

    public static Vector2 DefensiveAimDirection => DefensiveMode
        ? instance.GetDefensiveAimDirection()
        : Vector2.down;

    public static bool HasDefensiveTarget => DefensiveMode && instance.HasValidDefensiveTarget;

    /// <summary>Cuanto la esta corrompiendo el librero mas cercano, de 0 a 1
    /// (ver `BookshelfJammer`).
    ///
    /// SALE POR ACA Y NO POR LA HABILIDAD porque el que lo pregunta es el
    /// icono del HUD, que no tiene ninguna referencia al componente — este
    /// estatico es la unica puerta que el resto del juego usa para hablar de
    /// la Sombra. Con la habilidad apagada devuelve 0: sin Sombra no hay nada
    /// que corromper, y el icono tiene que quedarse quieto.</summary>
    public static float JamAmount => instance != null ? instance.JamAmount : 0f;

    /// <summary>Desde donde se mide la interferencia de los libreros. Ojo:
    /// NO es `Position` — esa es la del clon, y la interferencia se ancla al
    /// jugador a proposito (ver `ShadowCloneAbility.Update`).</summary>
    public static Vector2 JamProbe => instance != null
        ? instance.JamProbe
        : Vector2.zero;

    public static bool SpecialAttackStartedThisFrame => specialAttackStartedFrame == Time.frameCount;

    public static void NotifySpecialAttack()
    {
        if (DefensiveMode) specialAttackStartedFrame = Time.frameCount;
    }

    /// <summary>Desde dónde salen los ataques de la sombra. Ojo: NO es la
    /// posición del jugador — es la del clon, que está parado espalda con
    /// espalda detrás de él.</summary>
    public static Vector2 Position => instance != null ? instance.ShadowPosition : Vector2.zero;

    /// <summary>La dirección contraria, siempre: si apuntás a 45°, la sombra
    /// apunta a 225°.</summary>
    public static Vector2 Mirror(Vector2 direction)
    {
        return -direction;
    }

    /// <summary>Lo que la sombra pega POR DERECHO PROPIO: su base mas las
    /// mejoras compradas, sin descontar nada.
    ///
    /// Existe aparte de `DamageMultiplier` porque los espejos le roban fuerza
    /// (ver `ShadowSiphon`) y hay dos preguntas distintas que antes eran la
    /// misma: "cuanto pega ahora" —que es lo que usan los ataques— y "cuanto
    /// deberia pegar", que es el rasero contra el que se mide lo robado. Si el
    /// robo se midiera contra la fuerza ya robada, la cuenta se morderia la
    /// cola: sacarle la mitad bajaria el 100% a la mitad y el mismo robo
    /// valdria el doble.</summary>
    public static float FullDamageMultiplier
    {
        get { return BaseDamageFraction + DamageFractionPerUpgradeLevel * PlayerProgress.ShadowCloneUpgradePurchases; }
    }

    /// <summary>Multiplicador de daño de cualquier golpe de la sombra (ver
    /// BaseDamageFraction).
    ///
    /// ====================== ACA ENTRA EL ROBO DE LOS ESPEJOS ======================
    ///
    /// Y ENTRA SOLO ACA. Los diez ataques que la sombra copia —la daga, las
    /// flechas, la Rafaga de Huesos, los meteoros, las hachas, el boomerang...—
    /// ya pasaban todos por esta propiedad para saber cuanto pegan. Multiplicar
    /// una vez en la puerta deja la Sombra debilitada en todos a la vez, con
    /// los que alguien agregue maniana incluidos.
    ///
    /// La alternativa era una condicion nueva en cada habilidad: el mismo
    /// efecto escrito diez veces, y nueve lugares donde olvidarselo.</summary>
    public static float DamageMultiplier
    {
        get { return FullDamageMultiplier * ShadowSiphon.ShadowFactor; }
    }

    /// <summary>Versión casi negra de un color, conservando el alfa. Para
    /// colores que una habilidad pasa a mano (estelas de partículas, rayos,
    /// chispazos de impacto) — para los SpriteRenderer de un proyectil entero
    /// es más cómodo `Tint`.</summary>
    public static Color Darken(Color color)
    {
        return new Color(color.r * DarkenFactor, color.g * DarkenFactor, color.b * DarkenFactor, color.a);
    }

    public static bool IsAlreadyDark(Color color)
    {
        float luminance = 0.299f * color.r + 0.587f * color.g + 0.114f * color.b;
        return luminance <= AlreadyDarkLuminance;
    }

    /// <summary>Marca a un objeto (y a todos sus hijos, ahora y los que le
    /// cuelguen después) para que se dibuje en versión oscura mientras exista
    /// — es la forma cómoda de oscurecer un proyectil sin que la habilidad
    /// que lo creó tenga que saber cómo está armado por dentro ni cuándo
    /// aparece cada SpriteRenderer.</summary>
    public static void Tint(GameObject go)
    {
        if (go == null || go.GetComponent<ShadowTint>() != null) return;

        go.AddComponent<ShadowTint>();
    }
}

/// <summary>
/// Mantiene oscuro todo lo que se dibuje en este objeto y en sus hijos (ver
/// `ShadowClone.Tint`). Corre en LateUpdate, o sea después del Update de la
/// habilidad dueña, después de sus coroutines (un `yield return null` se
/// reanuda entre Update y LateUpdate) y después del Animator — así siempre
/// gana sobre quien haya escrito el color ese frame, sin importar el orden en
/// el que corran los componentes.
///
/// Vuelve a buscar los renderers en cada frame a propósito: varias
/// habilidades crean el SpriteRenderer del proyectil DESPUÉS de pedir el
/// tintado (ej. `BoneProjectile.Launch`, que lo arma dentro), y otras le
/// cuelgan hijos en el camino. Es una llamada a GetComponentsInChildren por
/// proyectil por frame, del mismo orden de costo que el Physics2D.Overlap
/// CircleAll que esos mismos proyectiles ya hacen por frame.
/// </summary>
public class ShadowTint : MonoBehaviour
{
    private readonly List<SpriteRenderer> sprites = new List<SpriteRenderer>();
    private readonly List<LineRenderer> lines = new List<LineRenderer>();
    private readonly List<TrailRenderer> trails = new List<TrailRenderer>();

    private void LateUpdate()
    {
        GetComponentsInChildren(true, sprites);
        for (int i = 0; i < sprites.Count; i++)
        {
            SpriteRenderer sr = sprites[i];
            if (sr == null || ShadowClone.IsAlreadyDark(sr.color)) continue;

            sr.color = ShadowClone.Darken(sr.color);
        }

        GetComponentsInChildren(true, lines);
        for (int i = 0; i < lines.Count; i++)
        {
            LineRenderer lr = lines[i];
            if (lr == null) continue;

            if (!ShadowClone.IsAlreadyDark(lr.startColor)) lr.startColor = ShadowClone.Darken(lr.startColor);
            if (!ShadowClone.IsAlreadyDark(lr.endColor)) lr.endColor = ShadowClone.Darken(lr.endColor);
        }

        GetComponentsInChildren(true, trails);
        for (int i = 0; i < trails.Count; i++)
        {
            TrailRenderer tr = trails[i];
            if (tr == null) continue;

            if (!ShadowClone.IsAlreadyDark(tr.startColor)) tr.startColor = ShadowClone.Darken(tr.startColor);
            if (!ShadowClone.IsAlreadyDark(tr.endColor)) tr.endColor = ShadowClone.Darken(tr.endColor);
        }
    }
}
