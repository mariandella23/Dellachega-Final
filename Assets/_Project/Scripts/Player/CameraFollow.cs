using UnityEngine;

namespace CatacumbasWhitemore
{
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        [Tooltip("El transform del jugador (EdmundGrey) a seguir.")]
        public Transform target;

        [Tooltip("Velocidad de suavizado del seguimiento de la cámara (mayor es más rápido).")]
        public float smoothSpeed = 6f;

        [Tooltip("Offset o desplazamiento de la cámara respecto al jugador.")]
        public Vector3 offset = new Vector3(0f, 0f, -10f);

        [Header("Zona Muerta (Dead Zone)")]
        [Tooltip("Tamaño de la zona muerta en la que el jugador se mueve libremente sin mover la cámara.")]
        public Vector2 deadZoneSize = new Vector2(2f, 2f);

        private void Awake()
        {
            // Solo limpiar componentes de física si este script está en un objeto con Cámara (evita accidentes si se asignó mal)
            Camera cam = GetComponent<Camera>();
            if (cam != null)
            {
                // Asegurar que limpie el fondo para evitar el efecto de rastro/bucle infinito visual (Clear Flags)
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.05f, 0.05f, 1f); // Gris oscuro
                
                // Asegurar que el tamaño ortográfico sea adecuado (zoom)
                cam.orthographicSize = 8f;

                Collider2D col2D = GetComponent<Collider2D>();
                if (col2D != null)
                {
                    Debug.LogWarning($"[CameraFollow] Eliminando Collider2D del objeto de la cámara para evitar colisiones físicas.");
                    Destroy(col2D);
                }

                Rigidbody2D rb2D = GetComponent<Rigidbody2D>();
                if (rb2D != null)
                {
                    Debug.LogWarning($"[CameraFollow] Eliminando Rigidbody2D del objeto de la cámara para evitar colisiones físicas.");
                    Destroy(rb2D);
                }

                Collider col3D = GetComponent<Collider>();
                if (col3D != null)
                {
                    Debug.LogWarning($"[CameraFollow] Eliminando Collider 3D del objeto de la cámara para evitar colisiones físicas.");
                    Destroy(col3D);
                }

                Rigidbody rb3D = GetComponent<Rigidbody>();
                if (rb3D != null)
                {
                    Debug.LogWarning($"[CameraFollow] Eliminando Rigidbody 3D del objeto de la cámara para evitar colisiones físicas.");
                    Destroy(rb3D);
                }
            }
        }

        private void Start()
        {
            // Desvincular la cámara de cualquier padre al iniciar (evita bucles de movimiento infinitos)
            if (transform.parent != null)
            {
                Debug.Log($"[CameraFollow] Desvinculando la cámara de su padre '{transform.parent.name}' para evitar bucles.");
                transform.SetParent(null);
            }

            // Desvincular cualquier hijo de la cámara que no deba estar ahí (como el nivel, grids, colisionadores)
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.GetComponentInChildren<Collider2D>() != null || 
                    child.GetComponentInChildren<Rigidbody2D>() != null || 
                    child.GetComponentInChildren<UnityEngine.Tilemaps.Tilemap>() != null ||
                    child.name.ToLower().Contains("grid") || 
                    child.name.ToLower().Contains("dungeon") ||
                    child.name.ToLower().Contains("walls") ||
                    child.name.ToLower().Contains("level"))
                {
                    Debug.LogWarning($"[CameraFollow] Desvinculando el objeto hijo '{child.name}' de la cámara para evitar conflictos físicos.");
                    child.SetParent(null);
                }
            }

            // Evitar que el target sea la propia cámara
            if (target == transform)
            {
                Debug.LogError("[CameraFollow] El Target de la cámara no puede ser ella misma. Restableciendo...");
                target = null;
            }

            // Evitar que el target sea un Prefab de la carpeta de proyecto (Asset) en lugar de una instancia de escena
            if (target != null && !target.gameObject.scene.IsValid())
            {
                Debug.LogWarning("[CameraFollow] El Target asignado en el Inspector es un Prefab de la carpeta Project. Buscando la instancia real en la escena...");
                target = null;
            }

            // Intentar buscar al jugador automáticamente al inicio si no está asignado
            if (target == null)
            {
                FindPlayerTarget();
            }

            // Si el jugador está emparentado a la cámara, desvincularlo también para evitar bucles
            if (target != null && target.parent == transform)
            {
                Debug.Log($"[CameraFollow] Desvinculando al jugador '{target.name}' de la cámara para evitar bucles.");
                target.SetParent(null);
            }
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                // Reintentar si se perdió el jugador (por ejemplo, después de reaparecer)
                FindPlayerTarget();
                return;
            }

            // Usar una zona muerta en pantalla para que el personaje se mueva libremente dentro de un margen central.
            // Esto evita la ilusión óptica de "caminar sobre el mismo sitio" (visualización de infinito) en áreas oscuras.
            Vector3 currentCamPos = transform.position;
            Vector3 targetPos = target.position;

            float deltaX = targetPos.x - currentCamPos.x;
            float deltaY = targetPos.y - currentCamPos.y;

            Vector3 targetPosition = currentCamPos;

            if (Mathf.Abs(deltaX) > deadZoneSize.x)
            {
                targetPosition.x = targetPos.x - Mathf.Sign(deltaX) * deadZoneSize.x;
            }
            if (Mathf.Abs(deltaY) > deadZoneSize.y)
            {
                targetPosition.y = targetPos.y - Mathf.Sign(deltaY) * deadZoneSize.y;
            }

            // Aplicar el offset Z
            targetPosition.z = offset.z;
            
            // Suavizar el movimiento usando Lerp
            Vector3 smoothedPosition = Vector3.Lerp(transform.position, targetPosition, smoothSpeed * Time.deltaTime);
            
            // Mantener el eje Z de la cámara
            smoothedPosition.z = offset.z;
            
            transform.position = smoothedPosition;
        }

        private void FindPlayerTarget()
        {
            GameObject playerObj = GameObject.Find("EdmundGrey");
            if (playerObj == null) playerObj = GameObject.Find("Player");
            if (playerObj != null)
            {
                target = playerObj.transform;
            }
        }
    }
}
