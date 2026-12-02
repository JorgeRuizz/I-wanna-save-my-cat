using UnityEngine;
using UnityEngine.UI;

public class LevelPipBar : MonoBehaviour
{
    [SerializeField] private Image pipPrefab;
    [SerializeField] private Color filledColor = Color.white;
    [SerializeField] private Color emptyColor = new Color(1f, 1f, 1f, 0.25f);

    private Image[] pips;

    public void SetLevel(int current, int max)
    {
        EnsurePips(max);

        for (int i = 0; i < pips.Length; i++)
        {
            pips[i].color = i < current ? filledColor : emptyColor;
        }
    }

    /// <summary>Para no repetir el aviso en cada cuadro. Ver abajo.</summary>
    private bool warnedAboutMissingPrefab;

    private void EnsurePips(int count)
    {
        // SIN PREFAB NO SE REVIENTA, SE AVISA.
        //
        // Antes esto llamaba a `Instantiate(null)` y tiraba una
        // ArgumentException. Lo caro no era el error en si: la excepcion sube
        // por `SetLevel` hasta `Shop.UpdateAllCostTexts`, que actualiza TODOS
        // los precios y niveles de la Tienda uno tras otro — asi que una sola
        // referencia perdida dejaba la Tienda ENTERA sin precios, sin niveles y
        // sin puntitos, y el mensaje de la consola no decia cual de las 32
        // filas era.
        //
        // Ahora la fila se queda sin puntitos, el resto de la Tienda se arma
        // igual, y el aviso dice exactamente que objeto hay que mirar.
        if (pipPrefab == null)
        {
            if (pips == null) pips = new Image[0];

            if (!warnedAboutMissingPrefab)
            {
                warnedAboutMissingPrefab = true;
                Debug.LogWarning("LevelPipBar sin \"Pip Prefab\" asignado en \"" + HierarchyPath()
                    + "\". Esa fila se queda sin puntitos; el resto de la Tienda sigue funcionando."
                    + " Arrastrale Assets/prefabs/ui/Pip Prefab.prefab en el Inspector.", this);
            }

            return;
        }

        if (pips != null && pips.Length == count) return;

        if (pips != null)
        {
            foreach (Image pip in pips)
            {
                if (pip != null) Destroy(pip.gameObject);
            }
        }

        pips = new Image[count];
        for (int i = 0; i < count; i++)
        {
            pips[i] = Instantiate(pipPrefab, transform);
            pips[i].gameObject.SetActive(true);
        }
    }

    /// <summary>La ruta completa en la jerarquia, para que el aviso sirva de
    /// algo: "LevelPipBar sin prefab" sin decir cual, entre 32 filas, obliga a
    /// revisarlas una por una. El `this` que se le pasa al LogWarning ademas lo
    /// deja seleccionable desde la consola.</summary>
    private string HierarchyPath()
    {
        string path = name;

        for (Transform parent = transform.parent; parent != null; parent = parent.parent)
        {
            path = parent.name + "/" + path;
        }

        return path;
    }
}
