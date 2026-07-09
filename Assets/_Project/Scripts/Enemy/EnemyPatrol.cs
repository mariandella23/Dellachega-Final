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
        public float speed = 1.5f;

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
        [SerializeField] private float chaseSpeed = 4.0f;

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

        private float baseSpeed = 1.5f;
        private float baseChaseSpeed = 4.0f;
        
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

        // Anti-atasco: detecta cuando el enemigo debería moverse pero no avanza
        private float antiStuckTimer = 0f;
        private Vector2 antiStuckLastPos;
        private int consecutiveStucks = 0;

        // Indica si este frame se está siguiendo un camino del A* (los nodos ya evitan
        // las paredes, así que el steering debe interferir menos)
        private bool followingPath = false;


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
            ambientLoopClip = Resources.Load<AudioClip>("Dead By Daylight - Nightfall in effect");
            closeTensionClip = Resources.Load<AudioClip>("Enemigo Cerca");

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
                enemyCollider = gameObject.AddComponent<CircleCollider2D>();
                ((CircleCollider2D)enemyCollider).radius = 0.3f; // Radio pequeño para esquivar esquinas
            }
            else if (enemyCollider is BoxCollider2D)
            {
                // Destruir el collider cuadrado y reemplazarlo por uno circular para que no se trabe
                Destroy(enemyCollider);
                enemyCollider = gameObject.AddComponent<CircleCollider2D>();
                ((CircleCollider2D)enemyCollider).radius = 0.3f;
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

            // Achicar el colisionador físico si supera ~0.9 unidades: el tamaño
            // automático según el sprite lo hacía más ancho que las puertas y se
            // atoraba en los marcos. El sprite puede solapar apenas las paredes,
            // pero el cuerpo pasa por todos lados (estándar en juegos top-down).
            BoxCollider2D enemyBox = enemyCollider as BoxCollider2D;
            if (enemyBox != null && enemyCollider.bounds.size.x > 0.01f)
            {
                float maxHalf = 0.45f;
                float ex = enemyCollider.bounds.extents.x;
                float ey = enemyCollider.bounds.extents.y;
                Vector2 s = enemyBox.size;
                if (ex > maxHalf) s.x *= maxHalf / ex;
                if (ey > maxHalf) s.y *= maxHalf / ey;
                enemyBox.size = s;
            }

            // Ajustar la holgura del pathfinding al tamaño real del enemigo: si el A*
            // traza caminos por huecos donde el cuerpo no entra, el enemigo se traba.
            if (enemyCollider != null)
            {
                float bodyRadius = Mathf.Max(enemyCollider.bounds.extents.x, enemyCollider.bounds.extents.y);
                Pathfinding2D.clearanceRadius = Mathf.Clamp(bodyRadius * 1.05f, 0.38f, 0.55f);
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

            // 1. LATIDOS DE CORAZÓN (Loop Dinámico removido a petición)
            // ----------------------------------------------------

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
            float detectionRadius = 0.55f;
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

                // Colchón de seguridad: si está muy cerca de una pared, empujar activamente
                float safetyMargin = 0.3f;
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

            // Si se sigue un camino del A* (que ya esquiva paredes), el peso del peligro
            // baja para que el steering no pelee contra el camino en las esquinas.
            float dangerWeight = followingPath ? 1.8f : 3.5f;

            for (int i = 0; i < 24; i++)
            {
                float score = interest[i] - danger[i] * dangerWeight;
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
                // Siguiendo un camino del A*, el empuje de escape se reduce para no
                // pelear contra la ruta (causaba órbitas contra paredes y escondites)
                float escapeWeight = followingPath ? 0.45f : 0.8f;
                return (chosenDir.normalized * 1.0f + escapeVector.normalized * escapeWeight).normalized;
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

                        // Detección por sonido (GDD, "Sistema de percepción del Cuidador"):
                        // los pasos rápidos hacen ruido, correr amplía el radio al que
                        // el Cuidador te oye (7.5 base -> 15 corriendo). Correr para
                        // escapar tiene un costo táctico real.
                        if (player.IsSprinting)
                        {
                            currentDetectionRange += 7.5f;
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

                    moveTarget = AdvanceAlongPath(playerTransform.position);
                    shouldMove = true;
                }
                else
                {
                    // ESTADO: Patrulla (Patrol) - Sigue únicamente la ruta cargada
                    isChasing = false;
                    if (wasChasingLastFrame)
                    {
                        currentPath = null; // Forzar recalculación al volver a patrulla
                        EncontrarWaypointMasCercano();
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

                        // En patrulla el destino es fijo: solo recalcular si no hay
                        // camino o ya se consumió (recalcular cada 0.25s era carísimo
                        // con rutas largas y causaba microtirones)
                        pathUpdateTimer += Time.fixedDeltaTime;
                        bool pathConsumed = (currentPath != null && currentPathIndex >= currentPath.Count);
                        if (currentPath == null || currentPath.Count == 0 || pathConsumed)
                        {
                            if (pathUpdateTimer >= 0.4f)
                            {
                                pathUpdateTimer = 0f;
                                currentPath = Pathfinding2D.FindPath(transform.position, currentWaypoint);
                                currentPathIndex = 0;
                            }
                        }

                        moveTarget = AdvanceAlongPath(currentWaypoint);
                        shouldMove = true;
                    }
                }
                wasChasingLastFrame = isChasing;
            }

            if (shouldMove && rb != null && !isSpawnWalkingDown)
            {
                CheckIfStuck();
            }
            else
            {
                antiStuckTimer = 0f;
                consecutiveStucks = 0;
                if (rb != null) antiStuckLastPos = rb.position;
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

        // Devuelve el próximo punto del camino A* a seguir. Avanza el índice al llegar
        // a cada nodo y saltea nodos intermedios si hay línea de visión directa,
        // eliminando el zigzag del grid que hacía que el enemigo se trabara en esquinas.
        private Vector2 AdvanceAlongPath(Vector2 fallbackTarget)
        {
            followingPath = false;
            if (currentPath == null || currentPath.Count == 0) return fallbackTarget;

            while (currentPathIndex < currentPath.Count &&
                   Vector2.Distance(transform.position, currentPath[currentPathIndex]) < 0.45f)
            {
                currentPathIndex++;
            }
            if (currentPathIndex >= currentPath.Count) return fallbackTarget;

            int lookahead = Mathf.Min(currentPathIndex + 6, currentPath.Count - 1);
            for (int i = lookahead; i > currentPathIndex; i--)
            {
                if (HasClearLine(transform.position, currentPath[i]))
                {
                    currentPathIndex = i;
                    break;
                }
            }

            followingPath = true;
            return currentPath[currentPathIndex];
        }

        private bool HasClearLine(Vector2 from, Vector2 to)
        {
            Vector2 dir = to - from;
            float dist = dir.magnitude;
            if (dist < 0.01f) return true;

            RaycastHit2D[] hits = Physics2D.CircleCastAll(from, 0.35f, dir / dist, dist);
            foreach (var hit in hits)
            {
                Collider2D c = hit.collider;
                if (c == null || c == enemyCollider || c.isTrigger) continue;
                if (c.CompareTag("Player") || c.CompareTag("Enemy")) continue;
                if (c.gameObject.name.ToUpper().Contains("OBJETO")) continue;
                return false;
            }
            return true;
        }

        // Si el enemigo debería estar moviéndose pero casi no avanza, recalcula el
        // camino. Si se traba dos veces seguidas en el mismo lugar (chocando contra
        // un objeto o esquina), se despega activamente del obstáculo más cercano.
        private void CheckIfStuck()
        {
            antiStuckTimer += Time.fixedDeltaTime;
            if (antiStuckTimer < 0.6f) return;

            if (Vector2.Distance(rb.position, antiStuckLastPos) < 0.15f)
            {
                consecutiveStucks++;
                Debug.LogWarning($"[EnemyPatrol] Atascado en {rb.position} (racha {consecutiveStucks}, persiguiendo: {isChasing}). Recalculando camino...");

                // Descartar el camino actual para forzar un recálculo inmediato
                currentPath = null;
                pathUpdateTimer = 1f;

                // Caso crítico (racha >= 3) durante patrulla: el waypoint actual es inalcanzable.
                // Saltamos el waypoint y teletransportamos al enemigo al nuevo para cruzar el obstáculo/pared.
                if (!isChasing && consecutiveStucks >= 3 && patrolWaypoints != null && patrolWaypoints.Length > 0)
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

                    Vector2 targetWaypoint = patrolWaypoints[currentPatrolIndex];
                    Debug.LogWarning($"[EnemyPatrol] IA persistentemente atascada. Teletransportando directamente al nuevo waypoint {currentPatrolIndex} en {targetWaypoint}");
                    rb.position = targetWaypoint;
                    transform.position = targetWaypoint;
                    consecutiveStucks = 0;
                }
                // Caso moderado (racha >= 2): aplicar un empujón físico duro para destrabar de esquinas/escondites
                else if (consecutiveStucks >= 2)
                {
                    Vector2 escapeDir = Vector2.zero;
                    Collider2D[] nearby = Physics2D.OverlapCircleAll(rb.position, 1.0f);
                    foreach (var obs in nearby)
                    {
                        if (obs == null || obs == enemyCollider || obs.isTrigger) continue;
                        if (obs.CompareTag("Player") || obs.CompareTag("Enemy")) continue;

                        Vector2 closest = obs.ClosestPoint(rb.position);
                        Vector2 away = rb.position - closest;
                        if (away.sqrMagnitude < 0.0001f)
                        {
                            away = (rb.position - (Vector2)obs.bounds.center);
                        }
                        if (away.sqrMagnitude > 0.0001f)
                        {
                            escapeDir += away.normalized;
                        }
                    }

                    if (escapeDir.sqrMagnitude < 0.01f)
                    {
                        escapeDir = Random.insideUnitCircle.normalized;
                    }

                    // Teletransporte físico corto duro (bypasseando colisiones de barrido)
                    rb.position = rb.position + escapeDir.normalized * 0.4f;
                }
            }
            else
            {
                consecutiveStucks = 0;
            }

            antiStuckLastPos = rb.position;
            antiStuckTimer = 0f;
        }

        private void EncontrarWaypointMasCercano()
        {
            if (patrolWaypoints == null || patrolWaypoints.Length == 0) return;

            float minDistance = float.MaxValue;
            int closestIndex = 0;
            Vector2 currentPos = transform.position;

            for (int i = 0; i < patrolWaypoints.Length; i++)
            {
                float dist = Vector2.Distance(currentPos, patrolWaypoints[i]);
                if (dist < minDistance)
                {
                    minDistance = dist;
                    closestIndex = i;
                }
            }

            currentPatrolIndex = closestIndex;
            currentPath = null;
            pathUpdateTimer = 1f; // Forzar recálculo inmediato en el siguiente frame
            Debug.Log($"[EnemyPatrol] Fin de persecución. Retomando patrulla en el waypoint más cercano (índice {closestIndex}) en {patrolWaypoints[closestIndex]}. Distancia: {minDistance:F1} unidades.");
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

            // --- NUEVO: Arranca directamente con la música en bucle ---
            if (ambientLoopClip != null)
            {
                ambientAudioSource.clip = ambientLoopClip;
                ambientAudioSource.Play();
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
                    // Patrulla: más lento que el jugador caminando, para que se lo pueda esquivar.
                    speed = player.walkSpeed * 0.85f;
                    // Persecución: más rápido que caminar pero más lento que el sprint.
                    // Correr sirve para escapar, pero la estamina limita cuánto podés huir.
                    chaseSpeed = player.RunSpeed * 0.9f;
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

            // Holgura mínima entre el centro del enemigo y las paredes. Se ajusta al
            // tamaño real del colisionador en Start() para no trazar caminos por
            // huecos donde el cuerpo no entra.
            public static float clearanceRadius = 0.38f;
            private static float currentRadius = 0.38f;

            // Caché de celdas bloqueadas por búsqueda: evita repetir miles de
            // consultas de física al explorar rutas largas.
            private static Dictionary<Vector2, bool> blockedCache = new Dictionary<Vector2, bool>();

            public static List<Vector2> FindPath(Vector2 start, Vector2 target)
            {
                currentRadius = clearanceRadius;
                blockedCache.Clear();
                List<Vector2> path = FindPathInternal(start, target);

                // Pasajes muy estrechos: reintentar con menos holgura antes de rendirse
                if (path == null && clearanceRadius > 0.32f)
                {
                    currentRadius = 0.3f;
                    blockedCache.Clear();
                    path = FindPathInternal(start, target);
                }

                if (path == null)
                {
                    Debug.LogWarning($"[EnemyPatrol] Sin camino de {start} a {target} (distancia {Vector2.Distance(start, target):F1})");
                }
                return path;
            }

            private static List<Vector2> FindPathInternal(Vector2 start, Vector2 target)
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

                // Tope alto: la ruta de patrulla tiene tramos de más de 20 unidades y
                // con 500 iteraciones el A* se rendía antes de encontrar el camino
                // (el enemigo se quedaba sin ruta). El caché de celdas lo hace barato.
                int maxIterations = 4000;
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
                bool cached;
                if (blockedCache.TryGetValue(point, out cached)) return cached;

                bool blocked = IsPointBlockedRaw(point);
                blockedCache[point] = blocked;
                return blocked;
            }

            private static bool IsPointBlockedRaw(Vector2 point)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll(point, currentRadius);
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