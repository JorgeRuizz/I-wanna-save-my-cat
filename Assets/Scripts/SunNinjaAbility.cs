using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Ninja del Sol: cada tantos segundos, si hay enemigos a tiro, el mago suelta
/// una ráfaga de estrellas amarillas sin que el jugador apriete nada.
///
/// ====================== PARA QUÉ SIRVE ======================
///
/// Para SALIR DE AHÍ. Pega, pero lo que la hace valer no es el daño: es que
/// cada estrella desacomoda al que la recibe —le interrumpe el golpe, lo manda
/// al lugar equivocado, lo corre una loseta, le confunde el próximo ataque—.
/// Es la habilidad de romper una persecución y reposicionarse, no la de
/// limpiar una sala. Por eso el daño ronda el de una flecha cargada al tope en
/// vez de superarla: el que mata sigue siendo el arco.
///
/// ====================== LAS CINCO SALEN DESDE EL PRIMER TIRO ======================
///
/// No hay variantes que se desbloqueen: cada estrella se sortea aparte y
/// pareja entre las cinco, así que una ráfaga de cinco puede traer cinco
/// distintas o cinco iguales. Lo que compran las mejoras es CUÁNTAS salen y
/// cada cuánto, no cuáles.
///
/// Es a propósito, y es lo que hace que la habilidad se entienda: si los tipos
/// se fueran desbloqueando, el jugador vería un efecto nuevo cada tantas
/// compras y no podría saber nunca cuál de los cinco acaba de pasar. Saliendo
/// las cinco desde el principio, los cinco efectos se aprenden juntos — y el
/// que no se aprende igual se lee, porque cada silueta es distinta.
///
/// ====================== UNA SOLA RÁFAGA A LA VEZ ======================
///
/// La corrutina es el estado: mientras `burst` no sea null hay una ráfaga en
/// curso y el enfriamiento ni siquiera se mira. Sin eso, con cinco estrellas y
/// un enfriamiento de 5.5 segundos dos ráfagas podrían solaparse en una caída
/// de cuadros y el jugador vería diez estrellas donde el HUD prometía cinco.
///
/// Y EL ENFRIAMIENTO EMPIEZA A CONTAR AL SOLTAR LA PRIMERA (pedido), no al
/// terminar la ráfaga: si contara desde el final, el intervalo entre estrellas
/// se sumaría al enfriamiento y la habilidad andaría más lenta cuantas más
/// estrellas tuviera comprada. Mejorarla la haría peor.
/// </summary>
public class SunNinjaAbility : MonoBehaviour
{
    /// <summary>Quién pegó, para la barra de daño y el registro de muertes.</summary>
    public const string SourceName = "Ninja del Sol";

    // ====================== LOS NÚMEROS ======================
    //
    // Los del plan. Van como constantes y no como campos del Inspector porque
    // la habilidad se engancha por código (ver `PlayerDeathHandler`): un
    // `[SerializeField]` que nadie puede tocar en el Editor es una promesa
    // falsa de que se puede ajustar desde ahí.

    /// <summary>Enfriamiento por nivel de mejora, en segundos de juego. El
    /// índice es el nivel: sin mejoras 8 s, con las cinco 5.5 s.</summary>
    private static readonly float[] CooldownByLevel = { 8f, 7.5f, 7f, 6.5f, 6f, 5.5f };

    /// <summary>Estrellas por ráfaga, por nivel. La primera compra NO suma
    /// estrella —sólo baja el enfriamiento—, y de la segunda a la quinta suma
    /// una cada vez.</summary>
    private static readonly int[] StarsByLevel = { 1, 1, 2, 3, 4, 5 };

    /// <summary>Hasta dónde busca enemigos, en losetas.</summary>
    private const float SearchRadius = 8f;

    /// <summary>Entre una estrella y la siguiente, en segundos de juego.
    /// Corto: tiene que leerse como una ráfaga, no como cinco tiros.</summary>
    private const float StarInterval = 0.09f;

    /// <summary>Si no hay a quién tirarle, se vuelve a fijar en un rato en vez
    /// de quemar el enfriamiento entero. Mismo criterio que el Hueso
    /// Rebotante y los Meteoros Dirigidos.</summary>
    private const float NoTargetRetryDelay = 0.3f;

