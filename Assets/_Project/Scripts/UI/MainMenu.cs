using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatacumbasWhitemore
{
    public class MainMenu : MonoBehaviour
    {
        [Header("Configuración de Escenas")]
        [Tooltip("Nombre de la escena del juego a la que queremos ir.")]
        [SerializeField] private string gameSceneName = "juego";

        [Header("Paneles de la Interfaz (UI Tradicional)")]
        [Tooltip("Panel principal del menú.")]
        [SerializeField] private GameObject mainPanel;
        
        [Tooltip("Panel de opciones/configuración.")]
        [SerializeField] private GameObject optionsPanel;

        [Header("Navegación por Cámara (Menú con Sprites)")]
        [Tooltip("¿Usar movimiento de cámara para navegar entre inicio y mecánico?")]
        [SerializeField] private bool usarNavegacionCamara = true;
        [SerializeField] private float yInicio = 0f;
        [SerializeField] private float yMecanico = -12.48f;

        [Header("Botones Físicos (Sprite Colliders)")]
        [Tooltip("Objeto que al hacer clic inicia el juego.")]
        [SerializeField] private GameObject botonInicioJuego;
        [Tooltip("Objeto que al hacer clic abre mecánico.")]
        [SerializeField] private GameObject botonConfiguracion;
        [Tooltip("Objeto que al hacer clic vuelve al inicio.")]
        [SerializeField] private GameObject botonVolver;

        private float targetY;
        private Camera camaraPrincipal;

        private void Start()
        {
            targetY = yInicio;
            camaraPrincipal = GetComponent<Camera>();
            if (camaraPrincipal == null) camaraPrincipal = Camera.main;

            if (camaraPrincipal != null && usarNavegacionCamara)
            {
                Vector3 pos = camaraPrincipal.transform.position;
                pos.y = yInicio;
                camaraPrincipal.transform.position = pos;
            }

            // Asegurarnos de que las imágenes estén activas si usamos la cámara
            if (usarNavegacionCamara)
            {
                var inicioObj = GameObject.Find("inicio");
                if (inicioObj != null) inicioObj.SetActive(true);
                var mecanicoObj = GameObject.Find("mecanico");
                if (mecanicoObj != null) mecanicoObj.SetActive(true);
            }

            ShowMainPanel();
        }

        private void Update()
        {
            // Detectar clics para los colisionadores 2D
            if (Input.GetMouseButtonDown(0))
            {
                DetectarClicColisionador();
            }
        }

        private void DetectarClicColisionador()
        {
            if (camaraPrincipal == null) return;

            Vector3 mouseWorldPos = camaraPrincipal.ScreenToWorldPoint(Input.mousePosition);
            RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero);

            if (hit.collider != null)
            {
                GameObject hitObj = hit.collider.gameObject;

                if (hitObj == botonInicioJuego || hitObj.name.ToLower().Contains("jugar") || hitObj.name.ToLower().Contains("play") || hitObj.name.ToLower().Contains("inicio"))
                {
                    PlayGame();
                }
                else if (hitObj == botonConfiguracion || hitObj.name.ToLower().Contains("config") || hitObj.name.ToLower().Contains("mecanico"))
                {
                    OpenOptions();
                }
                else if (hitObj == botonVolver || hitObj.name.ToLower().Contains("volver") || hitObj.name.ToLower().Contains("back"))
                {
                    ShowMainPanel();
                }
            }
        }

        /// <summary>
        /// Inicia el juego cargando la escena correspondiente.
        /// </summary>
        public void PlayGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(gameSceneName);
        }

        /// <summary>
        /// Abre el panel de opciones/mecánico.
        /// </summary>
        public void OpenOptions()
        {
            if (usarNavegacionCamara)
            {
                targetY = yMecanico;
                if (camaraPrincipal != null)
                {
                    Vector3 pos = camaraPrincipal.transform.position;
                    pos.y = yMecanico;
                    camaraPrincipal.transform.position = pos;
                }
            }
            else
            {
                if (mainPanel != null) mainPanel.SetActive(false);
                if (optionsPanel != null) optionsPanel.SetActive(true);
            }
        }

        /// <summary>
        /// Vuelve al menú principal.
        /// </summary>
        public void ShowMainPanel()
        {
            if (usarNavegacionCamara)
            {
                targetY = yInicio;
                if (camaraPrincipal != null)
                {
                    Vector3 pos = camaraPrincipal.transform.position;
                    pos.y = yInicio;
                    camaraPrincipal.transform.position = pos;
                }
            }
            else
            {
                if (mainPanel != null) mainPanel.SetActive(true);
                if (optionsPanel != null) optionsPanel.SetActive(false);
            }
        }

        /// <summary>
        /// Cierra la aplicación.
        /// </summary>
        public void QuitGame()
        {
            Debug.Log("Saliendo del juego...");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
