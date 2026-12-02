using UnityEngine;

/// <summary>
/// Los primeros segundos de una partida no matan a nadie.
///
/// ====================== EL PEDIDO ======================
///
/// (L2-18) "A veces una partida guardada carga con tensión y ataques de
/// grieta activos; conserva esa reanudación inmediata, pero protege
/// temporalmente al jugador y al Centro mientras termina la presentación de
/// cámara y durante los primeros segundos jugables. (...) Debe cubrir toda la
/// animación de cámara y añadir una gracia breve después de que el gameplay
/// quede disponible."
///
/// ====================== QUE HABIA ANTES ======================
///
/// Media solución, y vale la pena decir qué le faltaba porque esto la
/// reemplaza: `DifficultyApplier.ProtectPlayerUntilChosen` hacía invulnerable
/// al jugador hasta que elegía dificultad. Nació por el mismo motivo que esto
/// —"el jugador puede nacer encima de una Trampa de Pinchos y empezar a
/// perder vida mientras lee el cartel"— pero:
///
/// - era SOLO el jugador, y el Centro también nace donde nació;
/// - se terminaba en el instante de elegir, sin un segundo de gracia jugable;
/// - no existía para una ranura cargada, donde la dificultad ya está elegida
///   y por lo tanto nunca se prendía;
/// - y escribía `Health.IsInvulnerable` a ciegas en los dos sentidos, así que
///   apagarla borraba la gracia de reaparición o el escudo de un Dash que
///   estuviera puesto.
///
/// ====================== COMO SE MIDE LA VENTANA ======================
///
/// Dos fases, y la primera NO cuenta tiempo:
///
/// 1. MIENTRAS LA PARTIDA SE ESTA ABRIENDO —la pantalla de partidas arriba,
///    la cámara paseando, el cartel de dificultad sin contestar— el escudo se
///    SOSTIENE. Contarle tiempo a esa fase sería gastar la protección en algo
///    que el jugador no está jugando, que es justo lo que el pedido evita.
/// 2. CUANDO EL GAMEPLAY QUEDA DISPONIBLE arrancan los tres segundos de
///    gracia, los mismos que da `RespawnImmunity` al reaparecer. Es la
///    duración que el pedido manda usar de referencia y además la que el
///    jugador ya conoce.
///
/// Y LA PAUSA NO LA GASTA, gratis: `Time.deltaTime` vale 0 con el juego
/// pausado, así que el contador simplemente no avanza. No hace falta
/// preguntar por `timeScale` en ningún lado.
///
/// ====================== NO ESCRIBE A CIEGAS ======================
///
/// Se anota lo que había al tomarlo y se devuelve eso mismo al soltarlo, y
/// además se respeta cualquier inmunidad que `RespawnImmunity` tenga viva en
/// ese momento (la de reaparecer, la del viaje del gato, la compartida del
/// Lazo de L2-16). El pedido lo dice con todas las letras: "el escudo inicial
/// termina por su propia duración y no borra una inmunidad de respawn, del
/// lazo, de minijuego o de otra habilidad".
///
/// ====================== Y NO PARPADEA ======================
///
/// El pedido lo deja abierto ("si se reutiliza el parpadeo/semitransparencia
/// de inmunidad..."). No se reutiliza, a propósito: el alfa del jugador tiene
/// dueño —`RespawnImmunity` lo escribe en `LateUpdate`, `ShadowForm` escribe
/// el RGB— y un cuarto que lo pise durante la intro es el bug del arco negro
/// otra vez. Además la apertura ya se ve: hay una cámara paseando y un cartel
/// de dificultad en pantalla.
/// </summary>
public class OpeningImmunity : MonoBehaviour
{
    /// <summary>La gracia jugable, una vez que la partida de verdad
    /// empezó.</summary>
    private const float GraceSeconds = RespawnImmunity.Seconds;

    /// <summary>Tope de la fase de apertura, por si algo deja la intro a
    /// medias y nadie la termina. No corre en pausa, igual que el resto.</summary>
    private const float MaxOpeningSeconds = 30f;

    private float remaining = GraceSeconds;
    private float openingElapsed;
    private bool hadImmunity;
    private bool holding;

    /// <summary>Protege al jugador y a TODOS los Centros vivos. La llama el
    /// arranque de la presentación del nivel.
    ///
    /// Los Centros entran por `FindObjectsOfType` y no por el más cercano: el
    /// pedido dice "Player y todos los Centros activos", y un piso con dos
    /// Centros no tiene por qué elegir cuál se salva.</summary>
    public static void GrantForRunStart()
    {
        GameObject playerObject = GameObject.FindWithTag("Player");
        if (playerObject != null) Grant(playerObject.GetComponent<Health>());

        foreach (EnergyCenterEffects center in Object.FindObjectsOfType<EnergyCenterEffects>())
        {
            if (center != null) Grant(center.GetComponent<Health>());
        }
    }

    /// <summary>Lo pone sobre una entidad. Si ya lo tiene, NO lo reinicia: el
    /// pedido pide que "las rutinas repetidas de inicialización no (lo)
    /// alarguen indefinidamente", y varias llamadas en el arranque son
    /// normales.</summary>
    public static void Grant(Health health)
    {
        if (health == null || health.CurrentHealth <= 0) return;

        if (health.GetComponent<OpeningImmunity>() != null) return;

        OpeningImmunity shield = health.gameObject.AddComponent<OpeningImmunity>();

        shield.hadImmunity = health.IsInvulnerable;
        shield.holding = true;

        health.IsInvulnerable = true;
    }

    /// <summary>True mientras la partida todavía se está abriendo: la
    /// pantalla de partidas arriba, la cámara de presentación paseando, o el
    /// cartel de dificultad sin contestar.
    ///
    /// Las tres salen de quien ya las sabía — no hay un estado nuevo acá que
    /// alguien tenga que acordarse de apagar.</summary>
    private static bool StillOpening()
    {
        return SaveSlotPanel.BlocksRunStart()
            || LevelIntroSequence.IsPlaying
            || !GameDifficulty.HasChosen;
    }

    private void Update()
    {
        Health health = GetComponent<Health>();

        // Morirse durante la apertura la termina: de ahí en más manda la
        // muerte y su propia reaparición, que trae la suya.
        if (health == null || health.CurrentHealth <= 0)
        {
            Finish(health);
            return;
        }

        if (StillOpening())
        {
            openingElapsed += Time.deltaTime;

            if (openingElapsed < MaxOpeningSeconds)
            {
                health.IsInvulnerable = true;
                return;
            }

            // La apertura se colgó. Se pasa igual a la gracia: quedarse
            // sosteniendo para siempre sería peor que soltar temprano.
        }

        remaining -= Time.deltaTime;

        if (remaining > 0f)
        {
            health.IsInvulnerable = true;
            return;
        }

        Finish(health);
    }

    private void Finish(Health health)
    {
        Release(health);
        Destroy(this);
    }

    private void Release(Health health)
    {
        if (!holding) return;

        holding = false;

        if (health == null) return;

        // LO QUE HABIA, mas lo que haya empezado mientras tanto. Nunca un
        // `false` pelado: ver el comentario de la clase.
        health.IsInvulnerable = hadImmunity || RespawnImmunity.IsActiveFor(health);
    }

    /// <summary>Red de seguridad: reiniciar, Game Over o cambiar de escena no
    /// pueden dejar a nadie invulnerable para siempre.</summary>
    private void OnDisable()
    {
        Release(GetComponent<Health>());
    }
}