    /// <summary>Velocidad y alcance de cada estrella, en losetas y
    /// losetas/segundo. El alcance es más largo que el radio de búsqueda a
    /// propósito: un enemigo que estaba a 8 losetas y se alejó un poco
    /// mientras volaba la estrella igual la recibe.</summary>
    private const float StarSpeed = 16f;
    private const float StarRange = 9f;

    /// <summary>Cuánto se aparta el daño del centro, para arriba y para abajo.</summary>
    private const int DamageSpread = 2;

    /// <summary>De dónde sale la estrella, en losetas por encima del pivote
    /// del jugador — de la mano, no de los pies. Es el punto REAL de
    /// lanzamiento, el mismo con el que se valida la línea de tiro.</summary>
    private const float LaunchHeight = 0.35f;

    private float cooldownTimer;
    private Coroutine burst;
    private PlayerAttack bow;
    private Health ownHealth;

    /// <summary>Los blancos de esta ráfaga, en orden de cercanía. Se arma al
    /// empezar y se vuelve a validar estrella por estrella.</summary>
    private readonly List<Health> targets = new List<Health>();

    private static readonly Collider2D[] SearchBuffer = new Collider2D[32];

    private void Awake()
    {
        bow = GetComponent<PlayerAttack>();
        ownHealth = GetComponent<Health>();
    }

    /// <summary>La fila del ícono en la tira de habilidades.
    ///
    /// SE BUSCA CADA CUADRO HASTA ENCONTRARLA, igual que el Látigo y la
    /// Varita: la tira la arma `AbilitiesHudIconStyler`, que a su vez agrega
    /// `Shop.Start()`, así que cuando esta habilidad arranca la fila todavía
    /// puede no estar clonada. Intentarlo una sola vez la dejaría sin ícono
    /// para siempre.</summary>
    private GameObject hudRow;
    private UnityEngine.UI.Image hudIcon;

    /// <summary>Prende o apaga la fila, y le muestra la recarga.
    ///
    /// ====================== LA RECARGA SE MUESTRA CON LUZ, NO CON UN BOTÓN ======================
    ///
    /// El pedido es explícito: "un indicador de recarga pasivo, sin botón,
    /// animación de clic ni check de activación manual". Así que el ícono se
    /// ENCIENDE a medida que se recarga —apagado y azulado recién tirada,
    /// blanco entero cuando vuelve a estar lista— usando los dos mismos tonos
    /// con los que el resto del HUD dice "prendido" y "apagado" (ver
    /// `AbilityHudArt.PlateOn`/`PlateOff`).
    ///
    /// Es la única forma honesta de decirlo acá: las filas de esta tira traen
    /// de la escena el brillo y el latido de "clickeame", y esta habilidad no
    /// se clickea. Un latido en una fila que no responde al clic sería una
    /// promesa falsa — por eso además queda fuera de ese brillo (ver
    /// `AbilitiesHudIconStyler.passiveAutomaticAbility`).</summary>
    private void TickHudRow()
    {
        if (hudRow == null)
        {
            GameObject canvas = GameObject.Find("Canvas");
            if (canvas == null) return;

            Transform row = canvas.transform.Find(AbilitiesHudIconStyler.NinjaSolRowName);
            if (row == null) return;

            hudRow = row.gameObject;
            if (row.childCount > 1)
                hudIcon = row.GetChild(1).GetComponent<UnityEngine.UI.Image>();
        }

        if (hudRow.activeSelf != PlayerProgress.SunNinjaUnlocked)
            hudRow.SetActive(PlayerProgress.SunNinjaUnlocked);

        if (hudIcon == null) return;

        float total = CurrentCooldown();
        float ready = total <= 0f ? 1f : 1f - Mathf.Clamp01(cooldownTimer / total);

        hudIcon.color = Color.Lerp(AbilityHudArt.PlateOff, AbilityHudArt.PlateIcon, ready);
    }

