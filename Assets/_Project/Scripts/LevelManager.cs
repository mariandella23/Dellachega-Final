using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatacumbasWhitemore
{
    public class LevelManager : MonoBehaviour
    {
        public static LevelManager Instance { get; private set; }

        [Header("Ajustes de Juego")]
        [SerializeField] private int maxLives = 3;
        private int currentLives;

        [Header("Referencias de Entidades")]
        [Tooltip("El GameObject del jugador (EdmundGrey).")]
        [SerializeField] private GameObject player;
        
        [Tooltip("El GameObject del enemigo.")]
        [SerializeField] private GameObject enemy;

       [Header("Audio y Animación de Game Over")]
        [Tooltip("AudioSource que reproduce la música del nivel para apagarla al perder.")]
        public AudioSource musicaFondo;
        [Tooltip("AudioSource dedicado al susto final.")]
        public AudioSource audioGameOver;
        [Tooltip("El clip de audio 'Atrapado_2.mp3'.")]
        public AudioClip sonidoAtrapado;

        [Header("Elementos UI de Game Over")]
        [Tooltip("La imagen espeluznante de fondo.")]
        public GameObject fondoEspeluznante;
        [Tooltip("El panel que dice 'Has desaparecido'.")]
        public GameObject gameOverTextPanel;
        [Tooltip("El botón para reiniciar.")]
        public GameObject restartButton;
        [Tooltip("El botón para volver al menú.")]
        public GameObject exitButton;
        [Tooltip("Imagen negra que ocupa toda la pantalla, usada para el fundido. (Debe tener Alpha en 0 al iniciar)")]
        public UnityEngine.UI.Image fadeImage;

        [Header("Puntos de Spawn / Reinicio")]
        [Tooltip("Punto de inicio donde Edmund reaparece.")]
        [SerializeField] private Transform playerSpawnPoint;

        [Tooltip("Punto de inicio del enemigo para reiniciar su patrulla.")]
        [SerializeField] private Transform enemySpawnPoint;

        [Header("Seguridad de Respawn")]
        [Tooltip("Tiempo de inmunidad temporal después de recibir un golpe (evita bucles de muerte).")]
        [SerializeField] private float invulnerabilityDuration = 2.0f;
        private float invulnerabilityEndTime = 0f;
        private Vector3 playerRespawnPosition;



        // Llaves y Evidencias de Tesoro
        private int treasureKeys = 0;
        private int totalKeysCollected = 0;
        private int evidenceCount = 0;

        public int TreasureKeys => treasureKeys;
        public int TotalKeysCollected => totalKeysCollected;
        public int EvidenceCount => evidenceCount;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                enabled = false;
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (!enabled) return;

            // Auto-buscar referencias si no están asignadas en el Inspector
            if (player == null)
            {
                player = GameObject.Find("EdmundGrey");
                if (player == null) player = GameObject.Find("Player");
            }
            if (enemy == null)
            {
                enemy = GameObject.Find("Enemy");
            }
            if (playerSpawnPoint == null)
            {
                GameObject pSpawn = GameObject.Find("PlayerSpawnPoint");
                if (pSpawn != null) playerSpawnPoint = pSpawn.transform;
            }
            if (enemySpawnPoint == null)
            {
                GameObject foundEnemySpawn = GameObject.Find("EnemySpawnPoint");
                if (foundEnemySpawn != null) enemySpawnPoint = foundEnemySpawn.transform;
            }

            currentLives = maxLives;
            playerRespawnPosition = (playerSpawnPoint != null) ? playerSpawnPoint.position : (player != null ? player.transform.position : Vector3.zero);
            Time.timeScale = 1f; // Asegurar que el tiempo corra normalmente al inicio

            // Configurar dinámicamente la Puerta de Salida (ExitGate) en la posición de la puerta abierta donde sale el enemigo
            Vector3 targetExitPosition = (enemy != null) ? enemy.transform.position : (enemySpawnPoint != null ? enemySpawnPoint.position : new Vector3(-3.15f, 3.65f, 0f));
            
            GameObject existingExit = GameObject.FindWithTag("ExitGate");
            if (existingExit == null)
            {
                existingExit = GameObject.Find("ExitGate");
            }

            if (existingExit != null)
            {
                existingExit.transform.position = targetExitPosition;
                BoxCollider2D col = existingExit.GetComponent<BoxCollider2D>();
                if (col == null) col = existingExit.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(2.0f, 2.0f);
            }
            else
            {
                GameObject newExit = new GameObject("ExitGate");
                newExit.tag = "ExitGate";
                newExit.transform.position = targetExitPosition;
                BoxCollider2D col = newExit.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(2.0f, 2.0f);
            }

            // Inicializar UI al iniciar
            if (GameUI.Instance != null)
            {
                GameUI.Instance.UpdateLivesUI(currentLives);
                GameUI.Instance.ShowGameOverPanel(false);
                GameUI.Instance.UpdateTreasureKeysUI(treasureKeys);
                GameUI.Instance.UpdateEvidenceUI(evidenceCount);
                GameUI.Instance.ShowNote("mision");
            }

            ActualizarDificultadYLuces();
            InitializeOilItemsInScene();
        }

        public void AddTreasureKey()
        {
            treasureKeys++;
            totalKeysCollected++;

            if (player != null)
            {
                playerRespawnPosition = player.transform.position;
            }

            if (GameUI.Instance != null)
            {
                GameUI.Instance.UpdateTreasureKeysUI(treasureKeys);
                GameUI.Instance.ShowFeedbackMessage("Has obtenido una llave de tesoro.");
            }
            ActualizarDificultadYLuces();
        }

        public bool UseTreasureKey()
        {
            if (treasureKeys > 0)
            {
                treasureKeys--;
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.UpdateTreasureKeysUI(treasureKeys);
                }
                return true;
            }
            return false;
        }

        public void AddEvidence()
        {
            evidenceCount++;
            if (GameUI.Instance != null)
            {
                GameUI.Instance.UpdateEvidenceUI(evidenceCount);
            }
        }

        public void CollectKey(KeyType keyType)
        {
            totalKeysCollected++;

            if (player != null)
            {
                playerRespawnPosition = player.transform.position;
            }

            if (keyType == KeyType.PrisonerKey)
            {
                Debug.Log("¡Llave del Prisionero recolectada!");
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage("Has obtenido la Llave del Prisionero.");
                }
            }
            else if (keyType == KeyType.GuardianKey)
            {
                Debug.Log("¡Llave del Guardián recolectada!");
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage("Has obtenido la Llave del Guardián.");
                }
            }
            ActualizarDificultadYLuces();
        }

        public void PlayerHit()
        {
            // Si el jugador está en tiempo de inmunidad, ignorar el golpe
            if (Time.time < invulnerabilityEndTime) return;

            // Sacudir la cámara para dar impacto visual al golpe
            if (Camera.main != null)
            {
                CameraFollow camFollow = Camera.main.GetComponent<CameraFollow>();
                if (camFollow != null)
                {
                    camFollow.ShakeCamera(0.4f, 0.35f);
                }
            }

            // Reproducir sonido "Atrapado" al ser capturado
            AudioClip clipAtrapado = Resources.Load<AudioClip>("Atrapado");
            if (audioGameOver != null && clipAtrapado != null)
            {
                audioGameOver.PlayOneShot(clipAtrapado);
            }
            else if (clipAtrapado != null)
            {
                AudioSource.PlayClipAtPoint(clipAtrapado, Camera.main.transform.position);
            }

            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowNote("continuar", () => {
                    currentLives--;

                    // Activar inmunidad para evitar bucles de golpes inmediatos
                    invulnerabilityEndTime = Time.time + invulnerabilityDuration;

                    // Actualizar interfaz
                    if (GameUI.Instance != null)
                    {
                        GameUI.Instance.UpdateLivesUI(currentLives);
                    }

                    if (currentLives <= 0)
                    {
                        GameOver();
                    }
                    else
                    {
                        ResetPositions();
                        if (GameUI.Instance != null)
                        {
                            GameUI.Instance.ShowFeedbackMessage("Fuiste atrapado. Volviendo a la zona segura...");
                        }
                    }
                });
            }
            else
            {
                currentLives--;
                invulnerabilityEndTime = Time.time + invulnerabilityDuration;

                if (currentLives <= 0)
                {
                    GameOver();
                }
                else
                {
                    ResetPositions();
                }
            }
        }

        private void ResetPositions()
        {
            // Resetear jugador
            if (player != null)
            {
                player.transform.position = playerRespawnPosition;
                
                // Si el jugador tiene un Rigidbody2D, detener su inercia
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero; // En versiones nuevas de Unity es linearVelocity, en antiguas es velocity.
                    // Para ser compatible con ambas, usamos velocity:
                    #pragma warning disable 0618
                    rb.velocity = Vector2.zero;
                    #pragma warning restore 0618
                }
            }

            // Resetear enemigo
            if (enemy != null)
            {
                var patrol = enemy.GetComponent<EnemyPatrol>();
                if (patrol != null)
                {
                    patrol.ResetToInitialPosition();
                }
                else if (enemySpawnPoint != null)
                {
                    enemy.transform.position = enemySpawnPoint.position;
                }
                
                Rigidbody2D rbEnemy = enemy.GetComponent<Rigidbody2D>();
                if (rbEnemy != null)
                {
                    #pragma warning disable 0618
                    rbEnemy.velocity = Vector2.zero;
                    #pragma warning restore 0618
                }
            }
        }

        public void GameOver()
        {
            Time.timeScale = 0f; // Detener la física y lógica del juego
            Debug.Log("¡Game Over!");
            
            // Iniciar la secuencia animada ignorando la pausa del tiempo
            StartCoroutine(SecuenciaGameOverCoroutine());
        }

        private System.Collections.IEnumerator SecuenciaGameOverCoroutine()
        {
            // 1. Apagar la música general del nivel
            if (musicaFondo != null) musicaFondo.Stop();

            // 2. Reproducir tu sonido "Atrapado_2.mp3"
            if (audioGameOver != null && sonidoAtrapado != null)
            {
                audioGameOver.PlayOneShot(sonidoAtrapado);
            }

            // 3. Activar el Canvas del Game Over y limpiar textos viejos
            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowGameOverPanel(true);
                GameUI.Instance.ShowFeedbackMessage(""); 
            }

            // 4. Mostrar SOLO el fondo espeluznante (todo lo demás apagado)
            if (fondoEspeluznante != null) fondoEspeluznante.SetActive(true);
            if (gameOverTextPanel != null) gameOverTextPanel.SetActive(false);
            if (restartButton != null) restartButton.SetActive(false);
            if (exitButton != null) exitButton.SetActive(false);
            
            // Asegurarnos de que el fundido sea transparente al iniciar
            if (fadeImage != null) 
            {
                fadeImage.gameObject.SetActive(true);
                fadeImage.color = new Color(0f, 0f, 0f, 0f);
            }

            // 5. Esperar exactamente 5 segundos de tensión
            yield return new WaitForSecondsRealtime(5.0f); 

            // 6. Mostrar el texto y los botones
            if (gameOverTextPanel != null) gameOverTextPanel.SetActive(true);
            if (restartButton != null) restartButton.SetActive(true);
            if (exitButton != null) exitButton.SetActive(true);
        }

        public void TryExit()
        {
            if (evidenceCount >= 3)
            {
                WinGame();
            }
            else
            {
                string msg = $"La puerta de salida está bloqueada. Necesitas recuperar las 3 evidencias de los cofres para escapar (Llevas {evidenceCount}/3).";

                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage(msg, 4f);
                }
                Debug.Log("Intento de escape fallido: faltan evidencias.");
            }
        }

        private void WinGame()
        {
            Debug.Log("¡Felicidades, ganaste!");
            
            // Cargar escena de Final de manera segura
            if (Application.CanStreamedLevelBeLoaded("Final"))
            {
                SceneManager.LoadScene("Final");
            }
            else
            {
                Debug.LogWarning("Escena 'Final' no está en Build Settings. Ejecutando fallback de victoria en pantalla.");
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage("¡Felicidades! Lograste abrir la reja y escapar.", 6f);
                }
                Time.timeScale = 0f; // Congelar el juego como estado de victoria
            }
        }

        // Llamado por el botón 'Reiniciar Nivel' en el panel de Game Over
        // Llamado por el botón 'RestartButton'
        public void RestartLevel()
        {
            StartCoroutine(FadeAndLoadScene(SceneManager.GetActiveScene().name));
        }

        // Llamado por el botón 'ExitButton'
        public void ExitToMainMenu()
        {
            // Opcional: También puedes usar FadeAndLoadScene("Menu") si quieres fundido aquí también.
            Time.timeScale = 1f;
            SceneManager.LoadScene("Menu"); 
        }

        private System.Collections.IEnumerator FadeAndLoadScene(string sceneName)
        {
            // Desactivar los botones para que el jugador no haga doble clic durante el fundido
            if (restartButton != null) restartButton.SetActive(false);
            if (exitButton != null) exitButton.SetActive(false);

            if (fadeImage != null)
            {
                fadeImage.gameObject.SetActive(true);
                float alpha = 0f;
                
                // Fundido gradual a negro (ignora el Time.timeScale = 0)
                while (alpha < 1f)
                {
                    alpha += Time.unscaledDeltaTime * 1.2f; // El 1.2f controla la velocidad del fundido
                    fadeImage.color = new Color(0f, 0f, 0f, alpha);
                    yield return null;
                }
            }
            
            // Reanudar el tiempo y cargar la escena
            Time.timeScale = 1f; 
            SceneManager.LoadScene(sceneName);
        }

        public void ActualizarDificultadYLuces()
        {
            var globalLight = GameObject.Find("Global Light 2D")?.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
            if (globalLight == null)
            {
                var allLights = FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsSortMode.None);
                foreach (var l in allLights)
                {
                    if (l != null && l.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global)
                    {
                        globalLight = l;
                        break;
                    }
                }
            }

            if (globalLight == null) return;

            // Activar o desactivar la linterna del jugador según si tiene al menos una llave
            if (player != null)
            {
                var pController = player.GetComponent<PlayerController>();
                if (pController != null)
                {
                    pController.SetFlashlightActive(totalKeysCollected >= 1);
                }
            }

            if (flickerCoroutine != null)
            {
                StopCoroutine(flickerCoroutine);
                flickerCoroutine = null;
            }

            switch (totalKeysCollected)
            {
                case 0:
                    globalLight.intensity = 0.7f;
                    globalLight.color = Color.white;
                    if (enemy != null)
                    {
                        var patrol = enemy.GetComponent<EnemyPatrol>();
                        if (patrol != null) patrol.SetEnemyActiveState(false);
                    }
                    break;
                case 1:
                    globalLight.intensity = 0.6f;
                    globalLight.color = new Color(0.6f, 0.65f, 0.75f);
                    if (enemy != null)
                    {
                        var patrol = enemy.GetComponent<EnemyPatrol>();
                        if (patrol != null) patrol.SetEnemyActiveState(true);
                    }
                    break;
                case 2:
                    globalLight.intensity = 0.45f;
                    globalLight.color = new Color(0.45f, 0.5f, 0.6f);
                    if (enemy != null)
                    {
                        var patrol = enemy.GetComponent<EnemyPatrol>();
                        if (patrol != null) patrol.SetEnemyActiveState(true);
                    }
                    break;
                case 3:
                    globalLight.intensity = 0.3f;
                    globalLight.color = new Color(0.3f, 0.35f, 0.45f);
                    if (enemy != null)
                    {
                        var patrol = enemy.GetComponent<EnemyPatrol>();
                        if (patrol != null) patrol.SetEnemyActiveState(true);
                    }
                    break;
                case 4:
                    globalLight.intensity = 0.18f;
                    globalLight.color = new Color(0.2f, 0.25f, 0.35f);
                    if (enemy != null)
                    {
                        var patrol = enemy.GetComponent<EnemyPatrol>();
                        if (patrol != null)
                        {
                            patrol.SetEnemyActiveState(true);
                            patrol.ApplyDifficultySettings();
                        }
                    }
                    break;
                case 5:
                    globalLight.intensity = 0.08f;
                    globalLight.color = new Color(0.1f, 0.15f, 0.2f);
                    if (enemy != null)
                    {
                        var patrol = enemy.GetComponent<EnemyPatrol>();
                        if (patrol != null)
                        {
                            patrol.SetEnemyActiveState(true);
                            patrol.ApplyDifficultySettings();
                        }
                    }
                    break;
                case 6:
                default:
                    globalLight.intensity = 0.01f;
                    globalLight.color = new Color(0.05f, 0.05f, 0.1f);
                    if (enemy != null)
                    {
                        var patrol = enemy.GetComponent<EnemyPatrol>();
                        if (patrol != null)
                        {
                            patrol.SetEnemyActiveState(true);
                            patrol.ApplyDifficultySettings();
                        }
                    }
                    flickerCoroutine = StartCoroutine(FlickerLightCoroutine(globalLight));
                    break;
            }
        }

        private Coroutine flickerCoroutine;
        private System.Collections.IEnumerator FlickerLightCoroutine(UnityEngine.Rendering.Universal.Light2D light)
        {
            float baseIntensity = 0.01f;
            while (true)
            {
                // Esperar un intervalo aleatorio entre ráfagas de parpadeos
                float waitTime = Random.Range(0.5f, 3.5f);
                yield return new WaitForSeconds(waitTime);

                // Ráfaga rápida de micro-parpadeos (tiritera)
                int stutters = Random.Range(2, 6);
                for (int i = 0; i < stutters; i++)
                {
                    light.intensity = Random.Range(0f, 0.003f);
                    yield return new WaitForSeconds(Random.Range(0.03f, 0.09f));
                    light.intensity = Random.Range(0.007f, baseIntensity);
                    yield return new WaitForSeconds(Random.Range(0.03f, 0.09f));
                }

                // Restaurar la intensidad base al terminar la ráfaga
                light.intensity = baseIntensity;
            }
        }

        private void InitializeOilItemsInScene()
        {
            GameObject[] allObjs = Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var obj in allObjs)
            {
                // Ignorar elementos de UI (capa 5 es UI)
                if (obj.layer == 5) continue;

                SpriteRenderer sr = obj.GetComponent<SpriteRenderer>();
                bool isOil = false;

                // 1. Verificar por nombre de GameObject
                string nameLower = obj.name.ToLower();
                if (nameLower.Contains("aceite") || nameLower.Contains("oil"))
                {
                    // Evitar el UI o contenedores del HUD por nombre
                    if (!nameLower.Contains("bar") && !nameLower.Contains("ui") && !nameLower.Contains("container"))
                    {
                        isOil = true;
                    }
                }

                // 2. Verificar por sprite (¡Infalible! Si usa el sprite 'aceite')
                if (!isOil && sr != null && sr.sprite != null)
                {
                    string spriteNameLower = sr.sprite.name.ToLower();
                    if (spriteNameLower.Contains("aceite") || spriteNameLower.Contains("oil"))
                    {
                        isOil = true;
                    }
                }

                if (isOil)
                {
                    if (obj.GetComponent<OilItem>() == null)
                    {
                        obj.AddComponent<OilItem>();
                        Debug.Log($"[OilItem] Añadido OilItem component automáticamente a '{obj.name}' en {obj.transform.position}");
                    }
                }
            }
        }
    }
}
