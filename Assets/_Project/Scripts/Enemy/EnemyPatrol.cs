using UnityEngine;
using System.Collections;

namespace CatacumbasWhitemore
{
    public class EnemyPatrol : MonoBehaviour
    {
        public enum DifficultyLevel { Easy, Medium, Hard }

        [Header("Ajustes de Dificultad")]
        [Tooltip("Nivel de dificultad que ajustará automáticamente el comportamiento del enemigo.")]
        [SerializeField] private DifficultyLevel difficulty = DifficultyLevel.Hard;

        [Header("Ajustes de Patrulla (Compatibilidad)")]
        [Tooltip("Punto de inicio o extremo A (guardado por compatibilidad).")]
        public Vector2 pointA;
        
        [Tooltip("Extremo B (guardado por compatibilidad).")]
        public Vector2 pointB;
        
        [Tooltip("Velocidad del enemigo al merodear.")]
        public float speed = 2.0f;

        [Header("Ajustes de Persecución")]
        [Tooltip("Velocidad de persecución cuando el enemigo corre tras de ti.")]
        [SerializeField] private float chaseSpeed = 3.2f;

        [Tooltip("Distancia a partir de la cual el enemigo te detecta (guardado por compatibilidad).")]
        [SerializeField] private float detectionRange = 7.5f;

        [Header("Ajustes de Ataque")]
        [Tooltip("Distancia mínima para que el enemigo golpee al protagonista.")]
        [SerializeField] private float attackRange = 2.2f;
        
        [Tooltip("Tiempo de enfriamiento entre ataques.")]
        [SerializeField] private float attackCooldown = 1.5f;

        [Header("Música de Tensión Dinámica")]
        [Tooltip("Clip de música que sonará y cambiará de volumen según la distancia.")]
        [SerializeField] private AudioClip tensionMusicClip;

        [Tooltip("Distancia a la que la música alcanzará su volumen máximo.")]
        [SerializeField] private float minTensionDistance = 3.0f;

        [Tooltip("Distancia a la que la música quedará en silencio.")]
        [SerializeField] private float maxTensionDistance = 15.0f;

        [Tooltip("Volumen base de la música cuando el enemigo está lejos.")]
        [SerializeField] private float baselineTensionVolume = 0.15f;

        [Tooltip("Volumen máximo de la música de tensión.")]
        [SerializeField] private float maxTensionVolume = 0.8f;

        private Vector2 target;
        private AudioSource tensionAudioSource;
        private SpriteRenderer spriteRenderer;
        private Animator anim;
        private Transform playerTransform;
        
        private float nextAttackTime;
        private string currentAnimState;

        // Variables de física, spawning y merodeo
        private Rigidbody2D rb;
        private Collider2D enemyCollider;
        private Vector3 initialPosition;
        private bool isDelayed = true;
        private bool isSpawnWalkingDown = false;

        private bool isWandering = false;
        private bool startedWanderingThisHideSession = false;
        private Vector2 wanderTarget;
        private float wanderTimer = 0f;
        private Vector2 lastPosition;
        private float stuckCheckTimer = 0f;

        private GameObject enemyAuraObj;
        private Vector2[] directions;

        // Detección física de atascos y contacto con paredes
        private Vector2 collisionNormal = Vector2.zero;
        private bool isCollidingWithWall = false;
        private float physicsStuckTimer = 0f;
        private float physicsStuckCheckTimer = 0f;
        private Vector2 physicsLastPosition;
        private bool isPhysicsStuck = false;
        private Vector2 stuckMoveOffset = Vector2.zero;
        private float stuckResolveTimer = 0f;