    private void Update()
    {
        // ANTES de cualquier salida: el ícono tiene que poder APAGARSE también.
        // Si el chequeo viviera después del `return`, una habilidad prestada
        // por el gatito dejaría su ícono prendido para siempre al vencerse.
        TickHudRow();

        if (!PlayerProgress.SunNinjaUnlocked)
        {
            // Pudo haberla perdido en pleno vuelo (ver `CancelBurst`).
            if (burst != null) CancelBurst();
            return;
        }

        // La partida todavía no empezó, o el modo pacífico la tiene quieta.
        if (AbilityAutoFire.Paused) return;

        if (ownHealth != null && ownHealth.CurrentHealth <= 0)
        {
            if (burst != null) CancelBurst();
            return;
        }

        // Con una ráfaga en curso no se mira el enfriamiento: ya está contando
        // desde que salió la primera estrella.
        if (burst != null) return;

        cooldownTimer -= Time.deltaTime;
        if (cooldownTimer > 0f) return;

        Vector2 origin = LaunchPoint();
        CollectTargets(origin);

        // EL ENFRIAMIENTO LISTO ESPERA (pedido): sin blanco válido no se gasta,
        // se vuelve a fijar enseguida.
        if (targets.Count == 0)
        {
            cooldownTimer = NoTargetRetryDelay;
            return;
        }

        cooldownTimer = CurrentCooldown();
        burst = StartCoroutine(BurstRoutine());
    }

    private void OnDisable()
    {
        // Salir del piso destruye al jugador con la escena: la ráfaga se corta
        // acá y no deja nada colgado. No toca `PlayerProgress`, así que lo
        // guardado queda igual (pedido).
        if (burst != null) CancelBurst();
    }

    private void CancelBurst()
    {
        if (burst != null) StopCoroutine(burst);

        burst = null;
        targets.Clear();
    }

    public static int CurrentLevel =>
        Mathf.Clamp(PlayerProgress.SunNinjaUpgradePurchases, 0, AbilityUpgradeRegistry.MaxLevel);

    /// <summary>Cuántas estrellas tira hoy. Público porque lo muestra el HUD y
    /// lo lee la fila de la tienda: un segundo lugar que vuelva a calcularlo
    /// se desincroniza a la primera que alguien toque la tabla.</summary>
    public static int CurrentStarCount => StarsByLevel[CurrentLevel];

    public static float CurrentCooldownSeconds => CooldownByLevel[CurrentLevel];

    private float CurrentCooldown()
    {
        return CooldownByLevel[CurrentLevel];
    }

    /// <summary>Cuánto pega una estrella: el máximo REAL de una flecha cargada
    /// al tope, más/menos dos.
    ///
    /// ====================== SE LE PREGUNTA AL ARCO, NO SE LO RECALCULA ======================
    ///
    /// `PlayerAttack.MaxDamageAtFullCharge` ya trae adentro todo lo que el
    /// jugador compró de "Daño Distancia" (la tienda se lo suma con
    /// `IncreaseDamage`). Sumarle otra vez `PlayerProgress.DamagePurchases`
    /// —que es lo que hace el Hueso Rebotante con su propio multiplicador—
    /// contaría la misma mejora dos veces.
    ///
    /// Y QUEDAN AFUERA, a propósito: críticos, flechas especiales, disparo
    /// triple y el daño de la Sombra. Ninguno de esos es "el máximo de una
    /// flecha normal", que es la vara que pidió el pedido.</summary>
    private int RollDamage()
    {
        int center = bow != null
            ? Mathf.RoundToInt(bow.MaxDamageAtFullCharge)
            : 8;

        int low = Mathf.Max(1, center - DamageSpread);
        int high = center + DamageSpread;

        return Random.Range(low, high + 1);
    }

    private Vector2 LaunchPoint()
    {
        return (Vector2)transform.position + Vector2.up * LaunchHeight;
    }

    /// <summary>Arma la lista de blancos: lo que se mueve, está vivo, está en
    /// rango y se ve desde la mano. Ordenada por cercanía al jugador, que es
    /// el orden en que se les va a tirar.</summary>
    private void CollectTargets(Vector2 origin)
    {
        targets.Clear();

        Vector2 center = transform.position;
        int count = Physics2D.OverlapCircleNonAlloc(center, SearchRadius, SearchBuffer);

        for (int i = 0; i < count; i++)
        {
            Health health = SunNinjaTargets.Resolve(SearchBuffer[i]);
            if (health == null || targets.Contains(health)) continue;
            if (!SunNinjaTargets.HasLineOfFire(origin, health.transform.position)) continue;

            targets.Add(health);
        }

        targets.Sort(CompareByDistance);
    }

