using UnityEngine;

namespace CatacumbasWhitemore
{
    [RequireComponent(typeof(Collider2D))]
    public class HidingSpot : MonoBehaviour
    {
        [Header("Ajustes de Escondite")]
        [Tooltip("Nombre descriptivo del escondite (ej. Ataúd, Caja, Columna).")]
        public string spotName = "Escondite";

        [Header("Ajustes de Sprites (Cambio al esconderse)")]
        [Tooltip("Sprite opcional que se muestra cuando el jugador está escondido aquí (ej. caja cerrada).")]
        [SerializeField] private Sprite closedSprite;

        private SpriteRenderer spriteRenderer;
        private Sprite defaultSprite;
        private Animator animator;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                defaultSprite = spriteRenderer.sprite;
            }
            animator = GetComponent<Animator>();

            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                // 1. Guardar las dimensiones originales antes de modificar el collider principal
                Vector2 originalSize = Vector2.one;
                Vector2 originalOffset = col.offset;
                bool isBox = col is BoxCollider2D;
                bool isCircle = col is CircleCollider2D;

                if (isBox)
                {
                    originalSize = ((BoxCollider2D)col).size;
                }
                else if (isCircle)
                {
                    originalSize = new Vector2(((CircleCollider2D)col).radius * 2f, 0f);
                }
                else
                {
                    originalSize = col.bounds.size;
                }

                // 2. Hacer que el collider principal sea TRIGGER para detectar la cercanía del jugador
                col.isTrigger = true;

                // 3. Crear automáticamente un objeto hijo con un collider SÓLIDO para bloquear el paso (física)
                GameObject solidChild = new GameObject("SolidCollider");
                solidChild.transform.SetParent(transform, false);
                solidChild.layer = gameObject.layer; // Conservar la misma capa para físicas y cámara

                if (isBox)
                {
                    BoxCollider2D childBox = solidChild.AddComponent<BoxCollider2D>();
                    childBox.isTrigger = false;
                    childBox.size = originalSize;
                    childBox.offset = originalOffset;
                }
                else if (isCircle)
                {
                    CircleCollider2D childCircle = solidChild.AddComponent<CircleCollider2D>();
                    childCircle.isTrigger = false;
                    childCircle.radius = originalSize.x / 2f;
                    childCircle.offset = originalOffset;
                }
                else
                {
                    BoxCollider2D childBox = solidChild.AddComponent<BoxCollider2D>();
                    childBox.isTrigger = false;
                    childBox.size = originalSize;
                    childBox.offset = originalOffset;
                }

                // 4. Agrandar ligeramente el área del trigger principal para que el jugador pueda interactuar
                // sin tener que incrustarse físicamente en el objeto sólido
                if (isBox)
                {
                    BoxCollider2D parentBox = (BoxCollider2D)col;
                    parentBox.size = new Vector2(parentBox.size.x + 0.6f, parentBox.size.y + 0.6f);
                }
                else if (isCircle)
                {
                    CircleCollider2D parentCircle = (CircleCollider2D)col;
                    parentCircle.radius = parentCircle.radius + 0.3f;
                }
            }
        }

        private void Start()
        {
            SetupGoldenHighlight();
        }

        private void SetupGoldenHighlight()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = new Color(1.0f, 0.9f, 0.6f);
            }

            GameObject highlightLightObj = new GameObject("HidingSpotHighlightLight");
            highlightLightObj.transform.SetParent(transform, false);
            highlightLightObj.transform.localPosition = Vector3.zero;

            var light = highlightLightObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            light.color = new Color(1.0f, 0.82f, 0.35f);
            light.intensity = 1.0f;
            light.pointLightOuterRadius = 2.2f;
            light.pointLightInnerRadius = 0.2f;
        }

        [Header("Ajustes de Posición Personalizada")]
        [Tooltip("Si se activa, el jugador se posicionará en esta coordenada exacta al esconderse.")]
        [SerializeField] private bool useCustomPosition = false;
        [SerializeField] private Vector2 customPosition;

        public Vector3 GetHidingPosition()
        {
            if (useCustomPosition)
            {
                return new Vector3(customPosition.x, customPosition.y, transform.position.z);
            }
            return transform.position;
        }

        public void SetHidingState(bool isPlayerHiding)
        {
            if (animator != null)
            {
                animator.enabled = !isPlayerHiding;
            }

            if (spriteRenderer != null && closedSprite != null)
            {
                spriteRenderer.sprite = isPlayerHiding ? closedSprite : defaultSprite;
            }
        }
    }
}
