using System.Collections;
using UnityEngine;

/// <summary>
/// La habilidad Cobra: encantar a una serpiente enemiga con música para que
/// pase a pelear de tu lado.
///
/// NO INVOCA NADA. Esa es la decisión que la separa de las demás habilidades de
/// compañero: el Vampiro aparece de la nada, la Cobra hay que IR A BUSCARLA. Sin
/// una serpiente cerca no se puede usar, así que la habilidad convierte una
/// parte del mapa —"ahí hay una serpiente"— en una oportunidad, y la decisión
/// del jugador deja de ser "cuándo aprieto el botón" y pasa a ser "a cuál me
/// acerco y en qué momento".
///
/// EL RITO, paso por paso (todo en menos de 3 segundos, es combate):
///
/// 1. Se elige la serpiente más cercana. **Una vez elegida no cambia**: si
///    pudiera cambiar a mitad de camino, las notas que ya volaban quedarían
///    yendo a un blanco viejo y el efecto se desarmaría.
/// 2. La serpiente **se queda quieta y se vuelve inmune al jugador** desde la
///    PRIMERA nota. A partir de ese momento ya es de los nuestros, y matarla
///    por accidente con un flechazo en el medio del rito sería el peor final
///    posible para algo que el jugador acaba de decidir.
/// 3. Salen N notas de a una, ondulando.
/// 4. Al llegar la última, se convierte.
/// </summary>
public class CobraAbility : MonoBehaviour
{
    [Header("Búsqueda de la serpiente")]
    [Tooltip("A qué distancia se puede encantar. Corta a propósito: hay que ir hasta ella.")]
    [SerializeField] private float tameRange = 6f;

    [Header("El rito")]
    [Tooltip("Cuántas notas hacen falta. Pocas: todo el rito tiene que durar 2 o 3 segundos, es combate y no una ceremonia.")]
    [SerializeField] private int noteCount = 5;
    [SerializeField] private float noteInterval = 0.16f;
    [SerializeField] private float noteFlightDuration = 0.7f;

    [Header("Cooldown")]
    [SerializeField] private float cooldown = 24f;

    [Header("HUD")]
    [SerializeField] private GameObject cobraHudRow;

    private float cooldownRemaining;
    private bool taming;

    private UnityEngine.UI.Image cooldownFill;
    private bool hudBuilt;

    /// <summary>Lo que el HUD dibuja como "cuánto falta".
    ///
    /// Mientras la Cobra está en su refugio regenerándose, esto devuelve el
    /// progreso de la regeneración en vez del cooldown: para el jugador las dos
    /// cosas significan lo mismo —"todavía no está lista"— y mostrarlas en el
    /// mismo lugar le ahorra tener que aprender un segundo indicador.</summary>
    public float ReadyProgress
    {
        get
        {
            if (CobraCompanion.Current != null && CobraCompanion.Current.InRefuge)
            {
                return CobraCompanion.Current.RefugeProgress;
            }

            if (cooldownRemaining <= 0f) return 1f;

            return 1f - Mathf.Clamp01(cooldownRemaining / Mathf.Max(0.01f, cooldown));
        }
    }

    private void Update()
    {
        if (!hudBuilt) BuildHudButton();

        bool unlocked = PlayerProgress.CobraUnlocked;
        if (cobraHudRow != null) cobraHudRow.SetActive(unlocked);

        if (!unlocked) return;

        if (cooldownRemaining > 0f) cooldownRemaining -= Time.deltaTime;

        // El relleno de la fila es lo que el HUD lee para saber si la habilidad
        // esta lista (ver `AbilitiesHudIconStyler.FindCooldownFill`): se le
        // escribe el mismo numero que muestra el cooldown, asi que mientras la
        // Cobra se regenera en su refugio el icono se ve cargando igual que si
        // estuviera en cooldown. Para el jugador las dos cosas significan lo
        // mismo y no tiene que aprender un segundo indicador.
        if (cooldownFill != null) cooldownFill.fillAmount = ReadyProgress;
    }

