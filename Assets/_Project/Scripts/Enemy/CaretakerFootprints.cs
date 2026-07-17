using UnityEngine;

namespace CatacumbasWhitemore
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class CaretakerFootprints : MonoBehaviour
    {
        [Header("Activación")]
        [Tooltip("Activa o desactiva la generación de huellas en tiempo real.")]
        [SerializeField] private bool activarHuellas = true;

        [Header("Sprites y Visuales")]
        [Tooltip("Sprite PNG del par de huellas de botas con barro.")]
        [SerializeField] private Sprite spriteHuella;
        
        [Tooltip("Escala o tamaño de las huellas en la escena.")]
        [SerializeField] private Vector3 escalaHuella = new Vector3(0.5f, 0.5f, 1f);

        [Tooltip("Opacidad de la huella al aparecer (0 a 1).")]
        [Range(0f, 1f)]
        [SerializeField] private float opacidadInicial = 0.5f;

        [Tooltip("Color de tinte para las huellas. Permite oscurecerlas o cambiar su tono (ej. negro o marrón oscuro).")]
        [SerializeField] private Color colorTinte = Color.white;

        [Tooltip("Sorting Layer para las huellas (debe ser el mismo del piso para quedar debajo de personajes).")]
        [SerializeField] private string sortingLayerName = "Default";

        [Tooltip("Order in Layer (un número como 1 o 2 para pintar por encima del suelo y por debajo del personaje).")]
        [SerializeField] private int orderInLayer = 1;

        [Header("Configuración del Rastro")]
        [Tooltip("Distancia mínima recorrida en metros entre huellas.")]
        [SerializeField] private float distanciaMinima = 2.0f;

        [Tooltip("Cooldown de tiempo mínimo en segundos entre la aparición de cada huella.")]
        [SerializeField] private float intervaloEntreHuellas = 0.9f;

        [Tooltip("Distancia en el eje de movimiento que se desfasa la huella por detrás de la posición del Cuidador.")]
        [SerializeField] private float offsetDetras = 0.7f;

        [Tooltip("Ajuste de ángulo de rotación (en grados) para que las huellas apunten hacia adelante. Por defecto -90 si el sprite original apunta verticalmente.")]
        [SerializeField] private float offsetRotacion = -90f;

        [Header("Tiempos de Vida")]
        [Tooltip("Segundos que la huella permanece 100% visible antes de desvanecerse.")]
        [SerializeField] private float tiempoDeVida = 5.5f;

        [Tooltip("Segundos que tarda en desvanecerse por completo hasta destruirse.")]
        [SerializeField] private float duracionFadeOut = 2.0f;

        private Rigidbody2D rb;
        private Vector2 ultimaPosicionHuella;
        private float tiempoUltimaHuella;

        private void Start()
        {
            rb = GetComponent<Rigidbody2D>();
            ultimaPosicionHuella = transform.position;
            tiempoUltimaHuella = Time.time;

            if (spriteHuella == null)
            {
                Debug.LogWarning("[CaretakerFootprints] ¡Atención! No has asignado el 'Sprite Huella' en el Inspector de Enemy. Las huellas no se generarán hasta que arrastres la imagen PNG al campo correspondiente.");
            }
        }

        private void Update()
        {
            if (!activarHuellas || spriteHuella == null) return;

            // En Unity moderno (como el proyecto), usamos Rigidbody2D.linearVelocity
            float velocidad = rb.linearVelocity.magnitude;
            if (velocidad > 0.15f)
            {
                float distanciaRecorrida = Vector2.Distance(transform.position, ultimaPosicionHuella);
                
                // Instanciar rastro si superó la distancia mínima y el cooldown de tiempo
                if (distanciaRecorrida >= distanciaMinima && Time.time - tiempoUltimaHuella >= intervaloEntreHuellas)
                {
                    InstanciarHuella(rb.linearVelocity.normalized);
                }
            }
        }

        private void InstanciarHuella(Vector2 direccionMovimiento)
        {
            // 1. Calcular la posición desplazada por detrás del Cuidador (rastros del camino recorrido)
            Vector3 posicionHuella = (Vector3)((Vector2)transform.position - (direccionMovimiento * offsetDetras));
            posicionHuella.z = transform.position.z; // Mantener profundidad Z

            // 2. Calcular la rotación en base a la dirección
            float angulo = Mathf.Atan2(direccionMovimiento.y, direccionMovimiento.x) * Mathf.Rad2Deg;
            Quaternion rotacionHuella = Quaternion.Euler(0f, 0f, angulo + offsetRotacion);

            // 3. Crear el GameObject temporal de la huella
            GameObject huellaObj = new GameObject("CaretakerFootprint_Rastro");
            huellaObj.transform.position = posicionHuella;
            huellaObj.transform.rotation = rotacionHuella;
            huellaObj.transform.localScale = escalaHuella;

            // 4. Configurar el SpriteRenderer (sin collider, totalmente pasivo)
            SpriteRenderer sr = huellaObj.AddComponent<SpriteRenderer>();
            sr.sprite = spriteHuella;
            sr.sortingLayerName = sortingLayerName;
            sr.sortingOrder = orderInLayer;

            Color col = colorTinte;
            col.a = opacidadInicial;
            sr.color = col;

            // 5. Agregar y configurar el temporizador de desvanecimiento
            FootprintFade fadeComponent = huellaObj.AddComponent<FootprintFade>();
            fadeComponent.Inicializar(tiempoDeVida, duracionFadeOut, opacidadInicial);

            Debug.Log($"[CaretakerFootprints] Huella instanciada en {posicionHuella} con SortingOrder: {orderInLayer}.");

            // 6. Registrar datos para la próxima huella
            ultimaPosicionHuella = transform.position;
            tiempoUltimaHuella = Time.time;
        }
    }
}
