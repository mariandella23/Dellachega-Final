using UnityEngine;

namespace CatacumbasWhitemore
{
    [RequireComponent(typeof(Collider2D))]
    public class TreasureKey : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;

        private void Start()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            if (spriteRenderer.sprite == null)
            {
                Sprite keySprite = Resources.Load<Sprite>("llave de tesoro");
                if (keySprite == null)
                {
                    Texture2D texture = Resources.Load<Texture2D>("llave de tesoro");
                    if (texture != null)
                    {
                        keySprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                    }
                }

                if (keySprite != null)
                {
                    spriteRenderer.sprite = keySprite;
                }
                else
                {
                    Debug.LogWarning("No se encontró el sprite o textura 'llave de tesoro' en la carpeta Resources.");
                }
            }

            // Asegurar que el collider principal esté configurado como Trigger
            Collider2D col = GetComponent<Collider2D>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider2D>();
            }
            col.isTrigger = true;

            // Ajustar el tamaño del trigger para que sea fácil de tocar (mínimo 1.5 unidades)
            if (col is BoxCollider2D)
            {
                BoxCollider2D boxCol = (BoxCollider2D)col;
                Vector2 spriteSize = spriteRenderer.sprite != null ? spriteRenderer.sprite.bounds.size : Vector2.one;
                boxCol.size = new Vector2(Mathf.Max(spriteSize.x, 1.5f), Mathf.Max(spriteSize.y, 1.5f));
            }

            SetupGoldenHighlight();
        }

        private void SetupGoldenHighlight()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                sr.color = new Color(1.0f, 0.9f, 0.6f);
            }

            GameObject highlightLightObj = new GameObject("KeyHighlightLight");
            highlightLightObj.transform.SetParent(transform, false);
            highlightLightObj.transform.localPosition = Vector3.zero;

            var light = highlightLightObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            light.color = new Color(1.0f, 0.82f, 0.35f);
            light.intensity = 1.2f;
            light.pointLightOuterRadius = 1.8f;
            light.pointLightInnerRadius = 0.1f;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) player = other.GetComponentInParent<PlayerController>();

            if (player != null)
            {
                Debug.Log("[Tesoros] Jugador entró en el rango de la llave: " + gameObject.name);
                player.SetNearKey(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) player = other.GetComponentInParent<PlayerController>();

            if (player != null)
            {
                Debug.Log("[Tesoros] Jugador salió del rango de la llave: " + gameObject.name);
                player.RemoveNearKey(this);
            }
        }

        public void Collect()
        {
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.AddTreasureKey();
            }
            gameObject.SetActive(false);
        }
    }
}
