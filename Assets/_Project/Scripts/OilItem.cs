using UnityEngine;

namespace CatacumbasWhitemore
{
    public class OilItem : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private GameObject highlightLightObj;

        private void Start()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();
            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            // Cargar el sprite de aceite si no está asignado
            if (spriteRenderer.sprite == null)
            {
                spriteRenderer.sprite = Resources.Load<Sprite>("aceite");
            }

            // Destruir cualquier colisionador previo para evitar conflictos de tipo o áreas diminutas
            Collider2D[] oldColliders = GetComponents<Collider2D>();
            foreach (var oldCol in oldColliders)
            {
                DestroyImmediate(oldCol);
            }

            // Añadir un BoxCollider2D limpio
            BoxCollider2D boxCol = gameObject.AddComponent<BoxCollider2D>();
            boxCol.isTrigger = true;

            // Ajustar el tamaño del trigger para que sea fácil de recolectar en el mundo
            Vector2 spriteSize = spriteRenderer.sprite != null ? spriteRenderer.sprite.bounds.size : Vector2.one;
            float scaleX = transform.lossyScale.x != 0 ? Mathf.Abs(transform.lossyScale.x) : 1f;
            float scaleY = transform.lossyScale.y != 0 ? Mathf.Abs(transform.lossyScale.y) : 1f;

            // Asegurar que mida al menos 1.8 unidades en espacio de mundo
            boxCol.size = new Vector2(Mathf.Max(spriteSize.x, 1.8f / scaleX), Mathf.Max(spriteSize.y, 1.8f / scaleY));

            SetupGoldenHighlight();
        }

        private void SetupGoldenHighlight()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                // Tono amarillento/dorado para mantener la coherencia visual con llaves y cofres
                sr.color = new Color(1.0f, 0.9f, 0.6f);
            }

            highlightLightObj = new GameObject("OilHighlightLight");
            highlightLightObj.transform.SetParent(transform, false);
            highlightLightObj.transform.localPosition = Vector3.zero;

            var light = highlightLightObj.AddComponent<UnityEngine.Rendering.Universal.Light2D>();
            light.lightType = UnityEngine.Rendering.Universal.Light2D.LightType.Point;
            light.color = new Color(1.0f, 0.82f, 0.35f); // Luz amarilla/dorada de los interactuables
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
                Debug.Log("[OilItem] Jugador entró en el rango del aceite: " + gameObject.name);
                player.SetNearOil(this);
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player == null) player = other.GetComponentInParent<PlayerController>();

            if (player != null)
            {
                Debug.Log("[OilItem] Jugador salió del rango del aceite: " + gameObject.name);
                player.RemoveNearOil(this);
            }
        }

        public void Collect(PlayerController player)
        {
            // Recargar 2 bloques en la barra de aceite
            player.AddOil(2f);

            // Intentar reproducir sonido de recoger
            AudioClip clipRecoger = Resources.Load<AudioClip>("Sonidos/pasos_caminar_loop"); // Usar pasos como fallback o silencio si no hay
            if (clipRecoger != null)
            {
                AudioSource.PlayClipAtPoint(clipRecoger, transform.position, 0.5f);
            }

            // Ocultar el objeto
            gameObject.SetActive(false);
        }
    }
}
