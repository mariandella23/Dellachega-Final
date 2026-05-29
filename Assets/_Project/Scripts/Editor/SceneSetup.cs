using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;

namespace CatacumbasWhitemore.Editor
{
    public class SceneSetup
    {
        [MenuItem("Tools/Whitemore/Setup Scene (Sprites)")]
        public static void CreateSceneObjects()
        {
            // 0. Crear dinámicamente las etiquetas (Tags) necesarias si no existen para evitar excepciones de ejecución
            Object[] tagManagerAsset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagManagerAsset != null && tagManagerAsset.Length > 0)
            {
                SerializedObject tagManager = new SerializedObject(tagManagerAsset[0]);
                SerializedProperty tagsProp = tagManager.FindProperty("tags");

                string[] requiredTags = { "Enemy", "ExitGate" };
                foreach (string requiredTag in requiredTags)
                {
                    bool found = false;
                    for (int i = 0; i < tagsProp.arraySize; i++)
                    {
                        SerializedProperty t = tagsProp.GetArrayElementAtIndex(i);
                        if (t.stringValue == requiredTag)
                        {
                            found = true;
                            break;
                        }
                    }

                    if (!found)
                    {
                        tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                        tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = requiredTag;
                        Debug.Log($"Etiqueta añadida automáticamente al proyecto: {requiredTag}");
                    }
                }
                tagManager.ApplyModifiedProperties();
            }

            string texturePath = "Assets/_Project/Sprites/Tilemaps/walls_floor.png";
            
            // 1. Configure and Slice the texture
            TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Error", $"No se encontró la imagen en: {texturePath}", "OK");
                return;
            }

            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Repeat;

            byte[] fileData = File.ReadAllBytes(texturePath);
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(fileData);
            int width = tex.width;
            int height = tex.height;
            Object.DestroyImmediate(tex);

            int sliceWidth = 16;
            int sliceHeight = 16;
            List<SpriteMetaData> metadataList = new List<SpriteMetaData>();
            int index = 0;

            for (int y = height - sliceHeight; y >= 0; y -= sliceHeight)
            {
                for (int x = 0; x < width; x += sliceWidth)
                {
                    SpriteMetaData meta = new SpriteMetaData();
                    meta.rect = new Rect(x, y, sliceWidth, sliceHeight);
                    meta.alignment = 0; // Center
                    meta.pivot = new Vector2(0.5f, 0.5f);
                    meta.name = $"walls_floor_{index}";
                    metadataList.Add(meta);
                    index++;
                }
            }

