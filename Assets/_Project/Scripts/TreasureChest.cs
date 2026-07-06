using UnityEngine;

namespace CatacumbasWhitemore
{
    public class TreasureChest : MonoBehaviour
    {
        [Header("Configuración del Cofre")]
        [Tooltip("Índice de la carta que contiene este cofre (1, 2 o 3).")]
        public int cardIndex = 1;
        
        public enum ChestType { Normal, PoisonTrap, Empty }
        
        [Tooltip("Tipo de cofre. Normal (da carta), PoisonTrap (veneno, quita vida), Empty (nada).")]
        public ChestType chestType = ChestType.Normal;

        private SpriteRenderer spriteRenderer;
        private bool isOpened = false;

        public bool IsOpened => isOpened;

        private void Start()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            if (spriteRenderer.sprite == null)
            {
                Sprite chestSprite = Resources.Load<Sprite>("cofre");
                if (chestSprite == null)
                {
                    Texture2D texture = Resources.Load<Texture2D>("cofre");
                    if (texture != null)
                    {
                        chestSprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                    }
                }

                if (chestSprite != null)
                {
                    spriteRenderer.sprite = chestSprite;
                }
                else
                {
                    Debug.LogWarning("No se encontró el sprite o textura 'cofre' en la carpeta Resources.");
                }
            }

            // Configurar el collider físico principal (sólido)
            Collider2D mainCol = GetComponent<Collider2D>();
            if (mainCol == null)
            {
                mainCol = gameObject.AddComponent<BoxCollider2D>();
            }
            mainCol.isTrigger = false;

            // Ajustar el tamaño del collider principal al tamaño del sprite si tiene
            if (mainCol is BoxCollider2D && spriteRenderer.sprite != null)
            {
                ((BoxCollider2D)mainCol).size = spriteRenderer.sprite.bounds.size;
            }

            // Crear el trigger de interacción dinámicamente como un hijo
            GameObject triggerObj = new GameObject("InteractionTrigger");
            triggerObj.transform.SetParent(transform, false);
            
            BoxCollider2D triggerCol = triggerObj.AddComponent<BoxCollider2D>();
            triggerCol.isTrigger = true;
            
            // Hacer el área de interacción un poco más grande que el collider principal (mínimo 2.0 unidades)
            if (mainCol is BoxCollider2D)
            {
                BoxCollider2D mainBox = (BoxCollider2D)mainCol;
                float w = Mathf.Max(mainBox.size.x + 1.2f, 2.0f);
                float h = Mathf.Max(mainBox.size.y + 1.2f, 2.0f);
                triggerCol.size = new Vector2(w, h);
                triggerCol.offset = mainBox.offset;
            }
            else
            {
                triggerCol.size = new Vector2(2f, 2f);
            }

            // Añadir el script puente para redireccionar colisiones
            var bridge = triggerObj.AddComponent<TreasureChestTriggerBridge>();
            bridge.parentChest = this;

            SetupGoldenHighlight();
        }

        public void OnPlayerEnter(PlayerController player)
        {
            if (isOpened) return;
            Debug.Log("[Tesoros] Jugador entró en el rango del cofre: " + gameObject.name);
            player.SetNearChest(this);
        }

        public void OnPlayerExit(PlayerController player)
        {
            Debug.Log("[Tesoros] Jugador salió del rango del cofre: " + gameObject.name);
            player.RemoveNearChest(this);
        }

        public void Open(PlayerController player)
        {
            if (isOpened) return;

            isOpened = true;

            // Apagar brillo de highlight al abrirse
            if (highlightLightObj != null)
            {
                highlightLightObj.SetActive(false);
            }
            
            if (chestType == ChestType.PoisonTrap)
            {
                Debug.Log("¡Cofre trampa (Veneno) abierto!");
                if (LevelManager.Instance != null) LevelManager.Instance.PlayerHit();

                // Efecto visual de veneno
                if (spriteRenderer != null) spriteRenderer.color = new Color(0.2f, 0.8f, 0.2f, 1f);
                if (highlightLightObj != null)
                {
                    highlightLightObj.SetActive(true);
                    var l = highlightLightObj.GetComponent<UnityEngine.Rendering.Universal.Light2D>();
                    if (l != null) { l.color = Color.green; l.intensity = 2f; }
                }
                return; // Evita el oscurecimiento por defecto abajo
            }
            else if (chestType == ChestType.Empty)
            {
                Debug.Log("Cofre vacío.");
            }
            else
            {
                // Mostrar la carta correspondiente en el UI
                if (GameUI.Instance != null)
                {
                    GameUI.Instance.ShowCard(cardIndex);
                }
            }

            // Cambiar la apariencia del cofre para indicar que ya se abrió (oscurecerlo)
            if (spriteRenderer != null)
            {
                spriteRenderer.color = new Color(0.5f, 0.5f, 0.5f, 0.8f);
            }
        }

        private GameObject highlightLightObj;

        private void SetupGoldenHighlight()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = new Color(1.0f, 0.9f, 0.6f);
            }

            highlightLightObj = new GameObject("ChestHighlightLight");
            highlightLightObj.transform.SetParent(transform, false);
            highlightLightObj.transform.localPosition = Vector3.zero;

            var light = highlightLightObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            light.color = new Color(1.0f, 0.82f, 0.35f);
            light.intensity = 1.2f;
            light.pointLightOuterRadius = 2.5f;
            light.pointLightInnerRadius = 0.3f;
        }
    }

    // Script puente para detectar colisiones en el hijo y enviarlas al padre
    public class TreasureChestTriggerBridge : MonoBehaviour
    {
        public TreasureChest parentChest;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (parentChest == null) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) player = other.GetComponentInParent<PlayerController>();

            if (player != null)
            {
                parentChest.OnPlayerEnter(player);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (parentChest == null) return;

            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) player = other.GetComponentInParent<PlayerController>();

            if (player != null)
            {
                parentChest.OnPlayerExit(player);
            }
        }
    }
}