    private int CompareByDistance(Health a, Health b)
    {
        Vector2 center = transform.position;
        float da = ((Vector2)a.transform.position - center).sqrMagnitude;
        float db = ((Vector2)b.transform.position - center).sqrMagnitude;

        return da.CompareTo(db);
    }

    /// <summary>La ráfaga, una estrella por vez.
    ///
    /// EL REPARTO: la estrella `i` va al blanco `i % cantidad`, o sea que
    /// primero toca a todos y recién después repite desde el más cercano. Con
    /// dos enemigos y cinco estrellas sale A, B, A, B, A — que es el ejemplo
    /// del pedido, y no es casualidad que sea el mismo: con el resto se
    /// obtiene solo.
    ///
    /// Y ANTES DE CADA UNA se vuelve a mirar si ese blanco sigue sirviendo. En
    /// 0.09 segundos el enemigo pudo morir por otra cosa, haber sido convertido
    /// por una Flecha de Luz o haberse metido detrás de una pared.</summary>
    private IEnumerator BurstRoutine()
    {
        int toThrow = CurrentStarCount;

        for (int i = 0; i < toThrow; i++)
        {
            Vector2 origin = LaunchPoint();
            Health target = PickTarget(origin, i);

            // Ya no queda ninguno válido: la ráfaga TERMINA con las que
            // alcanzó a tirar (pedido), no espera a que vuelva alguno.
            if (target == null) break;

            Throw(origin, target);

            if (i < toThrow - 1) yield return new WaitForSeconds(StarInterval);
        }

        burst = null;
        targets.Clear();
    }

    /// <summary>El blanco de la estrella número `index`, o null si no queda
    /// ninguno sano. Los inválidos se sacan de la lista para que el reparto de
    /// las que faltan se recalcule sobre los que de verdad están.</summary>
    private Health PickTarget(Vector2 origin, int index)
    {
        for (int i = targets.Count - 1; i >= 0; i--)
        {
            if (!IsStillValid(origin, targets[i])) targets.RemoveAt(i);
        }

        if (targets.Count == 0) return null;

        return targets[index % targets.Count];
    }

    private bool IsStillValid(Vector2 origin, Health target)
    {
        if (target == null || target.CurrentHealth <= 0) return false;

        // Vuelve a pasar por el filtro entero y no sólo por la vida: la Flecha
        // de Luz puede haberlo convertido en aliado en el medio de la ráfaga, y
        // eso no lo dice la barra de vida sino el bando.
        if (SunNinjaTargets.Resolve(target) == null) return false;

        Vector2 center = transform.position;
        if (((Vector2)target.transform.position - center).sqrMagnitude
            > SearchRadius * SearchRadius) return false;

        return SunNinjaTargets.HasLineOfFire(origin, target.transform.position);
    }

    /// <summary>Suelta una estrella hacia donde está el blanco AHORA. A partir
    /// de ahí vuela derecho: no persigue (pedido).</summary>
    private void Throw(Vector2 origin, Health target)
    {
        Vector2 direction = (Vector2)target.transform.position - origin;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.right;

        SunNinjaStarType type = (SunNinjaStarType)Random.Range(0, 5);

        SunNinjaStar.Launch(origin, direction.normalized, StarSpeed, StarRange,
            RollDamage(), type);

        // ====================== LA SOMBRA NO TIRA LAS SUYAS ======================
        //
        // Y es la única habilidad del jugador de la que la Sombra no hace
        // copia. No es un olvido: el pedido lo dice ("La Sombra no añade otra
        // copia de la ráfaga") y el motivo se ve en los números. La Sombra
        // repite hacia el lado contrario; cinco estrellas más, hacia donde no
        // hay nadie, serían cinco efectos de control repartidos al azar por la
        // sala. Lo que esta habilidad promete es elegir a quién desacomodar.
    }
}
