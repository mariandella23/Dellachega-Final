using UnityEngine;

namespace CatacumbasWhitemore
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Ajustes de Movimiento")]
        [Tooltip("Velocidad base al caminar.")]
        public float walkSpeed = 5.5f;

        [Tooltip("Multiplicador aplicado a la velocidad base cuando se corre.")]
        [SerializeField] private float sprintMultiplier = 1.7f;
        
        [Header("Ajustes de Stamina")]
        public float maxStamina = 100f;
        public float staminaDrainRate = 14.2857f; // Consumir en 7 segundos (100 / 7)
        public float staminaRegenRate = 10f;       // Recuperar en 10 segundos (100 / 10)
        public float staminaRegenDelay = 1f;

        private float currentStamina;
        private float staminaRegenTimer;
        private bool isExhausted = false;

        [Header("Ajustes de Pánico")]
        public float maxPanic = 100f;
        public float panicIncreaseRate = 45f; 
        public float panicRadius = 15f; 
        
        private float currentPanic = 0f;
        public float CurrentPanic => currentPanic; 

        // --- Variables de Mecánica de Pánico ---
        private bool hasReachedPanicThreshold = false; // Define si ya se superó el 15%
        private bool hasShownHideNote = false;         // Control de tutorial de escondite
        private float timeSinceLastPress = 0f;         // Inactividad en el escondite
        private int consecutivePanicHits = 0;          // Aciertos acumulados en la sesión
        private AudioSource heartbeatAudioSource;      // AudioSource para el latido
        private AudioClip heartbeatClip;               // Clip "Corazon 1"

        // --- Variables del Sistema de Timing Bar (Zona Segura) ---
        private float cursorPos = 0f;          // Posición del cursor, 0 a 1
        private float cursorDir = 1f;          // Dirección: 1=derecha, -1=izquierda
        private float cursorSpeed = 0.35f;     // Velocidad actual
        private float safeZoneWidth = 0.5f;    // Ancho de la zona segura (0 a 1)
        private const float safeZoneCenter = 0.5f; // Centro fijo
        private float timeSinceHide = 0f;      // Tiempo dentro del escondite
        private bool canPressSpace = true;     // Cooldown entre pulsaciones
        private float pressCooldown = 0f;

        // Claustrofobia pasiva: el jugador NUNCA puede quedarse para siempre
        [SerializeField] private float claustrophobiaRate = 7.5f;
        // Radio para detectar al enemigo y acelerar el cursor
        [SerializeField] private float breathingEnemyRadius = 20f;
        // Tiempo mínimo entre pulsaciones de ESPACIO
        [SerializeField] private float pressCooldownDuration = 0.4f;

        public float SprintMultiplier => sprintMultiplier;
        public float RunSpeed => walkSpeed * sprintMultiplier;

        [Header("Ajustes de Linterna (Luz)")]
        [SerializeField] private float lanternAuraRadius = 2.0f;
        [SerializeField] private float lanternAuraIntensity = 0.45f;
        [SerializeField] private float lanternConeRadius = 5.0f;
        [SerializeField] private float lanternConeIntensity = 1.6f;
        [SerializeField] private float lanternConeAngle = 85f;

        private Rigidbody2D rb;
        private Animator anim;
        private SpriteRenderer spriteRenderer;
        
        private Vector2 movementInput;
        private bool isSprinting;
        private string currentAnimState;

        private bool isHiding = false;
        private HidingSpot currentHidingSpot;

        public bool IsHiding => isHiding;

        /// <summary>Verdadero mientras corre (sprint activo y en movimiento).
        /// El Cuidador lo usa para la detección por ruido de pasos (GDD).</summary>
        public bool IsSprinting => isSprinting;

        // --- Sonido de pasos (la contraparte audible de la detección por ruido) ---
        // Loops de pasos grabados, elegidos por el equipo (caminar / correr)
        private AudioSource footstepSource;
        private AudioClip walkLoopClip;
        private AudioClip runLoopClip;

        /// <summary>
        /// Reproduce el loop de pasos mientras el jugador se mueve. Correr suena
        /// más fuerte: es la señal audible de que el Cuidador te oye de más lejos.
        /// </summary>
        private void HandleFootsteps(bool isMoving)
        {
            if (footstepSource == null) return;

            AudioClip target = null;
            if (isMoving && !isHiding)
            {
                target = isSprinting ? runLoopClip : walkLoopClip;
            }

            // Quieto o escondido: silencio total
            if (target == null)
            {
                if (footstepSource.isPlaying) footstepSource.Stop();
                return;
            }

            float targetVolume = isSprinting ? 0.95f : 0.85f;

            if (footstepSource.clip != target)
            {
                footstepSource.clip = target;
                footstepSource.loop = true;
                footstepSource.volume = targetVolume;
                // Variar el tono ligeramente de manera aleatoria al iniciar
                footstepSource.pitch = Random.Range(0.93f, 1.07f);
                // Arrancar en un punto al azar del loop para que no suene siempre igual
                footstepSource.time = Random.Range(0f, Mathf.Max(0f, target.length - 0.5f));
                footstepSource.Play();
            }
            else
            {
                footstepSource.volume = targetVolume;
                if (!footstepSource.isPlaying)
                {
                    footstepSource.pitch = Random.Range(0.93f, 1.07f);
                    footstepSource.Play();
                }
                else
                {
                    // Modulación suave en tiempo real (seno a 8Hz) para simular el ritmo alternado de los pasos
                    float targetPitch = 1f + Mathf.Sin(Time.time * 10f) * 0.04f;
                    footstepSource.pitch = Mathf.MoveTowards(footstepSource.pitch, targetPitch, Time.deltaTime * 2f);
                }
            }
        }

        private GameObject lanternAuraObj;
        private GameObject lanternConeObj;
        private Vector2 lastMoveDir = Vector2.down; 
        private Vector3 positionBeforeHiding; 

        // Variables de interacción
        private TreasureKey currentKeyInRange;
        private KeyItem currentKeyItemInRange;
        private TreasureChest currentChestInRange;
        private OilItem currentOilInRange;
        private float maxOilBlocks = 8f;
        private float currentOil = 8f; // Inicia lleno (8 bloques)
        private float oilDurationSeconds = 80f; // Cada bloque dura 10 segundos -> 80s duración total
        private bool isUIActive = false;
        private bool isNearExitGate = false;

        private void Awake()
        {
            PlayerController[] controllers = GetComponents<PlayerController>();
            if (controllers.Length > 1 && controllers[0] != this)
            {
                Destroy(this);
                return;
            }

            gameObject.tag = "Player";

            // Forzar velocidades mínimas: los valores viejos guardados en la escena
            // (walk 4 / sprint 1.6) hacían que correr se sintiera lento.
            // Mínimos = los valores actuales del script (walk 5.5 / sprint 1.7).
            if (walkSpeed < 5.5f) walkSpeed = 5.5f;
            if (sprintMultiplier < 1.7f) sprintMultiplier = 1.7f;

            if (transform.parent != null) transform.SetParent(null);

            rb = GetComponent<Rigidbody2D>();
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
            anim = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null) spriteRenderer.sortingOrder = 10; 
            
            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = false; 
            
            UnstuckPlayer();
            SetupLanternLights();
            currentStamina = maxStamina; 
            currentPanic = 0f;
            hasReachedPanicThreshold = false; // Se resetea al cargar escena

            // Inicializar AudioSource para el latido de pánico/escondite
            heartbeatAudioSource = gameObject.AddComponent<AudioSource>();
            heartbeatAudioSource.loop = true;
            heartbeatAudioSource.playOnAwake = false;
            heartbeatClip = Resources.Load<AudioClip>("Corazon 1");
            if (heartbeatClip != null)
            {
                heartbeatAudioSource.clip = heartbeatClip;
            }

            // Sonido de pasos: caminar suena suave, correr fuerte (el mismo ruido
            // que amplía el radio de detección del Cuidador)
            footstepSource = gameObject.AddComponent<AudioSource>();
            footstepSource.playOnAwake = false;
            walkLoopClip = Resources.Load<AudioClip>("Sonidos/pasos_caminar_loop");
            runLoopClip = Resources.Load<AudioClip>("Sonidos/pasos_correr_loop");
            if (walkLoopClip == null) Debug.LogWarning("[PlayerController] Falta Sonidos/pasos_caminar_loop en Resources.");
            if (runLoopClip == null) Debug.LogWarning("[PlayerController] Falta Sonidos/pasos_correr_loop en Resources.");

            if (FindFirstObjectByType<CreadorColisionesRuntime>() == null)
            {
                GameObject colManager = new GameObject("ColisionesManager_Auto");
                colManager.AddComponent<CreadorColisionesRuntime>();
            }

            if (FindFirstObjectByType<TreasureInitializer>() == null)
            {
                GameObject treasureInit = new GameObject("TreasureInitializer_Auto");
                treasureInit.AddComponent<TreasureInitializer>();
            }

            if (FindFirstObjectByType<CaretakerEchoSystem>() == null)
            {
                GameObject echoSys = new GameObject("CaretakerEchoSystem_Auto");
                echoSys.AddComponent<CaretakerEchoSystem>();
                Debug.Log("[PlayerController] CaretakerEchoSystem auto-instanciado en la escena.");
            }
        }

        private void Update()
        {
            HandlePanic(); 

            // --- SISTEMA DE ACEITE DE LINTERNA ---
            bool shouldHaveFlashlight = LevelManager.Instance != null && LevelManager.Instance.TotalKeysCollected > 0;
            bool isFlashlightOn = shouldHaveFlashlight && !isHiding && currentOil > 0f;

            if (isFlashlightOn)
            {
                currentOil -= (maxOilBlocks / oilDurationSeconds) * Time.deltaTime;
                currentOil = Mathf.Clamp(currentOil, 0f, maxOilBlocks);
            }

            // Actualizar el estado visual de la linterna según el aceite restante
            if (lanternAuraObj != null) lanternAuraObj.SetActive(isFlashlightOn);
            if (lanternConeObj != null) lanternConeObj.SetActive(isFlashlightOn);

            // Actualizar la interfaz del HUD
            if (GameUI.Instance != null)
            {
                GameUI.Instance.UpdateOilUI(currentOil, maxOilBlocks);
            }
            // -------------------------------------

            if (isUIActive)
            {
                if (Input.GetKeyDown(KeyCode.R))
                {
                    if (GameUI.Instance != null) GameUI.Instance.SaveEvidence();
                }
                return;
            }

            if (Input.GetKeyDown(KeyCode.R))
            {
                if (currentKeyInRange != null)
                {
                    currentKeyInRange.Collect();
                    currentKeyInRange = null;
                    if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
                }
                else if (currentKeyItemInRange != null)
                {
                    currentKeyItemInRange.Collect();
                    currentKeyItemInRange = null;
                    if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
                }
                else if (currentChestInRange != null)
                {
                    if (LevelManager.Instance != null)
                    {
                        if (LevelManager.Instance.TreasureKeys > 0)
                        {
                            LevelManager.Instance.UseTreasureKey();
                            currentChestInRange.Open(this);
                            currentChestInRange = null;
                            if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
                        }
                        else
                        {
                            if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.FaltaLlave, true);
                        }
                    }
                }
            }

            if (Input.GetKeyDown(KeyCode.E))
            {
                if (isHiding) Unhide();
                else if (isNearExitGate)
                {
                    if (LevelManager.Instance != null) LevelManager.Instance.TryExit();
                }
                else if (currentOilInRange != null)
                {
                    currentOilInRange.Collect(this);
                    currentOilInRange = null;
                }
                else if (currentHidingSpot != null) Hide();
            }

            if (isHiding)
            {
                movementInput = Vector2.zero;
                isSprinting = false;
                HandleStamina();
                HandleFootsteps(false);
                UpdateAnimation(); 
                return;
            }

            bool isNearAnythingInteractive = (currentHidingSpot != null) || (currentKeyInRange != null) || (currentChestInRange != null) || (currentOilInRange != null);
            if (isNearAnythingInteractive && GameUI.Instance != null)
            {
                GameUI.Instance.UpdateIndicatorPosition(transform.position);
            }

            movementInput.x = Input.GetAxisRaw("Horizontal");
            movementInput.y = Input.GetAxisRaw("Vertical");

            if (movementInput.sqrMagnitude > 0.001f) lastMoveDir = movementInput;

            if (lanternConeObj != null)
            {
                float targetAngle = (Mathf.Atan2(lastMoveDir.y, lastMoveDir.x) * Mathf.Rad2Deg) - 90f;
                float currentAngle = lanternConeObj.transform.eulerAngles.z;
                float smoothedAngle = Mathf.LerpAngle(currentAngle, targetAngle, 12f * Time.deltaTime);
                lanternConeObj.transform.rotation = Quaternion.Euler(0f, 0f, smoothedAngle);
            }

            if (movementInput.sqrMagnitude > 1f) movementInput.Normalize();

            bool wantToSprint = Input.GetKey(KeyCode.LeftShift);
            bool isMoving = movementInput.sqrMagnitude > 0.001f;

            isSprinting = wantToSprint && !isExhausted && isMoving;

            HandleStamina();
            HandleFootsteps(isMoving);

            if (movementInput.x < -0.001f)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = true; 
                if (lanternAuraObj != null) lanternAuraObj.transform.localPosition = new Vector3(-0.4f, -0.1f, 0f);
                if (lanternConeObj != null) lanternConeObj.transform.localPosition = new Vector3(-0.4f, -0.1f, 0f);
            }
            else if (movementInput.x > 0.001f)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = false;
                if (lanternAuraObj != null) lanternAuraObj.transform.localPosition = new Vector3(0.4f, -0.1f, 0f);
                if (lanternConeObj != null) lanternConeObj.transform.localPosition = new Vector3(0.4f, -0.1f, 0f);
            }

            UpdateAnimation();
        }

        private void FixedUpdate()
        {
            if (isHiding || isUIActive)
            {
                if (rb != null)
                {
                    #pragma warning disable 0618
                    rb.velocity = Vector2.zero;
                    #pragma warning restore 0618
                }
                return;
            }
            MovePlayer();
        }

        private void HandlePanic()
        {
            if (isHiding)
            {
                timeSinceHide += Time.deltaTime;
                timeSinceLastPress += Time.deltaTime;

                // ── 1. DIFICULTAD PROGRESIVA POR CONSECUTIVOS ─────────────────────────
                // El bloque verde se hace más pequeño con cada acierto (consecutivePanicHits)
                // Empieza en 0.35f, baja 0.03f por hit hasta un mínimo de 0.08f
                safeZoneWidth = Mathf.Max(0.35f - consecutivePanicHits * 0.03f, 0.08f);

                // ── 2. VELOCIDAD DEL CURSOR ───────────────────────────────────────────
                // La velocidad aumenta un 15% por hit
                float speedMultiplier = 1.0f + consecutivePanicHits * 0.15f;

                float enemySpeedBonus = 0f;
                GameObject enemy = GameObject.FindWithTag("Enemy");
                if (enemy != null)
                {
                    float dist = Vector2.Distance(transform.position, enemy.transform.position);
                    if (dist <= breathingEnemyRadius)
                    {
                        float proximity = Mathf.Clamp01(1f - (dist / breathingEnemyRadius));
                        enemySpeedBonus = proximity * 0.65f; // bonus de enemigo cercano
                    }
                }

                // El cursor va más rápido a medida que sube el pánico (hasta un 2.2x)
                float panicFactor = 1.0f + (currentPanic / maxPanic) * 1.2f;
                cursorSpeed = (0.6f * speedMultiplier + enemySpeedBonus) * panicFactor;

                // ── 3. CLAUSTROFOBIA PASIVA E INACTIVIDAD ─────────────────────────────
                // Incremento pasivo base
                currentPanic += 2.0f * Time.deltaTime;

                // Si no se presiona nada durante 2.0 segundos, el pánico sube gradualmente solo
                if (timeSinceLastPress >= 2.0f)
                {
                    currentPanic += 12.0f * Time.deltaTime;
                }

                // ── 4. MOVER EL CURSOR (rebota en los bordes como péndulo) ────────────
                cursorPos += cursorDir * cursorSpeed * Time.deltaTime;
                if (cursorPos >= 1f) { cursorPos = 1f; cursorDir = -1f; }
                if (cursorPos <= 0f) { cursorPos = 0f; cursorDir =  1f; }

                // ── 5. COOLDOWN entre pulsaciones ────────────────────────────────────
                if (pressCooldown > 0f) { pressCooldown -= Time.deltaTime; canPressSpace = false; }
                else                   { canPressSpace = true; }

                // ── 6. INPUT DEL JUGADOR ─────────────────────────────────────────────
                if (Input.GetKeyDown(KeyCode.Space) && canPressSpace)
                {
                    timeSinceLastPress = 0f; // Reset del temporizador de inactividad

                    float safeMin = safeZoneCenter - safeZoneWidth * 0.5f;
                    float safeMax = safeZoneCenter + safeZoneWidth * 0.5f;

                    if (cursorPos >= safeMin && cursorPos <= safeMax)
                    {
                        // ✅ Acertó: baja un 10% de pánico y sumamos hit
                        currentPanic -= 10f;
                        consecutivePanicHits++;
                        if (GameUI.Instance != null) GameUI.Instance.ShowTimingFeedback(true);
                    }
                    else
                    {
                        // ❌ Falló: sube un 20% de pánico, pero NO se reinicia el contador de hits
                        currentPanic += 20f;
                        if (GameUI.Instance != null) GameUI.Instance.ShowTimingFeedback(false);
                    }

                    pressCooldown = pressCooldownDuration;
                }

                // ── 7. ACTUALIZAR UI DE LA BARRA ─────────────────────────────────────
                if (GameUI.Instance != null)
                    GameUI.Instance.UpdateTimingBar(cursorPos, safeZoneCenter, safeZoneWidth);

                // --- NUEVO: Modificar el latido del corazón según el pánico ---
                if (heartbeatAudioSource != null && heartbeatAudioSource.isPlaying)
                {
                    float panicPct = currentPanic / maxPanic;
                    heartbeatAudioSource.pitch = Mathf.Lerp(0.8f, 2.0f, panicPct);
                    heartbeatAudioSource.volume = Mathf.Lerp(0.2f, 0.95f, panicPct);
                }

                // ── 8. EXPULSIÓN SI PÁNICO AL 100% ───────────────────────────────────
                if (currentPanic >= maxPanic)
                {
                    ForceExpelFromHiding();
                    return;
                }
            }
            else
            {
                // Fuera del escondite: el pánico baja lentamente
                currentPanic -= (panicIncreaseRate * 0.15f) * Time.deltaTime;
            }

            if (currentPanic >= (maxPanic * 0.15f)) hasReachedPanicThreshold = true;
            float minimumPanic = hasReachedPanicThreshold ? (maxPanic * 0.15f) : 0f;
            currentPanic = Mathf.Clamp(currentPanic, minimumPanic, maxPanic);

            if (GameUI.Instance != null) GameUI.Instance.UpdatePanicUI(currentPanic / maxPanic);
        }

        public void AddPanic(float amount)
        {
            currentPanic += amount;
            currentPanic = Mathf.Clamp(currentPanic, 0f, maxPanic);
            if (GameUI.Instance != null) GameUI.Instance.UpdatePanicUI(currentPanic / maxPanic);
        }

        private void Hide()
        {
            isHiding = true;
            if (currentHidingSpot != null)
            {
                currentHidingSpot.SetHidingState(true);
            }
            movementInput = Vector2.zero;
            isSprinting = false;

            // Reiniciar el sistema de timing bar
            cursorPos      = 0f;
            cursorDir      = 1f;
            cursorSpeed    = 0.6f; // velocidad inicial lenta
            safeZoneWidth  = 0.35f; // bloque grande inicial
            timeSinceHide  = 0f;
            canPressSpace  = true;
            pressCooldown  = 0f;
            timeSinceLastPress = 0f;
            consecutivePanicHits = 0;

            // Reproducir latido de corazón en loop al esconderse
            if (heartbeatAudioSource != null && heartbeatClip != null)
            {
                heartbeatAudioSource.volume = 0.35f;
                heartbeatAudioSource.pitch = 1.0f;
                heartbeatAudioSource.Play();
            }

            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
                GameUI.Instance.ShowPanicUI(true);   // La barra de pánico se muestra ahora
                GameUI.Instance.ShowRhythmIndicator(true);
                
                if (!hasShownHideNote)
                {
                    hasShownHideNote = true;
                    GameUI.Instance.ShowNote("esconder");
                }
            }

            positionBeforeHiding = transform.position;

            Vector3 targetHidingPos = currentHidingSpot.GetHidingPosition();
            if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
                rb.position = targetHidingPos;
            }
            transform.position = targetHidingPos;

            if (spriteRenderer != null) spriteRenderer.enabled = false;
            if (lanternAuraObj != null) lanternAuraObj.SetActive(false);
            if (lanternConeObj != null) lanternConeObj.SetActive(false);

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = true;
        }

        private void Unhide()
        {
            isHiding = false;
            if (currentHidingSpot != null)
            {
                currentHidingSpot.SetHidingState(false);
            }

            // Resetear timing para la próxima vez
            cursorPos     = 0f;
            cursorDir     = 1f;
            timeSinceHide = 0f;
            canPressSpace = true;
            pressCooldown = 0f;
            currentPanic  = 0f;
            hasReachedPanicThreshold = false;
            consecutivePanicHits = 0;
            timeSinceLastPress = 0f;

            // Detener latido de corazón al salir
            if (heartbeatAudioSource != null)
            {
                heartbeatAudioSource.Stop();
            }

            if (GameUI.Instance != null) 
            {
                GameUI.Instance.ShowRhythmIndicator(false);
                GameUI.Instance.ShowPanicUI(false);
            }

            if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
                rb.position = positionBeforeHiding;
            }
            transform.position = positionBeforeHiding;

            if (spriteRenderer != null) spriteRenderer.enabled = true;
            bool shouldHaveFlashlight = LevelManager.Instance != null && LevelManager.Instance.TotalKeysCollected > 0;
            if (lanternAuraObj != null) lanternAuraObj.SetActive(shouldHaveFlashlight);
            if (lanternConeObj != null) lanternConeObj.SetActive(shouldHaveFlashlight);

            Collider2D col = GetComponent<Collider2D>();
            if (col != null) col.isTrigger = false;

            if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Escondite, true);
        }

        public void ForceExpelFromHiding()
        {
            if (!isHiding) return;

            Unhide();

            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowFeedbackMessage("¡Entraste en pánico y saliste corriendo del escondite!", 3.5f);
            }
        }

        private void MovePlayer()
        {
            float currentSpeed = walkSpeed;
            if (isSprinting) currentSpeed *= sprintMultiplier;

            if (movementInput.sqrMagnitude > 0.001f)
            {
                Vector2 targetPosition = rb.position + movementInput * (currentSpeed * Time.fixedDeltaTime);
                rb.MovePosition(targetPosition);
            }
            else
            {
                // Detener el Rigidbody por completo para evitar que el motor de físicas lo haga "vibrar" al intentar interpolar en el mismo lugar
                #pragma warning disable 0618
                if (rb.velocity.sqrMagnitude > 0.001f) rb.velocity = Vector2.zero;
                #pragma warning restore 0618
            }
        }

        private void UpdateAnimation()
        {
            if (anim == null) return;

            bool isMoving = movementInput.sqrMagnitude > 0.001f;
            if (isMoving)
            {
                anim.speed = 1f;
                if (isSprinting) ChangeAnimationState("Player_Run");
                else ChangeAnimationState("Player_Walk");
            }
            else
            {
                // Pedido del docente: el personaje debe quedar TOTALMENTE quieto.
                // Los cuadros del idle no están perfectamente alineados entre sí y
                // generaban un temblor, así que se congela la animación en el
                // primer cuadro mientras no haya movimiento.
                if (currentAnimState != "Player_Idle")
                {
                    anim.Play("Player_Idle", 0, 0f);
                    currentAnimState = "Player_Idle";
                }
                anim.speed = 0f;
            }
        }

        private void HandleStamina()
        {
            if (isSprinting)
            {
                currentStamina -= staminaDrainRate * Time.deltaTime;
                staminaRegenTimer = 0f; 

                if (currentStamina <= 0f)
                {
                    currentStamina = 0f;
                    isExhausted = true;
                    isSprinting = false;
                    
                    if (GameUI.Instance != null) GameUI.Instance.ShowFeedbackMessage("¡Exhausto! Debes descansar.", 2f);
                }
            }
            else
            {
                staminaRegenTimer += Time.deltaTime;
                if (staminaRegenTimer >= staminaRegenDelay)
                {
                    currentStamina += staminaRegenRate * Time.deltaTime;
                    if (currentStamina >= maxStamina)
                    {
                        currentStamina = maxStamina;
                        isExhausted = false;
                    }
                }
            }

            if (GameUI.Instance != null) GameUI.Instance.UpdateStaminaUI(currentStamina / maxStamina, isExhausted);
        } 

        private void ChangeAnimationState(string newState)
        {
            if (currentAnimState == newState) return;
            anim.Play(newState);
            currentAnimState = newState;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isHiding) return;

            if (other.CompareTag("Enemy"))
            {
                if (LevelManager.Instance != null) LevelManager.Instance.PlayerHit();
            }
            else if (other.CompareTag("ExitGate"))
            {
                isNearExitGate = true;
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage("Puerta de Salida. Presiona E para escapar.");
                    GameUI.Instance.ShowIndicator(GameUI.InteractType.Escondite, true);
                }
            }

            HidingSpot spot = other.GetComponent<HidingSpot>();
            if (spot != null)
            {
                currentHidingSpot = spot;
                if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Escondite, true);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            HidingSpot spot = other.GetComponent<HidingSpot>();
            if (spot != null && currentHidingSpot == spot)
            {
                currentHidingSpot = null;
                if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
            }
            else if (other.CompareTag("ExitGate"))
            {
                isNearExitGate = false;
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage("");
                    GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
                }
            }
        }

        private void OnCollisionEnter2D(Collision2D other)
        {
            if (isHiding) return;
            if (other.gameObject.CompareTag("Enemy"))
            {
                if (LevelManager.Instance != null) LevelManager.Instance.PlayerHit();
            }
        }

        private void UnstuckPlayer()
        {
            Collider2D pCol = GetComponent<Collider2D>();
            if (pCol == null) return;

            Collider2D[] overlaps = Physics2D.OverlapBoxAll(transform.position, pCol.bounds.size, 0f);
            bool isStuck = false;
            foreach (var ov in overlaps)
            {
                if (ov != null && ov.gameObject != gameObject && !ov.isTrigger)
                {
                    isStuck = true;
                    break;
                }
            }

            if (isStuck)
            {
                Vector2 originalPos = transform.position;
                float step = 0.5f;
                for (int r = 1; r <= 15; r++)
                {
                    for (int angle = 0; angle < 360; angle += 45)
                    {
                        float rad = angle * Mathf.Deg2Rad;
                        Vector2 candidatePos = originalPos + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (r * step);
                        
                        Collider2D[] candidateOverlaps = Physics2D.OverlapBoxAll(candidatePos, pCol.bounds.size, 0f);
                        bool candidateStuck = false;
                        foreach (var cov in candidateOverlaps)
                        {
                            if (cov != null && cov.gameObject != gameObject && !cov.isTrigger)
                            {
                                candidateStuck = true;
                                break;
                            }
                        }

                        if (!candidateStuck)
                        {
                            transform.position = candidatePos;
                            if (rb != null) rb.position = candidatePos;
                            return;
                        }
                    }
                }
            }
        }

        public void SetUIActive(bool active)
        {
            isUIActive = active;
            if (active)
            {
                movementInput = Vector2.zero;
                isSprinting = false;
                if (rb != null)
                {
                    #pragma warning disable 0618
                    rb.velocity = Vector2.zero;
                    #pragma warning restore 0618
                }
                UpdateAnimation();
            }
        }

        public void SetNearKey(TreasureKey key)
        {
            currentKeyInRange = key;
            if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Llave, true);
        }

        public void RemoveNearKey(TreasureKey key)
        {
            if (currentKeyInRange == key)
            {
                currentKeyInRange = null;
                if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
            }
        }

        public void SetNearKeyItem(KeyItem keyItem)
        {
            currentKeyItemInRange = keyItem;
            if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Llave, true);
        }

        public void RemoveNearKeyItem(KeyItem keyItem)
        {
            if (currentKeyItemInRange == keyItem)
            {
                currentKeyItemInRange = null;
                if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
            }
        }

        public void SetNearChest(TreasureChest chest)
        {
            currentChestInRange = chest;
            if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Llave, true);
        }

        public void RemoveNearChest(TreasureChest chest)
        {
            if (currentChestInRange == chest)
            {
                currentChestInRange = null;
                if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
            }
        }

        public void SetNearOil(OilItem oil)
        {
            currentOilInRange = oil;
            if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Aceite, true);
        }

        public void RemoveNearOil(OilItem oil)
        {
            if (currentOilInRange == oil)
            {
                currentOilInRange = null;
                if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
            }
        }

        public void AddOil(float amount)
        {
            currentOil += amount;
            currentOil = Mathf.Clamp(currentOil, 0f, maxOilBlocks);
            if (GameUI.Instance != null) GameUI.Instance.UpdateOilUI(currentOil, maxOilBlocks);
        }

        private void SetupLanternLights()
        {
            var allLights = FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsSortMode.None);
            bool hasGlobal = false;
            foreach (var l in allLights)
            {
                if (l != null && l.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global)
                {
                    l.intensity = 0.7f; 
                    l.color = Color.white; 
                    hasGlobal = true;
                }
            }

            if (!hasGlobal)
            {
                GameObject glObj = new GameObject("Global Light 2D");
                var gl = glObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
                gl.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
                gl.intensity = 0.7f;
                gl.color = Color.white;
            }

            lanternAuraObj = new GameObject("PlayerLanternAura");
            lanternAuraObj.transform.SetParent(transform);
            lanternAuraObj.transform.localPosition = new Vector3(0.4f, -0.1f, 0f);

            var aura = lanternAuraObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            aura.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            aura.color = new Color(1f, 0.92f, 0.8f); 
            aura.intensity = lanternAuraIntensity;
            aura.pointLightOuterRadius = lanternAuraRadius;
            aura.pointLightInnerRadius = lanternAuraRadius * 0.15f;

            lanternConeObj = new GameObject("PlayerLanternCone");
            lanternConeObj.transform.SetParent(transform);
            lanternConeObj.transform.localPosition = new Vector3(0.4f, -0.1f, 0f);

            var cone = lanternConeObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            cone.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            cone.color = new Color(1f, 0.95f, 0.85f); 
            cone.intensity = lanternConeIntensity;
            cone.pointLightOuterRadius = lanternConeRadius;
            cone.pointLightInnerRadius = lanternConeRadius * 0.12f;
            cone.pointLightOuterAngle = lanternConeAngle; 
            cone.pointLightInnerAngle = lanternConeAngle * 0.18f; 

            // Apagar por defecto al iniciar (se enciende al agarrar la primera llave)
            bool startWithFlashlight = LevelManager.Instance != null && LevelManager.Instance.TotalKeysCollected > 0;
            lanternAuraObj.SetActive(startWithFlashlight);
            lanternConeObj.SetActive(startWithFlashlight);
        }

        public void SetFlashlightActive(bool active)
        {
            if (lanternAuraObj != null) lanternAuraObj.SetActive(active && !isHiding && currentOil > 0f);
            if (lanternConeObj != null) lanternConeObj.SetActive(active && !isHiding && currentOil > 0f);
        }
    }
}