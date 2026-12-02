using UnityEditor;
using UnityEngine;

public static class SpriteGridSlicer
{
    private const int CellSize = 32;

    [MenuItem("Tools/Slice Selected Sprites (32x32)")]
    private static void SliceSelected()
    {
        foreach (var obj in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(obj);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (importer == null || texture == null) continue;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = CellSize;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            int columns = texture.width / CellSize;
            int rows = texture.height / CellSize;
            var metas = new SpriteMetaData[columns * rows];
            int index = 0;
            for (int row = rows - 1; row >= 0; row--)
            {
                for (int col = 0; col < columns; col++)
                {
                    metas[index] = new SpriteMetaData
                    {
                        name = $"{texture.name}_{index}",
                        rect = new Rect(col * CellSize, row * CellSize, CellSize, CellSize),
                        alignment = (int)SpriteAlignment.Center,
                        pivot = new Vector2(0.5f, 0.5f)
                    };
                    index++;
                }
            }

            importer.spritesheet = metas;
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            Debug.Log($"[SpriteGridSlicer] {texture.name}: {columns}x{rows} frames ({metas.Length} total)");
        }
    }
}
