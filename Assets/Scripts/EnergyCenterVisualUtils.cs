using UnityEngine;

/// <summary>
/// Material compartido para los efectos de línea por código de las
/// habilidades del Centro de Energía (anillo de hielo, rayos eléctricos) —
/// mismo material que ya usan `EnergyCenterEffects`/`SpawnPointObjective`
/// para sus propios rayos, solo que expuesto acá para no repetir el
/// `Shader.Find` en cada habilidad nueva.
/// </summary>
public static class EnergyCenterVisualUtils
{
    private static Material lineMaterial;

    public static Material GetLineMaterial()
    {
        if (lineMaterial != null) return lineMaterial;

        Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("UI/Default");
        lineMaterial = shader != null ? new Material(shader) : null;
        return lineMaterial;
    }
}
