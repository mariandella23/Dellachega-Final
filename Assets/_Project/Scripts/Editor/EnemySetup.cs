using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine.UI;

namespace CatacumbasWhitemore.Editor
{
    public class EnemySetup
    {
        [MenuItem("Tools/Whitemore/Setup Enemy Sprite")]
        public static void ConfigureEnemySprite()
        {
            // Configurar el sprite de caminata (3 frames)
            ConfigureSpriteSettings("Assets/_Project/Sprites/Enemy/Enemy_Walk.png", 3, "Enemy_Walk");
            // Configurar el sprite de ataque (3 frames)
            ConfigureSpriteSettings("Assets/_Project/Sprites/Enemy/Enemy_Attack.png", 3, "Enemy_Attack");
            
            EditorUtility.DisplayDialog("Éxito", "Los sprites de Caminata y Ataque del enemigo han sido importados, configurados a 16 PPU y recortados de forma Pixel Perfect.", "Buenísimo");
        }

        [MenuItem("Tools/Whitemore/Setup UI Sprites")]
        public static void ConfigureUISprite()
        {
            string texturePath = "Assets/_Project/Sprites/UI/vida.png";
            TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null)
            {
                EditorUtility.DisplayDialog("Error", $"No se encontró la imagen en: {texturePath}", "OK");
                return;
            }

            // Configurar como Sprite (2D y UI) nítido para Pixel Art
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100; // Valor estándar para interfaz UI
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);

            Debug.Log("vida.png configurada con éxito para la interfaz de usuario.");
            EditorUtility.DisplayDialog("Éxito", "El sprite de vida (vida.png) ha sido configurado en modo UI Pixel Perfect.", "¡Excelente!");
        }

        private static void ConfigureSpriteSettings(string texturePath, int frameCount, string prefixName)
        {
            TextureImporter importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"No se pudo obtener el TextureImporter para: {texturePath}");
                return;
            }

            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100; // Mismo PPU del jugador para escala consistente
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;

            byte[] fileData = File.ReadAllBytes(texturePath);
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(fileData);
            int width = tex.width;
            int height = tex.height;

            // Encontrar límites verticales de los píxeles con color (alpha > 0.01)
            int minY = height;
            int maxY = 0;
            Color[] pixels = tex.GetPixels();
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color pixel = pixels[y * width + x];
                    if (pixel.a > 0.05f)
                    {
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                    }
                }
            }

            Object.DestroyImmediate(tex);

            // Control de seguridad si la imagen está vacía
            if (minY > maxY)
            {
                minY = 0;
                maxY = height - 1;
            }

            // Añadir un pequeño margen de 8 píxeles por seguridad
            minY = Mathf.Max(0, minY - 8);
            maxY = Mathf.Min(height - 1, maxY + 8);

            int croppedHeight = (maxY - minY) + 1;
            int sliceWidth = width / frameCount;
            
            List<SpriteMetaData> metadataList = new List<SpriteMetaData>();
            
            for (int i = 0; i < frameCount; i++)
            {
                SpriteMetaData meta = new SpriteMetaData();
                meta.rect = new Rect(i * sliceWidth, minY, sliceWidth, croppedHeight);
                meta.alignment = 7; // Bottom Center (Pivote abajo al centro)
                meta.pivot = new Vector2(0.5f, 0.0f);
                meta.name = $"{prefixName}_{i}";
                metadataList.Add(meta);
            }

#pragma warning disable 618
            importer.spritesheet = metadataList.ToArray();
