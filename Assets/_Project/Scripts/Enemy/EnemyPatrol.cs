using UnityEngine;
using System.Collections;
using System.Collections.Generic;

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

        private int currentPatrolIndex = 0;
        private bool patrolForward = true;
        private Vector2[] patrolWaypoints = new Vector2[]
        {
            new Vector2(9f, 7f),    // Spawn area / Center
            new Vector2(18f, 7f),   // Center-Right corridor
            new Vector2(18f, 13f),  // Top-Right corridor
            new Vector2(13f, 11f),  // Inside right room
            new Vector2(10f, 13f),  // Top-Center
            new Vector2(1f, 13f),   // Top-Left corridor
            new Vector2(3f, 10f),   // Inside left room
            new Vector2(1f, 7f),    // Center-Left corridor
            new Vector2(1f, 5f),    // Bottom-Left corridor
            new Vector2(9f, 5f),    // Bottom-Center corridor
            new Vector2(9f, 1f),    // Bottom corridor
            new Vector2(18f, 1f),   // Bottom-Right corner
            new Vector2(18f, 5f),   // Bottom-Right room
            new Vector2(13f, 5f)    // Bottom-Center room
        };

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

        [Header("Música y Sonidos de Tensión")]
        [Tooltip("Aparicion Enemigo.mp3: Suena solo una vez al aparecer.")]
        [SerializeField] private AudioClip spawnSoundClip;
        
        [Tooltip("AmbienciaEnemigoDefault.mp3: Loop constante de fondo tras la aparición.")]
        [SerializeField] private AudioClip ambientLoopClip;
        
        [Tooltip("Enemigo Cerca.mp3: Stinger/susto que se dispara al acercarse mucho.")]
        [SerializeField] private AudioClip closeTensionClip;
        
        [Tooltip("Corazon.mp3: Loop cuyo volumen depende de la distancia.")]
        [SerializeField] private AudioClip heartbeatClip;

        [Header("Ajustes de Distancia de Audio")]
        [Tooltip("Distancia a la que salta el susto de 'Enemigo Cerca'.")]
        [SerializeField] private float closeTensionTriggerDistance = 6.0f;

        [Tooltip("Distancia a la que el corazón alcanzará su volumen máximo.")]
        [SerializeField] private float minHeartbeatDistance = 3.0f;

        [Tooltip("Distancia a la que el corazón quedará en silencio.")]
        [SerializeField] private float maxHeartbeatDistance = 15.0f;

        [Tooltip("Volumen máximo del latido de corazón.")]
        [SerializeField] private float maxHeartbeatVolume = 0.8f;

        // Nuevos AudioSources
        private AudioSource spawnAudioSource;
        private AudioSource ambientAudioSource;
        private AudioSource closeAudioSource;
        private AudioSource heartbeatAudioSource;

        private bool hasTriggeredCloseTension = false;

        private Vector2 target;
        private SpriteRenderer spriteRenderer;
        private Animator anim;
        private Transform playerTransform;

        private float baseSpeed = 2.0f;
        private float baseChaseSpeed = 3.2f;
        
        private float nextAttackTime;
        private string currentAnimState;

        private bool isChasing = false;
        private bool wasChasingLastFrame = false;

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

        private Vector2 collisionNormal = Vector2.zero;
        private bool isCollidingWithWall = false;

        // Variables de navegación A*
        private List<Vector2> currentPath;
        private int currentPathIndex;
        private float pathUpdateTimer = 0f;
        private LineRenderer pathLineRenderer;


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

            // --- INICIALIZACIÓN DE AUDIO ---
            spawnAudioSource = gameObject.AddComponent<AudioSource>();
            spawnAudioSource.playOnAwake = false;

            ambientAudioSource = gameObject.AddComponent<AudioSource>();
            ambientAudioSource.loop = true;
            ambientAudioSource.playOnAwake = false;
            ambientAudioSource.volume = 0.5f; // Ajusta a gusto

            closeAudioSource = gameObject.AddComponent<AudioSource>();
            closeAudioSource.playOnAwake = false;

            heartbeatAudioSource = gameObject.AddComponent<AudioSource>();
            heartbeatAudioSource.clip = heartbeatClip;
            heartbeatAudioSource.loop = true;
            heartbeatAudioSource.playOnAwake = false;
            heartbeatAudioSource.volume = 0f;
            // -------------------------------

            if (enemyCollider == null)
            {
                enemyCollider = gameObject.AddComponent<BoxCollider2D>();
            }

            // Forzar que el colisionador sea sólido
            if (enemyCollider != null)
            {
                enemyCollider.isTrigger = false;
                
                // Asignar material sin fricción para evitar trabarse en las esquinas
                PhysicsMaterial2D frictionless = new PhysicsMaterial2D("EnemyFrictionless");
                frictionless.friction = 0f;
                frictionless.bounciness = 0f;
                enemyCollider.sharedMaterial = frictionless;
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

            // Inicializar y configurar el LineRenderer para el recorrido
            pathLineRenderer = GetComponent<LineRenderer>();
            if (pathLineRenderer != null)
            {
                pathLineRenderer.positionCount = 0;
            }

            // Encontrar al jugador
            GameObject playerObj = GameObject.Find("EdmundGrey");
            if (playerObj == null) playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                playerTransform = playerObj.transform;
            }

            CargarRutaPatrullaDesdeJson();

            // Iniciar retraso de 5 segundos solo si ya se recogió al menos una llave
            if (LevelManager.Instance != null && LevelManager.Instance.TotalKeysCollected >= 1)
            {
                StartCoroutine(SpawnDelayCoroutine(5f));
            }
            else
            {
                SetEnemyActiveState(false);
            }
        }

        private void Update()
        {
            UpdateSpeedMultiplier();
            UpdateAudio();

            if (isDelayed)
            {
                ChangeAnimationState("Enemy_Idle");
                if (GameUI.Instance != null) GameUI.Instance.UpdateDangerVignette(0f);
                return;
            }

            if (isSpawnWalkingDown)
            {
                ChangeAnimationState("Enemy_Walk");
                if (spriteRenderer != null) spriteRenderer.flipX = false;
                if (GameUI.Instance != null) GameUI.Instance.UpdateDangerVignette(0f);
                return;
            }

            if (playerTransform == null)
            {
                Wander();
                if (GameUI.Instance != null) GameUI.Instance.UpdateDangerVignette(0f);
                return;
            }

            PlayerController player = playerTransform.GetComponent<PlayerController>();
            if (player != null && player.IsHiding)
            {
                float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
                // Si el enemigo está muy cerca (<= 4.0 unidades) y el pánico del jugador es superior al 70%,
                // el enemigo lo detecta en el escondite, lo expulsa y comienza la persecución directa.
                if (distToPlayer <= 4.0f && player.CurrentPanic > 70f)
                {
                    player.ForceExpelFromHiding();
                    isChasing = true;
                }
                else
                {
                    Wander();
                    if (GameUI.Instance != null) GameUI.Instance.UpdateDangerVignette(0f);
                    return;
                }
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

            // Actualizar la intensidad del peligro (efecto humo rojo) en base a la distancia
            float maxDangerDistance = detectionRange + 2.5f; // Comienza a verse un poco antes de entrar en rango de detección
            float minDangerDistance = attackRange;

            if (distance <= maxDangerDistance)
            {
                float t = (maxDangerDistance - distance) / (maxDangerDistance - minDangerDistance);
                float dangerIntensity = Mathf.Clamp01(t);
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.UpdateDangerVignette(dangerIntensity);
                }
            }
            else
            {
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.UpdateDangerVignette(0f);
                }
            }
        }

        private void LateUpdate()
        {
            DibujarLineaRuta();
        }

        private void DibujarLineaRuta()
        {
            if (pathLineRenderer != null)
            {
                pathLineRenderer.positionCount = 0;
            }
        }

        private void UpdateAudio()
        {
            if (isDelayed || playerTransform == null) return;

            float distance = Vector2.Distance(transform.position, playerTransform.position);

            // 1. LATIDOS DE CORAZÓN (Loop Dinámico)
            if (heartbeatClip != null)
            {
                float targetVolume = 0f;

                if (distance <= minHeartbeatDistance) targetVolume = maxHeartbeatVolume;
                else if (distance < maxHeartbeatDistance)
                {
                    float t = (maxHeartbeatDistance - distance) / (maxHeartbeatDistance - minHeartbeatDistance);
                    targetVolume = Mathf.Lerp(0f, maxHeartbeatVolume, t);
                }

                if (targetVolume > 0.005f && !heartbeatAudioSource.isPlaying) heartbeatAudioSource.Play();
                
                heartbeatAudioSource.volume = Mathf.MoveTowards(heartbeatAudioSource.volume, targetVolume, Time.deltaTime * 1.5f);

                if (heartbeatAudioSource.volume <= 0.001f && heartbeatAudioSource.isPlaying) heartbeatAudioSource.Pause();
            }

            // 2. ENEMIGO CERCA (Susto / Alerta para esconderse)
            if (closeTensionClip != null)
            {
                if (distance <= closeTensionTriggerDistance && !hasTriggeredCloseTension)
                {
                    // Reproducir como un clip normal en lugar de OneShot para poder detenerlo
                    closeAudioSource.clip = closeTensionClip;
                    closeAudioSource.Play();
                    hasTriggeredCloseTension = true;
                }
                // Damos un margen (+2.0f) para resetear el trigger. 
                else if (distance > closeTensionTriggerDistance + 2.0f) 
                {
                    // Si el sonido sigue sonando cuando se aleja, lo cortamos
                    if (hasTriggeredCloseTension)
                    {
                        closeAudioSource.Stop();
                        hasTriggeredCloseTension = false;
                    }
                }
            }
        } // ¡Esta es la llave que probablemente se había borrado accidentalmente!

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

            // 2. Escanear obstáculos a una distancia de seguridad reducida para pasillos estrechos
            float detectionRadius = 1.2f;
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

                // Colchón de seguridad: si está muy cerca de una pared (menos de 0.55 unidades), empujar activamente
                float safetyMargin = 0.55f;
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
                    rb.linearVelocity = Vector2.zero;
                    #pragma warning restore 0618
                }
                return;
            }

            Vector2 moveTarget = transform.position;
            float currentSpeed = speed;
            bool shouldMove = false;

            if (isSpawnWalkingDown)
            {
                // Salir de la puerta/escaleras dirigiéndose 2.0 unidades hacia abajo
                moveTarget = (Vector2)initialPosition + Vector2.down * 2.0f;
                currentSpeed = speed;
                shouldMove = true;
            }
            else
            {
                bool playerDetectable = false;
                if (playerTransform != null)
                {
                    PlayerController player = playerTransform.GetComponent<PlayerController>();
                    if (player != null && !player.IsHiding)
                    {
                        float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
                        
                        // El rango base es detectionRange
                        float currentDetectionRange = detectionRange;
                        
                        // Aumentar rango si el pánico es superior a 80
                        if (player.CurrentPanic > 80f) 
                        {
                            currentDetectionRange += 5.0f; // Ampliamos el rango de detección[cite: 9]
                        }
                        
                        if (distToPlayer <= currentDetectionRange)
                        {
                            playerDetectable = true;
                        }
                    }
                }

                if (playerDetectable)
                {
                    // ESTADO: Persecución (Chase)
                    isChasing = true;
                    if (!wasChasingLastFrame)
                    {
                        currentPath = null; // Forzar recalculación al empezar a perseguir
                    }
                    currentSpeed = chaseSpeed;

                    pathUpdateTimer += Time.fixedDeltaTime;
                    if (pathUpdateTimer >= 0.25f || currentPath == null || currentPath.Count == 0)
                    {
                        pathUpdateTimer = 0f;
                        currentPath = Pathfinding2D.FindPath(transform.position, playerTransform.position);
                        currentPathIndex = 0;
                    }

                    if (currentPath != null && currentPathIndex < currentPath.Count)
                    {
                        moveTarget = currentPath[currentPathIndex];
                        if (Vector2.Distance(transform.position, moveTarget) < 0.4f)
                        {
                            currentPathIndex++;
                            if (currentPathIndex < currentPath.Count)
                            {
                                moveTarget = currentPath[currentPathIndex];
                            }
                        }
                        shouldMove = true;
                    }
                    else
                    {
                        moveTarget = playerTransform.position;
                        shouldMove = true;
                    }
                }
                else
                {
                    // ESTADO: Patrulla (Patrol) - Sigue únicamente la ruta cargada
                    isChasing = false;
                    if (wasChasingLastFrame)
                    {
                        currentPath = null; // Forzar recalculación al volver a patrulla
                    }
                    currentSpeed = speed;

                    if (patrolWaypoints != null && patrolWaypoints.Length > 0)
                    {
                        Vector2 currentWaypoint = patrolWaypoints[currentPatrolIndex];
                        
                        bool reachedWaypoint = Vector2.Distance(transform.position, currentWaypoint) < 0.6f;
                        bool pathFinished = (currentPath != null && currentPath.Count > 0 && currentPathIndex >= currentPath.Count);

                        if (reachedWaypoint || pathFinished)
                        {
                            if (patrolForward)
                            {
                                currentPatrolIndex++;
                                if (currentPatrolIndex >= patrolWaypoints.Length)
                                {
                                    patrolForward = false;
                                    currentPatrolIndex = Mathf.Max(0, patrolWaypoints.Length - 2);
                                }
                            }
                            else
                            {
                                currentPatrolIndex--;
                                if (currentPatrolIndex < 0)
                                {
                                    patrolForward = true;
                                    currentPatrolIndex = Mathf.Min(patrolWaypoints.Length - 1, 1);
                                }
                            }

                            currentWaypoint = patrolWaypoints[currentPatrolIndex];
                            currentPath = null; // Forzar recalculación de camino al cambiar de waypoint
                        }

                        pathUpdateTimer += Time.fixedDeltaTime;
                        if (pathUpdateTimer >= 0.25f || currentPath == null || currentPath.Count == 0)
                        {
                            pathUpdateTimer = 0f;
                            currentPath = Pathfinding2D.FindPath(transform.position, currentWaypoint);
                            currentPathIndex = 0;
                        }

                        if (currentPath != null && currentPathIndex < currentPath.Count)
                        {
                            moveTarget = currentPath[currentPathIndex];
                            if (Vector2.Distance(transform.position, moveTarget) < 0.4f)
                            {
                                currentPathIndex++;
                                if (currentPathIndex < currentPath.Count)
                                {
                                    moveTarget = currentPath[currentPathIndex];
                                }
                            }
                            shouldMove = true;
                        }
                        else
                        {
                            moveTarget = currentWaypoint;
                            shouldMove = true;
                        }
                    }
                }
                wasChasingLastFrame = isChasing;
            }

            if (shouldMove && rb != null)
            {
                // Usamos GetSteeringDirection para evitar pequeños obstáculos dinámicos
                Vector2 finalDirection = GetSteeringDirection(moveTarget, currentSpeed);

                #pragma warning disable 0618
                rb.linearVelocity = finalDirection * currentSpeed;
                #pragma warning restore 0618

                // Voltear sprite según la dirección de la velocidad física
                #pragma warning disable 0618
                float vx = rb.linearVelocity.x;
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
                rb.linearVelocity = Vector2.zero;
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
                // Establecer un cooldown gigante para que ataque solo una vez en esta persecución (se resetea al reaparecer)
                nextAttackTime = float.MaxValue; 
                
                // Detener al enemigo para que no siga deslizándose mientras te mata/golpea
                if (rb != null) rb.linearVelocity = Vector2.zero;
                speed = 0;
                chaseSpeed = 0;
                isChasing = false;

                if (LevelManager.Instance != null)
                {
                    // Restar una vida en lugar de causar muerte instantánea directa
                    LevelManager.Instance.PlayerHit(); 
                }
                
                // Cortar TODA la música de tensión del enemigo de inmediato
                if (heartbeatAudioSource != null) heartbeatAudioSource.Stop();
                if (ambientAudioSource != null) ambientAudioSource.Stop();
                if (closeAudioSource != null) closeAudioSource.Stop();
                hasTriggeredCloseTension = false;
            }
        }

        public void ResetToInitialPosition()
        {
            nextAttackTime = 0f; // Resetear el cooldown de ataque para que pueda volver a atacar
            isChasing = false;

            // Cortar sonidos de tensión del enemigo al resetearse
            if (heartbeatAudioSource != null) heartbeatAudioSource.Stop();
            if (ambientAudioSource != null) ambientAudioSource.Stop();
            if (closeAudioSource != null) closeAudioSource.Stop();
            hasTriggeredCloseTension = false;

            if (gameObject.activeInHierarchy)
            {
                StopAllCoroutines();
                if (LevelManager.Instance != null && LevelManager.Instance.TotalKeysCollected >= 1)
                {
                    StartCoroutine(SpawnDelayCoroutine(5f));
                }
                else
                {
                    SetEnemyActiveState(false);
                }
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
                rb.linearVelocity = Vector2.zero;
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
                rb.linearVelocity = Vector2.zero;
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

            // --- NUEVO: Disparar audio de aparición y programar ambiencia ---
            if (spawnSoundClip != null)
            {
                spawnAudioSource.PlayOneShot(spawnSoundClip);
                
                if (ambientLoopClip != null)
                {
                    ambientAudioSource.clip = ambientLoopClip;
                    // Comienza el loop de ambiencia exactamente cuando termina el sonido de aparición
                    float spawnLength = spawnSoundClip != null ? spawnSoundClip.length : 0f;
                    ambientAudioSource.PlayDelayed(spawnLength);
                }
            }
            // -----------------------------------------------------------------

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
                    baseSpeed = 1.0f;
                    baseChaseSpeed = 1.8f;
                    detectionRange = 4.0f;
                    break;
                case DifficultyLevel.Medium:
                    baseSpeed = 1.5f;
                    baseChaseSpeed = 2.5f;
                    detectionRange = 5.5f;
                    break;
                case DifficultyLevel.Hard:
                    baseSpeed = 2.0f;
                    baseChaseSpeed = 3.2f;
                    detectionRange = 7.5f;
                    break;
            }
            UpdateSpeedMultiplier();
        }

        private void UpdateSpeedMultiplier()
        {
            if (playerTransform != null)
            {
                PlayerController player = playerTransform.GetComponent<PlayerController>();
                if (player != null)
                {
                    // La velocidad normal (patrulla) es igual a la del jugador corriendo
                    speed = player.RunSpeed;
                    // La velocidad de persecución es ligeramente superior
                    chaseSpeed = player.RunSpeed + 0.4f;
                    return;
                }
            }

            if (LevelManager.Instance != null)
            {
                int keys = LevelManager.Instance.TotalKeysCollected;
                speed = baseSpeed + (keys * 0.3f);
                chaseSpeed = baseChaseSpeed + (keys * 0.5f);
            }
            else
            {
                speed = baseSpeed;
                chaseSpeed = baseChaseSpeed;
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

        public void SetEnemyActiveState(bool active)
        {
            if (active)
            {
                if (isDelayed)
                {
                    // Si estaba inactivo, comenzar el proceso de spawn normal (delay de 5s)
                    isDelayed = false;
                    if (gameObject.activeInHierarchy)
                    {
                        StartCoroutine(SpawnDelayCoroutine(5f));
                    }
                }
            }
            else
            {
                isDelayed = true;
                isSpawnWalkingDown = false;
                StopAllCoroutines();
                transform.position = initialPosition;
                if (rb != null)
                {
                    #pragma warning disable 0618
                    rb.linearVelocity = Vector2.zero;
                    #pragma warning restore 0618
                    rb.position = initialPosition;
                }
                if (spriteRenderer != null) spriteRenderer.enabled = false;
                if (enemyCollider != null) enemyCollider.enabled = false;
                if (enemyAuraObj != null) enemyAuraObj.SetActive(false);

                // Cortar todo el audio al desactivarse
                if (ambientAudioSource != null) ambientAudioSource.Stop();
                if (heartbeatAudioSource != null) heartbeatAudioSource.Stop();
                if (closeAudioSource != null) closeAudioSource.Stop();
                hasTriggeredCloseTension = false;
            }
        }

        public void CargarRutaPatrullaDesdeJson()
        {
            string nombreSinExtension = "ruta_enemigo";
            string json = "";

#if UNITY_EDITOR
            string dirResources = System.IO.Path.Combine(Application.dataPath, "Resources");
            string path = System.IO.Path.Combine(dirResources, "ruta_enemigo.json");
            if (System.IO.File.Exists(path))
            {
                json = System.IO.File.ReadAllText(path);
            }
#else
            TextAsset textAsset = Resources.Load<TextAsset>(nombreSinExtension);
            if (textAsset != null)
            {
                json = textAsset.text;
            }
#endif

            if (!string.IsNullOrEmpty(json))
            {
                CreadorRutaEnemigoRuntime.RutaData data = JsonUtility.FromJson<CreadorRutaEnemigoRuntime.RutaData>(json);
                if (data != null && data.puntos != null && data.puntos.Count > 0)
                {
                    patrolWaypoints = data.puntos.ToArray();
                    currentPatrolIndex = 0;
                    patrolForward = true;
                    currentPath = null;
                    Debug.Log($"[EnemyPatrol] Cargada ruta dibujada a mano con {patrolWaypoints.Length} waypoints.");
                    return;
                }
            }

            EstablecerRutaPatrullaPorDefecto();
        }

        private void EstablecerRutaPatrullaPorDefecto()
        {
            patrolWaypoints = new Vector2[]
            {
                new Vector2(9f, 7f),
                new Vector2(18f, 7f),
                new Vector2(18f, 13f),
                new Vector2(13f, 11f),
                new Vector2(10f, 13f),
                new Vector2(1f, 13f),
                new Vector2(3f, 10f),
                new Vector2(1f, 7f),
                new Vector2(1f, 5f),
                new Vector2(9f, 5f),
                new Vector2(9f, 1f),
                new Vector2(18f, 1f),
                new Vector2(18f, 5f),
                new Vector2(13f, 5f)
            };
        }

        // Clase auxiliar interna para el pathfinding A*
        private class Pathfinding2D
        {
            private class Node
            {
                public Vector2 pos;
                public Node parent;
                public float gCost;
                public float hCost;
                public float fCost => gCost + hCost;
                public Node(Vector2 pos) { this.pos = pos; }
            }

            public static List<Vector2> FindPath(Vector2 start, Vector2 target)
            {
                float cellSize = 0.6f;
                Vector2 gridStart = RoundToGrid(start, cellSize);
                Vector2 gridTarget = RoundToGrid(target, cellSize);

                // Si la posición de inicio está bloqueada, buscar la celda libre más cercana
                if (IsPointBlocked(gridStart))
                {
                    Vector2 bestAlternate = gridStart;
                    float minDistance = float.MaxValue;
                    bool alternateFound = false;

                    for (int x = -2; x <= 2; x++)
                    {
                        for (int y = -2; y <= 2; y++)
                        {
                            if (x == 0 && y == 0) continue;
                            Vector2 alternate = gridStart + new Vector2(x * cellSize, y * cellSize);
                            if (!IsPointBlocked(alternate))
                            {
                                float dist = Vector2.Distance(alternate, start);
                                if (dist < minDistance)
                                {
                                    minDistance = dist;
                                    bestAlternate = alternate;
                                    alternateFound = true;
                                }
                            }
                        }
                    }

                    if (alternateFound)
                    {
                        gridStart = bestAlternate;
                    }
                }

                // Si el destino final está bloqueado por un muro, buscar la celda libre más cercana
                if (IsPointBlocked(gridTarget))
                {
                    Vector2 bestAlternate = gridTarget;
                    float minDistance = float.MaxValue;
                    bool alternateFound = false;

                    // Buscar en un radio de hasta 3 celdas (1.8 unidades)
                    for (int x = -3; x <= 3; x++)
                    {
                        for (int y = -3; y <= 3; y++)
                        {
                            if (x == 0 && y == 0) continue;
                            Vector2 alternate = gridTarget + new Vector2(x * cellSize, y * cellSize);
                            if (!IsPointBlocked(alternate))
                            {
                                float dist = Vector2.Distance(alternate, target);
                                if (dist < minDistance)
                                {
                                    minDistance = dist;
                                    bestAlternate = alternate;
                                    alternateFound = true;
                                }
                            }
                        }
                    }

                    if (alternateFound)
                    {
                        gridTarget = bestAlternate;
                    }
                }

                List<Node> openSet = new List<Node>();
                HashSet<Vector2> closedSet = new HashSet<Vector2>();

                Node startNode = new Node(gridStart);
                openSet.Add(startNode);

                int maxIterations = 500;
                int iterations = 0;

                while (openSet.Count > 0 && iterations < maxIterations)
                {
                    iterations++;
                    Node current = openSet[0];
                    for (int i = 1; i < openSet.Count; i++)
                    {
                        if (openSet[i].fCost < current.fCost || (openSet[i].fCost == current.fCost && openSet[i].hCost < current.hCost))
                        {
                            current = openSet[i];
                        }
                    }

                    openSet.Remove(current);
                    closedSet.Add(current.pos);

                    if (Vector2.Distance(current.pos, gridTarget) < cellSize * 1.1f)
                    {
                        return RetracePath(startNode, current);
                    }

                    Vector2[] neighbors = {
                        new Vector2(0, cellSize), new Vector2(0, -cellSize),
                        new Vector2(cellSize, 0), new Vector2(-cellSize, 0),
                        new Vector2(cellSize, cellSize), new Vector2(-cellSize, cellSize),
                        new Vector2(cellSize, -cellSize), new Vector2(-cellSize, -cellSize)
                    };

                    foreach (Vector2 dir in neighbors)
                    {
                        Vector2 neighborPos = current.pos + dir;

                        if (closedSet.Contains(neighborPos)) continue;
                        if (IsPointBlocked(neighborPos)) continue;

                        float newMovementCostToNeighbor = current.gCost + Vector2.Distance(current.pos, neighborPos);
                        Node neighborNode = openSet.Find(n => n.pos == neighborPos);

                        if (neighborNode == null)
                        {
                            neighborNode = new Node(neighborPos)
                            {
                                gCost = newMovementCostToNeighbor,
                                hCost = Vector2.Distance(neighborPos, gridTarget),
                                parent = current
                            };
                            openSet.Add(neighborNode);
                        }
                        else if (newMovementCostToNeighbor < neighborNode.gCost)
                        {
                            neighborNode.gCost = newMovementCostToNeighbor;
                            neighborNode.parent = current;
                        }
                    }
                }

                return null;
            }

            private static Vector2 RoundToGrid(Vector2 pos, float cellSize)
            {
                return new Vector2(
                    Mathf.Round(pos.x / cellSize) * cellSize,
                    Mathf.Round(pos.y / cellSize) * cellSize
                );
            }

            private static bool IsPointBlocked(Vector2 point)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(point, 0.38f);
                foreach (var hit in hits)
                {
                    if (hit == null) continue;
                    if (hit.isTrigger) continue;
                    if (hit.gameObject.CompareTag("Player") || hit.gameObject.CompareTag("Enemy")) continue;
                    if (hit.gameObject.name.ToUpper().Contains("OBJETO")) continue;
                    return true;
                }
                return false;
            }

            private static List<Vector2> RetracePath(Node startNode, Node endNode)
            {
                List<Vector2> path = new List<Vector2>();
                Node current = endNode;
                while (current != startNode)
                {
                    path.Add(current.pos);
                    current = current.parent;
                }
                path.Reverse();
                return path;
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, detectionRange);
        }
#endif
    }
}