using UnityEngine;

/// <summary>
/// «Ahora soy tu enemigo (tranqui, estoy camuflado)»: el Centro de Energía se
/// hace pasar por un enemigo y los goblins dejan de atacarlo.
///
/// ====================== POR QUÉ ES LA MÁS CARA ======================
///
/// Las otras seis defensas del Centro le agregan una forma de pelear: una daga
/// que gira sola, un contragolpe eléctrico, espinas. Ésta no pelea — hace que
/// la pelea no ocurra, que es categóricamente más fuerte. Durante su minuto el
/// jugador no tiene que defender nada y puede irse a limpiar la sala, a abrir
/// candados o a buscar llaves sin dejar a nadie cuidando.
///
/// Por eso cuesta 100 y por eso el cooldown es de varios minutos: tiene que ser
/// una decisión que se toma una vez por ronda y no una pared permanente.
///
/// ====================== EL DISFRAZ ES LA BARRA ROJA ======================
///
/// Y no es decoración. El jugador necesita saber de un vistazo si el Centro
/// está protegido ahora mismo, y el único sitio donde ya está mirando es su
/// barra de vida. Poniéndola del rojo de los enemigos se cuentan las dos cosas
/// a la vez: que está camuflado, y de QUÉ se disfrazó.
///
/// ====================== CÓMO DEJA DE SER UN OBJETIVO ======================
///
/// No se le toca la IA a nadie. Se usa el mismo camino que ya existe para lo
/// inalcanzable: `Targetable.FindNearest` y `FindNearestEnergyCenter` saltean a
/// quien no se puede o no se debe atacar — ahí ya están el jugador metido en una
/// pared (`WallWalkState`), las barricadas, las rejas y el Centro flotando sobre
/// un pozo. Un Centro camuflado es un caso más de la misma lista.
///
/// Es importante que sea así y no apagando su `Targetable`: ese componente
/// también lo usan los ALIADOS para encontrar a quién defender, y apagarlo
/// dejaría al Centro invisible para sus propios amigos.
/// </summary>
[RequireComponent(typeof(Health))]
public class EnergyCenterCamouflage : MonoBehaviour
{
    /// <summary>Las defensas de ESTE Centro. Se busca una vez y se guarda:
    /// esto se consulta por cuadro.
    ///
    /// Antes se preguntaba a `EnergyCenterProgress`, que era global — y con
    /// dos Centros en el piso, comprarle esta defensa a uno se la regalaba al
    /// otro. Ver `EnergyCenterUpgrades`.</summary>
    private EnergyCenterUpgrades upgrades;

    private EnergyCenterUpgrades Upgrades =>
        upgrades != null ? upgrades : (upgrades = GetComponent<EnergyCenterUpgrades>());

    /// <summary>El rojo de la barra de un enemigo. El mismo que `GoblinAI` le
    /// pone a la suya, para que el disfraz sea el disfraz y no un rojo
    /// parecido.</summary>
    private static readonly Color EnemyRed = new Color(0.85f, 0.08f, 0.12f);

