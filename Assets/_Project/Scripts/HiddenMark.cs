using UnityEngine;

namespace CatacumbasWhitemore
{
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Collider2D))]
    public class HiddenMark : MonoBehaviour
    {
        [Header("Pista del Inspector")]
        [TextArea(3, 5)]
        [SerializeField] private string textoPista = "WHITEMORE NO DESAPARECIÓ";
        
        [Header("Ajustes Visuales")]
        [SerializeField] private float fadeSpeed = 3.5f;

        private SpriteRenderer spriteRenderer;
        private float targetAlpha = 0f;
        private float currentAlpha = 0f;
        private bool jugadorEnRango = false;
        private bool iluminada = false;

        private void Start()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            
            // Forzar que el sprite empiece totalmente transparente al iniciar
            Color color = spriteRenderer.color;
            color.a = 0f;
            spriteRenderer.color = color;

            // Asegurar que el colisionador de la marca sea Trigger
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Update()
        {
            // Validar si la iluminación está activa en la jerarquía y libre de obstáculos (paredes)
            bool revelada = false;
            if (iluminada)
            {
                // Buscar si la FlashlightRevealZone del jugador sigue activa en la escena
                FlashlightRevealZone revealZone = FindFirstObjectByType<FlashlightRevealZone>();
                if (revealZone != null && revealZone.gameObject.activeInHierarchy)
                {
                    revelada = CheckLineOfSight();
                }
                else
                {
                    // Si la linterna se apagó o ya no está activa, forzar estado apagado
                    iluminada = false;
                }
            }

            // Efecto de Fade In / Fade Out dinámico en el alpha del SpriteRenderer
            targetAlpha = revelada ? 1f : 0f;
            currentAlpha = Mathf.MoveTowards(currentAlpha, targetAlpha, fadeSpeed * Time.deltaTime);

            Color color = spriteRenderer.color;
            color.a = currentAlpha;
            spriteRenderer.color = color;

            // Si está visible, el jugador está en rango de interacción y presiona R, muestra el mensaje
            if (jugadorEnRango && currentAlpha > 0.8f && Input.GetKeyDown(KeyCode.R))
            {
                MostrarPista();
            }
        }

        private bool CheckLineOfSight()
        {
            PlayerController player = FindFirstObjectByType<PlayerController>();
            if (player == null) return false;

            Vector2 playerPos = player.transform.position;
            Vector2 markPos = transform.position;

            // Lanzar un Linecast de física 2D para ver si hay obstáculos sólidos (paredes) en medio
            RaycastHit2D[] hits = Physics2D.LinecastAll(playerPos, markPos);
            foreach (var hit in hits)
            {
                if (hit.collider != null && !hit.collider.isTrigger)
                {
                    // Si el colisionador no es el jugador y tampoco la propia marca, es una obstrucción
                    if (hit.collider.gameObject != player.gameObject && hit.collider.gameObject != this.gameObject)
                    {
                        return false; // Visual obstruida por una pared u obstáculo sólido
                    }
                }
            }
            return true; // Línea de visión libre
        }

        private void MostrarPista()
        {
            if (GameUI.Instance != null)
            {
                GameUI.Instance.ShowFeedbackMessage(textoPista, 4.5f);
            }
            else
            {
                Debug.Log($"[HiddenMark] Pista leída: {textoPista}");
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Si la zona de revelación de la linterna entra en el trigger de la marca
            if (other.GetComponent<FlashlightRevealZone>() != null)
            {
                iluminada = true;
            }
            
            // Si el cuerpo del jugador entra en el rango de cercanía de la marca
            if (other.CompareTag("Player"))
            {
                jugadorEnRango = true;
                ActualizarIndicadorInteraccion();
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            // Mantenimiento de detección por si acaso
            if (other.GetComponent<FlashlightRevealZone>() != null)
            {
                iluminada = true;
            }
            if (other.CompareTag("Player"))
            {
                jugadorEnRango = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            // Si la linterna sale de la marca
            if (other.GetComponent<FlashlightRevealZone>() != null)
            {
                iluminada = false;
                ActualizarIndicadorInteraccion();
            }

            // Si el jugador se aleja del rango de cercanía
            if (other.CompareTag("Player"))
            {
                jugadorEnRango = false;
                ActualizarIndicadorInteraccion();
            }
        }

        private void ActualizarIndicadorInteraccion()
        {
            if (GameUI.Instance != null)
            {
                // Solo muestra el indicador de la tecla R si el jugador está cerca y la marca está revelada (visible)
                if (jugadorEnRango && currentAlpha > 0.8f)
                {
                    GameUI.Instance.ShowIndicator(GameUI.InteractType.Llave, true);
                }
                else
                {
                    // Si se aleja, apaga la linterna, o queda obstruida, se limpia el indicador
                    GameUI.Instance.ShowIndicator(GameUI.InteractType.Ninguno, false);
                }
            }
        }
    }
}
