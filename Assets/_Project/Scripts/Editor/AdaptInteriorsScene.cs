using UnityEngine;
using UnityEditor;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.Tilemaps;
using UnityEditor.SceneManagement;

namespace CatacumbasWhitemore.Editor
{
    public class AdaptInteriorsScene
    {
        private static void CleanSceneDuplicates()
        {
            // 1. Destruir mapas, grids y objetos de decoración importados
            GameObject gridObj = GameObject.Find("Grid");
            if (gridObj != null) Object.DestroyImmediate(gridObj);

            GameObject doorsObj = GameObject.Find("Doorslh");
            if (doorsObj != null) Object.DestroyImmediate(doorsObj);

            GameObject propsObj = GameObject.Find("props");
            if (propsObj != null) Object.DestroyImmediate(propsObj);

            GameObject props2Obj = GameObject.Find("props2");
            if (props2Obj != null) Object.DestroyImmediate(props2Obj);

            GameObject details1 = GameObject.Find("DetailsOnTheWall");
            if (details1 != null) Object.DestroyImmediate(details1);
            
            GameObject details3 = GameObject.Find("DetailsOnTheWall3");
            if (details3 != null) Object.DestroyImmediate(details3);

            // 2. Destruir personajes duplicados (Edmund y el Player genérico del asset pack)
            GameObject p1 = GameObject.Find("EdmundGrey");
            if (p1 != null) Object.DestroyImmediate(p1);
            GameObject p2 = GameObject.Find("Player");
            if (p2 != null) Object.DestroyImmediate(p2);

            // 3. Destruir todas las luces globales duplicadas
            GameObject gl1 = GameObject.Find("Global Light 2D");
            if (gl1 != null) Object.DestroyImmediate(gl1);
            GameObject gl2 = GameObject.Find("GlobalLight");
            if (gl2 != null) Object.DestroyImmediate(gl2);

            // 4. Destruir EventSystems duplicados
            GameObject es1 = GameObject.Find("EventSystem");
            if (es1 != null) Object.DestroyImmediate(es1);

            // 5. Destruir managers y UI antiguas
            GameObject lm = GameObject.Find("LevelManager");
            if (lm != null) Object.DestroyImmediate(lm);
            GameObject ui = GameObject.Find("GameUI");
            if (ui != null) Object.DestroyImmediate(ui);

            // 6. Destruir absolutamente todos los escondites, llaves, rejas y spawnpoints anteriores
            GameObject[] allObjs = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            foreach (var go in allObjs)
            {
                if (go != null && (go.name.Contains("_HidingSpot") || 
                                   go.name == "PrisonerKey" || 
                                   go.name == "GuardianKey" || 
                                   go.name == "ExitGate" || 
                                   go.name == "PlayerSpawnPoint" || 
                                   go.name == "EnemySpawnPoint" || 
                                   go.name == "Main Camera"))
                {
                    Object.DestroyImmediate(go);
                }
            }
        }