    /// <summary>Cuánto dura y cuánto espera, por dificultad.
    ///
    /// ====================== LOS DOS EXTREMOS SON LOS PEDIDOS ======================
    ///
    /// Fácil: 60 s de camuflaje y 180 de espera. Difícil: 30 y 240. Están tal
    /// cual se dieron y no se tocan.
    ///
    /// NORMAL SALE DEL PUNTO MEDIO, que es lo único que había que resolver y lo
    /// único que no se dio: 45 s de camuflaje y 210 de espera. No es un número
    /// inventado, es la interpolación entre los dos extremos que sí se
    /// fijaron — que es exactamente lo que pide "progresión coherente entre
    /// esos extremos, sin cambiar los extremos".
    ///
    /// La proporción lo confirma: la fracción del tiempo que el Centro pasa
    /// protegido cae parejo, de 1 de cada 4 minutos en Fácil a 1 de cada 9 en
    /// Difícil, con Normal en el medio.</summary>
    private static float DurationFor(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return 60f;
            case DifficultyLevel.Dificil: return 30f;
            default: return 45f;
        }
    }

    private static float CooldownFor(DifficultyLevel level)
    {
        switch (level)
        {
            case DifficultyLevel.Facil: return 180f;
            case DifficultyLevel.Dificil: return 240f;
            default: return 210f;
        }
    }

    /// <summary>Los Centros camuflados ahora mismo.
    ///
    /// Una lista estática y no una pregunta por componente porque quien
    /// necesita saberlo es `Targetable`, que recorre objetivos sueltos sin
    /// saber qué son: buscarle un componente a cada candidato en cada barrido
    /// sería un `GetComponent` por objetivo por enemigo por cuadro.</summary>
    private static readonly System.Collections.Generic.HashSet<Transform> hidden =
        new System.Collections.Generic.HashSet<Transform>();

    /// <summary>True si ese Centro está haciéndose pasar por enemigo. La
    /// consulta `Targetable`.</summary>
    public static bool IsDisguised(Transform center)
    {
        return center != null && hidden.Contains(center);
    }

    private Health health;
    private WorldHealthBar bar;
    private SpriteRenderer barFill;
    private Color originalBarColor;

    private float activeTimer;
    private float cooldownTimer;

    public bool IsActive => activeTimer > 0f;
    public float CooldownLeft => cooldownTimer;

    private void Awake()
    {
        health = GetComponent<Health>();

        bar = GetComponentInChildren<WorldHealthBar>(true);
        if (bar != null)
        {
            barFill = bar.GetComponentInChildren<SpriteRenderer>(true);
            if (barFill != null) originalBarColor = barFill.color;
        }
    }

    private void OnDisable()
    {
        // SE SALE DE LA LISTA PASE LO QUE PASE. Es una lista estática: un
        // Centro destruido mientras estaba camuflado dejaría su Transform
        // adentro para siempre, y el próximo objeto que Unity cree en esa
        // misma referencia heredaría el disfraz.
        hidden.Remove(transform);
    }

    /// <summary>Enciende el camuflaje. Devuelve false si todavía está en
    /// espera o ya está puesto.</summary>
    public bool TryActivate()
    {
        if (!(Upgrades != null && Upgrades.Camouflage)) return false;
        if (activeTimer > 0f || cooldownTimer > 0f) return false;

        activeTimer = DurationFor(GameDifficulty.Current);

        hidden.Add(transform);
        ApplyDisguise(true);

        AbilityUnlockBanner.Alert("AHORA SOY TU ENEMIGO",
            "Tranqui, estoy camuflado. No me miren.");

        return true;
    }

    private void Update()
    {
        if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime;

        if (activeTimer <= 0f)
        {
            // SE ENCIENDE SOLA EN CUANTO PUEDE.
            //
            // Es la misma decisión que las otras seis defensas del Centro: se
            // compran una vez y trabajan solas (ver `EnergyCenterAutoDagger`,
            // `EnergyCenterDodge`). El Centro no tiene botones propios en el
            // HUD — es un objeto que el jugador empuja, no un personaje que
            // maneja— así que una habilidad suya que esperara una pulsación no
            // tendría dónde pulsarse.
            if (Upgrades != null && Upgrades.Camouflage && cooldownTimer <= 0f) TryActivate();

            return;
        }

        activeTimer -= Time.deltaTime;

        if (activeTimer > 0f) return;

        // Se acabó: vuelve a ser un objetivo y arranca la espera.
        hidden.Remove(transform);
        ApplyDisguise(false);

        cooldownTimer = CooldownFor(GameDifficulty.Current);

        AbilityUnlockBanner.Alert("SE CAYÓ EL DISFRAZ", "Me volvieron a ver.");
    }

    private void ApplyDisguise(bool on)
    {
        if (barFill != null) barFill.color = on ? EnemyRed : originalBarColor;

        ArrowFx.Burst(transform.position, 16,
            on ? EnemyRed : new Color(0.5f, 0.85f, 1f), 0.12f, 0.5f, 0.8f);
    }
}