        private void Awake()
        {
            // Guardar posición inicial exacta del editor
            initialPosition = transform.position;
            
            gameObject.tag = "Enemy";

            if (transform.parent != null)
            {
                transform.SetParent(null);
            }

            // Configurar Rigidbody2D como Dinámico con gravedad 0 para colisionar correctamente y respetar paredes
            rb = GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody2D>();
            }

            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic;
                rb.gravityScale = 0f;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;
                rb.interpolation = RigidbodyInterpolation2D.Interpolate;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }
        }

        private void Start()
        {
            InitializeDirections();
            enemyCollider = GetComponent<Collider2D>();

            // Configurar AudioSource para música de tensión
            tensionAudioSource = gameObject.AddComponent<AudioSource>();
            tensionAudioSource.clip = tensionMusicClip;
            tensionAudioSource.loop = true;
            tensionAudioSource.playOnAwake = false;
            tensionAudioSource.volume = 0f;

            if (tensionMusicClip == null)
            {
                Debug.LogWarning("[Audio] No se ha asignado un clip de música de tensión en EnemyPatrol.");
            }
            if (enemyCollider == null)
            {
                enemyCollider = gameObject.AddComponent<BoxCollider2D>();
            }

            // Forzar que el colisionador sea sólido
            if (enemyCollider != null)
            {
                enemyCollider.isTrigger = false;
            }

            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = 9;
            }
            
            anim = GetComponent<Animator>();
            if (anim != null)
            {
                anim.applyRootMotion = false; // Desactivar root motion
            }

            ApplyDifficultySettings();
            SetupEnemyAuraLight();

            // Encontrar al jugador
            GameObject playerObj = GameObject.Find("EdmundGrey");
            if (playerObj == null) playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }

            // Iniciar retraso de 5 segundos
            StartCoroutine(SpawnDelayCoroutine(5f));
        }

        private void Update()
        {
            UpdateTensionMusic();

            if (isDelayed)
            {
                ChangeAnimationState("Enemy_Idle");
                return;
            }

            if (isSpawnWalkingDown)
            {
                ChangeAnimationState("Enemy_Walk");
                if (spriteRenderer != null) spriteRenderer.flipX = false;
                return;
            }

            if (playerTransform == null)
            {
                Wander();
                return;
            }

            PlayerController player = playerTransform.GetComponent<PlayerController>();
            if (player != null && player.IsHiding)
            {
                Wander();
                return;
            }

            isWandering = false; 
            startedWanderingThisHideSession = false;
            float distance = Vector2.Distance(transform.position, playerTransform.position);

            if (distance <= attackRange)
            {
                AttackPlayer();
            }
            else
            {
                ChangeAnimationState("Enemy_Walk");
            }
        }

        private void UpdateTensionMusic()
        {
            if (tensionAudioSource == null || tensionMusicClip == null) return;

            float targetVolume = 0f;

            if (!isDelayed && playerTransform != null)
            {
                float distance = Vector2.Distance(transform.position, playerTransform.position);
                if (distance <= minTensionDistance)
                {
                    targetVolume = maxTensionVolume;
                }
                else if (distance >= maxTensionDistance)
                {
                    targetVolume = baselineTensionVolume;
                }
                else
                {
                    // Interpolación de volumen suave entre la base y el máximo
                    float t = (maxTensionDistance - distance) / (maxTensionDistance - minTensionDistance);
                    targetVolume = Mathf.Lerp(baselineTensionVolume, maxTensionVolume, t);
                }
            }

            // Reproducir música si se requiere volumen y está en pausa o detenida
            if (targetVolume > 0.005f && !tensionAudioSource.isPlaying)
            {
                tensionAudioSource.Play();
            }

            // Interpolación de volumen suave
            tensionAudioSource.volume = Mathf.MoveTowards(tensionAudioSource.volume, targetVolume, Time.deltaTime * 1.5f);

            // Pausar si queda completamente en silencio para conservar recursos de CPU
            if (tensionAudioSource.volume <= 0.001f && tensionAudioSource.isPlaying)
            {
                tensionAudioSource.Pause();
            }
        }

        private void InitializeDirections()
        {
            directions = new Vector2[24];
            for (int i = 0; i < 24; i++)
            {
                float angle = i * 2 * Mathf.PI / 24;
                directions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }

        private Vector2 GetSteeringDirection(Vector2 targetPos, float currentSpeed)
        {
            Vector2 currentPos = transform.position;
            Vector2 targetDir = (targetPos - currentPos).normalized;

            if (targetDir.sqrMagnitude < 0.001f)
            {
                return Vector2.zero;
            }

            // Proyección de deslizamiento si colisiona físicamente contra una pared
            if (isCollidingWithWall && collisionNormal != Vector2.zero)
            {
                float dotNormal = Vector2.Dot(targetDir, collisionNormal);
                if (dotNormal < 0f) // Intentando avanzar hacia el muro
                {
                    Vector2 slideDir = targetDir - dotNormal * collisionNormal;
                    if (slideDir.sqrMagnitude > 0.01f)
                    {
                        targetDir = slideDir.normalized;
                    }
                }
            }

            if (directions == null || directions.Length == 0)
            {
                InitializeDirections();
            }

            float[] interest = new float[24];
            float[] danger = new float[24];

            // 1. Calcular interés alineado con la dirección objetivo
            for (int i = 0; i < 24; i++)
            {
                float dot = Vector2.Dot(directions[i], targetDir);
                interest[i] = Mathf.Max(0f, dot);
            }

            // 2. Escanear obstáculos a una distancia de seguridad amplia (3.0 unidades)
            float detectionRadius = 3.0f;
            Collider2D[] obstacles = Physics2D.OverlapCircleAll(currentPos, detectionRadius);

            Vector2 escapeVector = Vector2.zero;
            int closeObstaclesCount = 0;

            foreach (var obs in obstacles)
            {
                if (obs == null || obs == enemyCollider) continue;
                if (obs.isTrigger) continue;
                if (obs.gameObject.CompareTag("Player") || obs.gameObject.CompareTag("Enemy")) continue;
                if (playerTransform != null && obs.gameObject == playerTransform.gameObject) continue;

                // Ignorar físicamente y en la navegación a los objetos OBJETO1, OBJETO2, OBJETO3, OBJETO4
                if (obs.gameObject.name.ToUpper().Contains("OBJETO"))
                {
                    Physics2D.IgnoreCollision(enemyCollider, obs, true);
                    continue;
                }

                Vector2 closestPoint = obs.ClosestPoint(currentPos);
                Vector2 obstacleVec = closestPoint - currentPos;
                float distance = obstacleVec.magnitude;

                // Si el centro del enemigo está dentro del colisionador (traslape / absorción)
                if (obstacleVec.sqrMagnitude < 0.001f)
                {
                    // Calcular vector relativo usando el centro geométrico del colisionador
                    Vector2 obstacleCenter = obs.bounds.center;
                    Vector2 dirFromCenter = (currentPos - obstacleCenter).normalized;
                    if (dirFromCenter.sqrMagnitude < 0.01f)
                    {
                        dirFromCenter = Random.insideUnitCircle.normalized;
                    }
                    
                    // Apuntar hacia el centro del obstáculo
                    obstacleVec = -dirFromCenter * 0.1f;
                    distance = 0.05f;
                }

                // Colchón de seguridad: si está muy cerca de una pared (menos de 1.1 unidades), empujar activamente
                float safetyMargin = 1.1f;
                if (distance < safetyMargin)
                {
                    Vector2 pushDir = -obstacleVec.normalized;
                    float weight = (safetyMargin - distance) / safetyMargin;
                    escapeVector += pushDir * weight;
                    closeObstaclesCount++;
                }

                // Poblar el arreglo de peligro
                Vector2 dirToObstacle = obstacleVec.normalized;
                for (int i = 0; i < 24; i++)
                {
                    float dot = Vector2.Dot(directions[i], dirToObstacle);
                    if (dot > 0f)
                    {
                        float dangerFactor = (detectionRadius - distance) / detectionRadius;
                        float dangerValue = dot * dangerFactor;
                        danger[i] = Mathf.Max(danger[i], dangerValue);
                    }
                }
            }

            // 3. Restar peligro del interés para obtener las mejores direcciones
            Vector2 chosenDir = Vector2.zero;
            float maxScore = -999f;

            for (int i = 0; i < 24; i++)
            {
                // Multiplicador alto de peligro (3.5f) para evitar acercarse a las paredes
                float score = interest[i] - danger[i] * 3.5f;
                if (score > maxScore)
                {
                    maxScore = score;
                    chosenDir = directions[i];
                }
            }

            if (chosenDir == Vector2.zero)
            {
                float minDanger = 999f;
                for (int i = 0; i < 24; i++)
                {
                    if (danger[i] < minDanger)
                    {
                        minDanger = danger[i];
                        chosenDir = directions[i];
                    }
                }
            }

            // Combinar la dirección elegida (paralela a los muros) con la fuerza de escape (perpendicular)
            // Esto evita rebotes infinitos en pasillos estrechos o cerca de escondites
            if (closeObstaclesCount > 0 && escapeVector.sqrMagnitude > 0.01f)
            {
                return (chosenDir.normalized * 1.0f + escapeVector.normalized * 0.8f).normalized;
            }

            return chosenDir.normalized;
        }

        private void FixedUpdate()
        {
            if (isDelayed)
            {
                if (rb != null)
                {
                    #pragma warning disable 0618
                    rb.velocity = Vector2.zero;
                    #pragma warning restore 0618
                }
                return;
            }

            Vector2 moveTarget = transform.position;
            float currentSpeed = speed;
            bool shouldMove = false;

            if (isSpawnWalkingDown)
            {
                // Salir de la puerta/escaleras dirigiéndose 2.0 unidades hacia abajo pero usando esquive
                moveTarget = (Vector2)initialPosition + Vector2.down * 2.0f;
                currentSpeed = speed;
                shouldMove = true;
            }
            else if (playerTransform != null)
            {
                PlayerController player = playerTransform.GetComponent<PlayerController>();
                bool isPlayerHiding = player != null && player.IsHiding;

                if (!isPlayerHiding)
                {
                    float distance = Vector2.Distance(transform.position, playerTransform.position);
                    if (distance > attackRange)
                    {
                        moveTarget = playerTransform.position;
                        currentSpeed = chaseSpeed;
                        shouldMove = true;
                    }
                }
                else
                {
                    moveTarget = wanderTarget;
                    currentSpeed = speed;
                    shouldMove = true;
                }
            }
            else
            {
                moveTarget = wanderTarget;
                currentSpeed = speed;
                shouldMove = true;
            }

            // --- DETECTOR FÍSICO DE ATASCO ---
            if (shouldMove)
            {
                physicsStuckCheckTimer += Time.fixedDeltaTime;
                if (physicsStuckCheckTimer >= 0.2f)
                {
                    float distMoved = Vector2.Distance(transform.position, physicsLastPosition);
                    if (distMoved < 0.05f)
                    {
                        physicsStuckTimer += 0.2f;
                    }
                    else
                    {
                        physicsStuckTimer = 0f;
                        isPhysicsStuck = false;
                    }
                    physicsLastPosition = transform.position;
                    physicsStuckCheckTimer = 0f;
                }

                if (physicsStuckTimer >= 0.8f)
                {
                    if (!isPhysicsStuck)
                    {
                        isPhysicsStuck = true;
                        if (collisionNormal != Vector2.zero)
                        {
                            // Elegir dirección perpendicular al obstáculo para rodearlo lateralmente
                            stuckMoveOffset = new Vector2(-collisionNormal.y, collisionNormal.x).normalized;
                            if (Random.value > 0.5f) stuckMoveOffset = -stuckMoveOffset;
                        }
                        else
                        {
                            stuckMoveOffset = Random.insideUnitCircle.normalized;
                        }
                        stuckResolveTimer = 0.5f; // Resolver durante 0.5 segundos
                    }
                }
            }
            else
            {
                physicsStuckTimer = 0f;
                isPhysicsStuck = false;
            }

            if (isPhysicsStuck)
            {
                stuckResolveTimer -= Time.fixedDeltaTime;
                if (stuckResolveTimer <= 0f)
                {
                    isPhysicsStuck = false;
                    physicsStuckTimer = 0f;
                }
                // Sobrescribir el objetivo para obligar al enemigo a esquivar lateralmente
                moveTarget = (Vector2)transform.position + stuckMoveOffset * 2.0f;
            }
            // ---------------------------------

            if (shouldMove && rb != null)
            {
                Vector2 finalDirection = GetSteeringDirection(moveTarget, currentSpeed);

                #pragma warning disable 0618
                rb.velocity = finalDirection * currentSpeed;
                #pragma warning restore 0618

                // Voltear sprite según la dirección de la velocidad física
                #pragma warning disable 0618
                float vx = rb.velocity.x;
                #pragma warning restore 0618
                if (vx < -0.05f)
                {
                    if (spriteRenderer != null) spriteRenderer.flipX = true;
                }
                else if (vx > 0.05f)
                {
                    if (spriteRenderer != null) spriteRenderer.flipX = false;
                }
            }
            else if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
            }
        }

        private void Wander()
        {
            ChangeAnimationState("Enemy_Walk");

            if (!isWandering)
            {
                if (!startedWanderingThisHideSession)
                {
                    wanderTarget = GetInitialAwayTarget();
                    startedWanderingThisHideSession = true;
                    Debug.Log($"[Tesoros] Jugador escondido. El enemigo huye lejos en dirección: {wanderTarget}");
                }
                else
                {
                    wanderTarget = GetFarWanderTarget();
                }
                
                isWandering = true;
                wanderTimer = 0f;
                stuckCheckTimer = 0f;
                lastPosition = transform.position;
            }
            else
            {
                wanderTimer += Time.deltaTime;
                stuckCheckTimer += Time.deltaTime;

                if (Vector2.Distance(transform.position, wanderTarget) < 0.5f || wanderTimer > 8f)
                {
                    isWandering = false;
                }
                else if (stuckCheckTimer > 1.5f)
                {
                    if (Vector2.Distance(transform.position, lastPosition) < 0.2f)
                    {
                        isWandering = false;
                    }
                    lastPosition = transform.position;
                    stuckCheckTimer = 0f;
                }
            }
        }

        private Vector2 GetInitialAwayTarget()
        {
            if (playerTransform == null) return (Vector2)transform.position + Random.insideUnitCircle.normalized * 18f;

            Vector2 awayDir = ((Vector2)transform.position - (Vector2)playerTransform.position).normalized;
            if (awayDir.sqrMagnitude < 0.01f) awayDir = Random.insideUnitCircle.normalized;

            for (int i = 0; i < 30; i++)
            {
                float angle = Random.Range(-45f, 45f) * Mathf.Deg2Rad;
                Vector2 rotatedDir = new Vector2(
                    awayDir.x * Mathf.Cos(angle) - awayDir.y * Mathf.Sin(angle),
                    awayDir.x * Mathf.Sin(angle) + awayDir.y * Mathf.Cos(angle)
                ).normalized;

                Vector2 targetPoint = (Vector2)transform.position + rotatedDir * Random.Range(18f, 28f);
                
                // Verificar que no sea dentro de un muro sólido
                Collider2D hit = Physics2D.OverlapCircle(targetPoint, 0.4f);
                bool insideWall = false;
                if (hit != null && !hit.isTrigger && !hit.CompareTag("Player") && !hit.CompareTag("Enemy") && !hit.name.Contains("Player") && !hit.name.Contains("Enemy"))
                {
                    insideWall = true;
                }

                if (!insideWall)
                {
                    return targetPoint;
                }
            }

            return GetFarWanderTarget();
        }

        private Vector2 GetFarWanderTarget()
        {
            Vector2 fallback = transform.position;
            
            for (int i = 0; i < 30; i++)
            {
                Vector2 randomPoint = (Vector2)transform.position + Random.insideUnitCircle.normalized * Random.Range(18f, 28f);
                if (playerTransform != null)
                {
                    float distToPlayer = Vector2.Distance(randomPoint, playerTransform.position);
                    if (distToPlayer > 18f)
                    {
                        Collider2D hit = Physics2D.OverlapCircle(randomPoint, 0.4f);
                        bool insideWall = false;
                        if (hit != null && !hit.isTrigger && !hit.CompareTag("Player") && !hit.CompareTag("Enemy") && !hit.name.Contains("Player") && !hit.name.Contains("Enemy"))
                        {
                            insideWall = true;
                        }
                        
                        if (!insideWall)
                        {
                            return randomPoint;
                        }
                    }
                }
                else
                {
                    return randomPoint;
                }
                fallback = randomPoint;
            }
            return fallback;
        }

        private void AttackPlayer()
        {
            if (playerTransform.position.x < transform.position.x)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = true;
            }
            else
            {
                if (spriteRenderer != null) spriteRenderer.flipX = false;
            }

            ChangeAnimationState("Enemy_Attack");

            if (Time.time >= nextAttackTime)
            {
                nextAttackTime = Time.time + attackCooldown;
                
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.PlayerHit();
                }
            }
        }

        public void ResetToInitialPosition()
        {
            if (gameObject.activeInHierarchy)
            {
                StopAllCoroutines();
                StartCoroutine(SpawnDelayCoroutine(5f));
            }
        }

        private IEnumerator SpawnDelayCoroutine(float delay)
        {
            isDelayed = true;
            isSpawnWalkingDown = false;

            transform.position = initialPosition;
            if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
                rb.position = initialPosition;
            }

            if (spriteRenderer != null) spriteRenderer.enabled = false;
            if (enemyCollider != null) enemyCollider.enabled = false;
            if (enemyAuraObj != null) enemyAuraObj.SetActive(false);

            yield return new WaitForSeconds(delay);

            transform.position = initialPosition;
            if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
                rb.position = initialPosition;
            }

            if (spriteRenderer != null) spriteRenderer.enabled = true;
            if (enemyAuraObj != null) enemyAuraObj.SetActive(true);

            if (enemyCollider != null)
            {
                enemyCollider.enabled = true;
                enemyCollider.isTrigger = false; // Solid desde el inicio para evitar incrustarse en muros
            }

            isDelayed = false;
            isSpawnWalkingDown = true;

            yield return new WaitForSeconds(1.2f);

            isSpawnWalkingDown = false;
            lastPosition = transform.position;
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
            if (!Application.isPlaying)
            {
                ApplyDifficultySettings();
            }
        }
