using UnityEngine;

/// <summary>
/// Una fila de la Tienda de Habilidades para UNA habilidad especial en
/// particular — muestra el grupo "Locked Group" (candado, texto grisado, lo
/// que le pongas visualmente) mientras todavía no la conseguiste de un
/// cofre, y cambia solo al grupo "Unlocked Group" (donde van los botones de
/// mejora reales de esa habilidad, agregados de a uno a medida que se
/// definan — mismo patrón que "Tormenta Eléctrica") apenas la agarrás.
///
/// Reusa el mismo chequeo genérico que ya existe para las 16 habilidades
/// (`AbilityPickup.IsUnlocked`), así que esta clase no necesita saber nada
/// especial de ninguna — solo elegís CUÁL es desde el dropdown "Ability
/// Type" en el Inspector, una vez por fila.
/// </summary>
public class AbilityShopEntry : MonoBehaviour
{
    [SerializeField] private SpecialAbilityType abilityType;

    [Header("Se prende uno u otro según si ya la conseguiste de un cofre")]
    [SerializeField] private GameObject lockedGroup;
    [SerializeField] private GameObject unlockedGroup;

    private void OnEnable()
    {
        Refresh();
    }

    private void Update()
    {
        Refresh();
    }

    private void Refresh()
    {
        bool unlocked = AbilityPickup.IsUnlocked(abilityType);
        if (lockedGroup != null) lockedGroup.SetActive(!unlocked);
        if (unlockedGroup != null) unlockedGroup.SetActive(unlocked);
    }
}