    /// <summary>Busca la fila del HUD y le pone SU boton.
    ///
    /// La fila la crea `AbilitiesHudIconStyler` clonando otra, y ese clonado le
    /// destruye el boton heredado a proposito — si no, el clon se quedaria con
    /// el OnClick de la habilidad original cableado en el Inspector, y apretar
    /// el icono de la Cobra habria lanzado otra cosa. Asi que el boton de
    /// verdad se arma aca, apuntando a donde tiene que apuntar.</summary>
    private void BuildHudButton()
    {
        GameObject canvas = GameObject.Find("Canvas");
        if (canvas == null) return;

        Transform row = canvas.transform.Find(AbilitiesHudIconStyler.CobraRowName);
        if (row == null) return;

        hudBuilt = true;
        cobraHudRow = row.gameObject;

        foreach (UnityEngine.UI.Image candidate in row.GetComponentsInChildren<UnityEngine.UI.Image>(true))
        {
            if (candidate.type == UnityEngine.UI.Image.Type.Filled)
            {
                cooldownFill = candidate;
                break;
            }
        }

        UnityEngine.UI.Button button = row.gameObject.AddComponent<UnityEngine.UI.Button>();
        button.onClick.AddListener(TryActivate);

        row.gameObject.AddComponent<ClickableAbilityRow>();
    }

    /// <summary>La llama el HUD cuando el jugador hace clic en el ícono.</summary>
    public void TryActivate()
    {
        if (!PlayerProgress.CobraUnlocked || taming) return;

        if (CobraCompanion.Current != null)
        {
            AbilityUnlockBanner.Alert("YA TIENES UNA COBRA",
                "Solo puedes tener una a la vez");
            return;
        }

        if (cooldownRemaining > 0f) return;

        GoblinAI snake = FindNearestSnake();

        if (snake == null)
        {
            // EL AVISO QUE SE PIDIÓ, y hace falta: sin él, apretar el botón sin
            // serpiente cerca no haría nada y el jugador creería que la
            // habilidad está rota.
            AbilityUnlockBanner.Alert("NO HAY NINGUNA SERPIENTE CERCA",
                "Esta habilidad encanta serpientes: acércate a una y vuelve a usarla");
            return;
        }

        cooldownRemaining = cooldown;
        StartCoroutine(TameRoutine(snake));
    }

    /// <summary>La serpiente más cercana que todavía no sea aliada.</summary>
    private GoblinAI FindNearestSnake()
    {
        GoblinAI closest = null;
        float closestDistance = tameRange;

        foreach (GoblinAI candidate in FindObjectsOfType<GoblinAI>())
        {
            if (candidate == null || candidate.IsConvertedAlly) continue;
            if (!IsSnake(candidate)) continue;

            float distance = Vector2.Distance(transform.position, candidate.transform.position);
            if (distance >= closestDistance) continue;

            closestDistance = distance;
            closest = candidate;
        }

        return closest;
    }

    /// <summary>Si este enemigo es una serpiente.
    ///
    /// Se pregunta por el tipo de dibujo (`ProceduralEnemyKind.Snake`) y no por
    /// el nombre del prefab: el nombre se puede cambiar sin querer, y lo que de
    /// verdad define a una serpiente para el jugador es que se ve como una.</summary>
    private static bool IsSnake(GoblinAI enemy)
    {
        ProceduralSpriteAnimator animator = enemy.GetComponent<ProceduralSpriteAnimator>();
        return animator != null && animator.Kind == ProceduralEnemyKind.Snake;
    }

    private IEnumerator TameRoutine(GoblinAI snake)
    {
        taming = true;

        // Desde la PRIMERA nota ya es de los nuestros: se queda quieta y nada
        // del jugador le hace daño.
        snake.BeginTaming();

        int arrived = 0;

        for (int i = 0; i < noteCount; i++)
        {
            if (snake == null) break;

            MusicNote.Spawn(transform.position, snake.transform, noteFlightDuration,
                i * 1.3f, () => arrived++);

            yield return new WaitForSeconds(noteInterval);
        }

        // Se espera a que lleguen todas, con un techo por si alguna se perdió
        // (la serpiente murió de otra forma, por ejemplo).
        float timeout = noteFlightDuration + 1.5f;

        while (arrived < noteCount && timeout > 0f && snake != null)
        {
            timeout -= Time.deltaTime;
            yield return null;
        }

        taming = false;

        if (snake == null) yield break;

        CobraCompanion.Convert(snake, transform);
    }
}
