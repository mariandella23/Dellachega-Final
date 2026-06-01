using UnityEngine;

namespace CatacumbasWhitemore
{
    public class EnemyPatrol : MonoBehaviour
    {
        public enum DifficultyLevel { Easy, Medium, Hard }

        [Header("Ajustes de Dificultad")]
        [Tooltip("Nivel de dificultad que ajustará automáticamente el comportamiento del enemigo.")]
        [SerializeField] private DifficultyLevel difficulty = DifficultyLevel.Hard;

        [Header("Ajustes de Patrulla")]
        [Tooltip("Punto de inicio o extremo A de la patrulla.")]
        public Vector2 pointA;
        
        [Tooltip("Extremo B de la patrulla.")]
        public Vector2 pointB;
        
        [Tooltip("Velocidad del enemigo al patrullar.")]
        public float speed = 2.0f;

        [Header("Ajustes de Persecución")]
        [Tooltip("Velocidad de persecución cuando el enemigo corre tras de ti.")]
        [SerializeField] private float chaseSpeed = 3.2f;

        [Tooltip("Distancia a partir de la cual el enemigo te detecta y te empieza a perseguir.")]
        [SerializeField] private float detectionRange = 7.5f;

        [Header("Ajustes de Ataque")]
        [Tooltip("Distancia mínima para que el enemigo golpee al protagonista.")]
        [SerializeField] private float attackRange = 2.2f;
        
        [Tooltip("Tiempo de enfriamiento entre ataques.")]
        [SerializeField] private float attackCooldown = 1.5f;

        private Vector2 target;
        private SpriteRenderer spriteRenderer;
        private Animator anim;
        private Transform playerTransform;
        
        private float nextAttackTime;
        private string currentAnimState;

        private void Awake()
        {
            // Auto-etiquetar al enemigo para asegurar que las colisiones del jugador lo reconozcan
            gameObject.tag = "Enemy";

            // Desvincular al enemigo de cualquier padre al iniciar para evitar problemas de posicionamiento o físicas
            if (transform.parent != null)
            {
                Debug.Log($"[EnemyPatrol] Desvinculando al enemigo de su padre '{transform.parent.name}' para evitar bucles.");
                transform.SetParent(null);
            }
        }

        private void Start()
        {
            target = pointA;
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = 9; // Asegurar que el enemigo se dibuje por encima del escenario (muros/suelos) para evitar parpadeos
            }
            anim = GetComponent<Animator>();

            // Aplicar ajustes según la dificultad configurada al iniciar el juego
            ApplyDifficultySettings();

            // Configurar el aura de luz espectral roja del enemigo
            SetupEnemyAuraLight();

            // Intentar encontrar al jugador EdmundGrey
            GameObject playerObj = GameObject.Find("EdmundGrey");
            if (playerObj == null) playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                Patrol();
                return;
            }

            // Si el jugador está escondido, ignorarlo y continuar patrullando
            PlayerController player = playerTransform.GetComponent<PlayerController>();
            if (player != null && player.IsHiding)
            {
                Patrol();
                return;
            }

            // Calcular distancia al jugador
            float distance = Vector2.Distance(transform.position, playerTransform.position);

            if (distance <= attackRange)
            {
                // Modo Ataque (el jugador está en rango de golpe)
                AttackPlayer();
            }
            else if (distance <= detectionRange)
            {
                // Modo Persecución (el jugador está en rango de visión pero lejos de golpe)
                ChasePlayer();
            }
            else
            {
                // Modo Patrulla (el jugador está lejos de la zona de alerta)
                Patrol();
            }
        }

        private void Patrol()
        {
            // Reproducir animación de caminata
            ChangeAnimationState("Enemy_Walk");

            // Mover hacia el objetivo actual
            transform.position = Vector2.MoveTowards(transform.position, target, speed * Time.deltaTime);

            // Voltear sprite (FlipX) según la dirección del movimiento
            if (target.x < transform.position.x)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = true; // Izquierda
            }
            else if (target.x > transform.position.x)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = false; // Derecha
            }

            // Cambiar de objetivo al llegar al punto de destino
            if (Vector2.Distance(transform.position, target) < 0.05f)
            {
                target = (target == pointA) ? pointB : pointA;
            }
        }

        private void ChasePlayer()
        {
            // Reproducir animación de caminata al perseguir
            ChangeAnimationState("Enemy_Walk");

            // Perseguir directamente al jugador a velocidad de carrera (chaseSpeed)
            transform.position = Vector2.MoveTowards(transform.position, playerTransform.position, chaseSpeed * Time.deltaTime);

            // Voltear sprite según la posición del jugador
            if (playerTransform.position.x < transform.position.x)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = true; // Mirar izquierda
            }
            else
            {
                if (spriteRenderer != null) spriteRenderer.flipX = false; // Mirar derecha
            }
        }

        private void AttackPlayer()
        {
            // Detener el movimiento y orientarse hacia el jugador
            if (playerTransform.position.x < transform.position.x)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = true; // Mirar al jugador a la izquierda
            }
            else
            {
                if (spriteRenderer != null) spriteRenderer.flipX = false; // Mirar al jugador a la derecha
            }

            // Reproducir animación de ataque
            ChangeAnimationState("Enemy_Attack");

            // Ejecutar golpe si ya pasó el tiempo de enfriamiento (cooldown)
            if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                
                // Restar vida llamando al LevelManager
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.PlayerHit();
                }
                else
                {
                    Debug.LogWarning("El enemigo golpeó al jugador, pero LevelManager no está instanciado en la escena.");
                }
            }
        }

        public void ApplyDifficultySettings()
        {
            switch (difficulty)
            {
                case DifficultyLevel.Easy:
                    speed = 1.0f;
                    chaseSpeed = 1.8f;
                    detectionRange = 4.0f;
                    break;
                case DifficultyLevel.Medium:
                    speed = 1.5f;
                    chaseSpeed = 2.5f;
                    detectionRange = 5.5f;
                    break;
                case DifficultyLevel.Hard:
                    speed = 2.0f;
                    chaseSpeed = 3.2f;
                    detectionRange = 7.5f;
                    break;
            }
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Actualizar variables en tiempo real en el Inspector de Unity
            if (!Application.isPlaying)
            {
                ApplyDifficultySettings();
            }
        }
#endif

        private void ChangeAnimationState(string newState)
        {
            if (anim == null) return;
            if (currentAnimState == newState) return;

            anim.Play(newState);
            currentAnimState = newState;
        }

        private GameObject enemyAuraObj;

        private void SetupEnemyAuraLight()
        {
            // Crear una luz espectral y peligrosa alrededor del enemigo para verlo en la oscuridad
            enemyAuraObj = new GameObject("EnemySpookyAura");
            enemyAuraObj.transform.SetParent(transform);
            enemyAuraObj.transform.localPosition = new Vector3(0f, 0.8f, 0f); // Centrado en el torso

            var aura = enemyAuraObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            aura.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            aura.color = new Color(0.9f, 0.15f, 0.15f); // Rojo intenso espectral
            aura.intensity = 1.4f;
            aura.pointLightOuterRadius = 4.5f; // Radio para ser visible a distancia media
            aura.pointLightInnerRadius = 0.5f;
        }
    }
}
