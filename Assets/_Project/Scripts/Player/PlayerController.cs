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

        private Rigidbody2D rb;
        private Animator anim;
        private SpriteRenderer spriteRenderer;
        
        private Vector2 movementInput;
        private bool isSprinting;
        private string currentAnimState;

        private bool isHiding = false;
        private HidingSpot currentHidingSpot;

        public bool IsHiding => isHiding;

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
                rb.gravityScale = 0f; // Desactivar gravedad para movimiento top-down
                rb.constraints = RigidbodyConstraints2D.FreezeRotation; // Evitar que el personaje gire físicamente
            }
        }

        private void Start()
        {
            anim = GetComponent<Animator>();
            spriteRenderer = GetComponent<SpriteRenderer>();
            UnstuckPlayer();
            RunRuntimeDiagnostics();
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
            // Detectar interacción con escondites
            if (Input.GetKeyDown(KeyCode.E))
            {
                if (isHiding)
                {
                    Unhide();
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

            // 1. Capturar entrada de movimiento (WASD / Flechas)
            movementInput.x = Input.GetAxisRaw("Horizontal");
            movementInput.y = Input.GetAxisRaw("Vertical");

            // Normalizar el vector de entrada para evitar que el movimiento diagonal sea más rápido
            if (movementInput.sqrMagnitude > 1f)
            {
                movementInput.Normalize();
            }

            // Detectar si se está presionando Shift izquierdo para correr
            isSprinting = Input.GetKey(KeyCode.LeftShift);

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
            if (isHiding)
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
            
            if (rb != null)
            {
                #pragma warning disable 0618
                rb.velocity = Vector2.zero;
                #pragma warning restore 0618
                rb.position = currentHidingSpot.transform.position;
            }
            transform.position = currentHidingSpot.transform.position;

            // Opacidad reducida
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 0.25f;
                spriteRenderer.color = c;
            }

            // Hacer el collider trigger para pasar a través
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

            // Restaurar opacidad
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1.0f;
                spriteRenderer.color = c;
            }

            // Restaurar colisión física
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = false;
            }

            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowFeedbackMessage("Saliste del escondite.");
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
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.TryExit();
                }
            }

            // Detectar escondites
            HidingSpot spot = other.GetComponent<HidingSpot>();
            if (spot != null)
            {
                currentHidingSpot = spot;
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowFeedbackMessage($"Presiona E para esconderte en {spot.spotName}.");
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            HidingSpot spot = other.GetComponent<HidingSpot>();
            if (spot != null && currentHidingSpot == spot)
            {
                currentHidingSpot = null;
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
    }
}
