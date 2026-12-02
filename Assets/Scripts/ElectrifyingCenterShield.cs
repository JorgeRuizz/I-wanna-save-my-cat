using System.Collections.Generic;
using UnityEngine;

/// <summary>Escudo visual compartido por todas las trampas electrificantes
/// que cubren al mismo Centro. No añade collider, daño ni invulnerabilidad.</summary>
[DisallowMultipleComponent]
public class ElectrifyingCenterShield : MonoBehaviour
{
    private readonly HashSet<ElectrifyingTrap> owners = new HashSet<ElectrifyingTrap>();
    private SpriteRenderer shieldRenderer;
    private EnergyCenterEffects center;

    private void Awake()
    {
        center = GetComponent<EnergyCenterEffects>();
        GameObject visual = new GameObject("EscudoElectrificado");
        visual.transform.SetParent(transform, false);
        // Un poco por detrás del núcleo: el Centro y los personajes que
        // pasen por delante conservan la profundidad normal del suelo.
        visual.transform.localPosition = new Vector3(0f, 0.02f, -0.03f);
        visual.transform.localScale = new Vector3(1.35f, 1.35f, 1f);

        shieldRenderer = visual.AddComponent<SpriteRenderer>();
        shieldRenderer.sprite = ElectrifyingTrapSpriteFactory.CenterShield;
        if (center != null)
        {
            shieldRenderer.sortingLayerID = center.CoreVisualSortingLayerID;
            shieldRenderer.sortingOrder = center.CoreVisualSortingOrder;
        }
        else
        {
            shieldRenderer.sortingOrder = GroundDepth.GroundOrder + 1;
        }
        shieldRenderer.spriteSortPoint = SpriteSortPoint.Pivot;
        shieldRenderer.color = Color.white;
    }

    public static ElectrifyingCenterShield Ensure(EnergyCenterEffects center)
    {
        if (center == null) return null;
        ElectrifyingCenterShield shield = center.GetComponent<ElectrifyingCenterShield>();
        if (shield == null) shield = center.gameObject.AddComponent<ElectrifyingCenterShield>();
        return shield;
    }

    public void AddOwner(ElectrifyingTrap owner)
    {
        if (owner == null) return;
        owners.Add(owner);
        if (shieldRenderer != null && !shieldRenderer.enabled) shieldRenderer.enabled = true;
    }

    public void RemoveOwner(ElectrifyingTrap owner)
    {
        owners.Remove(owner);
        if (owners.Count == 0 && shieldRenderer != null) shieldRenderer.enabled = false;
    }

    private void Update()
    {
        if (owners.Count == 0)
        {
            if (shieldRenderer != null) shieldRenderer.enabled = false;
            return;
        }

        if (center != null && shieldRenderer != null)
        {
            shieldRenderer.sortingOrder = center.CoreVisualSortingOrder;
            float alpha = 0.62f + Mathf.Sin(Time.time * 5f) * 0.12f;
            shieldRenderer.color = new Color(0.9f, 0.97f, 1f, alpha);
        }
    }

    private void OnDestroy()
    {
        if (shieldRenderer != null) Destroy(shieldRenderer.gameObject);
    }
}
