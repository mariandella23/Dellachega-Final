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
        private Vector2 lastMoveDir = Vector2.down; 
        private Vector3 positionBeforeHiding; 

        // Variables de interacción de tesoros
        private TreasureKey currentKeyInRange;
        private KeyItem currentKeyItemInRange;
        private TreasureChest currentChestInRange;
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

            if (transform.parent != null)
            {
                Debug.Log($"[PlayerController] Desvinculando al jugador de su padre '{transform.parent.name}' para evitar bucles.");
                transform.SetParent(null);
            }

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
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = 10; 
            }
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = false; 
            }
            UnstuckPlayer();
            RunRuntimeDiagnostics();
            SetupLanternLights();
            currentStamina = maxStamina; 

            if (FindFirstObjectByType<CreadorColisionesRuntime>() == null)
            {
                GameObject colManager = new GameObject("ColisionesManager_Auto");
                colManager.AddComponent<CreadorColisionesRuntime>();
                Debug.Log("[Colisiones] CreadorColisionesRuntime cargado automáticamente en escena.");
            }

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
            // --- NUEVA LÓGICA DE INTERFAZ UNIFICADA ---
            if (isUIActive)
            {
                // Si la carta está abierta, presionar 'R' la guarda y devuelve el control
                if (Input.GetKeyDown(KeyCode.R))
                {
                    if (GameUI.Instance != null)
                    {
                        GameUI.Instance.SaveEvidence();
                    }
                }
                // Retornamos para congelar el movimiento mientras leemos
                return;
            }
            // ------------------------------------------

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
                UpdateAnimation(); 
                return;
            }

            bool isNearAnythingInteractive = (currentHidingSpot != null) || (currentKeyInRange != null) || (currentChestInRange != null);
            if (isNearAnythingInteractive && GameUI.Instance != null)
            {
                GameUI.Instance.UpdateIndicatorPosition(transform.position);
            }

            movementInput.x = Input.GetAxisRaw("Horizontal");
            movementInput.y = Input.GetAxisRaw("Vertical");

            if (movementInput.sqrMagnitude > 0.001f)
            {
                lastMoveDir = movementInput;
            }

            if (lanternConeObj != null)
            {
                float targetAngle = (Mathf.Atan2(lastMoveDir.y, lastMoveDir.x) * Mathf.Rad2Deg) - 90f;
                float currentAngle = lanternConeObj.transform.eulerAngles.z;
                float smoothedAngle = Mathf.LerpAngle(currentAngle, targetAngle, 12f * Time.deltaTime);
                lanternConeObj.transform.rotation = Quaternion.Euler(0f, 0f, smoothedAngle);
            }

            if (movementInput.sqrMagnitude > 1f)
            {
                movementInput.Normalize();
            }

            bool wantToSprint = Input.GetKey(KeyCode.LeftShift);
            bool isMoving = movementInput.sqrMagnitude > 0.001f;

            if (wantToSprint && !isExhausted && isMoving)
            {
                isSprinting = true;
            }
            else
            {
                isSprinting = false;
            }

            HandleStamina();

            if (movementInput.x < -0.001f)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = true; 
            }
            else if (movementInput.x > 0.001f)
            {
                if (spriteRenderer != null) spriteRenderer.flipX = false; 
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

        private void Hide()
        {
            isHiding = true;
            movementInput = Vector2.zero;
            isSprinting = false;
            
           if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
            }

            positionBeforeHiding = transform.position;

            if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
                rb.position = currentHidingSpot.transform.position;
            }
            transform.position = currentHidingSpot.transform.position;

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = false;
            }

            if (lanternAuraObj != null)
            {
                lanternAuraObj.SetActive(false);
            }
            if (lanternConeObj != null)
            {
                lanternConeObj.SetActive(false);
            }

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

            if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
                rb.position = positionBeforeHiding;
            }
            transform.position = positionBeforeHiding;

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }
            
            if (lanternAuraObj != null)
            {
                lanternAuraObj.SetActive(true);
            }
            if (lanternConeObj != null)
            {
                lanternConeObj.SetActive(true);
            }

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
                currentStamina -= staminaDrainRate * Time.deltaTime;
                staminaRegenTimer = 0f; 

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

            if (GameUI.Instance != null)
            {
                GameUI.Instance.UpdateStaminaUI(currentStamina / maxStamina, isExhausted);
            }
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
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.PlayerHit();
                }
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
            lanternAuraObj.transform.localPosition = new Vector3(0f, 0f, 0f);

            var aura = lanternAuraObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            aura.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            aura.color = new Color(1f, 0.92f, 0.8f); 
            aura.intensity = lanternAuraIntensity;
            aura.pointLightOuterRadius = lanternAuraRadius;
            aura.pointLightInnerRadius = lanternAuraRadius * 0.15f;

            lanternConeObj = new GameObject("PlayerLanternCone");
            lanternConeObj.transform.SetParent(transform);
            lanternConeObj.transform.localPosition = new Vector3(0f, 0f, 0f);

            var cone = lanternConeObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            cone.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            cone.color = new Color(1f, 0.95f, 0.85f); 
            cone.intensity = lanternConeIntensity;
            cone.pointLightOuterRadius = lanternConeRadius;
            cone.pointLightInnerRadius = lanternConeRadius * 0.12f;
            cone.pointLightOuterAngle = lanternConeAngle; 
            cone.pointLightInnerAngle = lanternConeAngle * 0.18f; 
        }
    }
}