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

        [Header("Limites de la Cámara")]
        [Tooltip("Activar para evitar que la cámara muestre áreas oscuras fuera del mapa.")]
        public bool useBounds = true;

        [Tooltip("Calcular automáticamente los límites en base a los Tilemaps del nivel.")]
        public bool autoCalculate = true;

        [Tooltip("Límites mínimos de la cámara (si autoCalculate está desactivado).")]
        public Vector2 minBounds = new Vector2(-15f, -10f);

        [Tooltip("Límites máximos de la cámara (si autoCalculate está desactivado).")]
        public Vector2 maxBounds = new Vector2(35f, 25f);

        [Header("Ajustes Finos de Límites (Offsets)")]
        [Tooltip("Margen adicional hacia adentro para el límite izquierdo (X mín). Incrementa este valor para empujar el límite izquierdo hacia la derecha.")]
        public float boundsOffsetMinX = 0f;

        [Tooltip("Margen adicional hacia adentro para el límite derecho (X máx). Incrementa este valor para empujar el límite derecho hacia la izquierda.")]
        public float boundsOffsetMaxX = 0f;

        [Tooltip("Margen adicional hacia adentro para el límite inferior (Y mín). Incrementa este valor para empujar el límite inferior hacia arriba.")]
        public float boundsOffsetMinY = 0f;

        [Tooltip("Margen adicional hacia adentro para el límite superior (Y máx). Incrementa este valor para empujar el límite superior hacia abajo.")]
        public float boundsOffsetMaxY = 0f;

        // Límites absolutos del mapa (obtenidos del auto-cálculo)
        private float mapMinX;
        private float mapMinY;
        private float mapMaxX;
        private float mapMaxY;
        private bool hasCalculatedMapBounds = false;

        private float shakeDuration = 0f;
        private float shakeMagnitude = 0.2f;

        public void ShakeCamera(float duration, float magnitude)
        {
            shakeDuration = duration;
            shakeMagnitude = magnitude;
        }

        private void Awake()
        {
            // Solo limpiar componentes de física si este script está en un objeto con Cámara (evita accidentes si se asignó mal)
            Camera cam = GetComponent<Camera>();
            if (cam != null)
            {
                // Asegurar que limpie el fondo para evitar el efecto de rastro/bucle infinito visual (Clear Flags)
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.05f, 0.05f, 0.05f, 1f); // Gris oscuro

                // Asegurar que el tamaño ortográfico sea adecuado (zoom).
                // OJO: solo en la escena del juego. En el menú las imágenes están
                // escaladas para el zoom propio de esa escena (5), y forzar el del
                // juego las hacía ver corridas y sin ajustar a la pantalla.
                bool esEscenaMenu = (GetComponent<MainMenu>() != null) || (FindFirstObjectByType<MainMenu>() != null);
                if (!esEscenaMenu)
                {
                    cam.orthographicSize = 12f;
                }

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

            if (useBounds && autoCalculate)
            {
                CalculateBoundsFromWalls();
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

            // El efecto de Camera Shake fue removido a petición del docente.

            // Anti-temblor: el Lerp nunca termina de llegar y ese arrastre sub-píxel
            // hacía que el personaje quieto pareciera vibrar. Cuando la cámara está
            // a menos de 0.02 unidades del destino, se clava ahí y deja de moverse.
            if ((smoothedPosition - targetPosition).sqrMagnitude < 0.0004f)
            {
                smoothedPosition = targetPosition;
            }

            // Mantener el eje Z de la cámara
            smoothedPosition.z = offset.z;

            // Aplicar límites para evitar mostrar áreas oscuras fuera del mapa
            if (useBounds)
            {
                if (autoCalculate)
                {
                    ActualizarLimitesCamara();
                }
                smoothedPosition.x = Mathf.Clamp(smoothedPosition.x, minBounds.x, maxBounds.x);
                smoothedPosition.y = Mathf.Clamp(smoothedPosition.y, minBounds.y, maxBounds.y);
            }

            if (shakeDuration > 0f)
            {
                Vector2 shakeOffset = Random.insideUnitCircle * shakeMagnitude;
                smoothedPosition.x += shakeOffset.x;
                smoothedPosition.y += shakeOffset.y;
                shakeDuration -= Time.unscaledDeltaTime;
            }
            
            transform.position = smoothedPosition;
        }

        [ContextMenu("Calcular Límites Desde Muros")]
        public void CalculateBoundsFromWalls()
        {
            var allColliders = FindObjectsByType<Collider2D>(FindObjectsSortMode.None);
            if (allColliders == null || allColliders.Length == 0)
            {
                CalculateBoundsFromTilemaps();
                return;
            }

            mapMinX = float.MaxValue;
            mapMinY = float.MaxValue;
            mapMaxX = float.MinValue;
            mapMaxY = float.MinValue;
            bool foundWall = false;

            foreach (var col in allColliders)
            {
                if (col.isTrigger) continue;
                if (col.transform == transform) continue;

                string objName = col.gameObject.name.ToLower();

                // Ignorar jugadores, enemigos y cámaras
                if (objName.Contains("player") || objName.Contains("enemy") || objName.Contains("edmund") || objName.Contains("camera"))
                    continue;

                bool isWall = false;

                // 1. Si el nombre del objeto contiene palabras clave de muros/colisión
                if (objName.Contains("wall") || objName.Contains("muro") || objName.Contains("colision") || objName.Contains("collision"))
                {
                    isWall = true;
                }
                // 2. Si tiene el helper de colisión de muro
                else if (col.GetComponent<MuroColisionHelper>() != null)
                {
                    isWall = true;
                }
                // 3. Si el padre contiene palabras clave de muros/colisión
                else if (col.transform.parent != null)
                {
                    string parentName = col.transform.parent.name.ToLower();
                    if (parentName.Contains("wall") || parentName.Contains("muro") || parentName.Contains("colision") || parentName.Contains("collision"))
                    {
                        isWall = true;
                    }
                }

                if (isWall)
                {
                    Bounds bounds = col.bounds;
                    mapMinX = Mathf.Min(mapMinX, bounds.min.x);
                    mapMinY = Mathf.Min(mapMinY, bounds.min.y);
                    mapMaxX = Mathf.Max(mapMaxX, bounds.max.x);
                    mapMaxY = Mathf.Max(mapMaxY, bounds.max.y);
                    foundWall = true;
                }
            }

            if (foundWall)
            {
                hasCalculatedMapBounds = true;
                ActualizarLimitesCamara();
                Debug.Log($"[CameraFollow] Límites de cámara autocalculados en base a colisiones de muros: Min({mapMinX}, {mapMinY}) Max({mapMaxX}, {mapMaxY})");
            }
            else
            {
                Debug.LogWarning("[CameraFollow] No se encontraron colisionadores de muros activos en la escena. Usando Tilemaps como fallback...");
                CalculateBoundsFromTilemaps();
            }
        }

        private void CalculateBoundsFromTilemaps()
        {
            var tilemaps = FindObjectsByType<UnityEngine.Tilemaps.Tilemap>(FindObjectsSortMode.None);
            if (tilemaps == null || tilemaps.Length == 0)
            {
                return;
            }

            mapMinX = float.MaxValue;
            mapMinY = float.MaxValue;
            mapMaxX = float.MinValue;
            mapMaxY = float.MinValue;
            bool foundTilemap = false;

            foreach (var tilemap in tilemaps)
            {
                if (tilemap.name.ToLower().Contains("debug")) continue;

                tilemap.CompressBounds();
                Bounds bounds = tilemap.localBounds;
                Vector3 minWorld = tilemap.transform.TransformPoint(bounds.min);
                Vector3 maxWorld = tilemap.transform.TransformPoint(bounds.max);

                mapMinX = Mathf.Min(mapMinX, minWorld.x);
                mapMinY = Mathf.Min(mapMinY, minWorld.y);
                mapMaxX = Mathf.Max(mapMaxX, maxWorld.x);
                mapMaxY = Mathf.Max(mapMaxY, maxWorld.y);
                foundTilemap = true;
            }

            if (foundTilemap)
            {
                hasCalculatedMapBounds = true;
                ActualizarLimitesCamara();
                Debug.Log($"[CameraFollow] Límites del mapa autocalculados: Min({mapMinX}, {mapMinY}) Max({mapMaxX}, {mapMaxY})");
            }
        }

        private void ActualizarLimitesCamara()
        {
            if (!hasCalculatedMapBounds) return;

            Camera cam = GetComponent<Camera>();
            if (cam == null) return;

            float camHeight = cam.orthographicSize;
            float camWidth = camHeight * cam.aspect;

            minBounds.x = mapMinX + camWidth + boundsOffsetMinX;
            maxBounds.x = mapMaxX - camWidth - boundsOffsetMaxX;
            minBounds.y = mapMinY + camHeight + boundsOffsetMinY;
            maxBounds.y = mapMaxY - camHeight - boundsOffsetMaxY;

            // Si el mapa es más pequeño que el tamaño de pantalla de la cámara, centrarla en esa dimensión
            if (minBounds.x > maxBounds.x)
            {
                float centerX = (mapMinX + mapMaxX) / 2f;
                minBounds.x = maxBounds.x = centerX;
            }
            if (minBounds.y > maxBounds.y)
            {
                float centerY = (mapMinY + mapMaxY) / 2f;
                minBounds.y = maxBounds.y = centerY;
            }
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
