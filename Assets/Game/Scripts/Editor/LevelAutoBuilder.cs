using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

[InitializeOnLoad]
public static class LevelAutoBuilder
{
    private const string PrefKey = "Level01_AutoBuilt_130Tiles_v2";
    private const string PackedSheetPath = "Assets/Game/Art/Kenney/tilemap_packed.png";
    private const string BgSheetPath = "Assets/Game/Art/Kenney/tilemap-backgrounds_packed.png";
    private const string GroundTileAssetPath = "Assets/Game/Art/Kenney/tilemap_packed_22.asset";
    private const string PlatformTileAssetPath = "Assets/Game/Art/Kenney/tilemap_packed_23.asset";
    private const string GroundSpritePath = "Assets/Game/Art/Kenney/ground_tile.png";
    private const string PlatformSpritePath = "Assets/Game/Art/Kenney/platform_tile.png";
    private const string BgSpritePath = "Assets/Game/Art/Kenney/bg_tile.png";

    static LevelAutoBuilder()
    {
        EditorApplication.delayCall += RunOnceIfNeeded;
    }

    private static void RunOnceIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorPrefs.GetBool(PrefKey, false)) return;

        BuildLevel();
        EditorPrefs.SetBool(PrefKey, true);
    }

    [MenuItem("Tools/Fix Sprites & Build 130-Tile Level")]
    public static void BuildLevel()
    {
        // 1. Extract valid 18x18 sprites from existing Kenney tilemap_packed.png
        Sprite groundSprite = ExtractFirstSolidBlock(PackedSheetPath, GroundSpritePath, 0, 18);
        Sprite platformSprite = ExtractFirstSolidBlock(PackedSheetPath, PlatformSpritePath, 1, 18);

        // Fallback if second solid block isn't found in row 0..8
        if (platformSprite == null) platformSprite = groundSprite;

        if (groundSprite == null)
        {
            Debug.LogError("[LevelAutoBuilder] Could not extract sprites from " + PackedSheetPath);
            return;
        }

        // 2. Assign sprites + solid Grid collider to existing tile assets
        Tile groundTile = ConfigureTileAsset(GroundTileAssetPath, groundSprite);
        Tile platformTile = ConfigureTileAsset(PlatformTileAssetPath, platformSprite);

        if (groundTile == null || platformTile == null)
        {
            Debug.LogError("[LevelAutoBuilder] Missing tilemap_packed_22.asset or tilemap_packed_23.asset.");
            return;
        }

        // 3. Open Level01 scene
        var activeScene = EditorSceneManager.GetActiveScene();
        if (!activeScene.isLoaded || activeScene.path != "Assets/Scenes/Level01.unity")
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            activeScene = EditorSceneManager.OpenScene("Assets/Scenes/Level01.unity");
        }

        // 4. Rebuild ground Tilemap (x: -14 to 115 => 130 tiles long)
        GameObject groundObj = GameObject.Find("ground");
        if (groundObj == null)
        {
            Debug.LogError("[LevelAutoBuilder] 'ground' GameObject not found in Level01.");
            return;
        }

        Tilemap groundTilemap = groundObj.GetComponent<Tilemap>();
        groundTilemap.ClearAllTiles();

        for (int x = -14; x <= 115; x++)
        {
            bool isGap = (x >= 18 && x <= 20) ||
                         (x >= 38 && x <= 40) ||
                         (x >= 58 && x <= 60) ||
                         (x >= 78 && x <= 80) ||
                         (x >= 96 && x <= 98);

            if (!isGap)
            {
                // Solid top floor row + sub-floor row so it looks grounded and substantial
                groundTilemap.SetTile(new Vector3Int(x, -7, 0), groundTile);
                groundTilemap.SetTile(new Vector3Int(x, -8, 0), platformTile);
            }
        }

        // Raised platforms
        FillRow(groundTilemap, platformTile, 4, 8, -4);
        FillRow(groundTilemap, platformTile, 14, 17, -3);
        FillRow(groundTilemap, platformTile, 24, 29, -4);
        FillRow(groundTilemap, platformTile, 31, 34, -2);
        FillRow(groundTilemap, platformTile, 44, 49, -4);
        FillRow(groundTilemap, platformTile, 51, 55, -2);
        FillRow(groundTilemap, platformTile, 64, 69, -4);
        FillRow(groundTilemap, platformTile, 71, 75, -2);
        FillRow(groundTilemap, platformTile, 84, 89, -4);
        FillRow(groundTilemap, platformTile, 102, 107, -4);

        // Finish staircase
        FillRow(groundTilemap, platformTile, 110, 115, -6);
        FillRow(groundTilemap, platformTile, 112, 115, -5);
        FillRow(groundTilemap, platformTile, 114, 115, -4);

        groundTilemap.CompressBounds();
        groundTilemap.RefreshAllTiles();

        // Ensure ground collider is solid and enabled (no empty CompositeCollider2D merge)
        var tilemapCollider = groundObj.GetComponent<TilemapCollider2D>();
        if (tilemapCollider != null)
        {
            tilemapCollider.enabled = true;
            tilemapCollider.isTrigger = false;
            tilemapCollider.compositeOperation = Collider2D.CompositeOperation.None;
            tilemapCollider.ProcessTilemapChanges();
        }

        // 5. Fill background Tilemap using existing Kenney background art
        GameObject bgObj = GameObject.Find("background");
        if (bgObj != null)
        {
            Tilemap bgTilemap = bgObj.GetComponent<Tilemap>();
            Sprite bgSprite = ExtractFirstSolidBlock(BgSheetPath, BgSpritePath, 0, 24);
            if (bgTilemap != null && bgSprite != null)
            {
                string bgTileAssetPath = "Assets/Game/Art/Kenney/bg_tile_asset.asset";
                Tile bgTile = AssetDatabase.LoadAssetAtPath<Tile>(bgTileAssetPath);
                if (bgTile == null)
                {
                    bgTile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(bgTile, bgTileAssetPath);
                }
                bgTile.sprite = bgSprite;
                bgTile.colliderType = Tile.ColliderType.None;
                bgTile.color = new Color(0.85f, 0.93f, 1f, 1f);
                EditorUtility.SetDirty(bgTile);

                bgTilemap.ClearAllTiles();
                for (int x = -25; x <= 130; x++)
                {
                    for (int y = -12; y <= 10; y++)
                    {
                        bgTilemap.SetTile(new Vector3Int(x, y, 0), bgTile);
                    }
                }
                bgTilemap.CompressBounds();
                bgTilemap.RefreshAllTiles();
                EditorUtility.SetDirty(bgTilemap);
            }
        }

        // 6. Set a pleasant sky background color on Main Camera too
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.backgroundColor = new Color(0.55f, 0.78f, 0.95f, 1f);
            EditorUtility.SetDirty(cam);
        }

        // 7. Wire PlayerController references properly
        GameObject playerObj = GameObject.Find("player");
        if (playerObj != null)
        {
            // Place player safely just above floor at x = -12
            Vector3 p = playerObj.transform.position;
            playerObj.transform.position = new Vector3(-12f, -5.2f, p.z);

            var controller = playerObj.GetComponent<PlayerController>();
            if (controller != null)
            {
                Transform gc = playerObj.transform.Find("GroundCheck");
                if (gc != null) controller.groundCheck = gc;
                int groundLayerIndex = LayerMask.NameToLayer("Ground");
                if (groundLayerIndex >= 0) controller.groundLayer = 1 << groundLayerIndex;
                EditorUtility.SetDirty(controller);
            }
            EditorUtility.SetDirty(playerObj.transform);
        }

        AssetDatabase.SaveAssets();
        EditorUtility.SetDirty(groundTilemap);
        EditorSceneManager.MarkSceneDirty(activeScene);
        EditorSceneManager.SaveScene(activeScene);
        EditorApplication.QueuePlayerLoopUpdate();
        SceneView.RepaintAll();

        Debug.Log("[LevelAutoBuilder] DONE! Fixed sprites, solid Grid colliders, background, and 130-tile Level01!");
    }

    private static Sprite ExtractFirstSolidBlock(string srcPath, string dstPath, int skipCount, int size)
    {
        if (!File.Exists(srcPath)) return null;

        byte[] bytes = File.ReadAllBytes(srcPath);
        Texture2D tex = new Texture2D(2, 2);
        if (!tex.LoadImage(bytes)) return null;

        int found = 0;
        int cols = tex.width / size;
        int rows = tex.height / size;

        // Scan from top row downward
        for (int r = rows - 1; r >= 0; r--)
        {
            for (int c = 0; c < cols; c++)
            {
                int px = c * size;
                int py = r * size;
                Color[] pixels = tex.GetPixels(px, py, size, size);

                int opaque = 0;
                for (int i = 0; i < pixels.Length; i++)
                {
                    if (pixels[i].a > 0.9f) opaque++;
                }

                // Only pick mostly solid blocks
                if (opaque >= (int)(pixels.Length * 0.95f))
                {
                    if (found == skipCount)
                    {
                        Texture2D outTex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                        outTex.SetPixels(pixels);
                        outTex.Apply();
                        File.WriteAllBytes(dstPath, outTex.EncodeToPNG());
                        Object.DestroyImmediate(outTex);
                        Object.DestroyImmediate(tex);

                        AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceUpdate);
                        var importer = AssetImporter.GetAtPath(dstPath) as TextureImporter;
                        if (importer != null)
                        {
                            importer.textureType = TextureImporterType.Sprite;
                            importer.spriteImportMode = SpriteImportMode.Single;
                            importer.spritePixelsToUnits = size;
                            importer.filterMode = FilterMode.Point;
                            importer.textureCompression = TextureImporterCompression.Uncompressed;
                            importer.SaveAndReimport();
                        }

                        return AssetDatabase.LoadAssetAtPath<Sprite>(dstPath);
                    }
                    found++;
                }
            }
        }

        Object.DestroyImmediate(tex);
        return null;
    }

    private static Tile ConfigureTileAsset(string assetPath, Sprite sprite)
    {
        Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(assetPath);
        if (tile == null) return null;
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.Grid;
        tile.color = Color.white;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    private static void FillRow(Tilemap tilemap, TileBase tile, int startX, int endX, int y)
    {
        for (int x = startX; x <= endX; x++)
        {
            tilemap.SetTile(new Vector3Int(x, y, 0), tile);
        }
    }
}
