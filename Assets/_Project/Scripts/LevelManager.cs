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

        [Header("Puntos de Spawn / Reinicio")]
        [Tooltip("Punto de inicio donde Edmund reaparece.")]
        [SerializeField] private Transform playerSpawnPoint;

        [Tooltip("Punto de inicio del enemigo para reiniciar su patrulla.")]
        [SerializeField] private Transform enemySpawnPoint;

        [Header("Seguridad de Respawn")]
        [Tooltip("Tiempo de inmunidad temporal después de recibir un golpe (evita bucles de muerte).")]
        [SerializeField] private float invulnerabilityDuration = 2.0f;
        private float invulnerabilityEndTime = 0f;

        // Estado de recolección de llaves
        private bool hasPrisonerKey = false;
        private bool hasGuardianKey = false;

        // Llaves y Evidencias de Tesoro
        private int treasureKeys = 0;
        private int evidenceCount = 0;

        public int TreasureKeys => treasureKeys;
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
                GameObject eSpawn = GameObject.Find("EnemySpawnPoint");
                if (eSpawn != null) enemySpawnPoint = eSpawn.transform;
            }

            currentLives = maxLives;
            Time.timeScale = 1f; // Asegurar que el tiempo corra normalmente al inicio

            // Inicializar UI al iniciar
            if (GameUI.Instance != null)
            {
                GameUI.Instance.UpdateLivesUI(currentLives);
                GameUI.Instance.ShowGameOverPanel(false);
                GameUI.Instance.UpdateTreasureKeysUI(treasureKeys);
                GameUI.Instance.UpdateEvidenceUI(evidenceCount);
            }
        }

        public void AddTreasureKey()
        {
            treasureKeys++;
            if (GameUI.Instance != null)
            {
                GameUI.Instance.UpdateTreasureKeysUI(treasureKeys);
                GameUI.Instance.ShowFeedbackMessage("Has obtenido una llave de tesoro.");
            }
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
            if (keyType == KeyType.PrisonerKey)
            {
                hasPrisonerKey = true;
                Debug.Log("¡Llave del Prisionero recolectada!");
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage("Has obtenido la Llave del Prisionero.");
                }
            }
            else if (keyType == KeyType.GuardianKey)
            {
                hasGuardianKey = true;
                Debug.Log("¡Llave del Guardián recolectada!");
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage("Has obtenido la Llave del Guardián.");
                }
            }
        }

        public void PlayerHit()
        {
            // Si el jugador está en tiempo de inmunidad, ignorar el golpe
            if (Time.time < invulnerabilityEndTime) return;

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
        }

        private void ResetPositions()
        {
            // Resetear jugador
            if (player != null && playerSpawnPoint != null)
            {
                player.transform.position = playerSpawnPoint.position;
                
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

        private void GameOver()
        {
            Time.timeScale = 0f; // Detener la física y lógica del juego
            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowGameOverPanel(true);
                GameUI.Instance.ShowFeedbackMessage("Te has quedado sin linternas de vida.");
            }
            Debug.Log("¡Game Over!");
        }

        public void TryExit()
        {
            if (hasPrisonerKey && hasGuardianKey)
            {
                WinGame();
            }
            else
            {
                string missingKeysMsg = "La reja está bloqueada. ";
                if (!hasPrisonerKey && !hasGuardianKey)
                    missingKeysMsg += "Necesitas ambas llaves para escapar.";
                else if (!hasPrisonerKey)
                    missingKeysMsg += "Te falta la Llave del Prisionero.";
                else
                    missingKeysMsg += "Te falta la Llave del Guardián.";

                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage(missingKeysMsg, 4f);
                }
                Debug.Log("Intento de escape fallido: faltan llaves.");
            }
        }

        private void WinGame()
        {
            Debug.Log("¡Felicidades, ganaste!");
            
            // Cargar escena de Victoria de manera segura
            if (Application.CanStreamedLevelBeLoaded("Victoria"))
            {
                SceneManager.LoadScene("Victoria");
            }
            else
            {
                Debug.LogWarning("Escena 'Victoria' no está en Build Settings. Ejecutando fallback de victoria en pantalla.");
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage("¡Felicidades! Lograste abrir la reja y escapar.", 6f);
                }
                Time.timeScale = 0f; // Congelar el juego como estado de victoria
            }
        }

        // Llamado por el botón 'Reiniciar Nivel' en el panel de Game Over
        public void RestartLevel()
        {
            Time.timeScale = 1f; // Reanudar el flujo del tiempo
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
