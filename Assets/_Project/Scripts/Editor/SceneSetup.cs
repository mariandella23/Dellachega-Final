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
        private static Sprite LoadAndConfigureSprite(string path, int ppu = 16)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                bool changed = false;
                if (importer.textureType != TextureImporterType.Sprite)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    changed = true;
                }
                if (importer.spritePixelsPerUnit != ppu)
                {
                    importer.spritePixelsPerUnit = ppu;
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
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                }
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        [MenuItem("Tools/Whitemore/Setup Scene (Sprites)")]
        public static void CreateSceneObjects()
        {
            // 0. Crear dinámicamente las etiquetas (Tags) necesarias si no existen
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

            // 1. Cargar y configurar todos los Sprites individuales (resolución 1024x1024)
            Sprite floorSprite = LoadAndConfigureSprite("Assets/_Project/Sprites/Environment/floor.png", 1024);
            Sprite wallSprite = LoadAndConfigureSprite("Assets/_Project/Sprites/Environment/wall.png", 1024);
            Sprite keySprite = LoadAndConfigureSprite("Assets/_Project/Sprites/Environment/key.png", 1024);
            Sprite gateSprite = LoadAndConfigureSprite("Assets/_Project/Sprites/Environment/gate.png", 1024);
            Sprite bgSprite = LoadAndConfigureSprite("Assets/_Project/Sprites/Environment/victorian_dungeon.png", 1024);
            Sprite coffinSprite = LoadAndConfigureSprite("Assets/_Project/Sprites/Environment/coffin.png", 1024);
            Sprite columnSprite = LoadAndConfigureSprite("Assets/_Project/Sprites/Environment/column.png", 1024);
            Sprite crateSprite = LoadAndConfigureSprite("Assets/_Project/Sprites/Environment/crate.png", 1024);

            if (floorSprite == null || wallSprite == null)
            {
                EditorUtility.DisplayDialog("Error", "No se encontraron los sprites base de piso o pared en Assets/_Project/Sprites/Environment/", "OK");
                return;
            }

            // 3. Limpiar objetos existentes para empezar de cero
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

            // 4. Mapa en forma de "P" con múltiples habitaciones y escondites
            // W = Pared, . = Piso vacío, S = Inicio Jugador, E = Enemigo, 1 y 2 = Llaves, G = Puerta de salida
            // B = Caja (Escondite), C = Ataúd (Escondite), L = Columna (Escondite)
            string[] map = new string[]
            {
                "WWWWWWWWWWWWWWWWWWWW",
                "W..................W",
                "W.WWWWWW.WWWWWWWWW.W",
                "W.W.B..W.W.B.2.C.W.W", // B = Caja, C = Ataúd, 2 = Llave 2
                "W.W.1..W.W.......W.W", // 1 = Llave 1
                "W.W.L..W.W.......W.W", // L = Columna
                "W.WWWWWW.WWWWWWWWW.W",
                "W........E.........W", // E = Spawn del Enemigo y patrulla
                "WWWWWWWW.W.WWWWWWWWW",
                "WSL......W.W.......W", // S = Jugador, L = Columna
                "WWWWWWWWWW.W.WWWWW.W",
                "W..........W.W.C.W.W", // C = Ataúd cerca de la salida
                "W.WWWWWWWWWW.W.G.W.W", // G = Reja de salida
                "W............W.B.W.W", // B = Caja cerca de la salida
                "WWWWWWWWWWWWWWWWWWWW"
            };

            int mapRows = map.Length;
            int mapCols = map[0].Length;

            Vector3 startPos = Vector3.zero;
            Vector3 enemyStartPos = Vector3.zero;
            Vector3 k1Pos = Vector3.zero;
            Vector3 k2Pos = Vector3.zero;
            Vector3 exitPos = Vector3.zero;

            // Colocar fondo victoriano
            if (bgSprite != null)
            {
                GameObject bgObj = new GameObject("Fondo_Victorian");
                bgObj.transform.SetParent(dungeonRoot.transform);
                // Centrado en el mapa
                bgObj.transform.position = new Vector3(mapCols / 2f - 0.5f, mapRows / 2f - 0.5f, 5f);
                bgObj.transform.localScale = new Vector3(25f, 20f, 1f); // Escalar para cubrir todo el nivel de 20x15
                SpriteRenderer bgSr = bgObj.AddComponent<SpriteRenderer>();
                bgSr.sprite = bgSprite;
                bgSr.sortingOrder = -10; // Fondo detrás de todo
                Debug.Log("Fondo victoriano colocado y centrado en la escena.");
            }

            // Generar cuadrícula del nivel
            for (int r = 0; r < mapRows; r++)
            {
                for (int c = 0; c < mapCols; c++)
                {
                    char tileType = map[r][c];
                    Vector3 tilePos = new Vector3(c, mapRows - 1 - r, 0);

                    // Todo lo que no sea pared tiene un piso abajo
                    if (tileType != 'W')
                    {
                        GameObject floorTile = new GameObject($"Floor_{c}_{r}");
                        floorTile.transform.SetParent(floorsRoot.transform);
                        floorTile.transform.position = tilePos;
                        SpriteRenderer sr = floorTile.AddComponent<SpriteRenderer>();
                        sr.sprite = floorSprite;
                        sr.sortingOrder = -2;
                    }

                    if (tileType == 'W')
                    {
                        GameObject wallTile = new GameObject($"Wall_{c}_{r}");
                        wallTile.transform.SetParent(wallsRoot.transform);
                        wallTile.transform.position = tilePos;
                        SpriteRenderer sr = wallTile.AddComponent<SpriteRenderer>();
                        sr.sprite = wallSprite;
                        sr.sortingOrder = -1;
                        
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
                    else if (tileType == '1')
                    {
                        k1Pos = tilePos;
                    }
                    else if (tileType == '2')
                    {
                        k2Pos = tilePos;
                    }
                    else if (tileType == 'G')
                    {
                        exitPos = tilePos;
                    }
                    else if (tileType == 'C' || tileType == 'L' || tileType == 'B')
                    {
                        string name = "";
                        Sprite sprite = null;
                        string spotName = "";
                        if (tileType == 'C')
                        {
                            name = "Coffin_HidingSpot";
                            sprite = coffinSprite;
                            spotName = "Ataúd";
                        }
                        else if (tileType == 'L')
                        {
                            name = "Column_HidingSpot";
                            sprite = columnSprite;
                            spotName = "Columna";
                        }
                        else if (tileType == 'B')
                        {
                            name = "Crate_HidingSpot";
                            sprite = crateSprite;
                            spotName = "Caja";
                        }

                        GameObject spotObj = new GameObject(name);
                        spotObj.transform.SetParent(dungeonRoot.transform);
                        spotObj.transform.position = tilePos;

                        SpriteRenderer sr = spotObj.AddComponent<SpriteRenderer>();
                        sr.sprite = sprite;
                        sr.sortingOrder = 0; // En la misma capa que el jugador

                        // Crear trigger collider 2D para interactuar
                        BoxCollider2D triggerCol = spotObj.AddComponent<BoxCollider2D>();
                        triggerCol.isTrigger = true;
                        triggerCol.size = new Vector2(0.8f, 0.8f);

                        // Adjuntar script HidingSpot
                        HidingSpot hs = spotObj.AddComponent<HidingSpot>();
                        hs.spotName = spotName;
                    }
                }
            }

            // 5. Posicionar EdmundGrey (Jugador)
            GameObject player = GameObject.Find("EdmundGrey");
            if (player == null) player = GameObject.Find("Player");

            if (player != null)
            {
                player.transform.position = startPos;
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

            // 6. Crear puntos de spawn auxiliares
            GameObject playerSpawnObj = GameObject.Find("PlayerSpawnPoint");
            if (playerSpawnObj == null) playerSpawnObj = new GameObject("PlayerSpawnPoint");
            playerSpawnObj.transform.position = startPos;

            GameObject enemySpawnObj = GameObject.Find("EnemySpawnPoint");
            if (enemySpawnObj == null) enemySpawnObj = new GameObject("EnemySpawnPoint");
            enemySpawnObj.transform.position = enemyStartPos;

            // 7. Crear llaves
            GameObject key1Obj = GameObject.Find("PrisonerKey");
            if (key1Obj != null) Object.DestroyImmediate(key1Obj);
            key1Obj = new GameObject("PrisonerKey");
            key1Obj.transform.position = k1Pos;
            key1Obj.tag = "Untagged";
            SpriteRenderer k1Sr = key1Obj.AddComponent<SpriteRenderer>();
            k1Sr.sprite = keySprite;
            k1Sr.sortingOrder = 0;
            BoxCollider2D k1Col = key1Obj.AddComponent<BoxCollider2D>();
            k1Col.isTrigger = true;
            k1Col.size = new Vector2(0.5f, 0.5f);
            KeyItem k1Script = key1Obj.AddComponent<KeyItem>();
            k1Script.keyType = KeyType.PrisonerKey;

            GameObject key2Obj = GameObject.Find("GuardianKey");
            if (key2Obj != null) Object.DestroyImmediate(key2Obj);
            key2Obj = new GameObject("GuardianKey");
            key2Obj.transform.position = k2Pos;
            key2Obj.tag = "Untagged";
            SpriteRenderer k2Sr = key2Obj.AddComponent<SpriteRenderer>();
            k2Sr.sprite = keySprite;
            k2Sr.sortingOrder = 0;
            BoxCollider2D k2Col = key2Obj.AddComponent<BoxCollider2D>();
            k2Col.isTrigger = true;
            k2Col.size = new Vector2(0.5f, 0.5f);
            KeyItem k2Script = key2Obj.AddComponent<KeyItem>();
            k2Script.keyType = KeyType.GuardianKey;

            // 8. Crear reja de salida
            GameObject exitGateObj = GameObject.Find("ExitGate");
            if (exitGateObj != null) Object.DestroyImmediate(exitGateObj);
            exitGateObj = new GameObject("ExitGate");
            exitGateObj.transform.position = exitPos;
            exitGateObj.tag = "ExitGate";
            SpriteRenderer gateSr = exitGateObj.AddComponent<SpriteRenderer>();
            gateSr.sprite = gateSprite;
            gateSr.sortingOrder = -1;
            BoxCollider2D gateCol = exitGateObj.AddComponent<BoxCollider2D>();
            gateCol.isTrigger = true;
            gateCol.size = new Vector2(1f, 1f);

            // 9. Crear y/o posicionar al Enemigo
            GameObject enemyObj = GameObject.Find("Enemy");
            bool isNewEnemy = false;
            if (enemyObj == null)
            {
                enemyObj = new GameObject("Enemy");
                isNewEnemy = true;
            }

            enemyObj.transform.position = enemyStartPos;
            enemyObj.tag = "Enemy";

            SpriteRenderer enemySr = enemyObj.GetComponent<SpriteRenderer>();
            if (enemySr == null)
            {
                enemySr = enemyObj.AddComponent<SpriteRenderer>();
            }

            // Asignar el sprite correcto del villano y quitar el tinte rojo si es nuevo o no tenía sprite
            if (isNewEnemy || enemySr.sprite == null || enemySr.sprite.name.Contains("parado"))
            {
                Object[] enemyAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Sprites/Enemy/Enemy_Walk.png");
                Sprite enemySprite = enemyAssets.OfType<Sprite>().FirstOrDefault();
                enemySr.sprite = enemySprite;
                enemySr.color = Color.white; // Sin tinte rojo
                enemySr.sortingOrder = 0;
            }

            Animator enemyAnim = enemyObj.GetComponent<Animator>();
            if (enemyAnim == null)
            {
                enemyAnim = enemyObj.AddComponent<Animator>();
            }

            if (isNewEnemy || enemyAnim.runtimeAnimatorController == null)
            {
                RuntimeAnimatorController enemyAnimCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Sprites/Enemy/EnemyController.controller");
                enemyAnim.runtimeAnimatorController = enemyAnimCtrl;
            }

            BoxCollider2D enemyCol = enemyObj.GetComponent<BoxCollider2D>();
            if (enemyCol == null)
            {
                enemyCol = enemyObj.AddComponent<BoxCollider2D>();
                enemyCol.size = new Vector2(0.8f, 0.8f);
            }

            EnemyPatrol patrol = enemyObj.GetComponent<EnemyPatrol>();
            if (patrol == null)
            {
                patrol = enemyObj.AddComponent<EnemyPatrol>();
            }
            // Patrulla el pasillo horizontal de la P (entre columna 8 y 18 en Y=7)
            patrol.pointA = new Vector2(8f, mapRows - 1 - 7);
            patrol.pointB = new Vector2(18f, mapRows - 1 - 7);
            patrol.speed = 2f;

            // 10. Actualizar referencias de LevelManager
            LevelManager levelManager = Object.FindFirstObjectByType<LevelManager>();
            if (levelManager != null)
            {
                SerializedObject so = new SerializedObject(levelManager);
                so.FindProperty("player").objectReferenceValue = player;
                so.FindProperty("enemy").objectReferenceValue = enemyObj;
                so.FindProperty("playerSpawnPoint").objectReferenceValue = playerSpawnObj.transform;
                so.FindProperty("enemySpawnPoint").objectReferenceValue = enemySpawnObj.transform;
                so.ApplyModifiedProperties();
                Debug.Log("Referencias de LevelManager actualizadas correctamente.");
            }

            // 11. Configurar cámara
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.05f, 0.05f, 1f);
                Debug.Log("Fondo de cámara configurado.");
            }

            // Marcar escena como sucia para guardar cambios
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log("Escenario victoriano en 'P' generado correctamente con escondites.");
            EditorUtility.DisplayDialog("Éxito", "¡Nivel victoriano en 'P' generado correctamente con fondo, muros, llaves, salida, enemigo y escondites (ataúdes, columnas, cajas)!", "A jugar");
        }
    }
}