#endif

        private void SetupEnemyAuraLight()
        {
            if (enemyAuraObj != null) return;

            enemyAuraObj = new GameObject("EnemySpookyAura");
            enemyAuraObj.transform.SetParent(transform);
            enemyAuraObj.transform.localPosition = new Vector3(0f, 0.8f, 0f);

            var aura = enemyAuraObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            aura.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            aura.color = new Color(0.9f, 0.15f, 0.15f);
            aura.intensity = 1.4f;
            aura.pointLightOuterRadius = 4.5f;
            aura.pointLightInnerRadius = 0.5f;
        }

        private void ChangeAnimationState(string newState)
        {
            if (anim == null) return;
            if (currentAnimState == newState) return;

            anim.Play(newState);
            currentAnimState = newState;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player") || collision.gameObject.CompareTag("Enemy")) return;
            isCollidingWithWall = true;
            UpdateCollisionNormal(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player") || collision.gameObject.CompareTag("Enemy")) return;
            isCollidingWithWall = true;
            UpdateCollisionNormal(collision);
        }

        private void OnCollisionExit2D(Collision2D collision)
        {
            if (collision.gameObject.CompareTag("Player") || collision.gameObject.CompareTag("Enemy")) return;
            isCollidingWithWall = false;
            collisionNormal = Vector2.zero;
        }

        private void UpdateCollisionNormal(Collision2D collision)
        {
            if (collision.contactCount > 0)
            {
                collisionNormal = collision.GetContact(0).normal;
            }
        }
    }
}
