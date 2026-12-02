using UnityEngine;

/// <summary>
/// Barra de vida en el mundo (escala un "fill" según Current/Max Health de
/// un Health cualquiera) — usada por los goblins, siempre visible mientras
/// el GameObject esté activo (comportamiento de siempre, sin cambios).
///
/// `Show Only While Damaged` es opcional (default false, así los goblins
/// quedan exactamente igual): si lo activás, la barra arranca oculta y
/// recién se muestra un rato cuando el target recibe un golpe (pensado
/// para props como las cajas rompibles, que no necesitan mostrar vida todo
/// el tiempo, solo mientras las están rompiendo).
/// </summary>
public class WorldHealthBar : MonoBehaviour
{
    [SerializeField] private Health target;
    [SerializeField] private Transform fillTransform;

    [Header("Mostrar solo mientras la están golpeando (opcional, default false = siempre visible como en los goblins)")]
    [SerializeField] private bool showOnlyWhileDamaged = false;
    [SerializeField] private float hideDelayAfterLastHit = 5f;
    [Tooltip("GameObject que se prende/apaga para mostrar u ocultar la barra (el fondo + el fill, normalmente un hijo de este objeto). NO uses el mismo GameObject donde vive este script — apagarlo apagaría también el script y sus listeners, y la barra se quedaría sorda para siempre. Si lo dejás en None, se usa este mismo GameObject (anda bien si Show Only While Damaged está en false).")]
    [SerializeField] private GameObject visualRoot;

    private float fullScaleX;
    private float hideTimer;

    /// <summary>Donde esta el relleno cuando la barra esta llena. Hace falta
    /// para poder correrlo a la izquierda mientras se vacia. Ver
    /// `UpdateBar`.</summary>
    private Vector3 fullLocalPosition;
    private bool hasFullLocalPosition;

    /// <summary>El ANCHO del relleno lleno, en unidades del padre. No es lo
    /// mismo que `fullScaleX` y confundirlos fue un defecto de verdad.
    ///
    /// ====================== LA ESCALA NO ES EL ANCHO ======================
    ///
    /// El primer intento de vaciar la barra de derecha a izquierda corria el
    /// relleno media `fullScaleX` — dando por hecho que una escala de 8
    /// significa ocho unidades de ancho. Solo es cierto si el sprite mide
    /// exactamente una unidad.
    ///
    /// Y no lo mide: la barra del Prefab del goblin tiene el relleno en
    /// escala 8.01 sobre un sprite chiquito. Con esa cuenta, la barra vacia
    /// se corria CUATRO UNIDADES a la izquierda — tres o cuatro casillas
    /// lejos del goblin, que es exactamente como se reporto.
    ///
    /// El ancho de verdad es `ancho del sprite x escala`, y se mide una sola
    /// vez al configurarse.</summary>
    private float fullWidth;

    /// <summary>Llamado por código (ver `GoblinAI.EnsureHealthBar`) cuando la
    /// barra se arma en runtime en vez de venir cableada a mano desde el
    /// Inspector — hace lo mismo que Awake() haría si `target`/`fillTransform`
    /// ya vinieran asignados, pero corriendo DESPUÉS de que quien la creó
    /// termine de configurar el GameObject (posición, escala, color), porque
    /// `AddComponent` dispara el Awake real de este script antes de que ese
    /// código alcance a asignar nada.</summary>
    public void Setup(Health targetHealth, Transform fill)
    {
        target = targetHealth;
        fillTransform = fill;
        MeasureFull();

        target.OnHealthChanged.AddListener(UpdateBar);
        target.OnDamaged.AddListener(HandleDamaged);
        UpdateBar(target.CurrentHealth, target.MaxHealth);
    }

    private void Awake()
    {
        if (fillTransform != null) MeasureFull();

        if (showOnlyWhileDamaged) SetVisible(false);
    }