        [MenuItem("Tools/Whitemore/Clear Map (Black Screen)")]
        public static void ClearMapAndSetBlackScreen()
        {
            // 1. Guardar la escena actual antes de hacer nada
            EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            // 2. Limpieza completa de duplicados, mapas y objetos viejos en la escena
            CleanSceneDuplicates();

            // 3. Volver a cargar los prefabs de Edmund y el Enemigo desde la escena original
            string sampleScenePath = "Assets/Scenes/juego.unity";
            if (!File.Exists(sampleScenePath))
            {
                sampleScenePath = "Assets/Scenes/SampleScene.unity";
            }
            if (!File.Exists(sampleScenePath))
            {
                Debug.LogError($"No se pudo encontrar la escena original en: {sampleScenePath}");
                return;
            }

            var originalScene = EditorSceneManager.OpenScene(sampleScenePath, OpenSceneMode.Additive);
            
            GameObject originalPlayer = GameObject.Find("EdmundGrey");
            if (originalPlayer == null) originalPlayer = GameObject.Find("Player");
            GameObject originalEnemy = GameObject.Find("Enemy");
            GameObject originalLevelManager = GameObject.Find("LevelManager");
            GameObject originalGameUI = GameObject.Find("GameUI");
            GameObject originalEventSystem = GameObject.Find("EventSystem");
            GameObject originalGlobalLight = GameObject.Find("Global Light 2D");

            string tempDir = "Assets/TempPrefabs";
            if (!Directory.Exists(tempDir)) Directory.CreateDirectory(tempDir);
            
            GameObject playerPrefab = PrefabUtility.SaveAsPrefabAsset(originalPlayer, tempDir + "/Player.prefab");
            GameObject enemyPrefab = originalEnemy != null ? PrefabUtility.SaveAsPrefabAsset(originalEnemy, tempDir + "/Enemy.prefab") : null;
            GameObject lmPrefab = originalLevelManager != null ? PrefabUtility.SaveAsPrefabAsset(originalLevelManager, tempDir + "/LevelManager.prefab") : null;
            GameObject uiPrefab = originalGameUI != null ? PrefabUtility.SaveAsPrefabAsset(originalGameUI, tempDir + "/GameUI.prefab") : null;
            GameObject esPrefab = originalEventSystem != null ? PrefabUtility.SaveAsPrefabAsset(originalEventSystem, tempDir + "/EventSystem.prefab") : null;
            GameObject glPrefab = originalGlobalLight != null ? PrefabUtility.SaveAsPrefabAsset(originalGlobalLight, tempDir + "/GlobalLight.prefab") : null;

            EditorSceneManager.CloseScene(originalScene, true);

            // 4. Instanciar en el vacío (Posiciones por defecto)
            GameObject playerObj = PrefabUtility.InstantiatePrefab(playerPrefab) as GameObject;
            playerObj.name = "EdmundGrey";
            playerObj.transform.position = Vector3.zero;

            GameObject enemyObj = enemyPrefab != null ? PrefabUtility.InstantiatePrefab(enemyPrefab) as GameObject : null;
            if (enemyObj != null)
            {
                enemyObj.name = "Enemy";
                enemyObj.transform.position = new Vector3(6f, 0f, 0f);
            }

            GameObject lmObj = lmPrefab != null ? PrefabUtility.InstantiatePrefab(lmPrefab) as GameObject : null;
            if (lmObj != null) lmObj.name = "LevelManager";

            GameObject uiObj = uiPrefab != null ? PrefabUtility.InstantiatePrefab(uiPrefab) as GameObject : null;
            if (uiObj != null) uiObj.name = "GameUI";

            GameObject esObj = esPrefab != null ? PrefabUtility.InstantiatePrefab(esPrefab) as GameObject : null;
            if (esObj != null) esObj.name = "EventSystem";

            GameObject glObj = glPrefab != null ? PrefabUtility.InstantiatePrefab(glPrefab) as GameObject : null;
            if (glObj == null) glObj = new GameObject("Global Light 2D");
            else glObj.name = "Global Light 2D";

            // Luz global a 0.85f (Intensidad alta para que se vea todo claro, sin oscuridad extrema)
            var lightComponent = glObj.GetComponent("Light2D");
            if (lightComponent == null) lightComponent = glObj.GetComponent("UnityEngine.Rendering.Universal.Light2D");
            if (lightComponent == null)
            {
                System.Type l2DType = System.Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
                if (l2DType != null) lightComponent = glObj.AddComponent(l2DType);
            }
            if (lightComponent != null)
            {
                var colorProp = lightComponent.GetType().GetProperty("color");
                var intensityProp = lightComponent.GetType().GetProperty("intensity");
                if (colorProp != null) colorProp.SetValue(lightComponent, Color.white); // Luz blanca natural
                if (intensityProp != null) intensityProp.SetValue(lightComponent, 0.85f); // 85% de brillo
            }

            // Desactivar luces de linterna y aura si las tuvieran para evitar distorsiones
            if (playerObj != null)
            {
                Transform tLight = playerObj.transform.Find("PlayerLanternLight");
                if (tLight != null) Object.DestroyImmediate(tLight.gameObject);
            }
            if (enemyObj != null)
            {
                Transform tLight = enemyObj.transform.Find("EnemyAuraLight");
                if (tLight != null) Object.DestroyImmediate(tLight.gameObject);
            }

            // Configurar cámara principal con seguimiento
            GameObject camObj = new GameObject("Main Camera");
            Camera mainCam = camObj.AddComponent<Camera>();
            camObj.tag = "MainCamera";
            mainCam.transform.position = new Vector3(0f, 0f, -10f);
            mainCam.orthographic = true;
            mainCam.orthographicSize = 6f;
            mainCam.clearFlags = CameraClearFlags.SolidColor;
            mainCam.backgroundColor = Color.black;

            CameraFollow camFollow = camObj.AddComponent<CameraFollow>();
            camFollow.target = playerObj.transform;
            camFollow.smoothSpeed = 5f;

            // Configurar spawn points en LevelManager
            if (lmObj != null)
            {
                LevelManager levelManager = lmObj.GetComponent<LevelManager>();
                if (levelManager != null)
                {
                    GameObject pSpawn = new GameObject("PlayerSpawnPoint");
                    pSpawn.transform.position = Vector3.zero;
                    GameObject eSpawn = new GameObject("EnemySpawnPoint");
                    eSpawn.transform.position = new Vector3(6f, 0f, 0f);

                    SerializedObject so = new SerializedObject(levelManager);
                    so.FindProperty("player").objectReferenceValue = playerObj;
                    so.FindProperty("enemy").objectReferenceValue = enemyObj;
                    so.FindProperty("playerSpawnPoint").objectReferenceValue = pSpawn.transform;
                    so.FindProperty("enemySpawnPoint").objectReferenceValue = eSpawn.transform;
                    so.ApplyModifiedProperties();
                }
            }

            // Configurar coordenadas de patrulla para el enemigo
            if (enemyObj != null)
            {
                EnemyPatrol patrol = enemyObj.GetComponent<EnemyPatrol>();
                if (patrol != null)
                {
                    patrol.pointA = new Vector2(2f, 0f);
                    patrol.pointB = new Vector2(10f, 0f);
                    patrol.speed = 1.8f;
                }
            }

            // 5. Eliminar la carpeta de prefabs temporales
            AssetDatabase.DeleteAsset(tempDir);

            // Guardar cambios en la escena
            var targetScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(targetScene);
            EditorSceneManager.SaveScene(targetScene);

            Debug.Log("¡Escena simplificada exitosamente a negro con buena iluminación!");
            EditorUtility.DisplayDialog("Limpieza Completa", "¡Se ha limpiado el mapa, los escondites y las llaves. Quedan únicamente Edmund, el Enemigo y la cámara con iluminación clara al 85%!", "¡Excelente!");
        }

        private static void CreateHidingSpot(string gameObjectName, Vector3 position, Sprite sprite, string spotName)
        {
            GameObject spotObj = new GameObject(gameObjectName);
            spotObj.transform.position = position;

            SpriteRenderer sr = spotObj.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 6;

            BoxCollider2D triggerCol = spotObj.AddComponent<BoxCollider2D>();
            triggerCol.isTrigger = true;
            triggerCol.size = new Vector2(0.8f, 0.8f);

            HidingSpot hs = spotObj.AddComponent<HidingSpot>();
            hs.spotName = spotName;
        }
    }
}
