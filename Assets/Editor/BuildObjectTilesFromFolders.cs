using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class BuildObjectTilesFromFolders
{
    private static readonly string[] Categories =
    {
        "Blockage", "Bookshelf", "Bookshelf decor", "Boxes", "Chairs",
        "Doors", "Other", "Tables", "Torches", "Trapdoors"
    };

    private const string RootFolder = "Assets/2 Dungeon Tileset/2 Objects";
    private const string TilesOutputFolder = "Assets/2 Dungeon Tileset/2 Objects/Tiles";
    private const int PixelsPerUnit = 16;

    [MenuItem("Tools/Armar tiles desde carpetas de Objects")]
    private static void Build()
    {
        if (!AssetDatabase.IsValidFolder(TilesOutputFolder))
        {
            AssetDatabase.CreateFolder(RootFolder, "Tiles");
        }

        int fixedImports = 0;
        int createdTiles = 0;

        foreach (string category in Categories)
        {
            string folder = $"{RootFolder}/{category}";
            if (!AssetDatabase.IsValidFolder(folder)) continue;

            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { folder });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);

                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool changed = false;
                if (importer.spriteImportMode != SpriteImportMode.Single)
                {
                    importer.spriteImportMode = SpriteImportMode.Single;
                    changed = true;
                }
                if (!Mathf.Approximately(importer.spritePixelsPerUnit, PixelsPerUnit))
                {
                    importer.spritePixelsPerUnit = PixelsPerUnit;
                    changed = true;
                }
                if (importer.filterMode != FilterMode.Point)
                {
                    importer.filterMode = FilterMode.Point;
                    changed = true;
                }
                if (importer.textureCompression != TextureImporterCompression.Uncompressed)
                {
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    changed = true;
                }

                if (changed)
                {
                    EditorUtility.SetDirty(importer);
                    importer.SaveAndReimport();
                    fixedImports++;
                }

                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (sprite == null) continue;

                string tileName = $"{category.Replace(" ", "_")}_{Path.GetFileNameWithoutExtension(path)}";
                string tilePath = $"{TilesOutputFolder}/{tileName}.asset";

                if (AssetDatabase.LoadAssetAtPath<Tile>(tilePath) != null) continue;

                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprite;
                tile.colliderType = Tile.ColliderType.None;
                AssetDatabase.CreateAsset(tile, tilePath);
                createdTiles++;
            }
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"Listo: {fixedImports} imagenes reconfiguradas, {createdTiles} tiles nuevos creados en '{TilesOutputFolder}'.");
    }
}