#pragma warning restore 618
            
            EditorUtility.SetDirty(importer);
            importer.SaveAndReimport();
            AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceUpdate);
        }

        [MenuItem("Tools/Whitemore/Setup Enemy Animation & Controller")]
        public static void CreateEnemyAnimationAndController()
        {
            string enemyFolder = "Assets/_Project/Sprites/Enemy";
            string controllerPath = $"{enemyFolder}/EnemyController.controller";

            // 1. Crear clip de caminata (con loop)
            AnimationClip walkClip = CreateClip($"{enemyFolder}/Enemy_Walk.png", $"{enemyFolder}/Enemy_Walk.anim", "Enemy_Walk", 6, true);
            
            // 2. Crear clip de ataque (sin loop, se reproduce una vez)
            AnimationClip attackClip = CreateClip($"{enemyFolder}/Enemy_Attack.png", $"{enemyFolder}/Enemy_Attack.anim", "Enemy_Attack", 6, false);

            if (walkClip == null || attackClip == null)
            {
                EditorUtility.DisplayDialog("Error", "Asegúrate de haber configurado los sprites primero con 'Setup Enemy Sprite'.", "OK");
                return;
            }

            // 3. Crear el Animator Controller
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;

            // Añadir estados al Animator
            AnimatorState walkState = stateMachine.AddState("Enemy_Walk");
            walkState.motion = walkClip;
            stateMachine.defaultState = walkState;

            AnimatorState attackState = stateMachine.AddState("Enemy_Attack");
            attackState.motion = attackClip;

            AssetDatabase.SaveAssets();

            Debug.Log("Animaciones y controlador de animación creados.");
            EditorUtility.DisplayDialog("Éxito", "Animaciones (Enemy_Walk, Enemy_Attack) y Controlador (EnemyController) creados y vinculados con éxito.", "¡Buenísimo!");
        }

        [MenuItem("Tools/Whitemore/Spawn Enemy in Scene")]
        public static void SpawnEnemyInScene()
        {
            // 1. Evitar duplicar el enemigo si ya existe en escena
            GameObject existingEnemy = GameObject.Find("Enemy");
            if (existingEnemy != null)
            {
                if (EditorUtility.DisplayDialog("Enemigo existente", "¿Deseas eliminar el enemigo existente y crear uno nuevo?", "Sí", "No"))
                {
                    Object.DestroyImmediate(existingEnemy);
                }
                else
                {
                    return;
                }
            }

            // 2. Crear el GameObject del Enemigo
            GameObject enemyObj = new GameObject("Enemy");
            enemyObj.tag = "Enemy";

            // Colocarlo a 3 unidades de distancia del jugador EdmundGrey
            GameObject player = GameObject.Find("EdmundGrey");
            if (player == null) player = GameObject.Find("Player");
            
            Vector3 spawnPos = Vector3.zero;
            if (player != null)
            {
                spawnPos = player.transform.position + new Vector3(3f, 0f, 0f);
            }
            enemyObj.transform.position = spawnPos;

            // 3. Agregar y configurar SpriteRenderer
            SpriteRenderer sr = enemyObj.AddComponent<SpriteRenderer>();
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Sprites/Enemy/Enemy_Walk.png");
            Sprite firstSprite = allAssets.OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();
            if (firstSprite != null)
            {
                sr.sprite = firstSprite;
            }
            sr.sortingOrder = 0; // Capa del jugador

            // 4. Agregar y configurar Animator
            Animator anim = enemyObj.AddComponent<Animator>();
            RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/_Project/Sprites/Enemy/EnemyController.controller");
            if (controller != null)
            {
                anim.runtimeAnimatorController = controller;
            }

            // 5. Agregar y configurar Rigidbody2D
            Rigidbody2D rb = enemyObj.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;

            // 6. Agregar BoxCollider2D en modo Trigger
            BoxCollider2D col = enemyObj.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.5f, 2.5f); // Tamaño adecuado para el esqueleto
            col.offset = new Vector2(0f, 1.25f); // Centrado en el cuerpo (con pivote a los pies)

            // 7. Agregar y configurar script de patrulla automática
            EnemyPatrol patrol = enemyObj.AddComponent<EnemyPatrol>();
            patrol.pointA = spawnPos;
            patrol.pointB = spawnPos + new Vector3(4f, 0f, 0f); // Patrulla 4 unidades a la derecha de su inicio
            patrol.speed = 1.5f;

            // Marcar la escena como modificada para guardar cambios
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            // Seleccionar el objeto creado
            Selection.activeGameObject = enemyObj;

            Debug.Log("Enemigo creado y configurado en la escena.");
            EditorUtility.DisplayDialog("Éxito", "Enemigo creado y configurado en la escena.\n\nSe ubico a la derecha de Edmund Grey, listo con animación y patrulla.", "¡Excelente!");
        }

        [MenuItem("Tools/Whitemore/Setup Level Manager")]
        public static void SetupLevelManagerAndSpawns()
        {
            // 1. Buscar jugador y enemigo
            GameObject player = GameObject.Find("EdmundGrey");
            if (player == null) player = GameObject.Find("Player");

            GameObject enemy = GameObject.Find("Enemy");

            if (player == null)
            {
                EditorUtility.DisplayDialog("Error", "No se encontró a EdmundGrey en la escena. Asegúrate de tener al jugador en la escena primero.", "OK");
                return;
            }

            // Asegurar que el jugador tenga el componente PlayerController
            PlayerController pc = player.GetComponent<PlayerController>();
            if (pc == null)
            {
                pc = player.AddComponent<PlayerController>();
                Debug.Log("Se añadió el componente PlayerController a EdmundGrey de forma automática.");
            }

            // 2. Crear o actualizar los Spawn Points
            GameObject playerSpawn = GameObject.Find("PlayerSpawnPoint");
            if (playerSpawn == null)
            {
                playerSpawn = new GameObject("PlayerSpawnPoint");
                playerSpawn.transform.position = player.transform.position;
            }

            GameObject enemySpawn = GameObject.Find("EnemySpawnPoint");
            if (enemySpawn == null)
            {
                enemySpawn = new GameObject("EnemySpawnPoint");
                if (enemy != null)
                {
                    enemySpawn.transform.position = enemy.transform.position;
                }
                else
                {
                    enemySpawn.transform.position = player.transform.position + new Vector3(6f, 0f, 0f);
                }
            }

            // Asegurar que el punto de spawn del enemigo esté a una distancia segura de spawn del jugador (mínimo 6 unidades)
            if (Vector3.Distance(enemySpawn.transform.position, playerSpawn.transform.position) < 5.0f)
            {
                enemySpawn.transform.position = playerSpawn.transform.position + new Vector3(6.0f, 0f, 0f);
                if (enemy != null)
                {
                    enemy.transform.position = enemySpawn.transform.position;
                    
                    // Actualizar los puntos de patrulla del script EnemyPatrol
                    EnemyPatrol patrol = enemy.GetComponent<EnemyPatrol>();
                    if (patrol != null)
                    {
                        patrol.pointA = enemy.transform.position;
                        patrol.pointB = enemy.transform.position + new Vector3(4f, 0f, 0f);
                    }
                }
            }

            // 3. Crear o buscar el LevelManager
            GameObject managerObj = GameObject.Find("LevelManager");
            if (managerObj == null)
            {
                managerObj = new GameObject("LevelManager");
            }

            LevelManager levelManager = managerObj.GetComponent<LevelManager>();
            if (levelManager == null)
            {
                levelManager = managerObj.AddComponent<LevelManager>();
            }

            // 4. Asignar referencias usando SerializedObject de forma segura
            SerializedObject so = new SerializedObject(levelManager);
            so.FindProperty("player").objectReferenceValue = player;
            if (enemy != null)
            {
                so.FindProperty("enemy").objectReferenceValue = enemy;
            }
            so.FindProperty("playerSpawnPoint").objectReferenceValue = playerSpawn.transform;
            so.FindProperty("enemySpawnPoint").objectReferenceValue = enemySpawn.transform;
            so.ApplyModifiedProperties();

            // Marcar escena como modificada
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log("LevelManager y Spawn Points creados y configurados con éxito.");
            EditorUtility.DisplayDialog("Éxito", "LevelManager configurado con éxito.\nSe enlazaron Edmund Grey, el enemigo y sus puntos de reaparición.", "¡Genial!");
        }

        [MenuItem("Tools/Whitemore/Setup UI Canvas")]
        public static void SetupUICanvas()
        {
            // 1. Cargar el sprite de la linterna
            Sprite lanternSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Sprites/UI/vida.png");
            if (lanternSprite == null)
            {
                EditorUtility.DisplayDialog("Error", "No se encontró el sprite de la linterna en Assets/_Project/Sprites/UI/vida.png. Ejecuta primero 'Setup UI Sprites'.", "OK");
                return;
            }

            // 2. Buscar o crear el Canvas de UI
            GameObject canvasObj = GameObject.Find("GameUI");
            if (canvasObj != null) Object.DestroyImmediate(canvasObj);

            canvasObj = new GameObject("GameUI");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObj.AddComponent<CanvasScaler>();
            canvasObj.AddComponent<GraphicRaycaster>();
            
            GameUI gameUI = canvasObj.AddComponent<GameUI>();

            // Asegurar que exista el EventSystem en la escena
            if (Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                GameObject esObj = new GameObject("EventSystem");
                esObj.AddComponent<UnityEngine.EventSystems.EventSystem>();
                esObj.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            }

            // 3. Crear contenedor de vidas (arriba a la derecha)
            GameObject livesContainer = new GameObject("LivesContainer");
            livesContainer.transform.SetParent(canvasObj.transform, false);
            RectTransform livesRect = livesContainer.AddComponent<RectTransform>();
            livesRect.anchorMin = new Vector2(1f, 1f);
            livesRect.anchorMax = new Vector2(1f, 1f);
            livesRect.pivot = new Vector2(1f, 1f);
            livesRect.anchoredPosition = new Vector2(-20f, -20f);
            livesRect.sizeDelta = new Vector2(320f, 150f);

            // Crear las 3 linternas de vida
            Image[] lanterns = new Image[3];
            float spacing = 110f;
            for (int i = 0; i < 3; i++)
            {
                GameObject lanternObj = new GameObject($"Linterna_{i+1}");
                lanternObj.transform.SetParent(livesContainer.transform, false);
                RectTransform latRect = lanternObj.AddComponent<RectTransform>();
                latRect.anchorMin = new Vector2(1f, 0.5f);
                latRect.anchorMax = new Vector2(1f, 0.5f);
                latRect.pivot = new Vector2(1f, 0.5f);
                latRect.anchoredPosition = new Vector2(-i * spacing, 0f);
                latRect.sizeDelta = new Vector2(100f, 140f); // Tamaño proporcional más grande para la linterna

                Image img = lanternObj.AddComponent<Image>();
                img.sprite = lanternSprite;
                img.preserveAspect = true;
                lanterns[i] = img;
            }

            // 4. Crear Panel de Game Over
            GameObject goPanelObj = new GameObject("GameOverPanel");
            goPanelObj.transform.SetParent(canvasObj.transform, false);
            RectTransform panelRect = goPanelObj.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.sizeDelta = Vector2.zero;

            Image panelImg = goPanelObj.AddComponent<Image>();
            panelImg.color = new Color(0f, 0f, 0f, 0.8f); // Fondo oscuro translúcido

            // Texto de Game Over
            GameObject goTextObj = new GameObject("GameOverText");
            goTextObj.transform.SetParent(goPanelObj.transform, false);
            RectTransform textRect = goTextObj.AddComponent<RectTransform>();
            textRect.anchoredPosition = new Vector2(0f, 50f);
            textRect.sizeDelta = new Vector2(400f, 50f);
            Text goText = goTextObj.AddComponent<Text>();
            goText.text = "HAS SUCUMBIDO";
            goText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            goText.fontSize = 32;
            goText.alignment = TextAnchor.MiddleCenter;
            goText.color = Color.red;

            // Botón de Reiniciar
            GameObject buttonObj = new GameObject("RestartButton");
            buttonObj.transform.SetParent(goPanelObj.transform, false);
            RectTransform buttonRect = buttonObj.AddComponent<RectTransform>();
            buttonRect.anchoredPosition = new Vector2(0f, -30f);
            buttonRect.sizeDelta = new Vector2(160f, 40f);
            Image btnImg = buttonObj.AddComponent<Image>();
            btnImg.color = new Color(0.3f, 0.1f, 0.1f, 1f); // Botón rojizo oscuro
            Button btn = buttonObj.AddComponent<Button>();

            // Texto del Botón
            GameObject btnTextObj = new GameObject("Text");
            btnTextObj.transform.SetParent(buttonObj.transform, false);
            RectTransform btnTextRect = btnTextObj.AddComponent<RectTransform>();
            btnTextRect.anchorMin = Vector2.zero;
            btnTextRect.anchorMax = Vector2.one;
            btnTextRect.sizeDelta = Vector2.zero;
            Text btnText = btnTextObj.AddComponent<Text>();
            btnText.text = "Reiniciar Nivel";
            btnText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            btnText.fontSize = 16;
            btnText.alignment = TextAnchor.MiddleCenter;
            btnText.color = Color.white;

            // Asociar evento OnClick del botón con LevelManager.RestartLevel
            LevelManager levelManager = Object.FindFirstObjectByType<LevelManager>();
            if (levelManager != null)
            {
                UnityEditor.Events.UnityEventTools.AddPersistentListener(btn.onClick, levelManager.RestartLevel);
            }

            // 5. Crear Texto de Feedback
            GameObject feedTextObj = new GameObject("FeedbackText");
            feedTextObj.transform.SetParent(canvasObj.transform, false);
            RectTransform feedRect = feedTextObj.AddComponent<RectTransform>();
            feedRect.anchoredPosition = new Vector2(0f, -150f);
            feedRect.sizeDelta = new Vector2(600f, 50f);
            Text feedText = feedTextObj.AddComponent<Text>();
            feedText.text = "";
            feedText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            feedText.fontSize = 20;
            feedText.alignment = TextAnchor.MiddleCenter;
            feedText.color = Color.yellow;

            // 6. Asignar referencias a las variables privadas serializadas en GameUI
            SerializedObject so = new SerializedObject(gameUI);
            
            // Asignar el arreglo de las 3 linternas
            SerializedProperty lanternsProp = so.FindProperty("lifeLanterns");
            lanternsProp.arraySize = 3;
            for (int i = 0; i < 3; i++)
            {
                lanternsProp.GetArrayElementAtIndex(i).objectReferenceValue = lanterns[i];
            }

            so.FindProperty("gameOverPanel").objectReferenceValue = goPanelObj;
            so.FindProperty("feedbackText").objectReferenceValue = feedText;
            so.ApplyModifiedProperties();

            // Ocultar el panel de Game Over al inicio
            goPanelObj.SetActive(false);

            // Marcar escena modificada
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log("UI Canvas del juego creado y configurado con éxito.");
            EditorUtility.DisplayDialog("Éxito", "¡Interfaz de linternas de vida y Game Over generada con éxito usando 'vida.png'!", "¡A jugar!");
        }

        private static AnimationClip CreateClip(string spritePath, string animPath, string prefixName, int fps, bool loop)
        {
            Object[] allAssets = AssetDatabase.LoadAllAssetsAtPath(spritePath);
            Sprite[] sprites = allAssets.OfType<Sprite>().OrderBy(s => s.name).ToArray();

            if (sprites.Length == 0)
            {
                Debug.LogError($"No se encontraron sprites en {spritePath}");
                return null;
            }

            AnimationClip clip = new AnimationClip();
            clip.frameRate = fps;

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorCurveBinding binding = new EditorCurveBinding();
            binding.type = typeof(SpriteRenderer);
            binding.path = "";
            binding.propertyName = "m_Sprite";

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length + 1];
            float frameTime = 1f / clip.frameRate;

            for (int i = 0; i < sprites.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe();
                keyframes[i].time = i * frameTime;
                keyframes[i].value = sprites[i];
            }
            
            keyframes[sprites.Length] = new ObjectReferenceKeyframe();
            keyframes[sprites.Length].time = sprites.Length * frameTime;
            keyframes[sprites.Length].value = sprites[0];

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            AssetDatabase.CreateAsset(clip, animPath);
            return clip;
        }

        [MenuItem("Tools/Whitemore/Setup Camera Follow")]
        public static void SetupCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                EditorUtility.DisplayDialog("Error", "No se encontró ninguna cámara marcada como 'MainCamera' en la escena.", "OK");
                return;
            }

            // 1. Ajustar el tamaño ortográfico a 8.0f para alejar el zoom y que no se vean gigantes
            cam.orthographicSize = 8.0f;

            // 2. Agregar el componente de seguimiento de cámara
            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow == null)
            {
                follow = cam.gameObject.AddComponent<CameraFollow>();
            }

            // 3. Buscar al jugador y enlazarlo usando SerializedObject
            GameObject player = GameObject.Find("EdmundGrey");
            if (player == null) player = GameObject.Find("Player");

            if (player != null)
            {
                SerializedObject so = new SerializedObject(follow);
                so.FindProperty("target").objectReferenceValue = player.transform;
                so.ApplyModifiedProperties();
            }

            // Marcar escena modificada
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());

            Debug.Log("Cámara configurada: Zoom a 8.0 y script de seguimiento asignado.");
            EditorUtility.DisplayDialog("Éxito", "La cámara ha sido configurada:\n\n1. Zoom alejado (Size = 8.0) para que los personajes se vean proporcionados.\n2. Se añadió el script CameraFollow para que siga a Edmund Grey.", "¡Buenísimo!");
        }
    }
}
