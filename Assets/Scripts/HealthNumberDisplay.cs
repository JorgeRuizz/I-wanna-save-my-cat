using UnityEngine;

/// <summary>Bajo qué condición se muestra el número de vida flotante (ver
/// HealthNumberDisplay) — OnDamage: aparece un rato cada vez que el objeto
/// recibe daño y se oculta solo (la Grieta, que ya muestra su barra todo
/// el tiempo — el número es solo un dato extra momentáneo). Proximity:
/// aparece mientras el jugador esté cerca, sin importar si lo atacó o no
/// (Cajas/Estantes, que de entrada no avisan que se pueden romper — ver su
/// vida da esa pista, y de paso deja comparar cuáles son más resistentes
/// que otras).</summary>
public enum HealthNumberTrigger { OnDamage, Proximity }

/// <summary>
/// Número flotante "actual/máxima" sobre un objeto con `Health` propio —
/// se agrega por código (ver BreakableLootObjectBase.
/// EnsureHealthNumberDisplay, pisado por SpawnPointObjective) y se
/// configura con Setup() apenas se agrega — nunca hace falta cablearlo a
/// mano en el Editor ni en ningún Prefab.
/// </summary>
[RequireComponent(typeof(Health))]
public class HealthNumberDisplay : MonoBehaviour
{
    private HealthNumberTrigger trigger;
    private float proximityRadius;
    private float hideDelayAfterLastHit;

    private Health health;
    private Transform player;
    private TextMesh textMesh;
    private GameObject labelObj;
    private float hideTimer;

    /// <summary>Llamado por quien agrega este componente (AddComponent),
    /// justo después — mismo motivo que WorldHealthBar.Setup: Awake() ya
    /// corrió para entonces, así que todo lo que de verdad hace falta armar
    /// (la etiqueta, los listeners) vive acá, no en Awake().</summary>
    public void Setup(HealthNumberTrigger triggerMode, float proximityRadiusValue, float hideDelayValue,
        Vector3 offset, float scale, int fontSize, Color color)
    {
        trigger = triggerMode;
        proximityRadius = proximityRadiusValue;
        hideDelayAfterLastHit = hideDelayValue;

        health = GetComponent<Health>();

        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;

        BuildLabel(offset, scale, fontSize, color);
        SetVisible(false);

        health.OnHealthChanged.AddListener(UpdateText);
        health.OnDamaged.AddListener(HandleDamaged);
        UpdateText(health.CurrentHealth, health.MaxHealth);
    }

    private void OnDestroy()
    {
        if (health != null)
        {
            health.OnHealthChanged.RemoveListener(UpdateText);
            health.OnDamaged.RemoveListener(HandleDamaged);
        }
    }

    private void Update()
    {
        if (health == null) return;

        if (health.CurrentHealth <= 0)
        {
            SetVisible(false);
            return;
        }

        if (trigger == HealthNumberTrigger.Proximity)
        {
            bool near = player != null && Vector2.Distance(transform.position, player.position) <= proximityRadius;
            SetVisible(near);
            return;
        }

        if (hideTimer > 0f)
        {
            hideTimer -= Time.deltaTime;
            if (hideTimer <= 0f) SetVisible(false);
        }
    }

    private void HandleDamaged(int amount, Vector2 sourcePosition)
    {
        if (trigger != HealthNumberTrigger.OnDamage) return;

        SetVisible(true);
        hideTimer = hideDelayAfterLastHit;
    }

    private void UpdateText(int current, int max)
    {
        if (textMesh != null) textMesh.text = "HP: " + current;
    }

    private void BuildLabel(Vector3 offset, float scale, int fontSize, Color color)
    {
        labelObj = new GameObject("HealthNumber");
        labelObj.transform.SetParent(transform, false);
        labelObj.transform.localPosition = offset;
        labelObj.transform.localScale = Vector3.one * scale;

        textMesh = labelObj.AddComponent<TextMesh>();

        // LA MISMA LETRA QUE EL RESTO DEL JUEGO. Un `TextMesh` recien creado
        // viene con la Arial que trae Unity, y al lado de los numeros de dano
        // —que usan la tipografia del juego— cantaba como texto de otro lado.
        //
        // Se la pide prestada al prefab de los numeros de dano en vez de tener
        // su propia referencia: asi no hay dos fuentes que mantener en sincrono
        // y el dia que se cambie la del juego, esto la sigue sin que nadie lo
        // toque. El material va junto con la fuente, si no el texto sale con el
        // atlas equivocado y se ve como cuadraditos.
        DamageNumber reference = HitFeedback.FindSharedDamageNumberPrefab();
        TextMesh referenceText = reference != null ? reference.GetComponent<TextMesh>() : null;

        if (referenceText != null && referenceText.font != null)
        {
            textMesh.font = referenceText.font;

            MeshRenderer fontRenderer = labelObj.GetComponent<MeshRenderer>();
            if (fontRenderer != null) fontRenderer.material = referenceText.font.material;
        }

        textMesh.color = color;
        textMesh.fontSize = fontSize;
        textMesh.anchor = TextAnchor.LowerCenter;
        textMesh.alignment = TextAlignment.Center;

        MeshRenderer meshRenderer = labelObj.GetComponent<MeshRenderer>();
        if (meshRenderer != null) meshRenderer.sortingOrder = 11;
    }

    private void SetVisible(bool visible)
    {
        if (labelObj != null) labelObj.SetActive(visible);
    }
}