    /// <summary>Los listeners se enganchan/desenganchan en OnEnable/OnDisable
    /// (no en Awake, que corre una sola vez en toda la vida del objeto) —
    /// BUG real encontrado jugando: `SpawnPointObjective` apaga este
    /// GameObject entero al romperse la Grieta (`HideHealthBar`) y lo vuelve
    /// a prender si el jugador pierde contra el jefe y el "castigo" revive
    /// la Grieta (`ResetForPunishment`). Antes, OnDisable SÍ sacaba los
    /// listeners pero no había ningún OnEnable que los repusiera — así que
    /// una vez que la barra se apagaba una vez, quedaba sorda PARA SIEMPRE:
    /// `ReviveFull()` revivía la vida de verdad por dentro, pero la barra
    /// nunca se enteraba y se quedaba pintada en 0 (la Grieta se veía "sin
    /// HP" aunque en los hechos estuviera sana de nuevo). Con esto, cada vez
    /// que el GameObject se vuelve a activar se vuelve a enganchar Y se
    /// refresca con el valor actual de una — no solo queda escuchando a
    /// partir de ahí, también corrige el dibujo que haya quedado viejo.</summary>
    private void OnEnable()
    {
        if (target == null) return;

        target.OnHealthChanged.AddListener(UpdateBar);
        target.OnDamaged.AddListener(HandleDamaged);
        UpdateBar(target.CurrentHealth, target.MaxHealth);
    }

    private void OnDisable()
    {
        if (target != null)
        {
            target.OnHealthChanged.RemoveListener(UpdateBar);
            target.OnDamaged.RemoveListener(HandleDamaged);
        }
    }

    private void Update()
    {
        if (!showOnlyWhileDamaged || hideTimer <= 0f) return;

        hideTimer -= Time.deltaTime;
        if (hideTimer <= 0f) SetVisible(false);
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        if (!showOnlyWhileDamaged) return;

        SetVisible(true);
        hideTimer = hideDelayAfterLastHit;
    }

    /// <summary>Toma las medidas del relleno lleno: su escala, su sitio y su
    /// ANCHO real. Ver `fullWidth`.</summary>
    private void MeasureFull()
    {
        if (fillTransform == null) return;

        fullScaleX = fillTransform.localScale.x;
        fullLocalPosition = fillTransform.localPosition;
        hasFullLocalPosition = true;

        // El ancho del sprite en unidades, por la escala. Sin sprite se cae
        // al valor de antes: es lo unico que se puede suponer, y al menos no
        // mueve nada si la escala ya era el ancho.
        SpriteRenderer art = fillTransform.GetComponent<SpriteRenderer>();

        float spriteWidth = art != null && art.sprite != null
            ? art.sprite.bounds.size.x
            : 1f;

        fullWidth = spriteWidth * fullScaleX;
    }

    private void UpdateBar(int current, int max)
    {
        if (fillTransform == null) return;

        float pct = max > 0 ? (float)current / max : 0f;

        Vector3 scale = fillTransform.localScale;
        scale.x = fullScaleX * pct;
        fillTransform.localScale = scale;

        // ====================== SE VACIA DE DERECHA A IZQUIERDA ======================
        //
        // Escalar en X y nada mas encoge el relleno hacia su PIVOTE, que esta
        // en el medio: la barra se consumia por los dos lados a la vez,
        // quedando un trocito flotando en el centro. Eso no se lee como una
        // barra de vida — se lee como un error.
        //
        // Corriendo el relleno media diferencia hacia la izquierda, el borde
        // izquierdo queda clavado y el que avanza es el derecho. Es la misma
        // forma que usan las dos barras del Lazo
        // (`LassoStatusBars.SetBar`) y la de la carta de maldicion.
        if (!hasFullLocalPosition) return;

        // Media diferencia de ANCHO, no de escala. Ver `fullWidth`.
        Vector3 position = fullLocalPosition;
        position.x -= fullWidth * (1f - pct) * 0.5f;
        fillTransform.localPosition = position;
    }

    /// <summary>Apaga/prende `Visual Root` (nunca este mismo GameObject —
    /// ver el Tooltip del campo). Como el script sigue activo todo el
    /// tiempo, el evento de Health del target lo sigue alcanzando sin
    /// problema aunque la parte visual esté oculta.</summary>
    private void SetVisible(bool visible)
    {
        (visualRoot != null ? visualRoot : gameObject).SetActive(visible);
    }
}
