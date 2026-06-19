using UnityEngine;

namespace CatacumbasWhitemore
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Ajustes de Movimiento")]
        [Tooltip("Velocidad base al caminar.")]
        public float walkSpeed = 4f;

        [Tooltip("Multiplicador aplicado a la velocidad base cuando se corre.")]
        [SerializeField] private float sprintMultiplier = 1.6f;
        
        [Header("Ajustes de Stamina")]
        [Tooltip("Stamina máxima del jugador.")]
        public float maxStamina = 100f;
        [Tooltip("Velocidad a la que se consume la stamina al correr.")]
        public float staminaDrainRate = 25f;
        [Tooltip("Velocidad a la que se recupera la stamina al caminar/estar quieto.")]
        public float staminaRegenRate = 15f;
        [Tooltip("Tiempo de espera antes de empezar a regenerar stamina tras correr.")]
        public float staminaRegenDelay = 1f;

        private float currentStamina;
        private float staminaRegenTimer;
        private bool isExhausted = false;

        public float SprintMultiplier => sprintMultiplier;
        public float RunSpeed => walkSpeed * sprintMultiplier;

        [Header("Ajustes de Linterna (Luz)")]
        [Tooltip("Radio exterior del aura de luz alrededor del jugador (vida).")]
        [SerializeField] private float lanternAuraRadius = 2.0f;
        [Tooltip("Intensidad del aura de luz.")]
        [SerializeField] private float lanternAuraIntensity = 0.45f;
        [Tooltip("Radio exterior del cono de luz de la linterna.")]
        [SerializeField] private float lanternConeRadius = 5.0f;
        [Tooltip("Intensidad del cono de luz.")]
        [SerializeField] private float lanternConeIntensity = 1.6f;
        [Tooltip("Ángulo de apertura del cono de luz de la linterna.")]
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

        private GameObject lanternAuraObj;
        private GameObject lanternConeObj;
        private Vector2 lastMoveDir = Vector2.down; // Dirección inicial por defecto hacia abajo
        private Vector3 positionBeforeHiding; // Almacenar la posición segura antes de entrar al escondite

        // Variables de cansancio (stamina)
        private float currentStamina = 1.0f;
        private float maxStamina = 1.0f;
        private bool isExhausted = false;

        // Variables de interacción de tesoros
        private TreasureKey currentKeyInRange;
        private KeyItem currentKeyItemInRange;
        private TreasureChest currentChestInRange;
        private bool isUIActive = false;
        private bool isNearExitGate = false;

        private void Awake()
        {
            // Evitar duplicados: si ya existe otro PlayerController en este GameObject, destruir este y salir
            PlayerController[] controllers = GetComponents<PlayerController>();
            if (controllers.Length > 1 && controllers[0] != this)
            {
                Destroy(this);
                return;
            }

            // Auto-etiquetar al jugador para evitar fallas en la detección de colisiones de los enemigos
            gameObject.tag = "Player";

            // Desvincular al jugador de cualquier padre al iniciar (evita bucles de físicas con la cámara)
            if (transform.parent != null)
            {
                Debug.Log($"[PlayerController] Desvinculando al jugador de su padre '{transform.parent.name}' para evitar bucles.");
                transform.SetParent(null);
            }

            rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.bodyType = RigidbodyType2D.Dynamic; // Forzar cuerpo dinámico para que las colisiones físicas sean activas y sólidas
                rb.gravityScale = 0f; // Desactivar gravedad para movimiento top-down
                rb.constraints = RigidbodyConstraints2D.FreezeRotation; // Evitar que el personaje gire físicamente
                rb.interpolation = RigidbodyInterpolation2D.Interpolate; // Suavizar movimiento físico y evitar vibración/parpadeo de cámara
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; // Evitar que el personaje atraviese paredes al correr rápido
            }
        }

        private void Start()
        {
            anim = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = 10; // Asegurar que el jugador se dibuje por encima de muros y suelos para evitar parpadeos de capa
            }
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = false; // Asegurar que el colisionador sea físico y sólido (no trigger) al iniciar el juego
            }
            UnstuckPlayer();
            RunRuntimeDiagnostics();
            SetupLanternLights();
            currentStamina = maxStamina; // Inicializar stamina

            // Cargar el creador de colisiones de forma automática si no existe en la escena
            if (FindFirstObjectByType<CreadorColisionesRuntime>() == null)
            {
                GameObject colManager = new GameObject("ColisionesManager_Auto");
                colManager.AddComponent<CreadorColisionesRuntime>();
                Debug.Log("[Colisiones] CreadorColisionesRuntime cargado automáticamente en escena.");
            }

            // Cargar el inicializador de tesoros automáticamente si no existe en la escena
            if (FindFirstObjectByType<TreasureInitializer>() == null)
            {
                GameObject treasureInit = new GameObject("TreasureInitializer_Auto");
                treasureInit.AddComponent<TreasureInitializer>();
                Debug.Log("[Tesoros] TreasureInitializer cargado en escena.");
            }
        }

        private void RunRuntimeDiagnostics()
        {
            Debug.Log("=== INICIANDO DIAGNÓSTICO DE COMPONENTES EN TIEMPO DE EJECUCIÓN ===");
            Debug.Log($"[Jugador] GameObject: '{gameObject.name}', Tag: '{gameObject.tag}', Padre: '{(transform.parent != null ? transform.parent.name : "Ninguno")}', Posición: {transform.position}");
            foreach (var comp in GetComponents<Component>())
            {
                if (comp != null)
                {
                    Debug.Log($" - Componente en Jugador: {comp.GetType().Name}");
                }
            }

            Camera cam = Camera.main;
            if (cam != null)
            {
                Debug.Log($"[Cámara] GameObject: '{cam.gameObject.name}', Tag: '{cam.gameObject.tag}', Padre: '{(cam.transform.parent != null ? cam.transform.parent.name : "Ninguno")}', Posición: {cam.transform.position}");
                foreach (var comp in cam.GetComponents<Component>())
                {
                    if (comp != null)
                    {
                        Debug.Log($" - Componente en Cámara: {comp.GetType().Name}");
                    }
                }
            }
            else
            {
                Debug.LogError("[Cámara] ¡No se encontró ninguna Cámara Principal en la escena!");
            }

            GameObject enemy = GameObject.Find("Enemy");
            if (enemy != null)
            {
                Debug.Log($"[Enemigo] GameObject: '{enemy.name}', Tag: '{enemy.tag}', Padre: '{(enemy.transform.parent != null ? enemy.transform.parent.name : "Ninguno")}', Posición: {enemy.transform.position}");
                foreach (var comp in enemy.GetComponents<Component>())
                {
                    if (comp != null)
                    {
                        Debug.Log($" - Componente en Enemigo: {comp.GetType().Name}");
                    }
                }
            }
            else
            {
                Debug.LogWarning("[Enemigo] No se encontró el GameObject 'Enemy' en la escena.");
            }

            // 4. Analizar colisiones del Jugador en su posición de inicio
            Collider2D pCol = GetComponent<Collider2D>();
            if (pCol != null)
            {
                Collider2D[] overlaps = Physics2D.OverlapBoxAll(transform.position, pCol.bounds.size, 0f);
                Debug.Log($"[Físicas] Colisionadores solapados con el Jugador ({overlaps.Length}) al iniciar:");
                foreach (var ov in overlaps)
                {
                    if (ov.gameObject != gameObject)
                    {
                        Debug.Log($" - Solapado con: '{ov.gameObject.name}' (Tag: {ov.gameObject.tag}, Trigger: {ov.isTrigger}, Layer: {LayerMask.LayerToName(ov.gameObject.layer)})");
                    }
                }
            }
            else
            {
                Debug.LogError("[Físicas] ¡El jugador no tiene ningún Collider2D!");
            }
            Debug.Log("=================================================================");
        }

        private void Update()
        {
            if (isUIActive)
            {
                // ... [código de UI activo] ...
            }

            // Detectar interacción con la tecla R (Llaves y Cofres)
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
                            currentChestInRange.Open();
                            currentChestInRange = null;
                            if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
                        }
                        else
                        {
                            if (GameUI.Instance != null)
                            {
                                GameUI.Instance.ShowIndicator(GameUI.InteractType.FaltaLlave, true);
                            }
                        }
                    }
                }
            }

            // Detectar interacción con la tecla E (Escondites y Salida)
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (isHiding)
                {
                    Unhide();
                }
                else if (isNearExitGate)
                {
                    if (LevelManager.Instance != null)
                    {
                        LevelManager.Instance.TryExit();
                    }
                }
                else if (currentHidingSpot != null)
                {
                    Hide();
                }
            }

            if (isHiding)
            {
                movementInput = Vector2.zero;
                isSprinting = false;
                UpdateAnimation(); // Mantener animación Idle
                return;
            }

            bool isNearAnythingInteractive = (currentHidingSpot != null) || (currentKeyInRange != null) || (currentChestInRange != null);
            if (isNearAnythingInteractive && GameUI.Instance != null)
            {
                GameUI.Instance.UpdateIndicatorPosition(transform.position);
            }

            // 1. Capturar entrada de movimiento (WASD / Flechas)
            movementInput.x = Input.GetAxisRaw("Horizontal");
            movementInput.y = Input.GetAxisRaw("Vertical");

            // Guardar última dirección de movimiento si hay entrada
            if (movementInput.sqrMagnitude > 0.001f)
            {
                lastMoveDir = movementInput;
            }

            // Rotar de forma suave el cono de la linterna hacia la dirección de movimiento
            if (lanternConeObj != null)
            {
                // En URP 2D, el centro del cono de la luz apunta por defecto hacia arriba (+Y).
                // Restamos 90 grados para alinear la rotación matemática de movimiento con la linterna.
                float targetAngle = (Mathf.Atan2(lastMoveDir.y, lastMoveDir.x) * Mathf.Rad2Deg) - 90f;
                float currentAngle = lanternConeObj.transform.eulerAngles.z;
                float smoothedAngle = Mathf.LerpAngle(currentAngle, targetAngle, 12f * Time.deltaTime);
                lanternConeObj.transform.rotation = Quaternion.Euler(0f, 0f, smoothedAngle);
            }

            // Normalizar el vector de entrada para evitar que el movimiento diagonal sea más rápido
            if (movementInput.sqrMagnitude > 1f)
            {
                movementInput.Normalize();
            }

            // Detectar intención de correr y si el jugador realmente se está moviendo
            bool wantToSprint = Input.GetKey(KeyCode.LeftShift);
            bool isMoving = movementInput.sqrMagnitude > 0.001f;

            // Solo puede correr si no está exhausto, quiere correr y se está moviendo
            if (wantToSprint && !isExhausted && isMoving)
            {
                isSprinting = true;
            }
            else
            {
                isSprinting = false;
            }

            // Procesar la lógica de consumo/regeneración de Stamina
            HandleStamina();

            // 3. Voltear sprite (FlipX) según la dirección del movimiento horizontal
            if (movementInput.x < -0.001f)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = true; // Mirar a la izquierda
            }
            else if (movementInput.x > 0.001f)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = false; // Mirar a la derecha
            }

            // 2. Controlar la animación en base a la entrada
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

        private void Hide()
        {
            isHiding = true;
            movementInput = Vector2.zero;
            isSprinting = false;
            
           if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
            }

            // Guardar la posición segura antes de esconderse para no quedar atascado dentro del objeto sólido al salir
            positionBeforeHiding = transform.position;

            if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
                rb.position = currentHidingSpot.transform.position;
            }
            transform.position = currentHidingSpot.transform.position;

            // Hacer que el personaje desaparezca físicamente de la escena
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }

            // Apagar las luces de la linterna y del aura mientras está escondido
            if (lanternAuraObj != null)
            {
                lanternAuraObj.SetActive(false);
            }
            if (lanternConeObj != null)
            {
                lanternConeObj.SetActive(false);
            }

            // Hacer el collider trigger para pasar a través y evitar colisiones físicas
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }

            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowFeedbackMessage($"Escondido en {currentHidingSpot.spotName}. Presiona E para salir.");
            }
        }

        private void Unhide()
        {
            isHiding = false;

            // Regresar al jugador a la posición segura que tenía antes de esconderse (fuera del colisionador sólido)
            if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
                rb.position = positionBeforeHiding;
            }
            transform.position = positionBeforeHiding;

            // Hacer que el personaje aparezca de nuevo en la escena
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }
            

            // Encender de nuevo la linterna y el aura del jugador
            if (lanternAuraObj != null)
            {
                lanternAuraObj.SetActive(true);
            }
            if (lanternConeObj != null)
            {
                lanternConeObj.SetActive(true);
            }

            // Restaurar colisión física
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = false;
            }

            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowIndicator(GameUI.InteractType.Escondite, true);
            }
        }

        private void MovePlayer()
        {
            float currentSpeed = walkSpeed;

            if (isSprinting)
            {
                currentSpeed *= sprintMultiplier;
            }

            // Mover el Rigidbody2D de forma suave y física
            Vector2 targetPosition = rb.position + movementInput * (currentSpeed * Time.fixedDeltaTime);
            rb.MovePosition(targetPosition);
        }

        private void UpdateAnimation()
        {
            if (anim == null) return;

            bool isMoving = movementInput.sqrMagnitude > 0.001f;

            if (isMoving)
            {
                if (isSprinting)
                {
                    ChangeAnimationState("Player_Run");
                }
                else
                {
                    ChangeAnimationState("Player_Walk");
                }
            }
            else
            {
                ChangeAnimationState("Player_Idle");
            }
        }

        private void HandleStamina()
        {
            if (isSprinting)
            {
                // Consumir stamina
                currentStamina -= staminaDrainRate * Time.deltaTime;
                staminaRegenTimer = 0f; // Reiniciar el contador de retraso para regenerar

                // Si la stamina se vacía, el jugador queda exhausto
                if (currentStamina <= 0f)
                {
                    currentStamina = 0f;
                    isExhausted = true;
                    isSprinting = false;
                    
                    if (GameUI.Instance != null)
                    {
                        GameUI.Instance.ShowFeedbackMessage("¡Exhausto! Debes descansar.", 2f);
                    }
                }
            }
            else
            {
                // Esperar un momento antes de regenerar
                staminaRegenTimer += Time.deltaTime;
                if (staminaRegenTimer >= staminaRegenDelay)
                {
                    currentStamina += staminaRegenRate * Time.deltaTime;
                    
                    // Si la stamina se recupera lo suficiente (o al máximo), quitar el estado de exhausto
                    if (currentStamina >= maxStamina)
                    {
                        currentStamina = maxStamina;
                        isExhausted = false;
                    }
                }
            }

            // Enviar el porcentaje actual y el estado de exhausto a la UI
            if (GameUI.Instance != null)
            {
                GameUI.Instance.UpdateStaminaUI(currentStamina / maxStamina, isExhausted);
            }
        } // <-- Fin del método HandleStamina()

        private void ChangeAnimationState(string newState)
        {
            // Evitar reiniciar la animación en cada frame si ya se está reproduciendo
            if (currentAnimState == newState) return;

            anim.Play(newState);
            currentAnimState = newState;
        }

        // DETECCION DE COLISIONES Y TRIGGERS
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (isHiding) return;

            // Colisionar con el enemigo
            if (other.CompareTag("Enemy"))
            {
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.PlayerHit();
                }
            }
            // Llegar a la puerta de salida (Ossuary Gate)
            else if (other.CompareTag("ExitGate"))
            {
                isNearExitGate = true;
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage("Puerta de Salida. Presiona E para escapar.");
                    GameUI.Instance.ShowIndicator(GameUI.InteractType.Escondite, true);
                }
            }

            // Detectar escondites
            HidingSpot spot = other.GetComponent<HidingSpot>();
            if (spot != null)
            {
                currentHidingSpot = spot;
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowIndicator(GameUI.InteractType.Escondite, true);
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            HidingSpot spot = other.GetComponent<HidingSpot>();
            if (spot != null && currentHidingSpot == spot)
            {
                currentHidingSpot = null;
                
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
                }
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

            // Colisionar físicamente con el enemigo (por si no es Trigger)
            if (other.gameObject.CompareTag("Enemy"))
            {
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.PlayerHit();
                }
            }
        }

        private void UnstuckPlayer()
        {
            Collider2D pCol = GetComponent<Collider2D>();
            if (pCol == null) return;

            // Comprobar si está solapado con algún colisionador sólido (no trigger)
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
                Debug.LogWarning("[PlayerController] ¡Jugador atascado en colisionador sólido al iniciar! Buscando una posición libre...");
                // Buscar en espiral alrededor de la posición actual
                Vector2 originalPos = transform.position;
                float step = 0.5f;
                for (int r = 1; r <= 15; r++)
                {
                    for (int angle = 0; angle < 360; angle += 45)
                    {
                        float rad = angle * Mathf.Deg2Rad;
                        Vector2 candidatePos = originalPos + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * (r * step);
                        
                        // Comprobar si la posición candidata está libre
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
                            Debug.Log($"[PlayerController] Posición libre encontrada en {candidatePos}. Teletransportando para evitar eyección física...");
                            transform.position = candidatePos;
                            if (rb != null)
                            {
                                rb.position = candidatePos;
                            }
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
            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowFeedbackMessage("");
            }
            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowIndicator(GameUI.InteractType.Llave, true);
            }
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
            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowFeedbackMessage("");
                GameUI.Instance.ShowIndicator(GameUI.InteractType.Llave, true);
            }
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
            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowFeedbackMessage("");
            }
            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowIndicator(GameUI.InteractType.Llave, true);
            }
        }

        public void RemoveNearChest(TreasureChest chest)
        {
            if (currentChestInRange == chest)
            {
                currentChestInRange = null;
                if (GameUI.Instance != null) GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
            }
        }
        private void SetupLanternLights()
        {
            // 1. Buscar y oscurecer la luz global en la escena
            var allLights = FindObjectsByType<UnityEngine.Rendering.Universal.Light2D>(FindObjectsSortMode.None);
            bool hasGlobal = false;
            foreach (var l in allLights)
            {
                if (l != null && l.lightType == UnityEngine.Rendering.Universal.Light2D.LightType.Global)
                {
                    l.intensity = 0.7f; // Brillo inicial alto
                    l.color = Color.white; // Luz blanca
                    hasGlobal = true;
                }
            }

            // Si no existiera una luz global por defecto, la creamos
            if (!hasGlobal)
            {
                GameObject glObj = new GameObject("Global Light 2D");
                var gl = glObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
                gl.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Global;
                gl.intensity = 0.7f;
                gl.color = Color.white;
            }

            // 2. Crear luz de Aura (360 grados) alrededor de Edmund
            lanternAuraObj = new GameObject("PlayerLanternAura");
            lanternAuraObj.transform.SetParent(transform);
            lanternAuraObj.transform.localPosition = new Vector3(0f, 0f, 0f);

            var aura = lanternAuraObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            aura.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            aura.color = new Color(1f, 0.92f, 0.8f); // Luz cálida y suave
            aura.intensity = lanternAuraIntensity;
            aura.pointLightOuterRadius = lanternAuraRadius;
            aura.pointLightInnerRadius = lanternAuraRadius * 0.15f;

            // 3. Crear el Cono de la Linterna (Spotlight direccional)
            lanternConeObj = new GameObject("PlayerLanternCone");
            lanternConeObj.transform.SetParent(transform);
            lanternConeObj.transform.localPosition = new Vector3(0f, 0f, 0f);

            var cone = lanternConeObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            cone.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            cone.color = new Color(1f, 0.95f, 0.85f); // Luz cálida intensa de linterna
            cone.intensity = lanternConeIntensity;
            cone.pointLightOuterRadius = lanternConeRadius;
            cone.pointLightInnerRadius = lanternConeRadius * 0.12f;
            cone.pointLightOuterAngle = lanternConeAngle; // Ángulo del cono de luz
            cone.pointLightInnerAngle = lanternConeAngle * 0.18f; // Suavizado de bordes
        }
    }
}
