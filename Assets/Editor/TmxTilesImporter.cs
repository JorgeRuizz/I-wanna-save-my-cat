using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class TmxTilesImporter
{
    private const uint FlippedHorizontally = 0x80000000;
    private const uint FlippedVertically = 0x40000000;
    private const uint FlippedDiagonally = 0x20000000;
    private const uint FlipMask = FlippedHorizontally | FlippedVertically | FlippedDiagonally;

    private const string TmxRelativePath = "5Tiled_files/Dungeon Tileset.tmx";
    private const string TilesetFolder = "Assets/2 Dungeon Tileset/1 Tiles";
    private const string LayerName = "Tiles";
    private const int TileSize = 16;
    private const int TilesetColumns = 19;
    private const int TilesetImageHeight = 176;
    private const int TilesetFirstGid = 1;
    private const int TilesetTileCount = 209;

    [MenuItem("Tools/Importar Dungeon (capa Tiles)")]
    public static void Import()
    {
        string tmxPath = Path.Combine(Application.dataPath, TmxRelativePath);
        if (!File.Exists(tmxPath))
        {
            Debug.LogError($"No se encontró el archivo: {tmxPath}");
            return;
        }

        GameObject tilemapObject = GameObject.Find("Tilemap");
        Tilemap tilemap = tilemapObject != null ? tilemapObject.GetComponent<Tilemap>() : null;
        if (tilemap == null)
        {
            Debug.LogError("No se encontró un GameObject 'Tilemap' con componente Tilemap en la escena activa.");
            return;
        }

        string xml = File.ReadAllText(tmxPath);
        List<Chunk> chunks = ExtractChunks(xml, LayerName);
        if (chunks.Count == 0)
        {
            Debug.LogError($"No se encontraron datos para la capa '{LayerName}' en el archivo .tmx.");
            return;
        }

        Dictionary<(int x, int y), TileBase> tileLookup = BuildTileLookup();

        BoundsInt area = ComputeCellArea(chunks);
        tilemap.BoxFill(area.position, null, area.xMin, area.yMin, area.xMax - 1, area.yMax - 1);

        int placed = 0;
        int skipped = 0;

        foreach (Chunk chunk in chunks)
        {
            for (int row = 0; row < chunk.Height; row++)
            {
                for (int col = 0; col < chunk.Width; col++)
                {
                    uint raw = chunk.Data[row * chunk.Width + col];
                    if (raw == 0) continue;

                    bool flipH = (raw & FlippedHorizontally) != 0;
                    bool flipV = (raw & FlippedVertically) != 0;
                    bool flipD = (raw & FlippedDiagonally) != 0;
                    uint gid = raw & ~FlipMask;

                    int localId = (int)gid - TilesetFirstGid;
                    if (localId < 0 || localId >= TilesetTileCount)
                    {
                        skipped++;
                        continue;
                    }

                    int srcCol = localId % TilesetColumns;
                    int srcRow = localId / TilesetColumns;
                    int px = srcCol * TileSize;
                    int py = TilesetImageHeight - (srcRow * TileSize) - TileSize;

                    if (!tileLookup.TryGetValue((px, py), out TileBase tile))
                    {
                        skipped++;
                        continue;
                    }

                    int worldTiledCol = chunk.X + col;
                    int worldTiledRow = chunk.Y + row;
                    Vector3Int cell = new Vector3Int(worldTiledCol, -worldTiledRow, 0);

                    tilemap.SetTile(cell, tile);
                    if (flipH || flipV || flipD)
                    {
                        tilemap.SetTransformMatrix(cell, BuildFlipMatrix(flipH, flipV, flipD));
                    }

                    placed++;
                }
            }
        }

        EditorUtility.SetDirty(tilemap);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(tilemap.gameObject.scene);

        Debug.Log($"Importación de '{LayerName}' completa: {placed} tiles colocados, {skipped} omitidos (vacíos en el tileset importado).");
    }

    private static BoundsInt ComputeCellArea(List<Chunk> chunks)
    {
        int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;
        foreach (Chunk chunk in chunks)
        {
            int left = chunk.X;
            int right = chunk.X + chunk.Width;
            int top = -(chunk.Y + chunk.Height);
            int bottom = -chunk.Y;
            minX = Mathf.Min(minX, left);
            maxX = Mathf.Max(maxX, right);
            minY = Mathf.Min(minY, top);
            maxY = Mathf.Max(maxY, bottom);
        }
        return new BoundsInt(minX, minY, 0, maxX - minX, maxY - minY, 1);
    }

    private static Matrix4x4 BuildFlipMatrix(bool flipH, bool flipV, bool flipD)
    {
        float rotationDeg = 0f;
        bool mirrorX = false;

        if (flipD)
        {
            if (flipH && flipV) { rotationDeg = -90f; mirrorX = true; }
            else if (flipH) { rotationDeg = 90f; }
            else if (flipV) { rotationDeg = -90f; }
            else { rotationDeg = 90f; mirrorX = true; }
        }
        else
        {
            if (flipH && flipV) { rotationDeg = 180f; }
            else if (flipH) { mirrorX = true; }
            else if (flipV) { rotationDeg = 180f; mirrorX = true; }
        }

        Vector3 scale = new Vector3(mirrorX ? -1f : 1f, 1f, 1f);
        Quaternion rotation = Quaternion.Euler(0, 0, rotationDeg);
        return Matrix4x4.TRS(Vector3.zero, rotation, scale);
    }

    private static Dictionary<(int x, int y), TileBase> BuildTileLookup()
    {
        var result = new Dictionary<(int, int), TileBase>();
        string[] guids = AssetDatabase.FindAssets("t:TileBase", new[] { TilesetFolder });
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null || tile.sprite == null) continue;

            Rect r = tile.sprite.rect;
            var key = (Mathf.RoundToInt(r.x), Mathf.RoundToInt(r.y));
            result[key] = tile;
        }
        return result;
    }

    private static List<Chunk> ExtractChunks(string xml, string layerName)
    {
        var chunks = new List<Chunk>();

        Match layerMatch = Regex.Match(
            xml,
            $"<layer[^>]*name=\"{Regex.Escape(layerName)}\"[^>]*>(.*?)</layer>",
            RegexOptions.Singleline);

        if (!layerMatch.Success) return chunks;

        string layerBody = layerMatch.Groups[1].Value;

        MatchCollection chunkMatches = Regex.Matches(
            layerBody,
            "<chunk x=\"(-?\\d+)\" y=\"(-?\\d+)\" width=\"(\\d+)\" height=\"(\\d+)\">(.*?)</chunk>",
            RegexOptions.Singleline);

        foreach (Match m in chunkMatches)
        {
            int x = int.Parse(m.Groups[1].Value);
            int y = int.Parse(m.Groups[2].Value);
            int width = int.Parse(m.Groups[3].Value);
            int height = int.Parse(m.Groups[4].Value);
            string csv = m.Groups[5].Value;

            string[] rawValues = csv.Split(new[] { ',', '\n', '\r' }, System.StringSplitOptions.RemoveEmptyEntries);
            var data = new uint[width * height];
            for (int i = 0; i < data.Length && i < rawValues.Length; i++)
            {
                data[i] = uint.Parse(rawValues[i].Trim());
            }

            chunks.Add(new Chunk { X = x, Y = y, Width = width, Height = height, Data = data });
        }

        return chunks;
    }

    private struct Chunk
    {
        public int X;
        public int Y;
        public int Width;
        public int Height;
        public uint[] Data;
    }
}