            importer.spritesheet = metadataList.ToArray();
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);

            // 2. Load the sliced sprites
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(texturePath);
            Sprite[] sprites = allAssets.OfType<Sprite>().ToArray();

            if (sprites.Length == 0)
            {
                EditorUtility.DisplayDialog("Error", "No se pudieron generar los sprites.", "OK");
                return;
            }

            Sprite floorSprite = sprites.FirstOrDefault(s => s.name == "walls_floor_63");
            Sprite wallSprite = sprites.FirstOrDefault(s => s.name == "walls_floor_8") ?? sprites.FirstOrDefault(s => s.name == "walls_floor_0");

            if (floorSprite == null) floorSprite = sprites[0];
            if (wallSprite == null) wallSprite = sprites[0];

            // 3. Clean existing generated level objects to start fresh
            GameObject oldEscenario = GameObject.Find("Escenario_Fondo");
            if (oldEscenario != null) Object.DestroyImmediate(oldEscenario);
            
            GameObject oldDungeon = GameObject.Find("Dungeon");
            if (oldDungeon != null) Object.DestroyImmediate(oldDungeon);

            GameObject dungeonRoot = new GameObject("Dungeon");
            dungeonRoot.transform.position = Vector3.zero;

            GameObject floorsRoot = new GameObject("Floors");
            floorsRoot.transform.SetParent(dungeonRoot.transform);
            
            GameObject wallsRoot = new GameObject("Walls");
            wallsRoot.transform.SetParent(dungeonRoot.transform);

            // 4. Define the 20x15 Map Grid representing a loop at the top and a vertical path downwards
            string[] map = new string[]
            {
                "WWWWWWWWWWWWWWWWWWWW",
                "W..................W",
                "W.WWWWWW.WWWWWWWWW.W",
                "W.W....W.W.......W.W",
                "W.W.1..W.W.2.....W.W", // 1 = Prisoner Key, 2 = Guardian Key
                "W.W....W.W.......W.W",
                "W.WWWWWW.WWWWWWWWW.W",
                "W........E.........W", // E = Enemy Spawn & Patrol area
                "WWWWWWWW.W.WWWWWWWWW",
                "WS.......W.W.......W", // S = Start Point
                "WWWWWWWWWW.W.WWWWW.W",
                "W..........W.W...W.W",
                "W.WWWWWWWWWW.W.G.W.W", // G = Exit Gate
                "W............W...W.W",
                "WWWWWWWWWWWWWWWWWWWW"
            };

            int mapRows = map.Length;
            int mapCols = map[0].Length;

            Vector3 startPos = Vector3.zero;
            Vector3 enemyStartPos = Vector3.zero;
            Vector3 k1Pos = Vector3.zero;
            Vector3 k2Pos = Vector3.zero;
            Vector3 exitPos = Vector3.zero;

            // Generate Grid
            for (int r = 0; r < mapRows; r++)
            {
                for (int c = 0; c < mapCols; c++)
                {
                    char tileType = map[r][c];
                    Vector3 tilePos = new Vector3(c, mapRows - 1 - r, 0);

                    // All cells get a floor tile behind them so there is no blue background showing through corridors
                    if (tileType != 'W')
                    {
                        GameObject floorTile = new GameObject($"Floor_{c}_{r}");
                        floorTile.transform.SetParent(floorsRoot.transform);
                        floorTile.transform.position = tilePos;
                        SpriteRenderer sr = floorTile.AddComponent<SpriteRenderer>();
                        sr.sprite = floorSprite;
                        sr.sortingOrder = -2; // Floor is behind
                    }

                    if (tileType == 'W')
                    {
                        GameObject wallTile = new GameObject($"Wall_{c}_{r}");
                        wallTile.transform.SetParent(wallsRoot.transform);
                        wallTile.transform.position = tilePos;
                        SpriteRenderer sr = wallTile.AddComponent<SpriteRenderer>();
                        sr.sprite = wallSprite;
                        sr.sortingOrder = -1; // Wall is below player, above floor
                        
                        // Add physical collider
                        BoxCollider2D col = wallTile.AddComponent<BoxCollider2D>();
                        col.size = Vector2.one;
                    }
                    else if (tileType == 'S')
                    {
                        startPos = tilePos;
                    }
                    else if (tileType == 'E')
                    {
                        enemyStartPos = tilePos;
                    }
                    else if (tileType == '1') // Prisoner Key
                    {
                        k1Pos = tilePos;
                    }
                    else if (tileType == '2') // Guardian Key
                    {
                        k2Pos = tilePos;
                    }
                    else if (tileType == 'G') // Exit Gate
                    {
                        exitPos = tilePos;
                    }
                }
            }

            // 5. Position EdmundGrey (Player)
            GameObject player = GameObject.Find("EdmundGrey");
            if (player == null) player = GameObject.Find("Player");

            if (player != null)
            {
                player.transform.position = startPos;
                // Ensure player has BoxCollider2D and tag Player
                player.tag = "Player";
                BoxCollider2D playerCol = player.GetComponent<BoxCollider2D>();
                if (playerCol == null)
                {
                    playerCol = player.AddComponent<BoxCollider2D>();
                    playerCol.size = new Vector2(0.8f, 0.8f);
                }
            }
            else
            {
                Debug.LogWarning("No se encontró al jugador EdmundGrey en la escena para posicionarlo.");
            }

            // 6. Create spawn point indicators
            GameObject playerSpawnObj = GameObject.Find("PlayerSpawnPoint");
            if (playerSpawnObj == null) playerSpawnObj = new GameObject("PlayerSpawnPoint");
            playerSpawnObj.transform.position = startPos;

            GameObject enemySpawnObj = GameObject.Find("EnemySpawnPoint");
            if (enemySpawnObj == null) enemySpawnObj = new GameObject("EnemySpawnPoint");
            enemySpawnObj.transform.position = enemyStartPos;

            // 7. Create Keys
            // Create Key 1
            GameObject key1Obj = GameObject.Find("PrisonerKey");
            if (key1Obj != null) Object.DestroyImmediate(key1Obj);
            key1Obj = new GameObject("PrisonerKey");
            key1Obj.transform.position = k1Pos;
            key1Obj.tag = "Untagged";
            // Set simple visual representing key (e.g. walls_floor_15 or similar)
            SpriteRenderer k1Sr = key1Obj.AddComponent<SpriteRenderer>();
            k1Sr.sprite = sprites.FirstOrDefault(s => s.name == "walls_floor_9") ?? sprites[0];
            k1Sr.color = Color.yellow; // Tint yellow
            BoxCollider2D k1Col = key1Obj.AddComponent<BoxCollider2D>();
            k1Col.isTrigger = true;
            k1Col.size = new Vector2(0.5f, 0.5f);
            KeyItem k1Script = key1Obj.AddComponent<KeyItem>();
            k1Script.keyType = KeyType.PrisonerKey;

            // Create Key 2
            GameObject key2Obj = GameObject.Find("GuardianKey");
            if (key2Obj != null) Object.DestroyImmediate(key2Obj);
            key2Obj = new GameObject("GuardianKey");
            key2Obj.transform.position = k2Pos;
            key2Obj.tag = "Untagged";
            SpriteRenderer k2Sr = key2Obj.AddComponent<SpriteRenderer>();
            k2Sr.sprite = sprites.FirstOrDefault(s => s.name == "walls_floor_9") ?? sprites[0];
            k2Sr.color = Color.yellow;
            BoxCollider2D k2Col = key2Obj.AddComponent<BoxCollider2D>();
            k2Col.isTrigger = true;
            k2Col.size = new Vector2(0.5f, 0.5f);
            KeyItem k2Script = key2Obj.AddComponent<KeyItem>();
            k2Script.keyType = KeyType.GuardianKey;

            // 8. Create Exit Gate
            GameObject exitGateObj = GameObject.Find("ExitGate");
            if (exitGateObj != null) Object.DestroyImmediate(exitGateObj);
            exitGateObj = new GameObject("ExitGate");
            exitGateObj.transform.position = exitPos;
            exitGateObj.tag = "ExitGate";
            SpriteRenderer gateSr = exitGateObj.AddComponent<SpriteRenderer>();
            gateSr.sprite = sprites.FirstOrDefault(s => s.name == "walls_floor_13") ?? sprites[0]; // gate shape
            gateSr.color = Color.green;
            BoxCollider2D gateCol = exitGateObj.AddComponent<BoxCollider2D>();
            gateCol.isTrigger = true;
            gateCol.size = new Vector2(1f, 1f);

            // 9. Create/Position Enemy
            GameObject enemyObj = GameObject.Find("Enemy");
            if (enemyObj != null) Object.DestroyImmediate(enemyObj);
            enemyObj = new GameObject("Enemy");
            enemyObj.transform.position = enemyStartPos;
            enemyObj.tag = "Enemy";
            SpriteRenderer enemySr = enemyObj.AddComponent<SpriteRenderer>();
            
            // Load player idle sprite and tint red for enemy visual fallback
            Object[] playerAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Sprites/Player/parado.png");
            Sprite enemySprite = playerAssets.OfType<Sprite>().FirstOrDefault();
            enemySr.sprite = enemySprite;
            enemySr.color = new Color(1f, 0.3f, 0.3f, 1f); // Tint red
            enemySr.sortingOrder = 0; // Draw on player layer

            BoxCollider2D enemyCol = enemyObj.AddComponent<BoxCollider2D>();
            enemyCol.size = new Vector2(0.8f, 0.8f);
            
            // Add EnemyPatrol script
            EnemyPatrol patrol = enemyObj.AddComponent<EnemyPatrol>();
            // Patrol corridor between column 8 and 18 at Y = 7
            patrol.pointA = new Vector2(8f, mapRows - 1 - 7);
            patrol.pointB = new Vector2(18f, mapRows - 1 - 7);
            patrol.speed = 2f;

            // 10. Update LevelManager references automatically in the active scene
            LevelManager levelManager = Object.FindObjectOfType<LevelManager>();
            if (levelManager != null)
            {
                // We use SerializedObject to safely assign references to private serialized fields
                SerializedObject so = new SerializedObject(levelManager);
                so.FindProperty("player").objectReferenceValue = player;
                so.FindProperty("enemy").objectReferenceValue = enemyObj;
                so.FindProperty("playerSpawnPoint").objectReferenceValue = playerSpawnObj.transform;
                so.FindProperty("enemySpawnPoint").objectReferenceValue = enemySpawnObj.transform;
                so.ApplyModifiedProperties();
                Debug.Log("LevelManager references configured successfully.");
            }

            // 11. Configure Camera solid background color
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.05f, 0.05f, 1f); // Dark grey background
                Debug.Log("Camera clear flags updated to SolidColor with dark color.");
            }

            // Mark scene as dirty
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log("Dungeon level map built successfully from scratch.");
            EditorUtility.DisplayDialog("Éxito", "¡Nivel completo de laberinto en 'P' generado de cero con colisiones, llaves, salida, enemigo y cámara!", "¡A jugar!");
        }
    }
}
