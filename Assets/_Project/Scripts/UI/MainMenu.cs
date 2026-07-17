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
        private GameObject pointerObj;
        private int menuSelectedIndex = 0;

        private void Start()
        {
            targetY = yInicio;
            camaraPrincipal = GetComponent<Camera>();
            if (camaraPrincipal == null) camaraPrincipal = Camera.main;

            Debug.Log($"[MainMenu] Inicializado. Cámara: {(camaraPrincipal != null ? camaraPrincipal.name : "Nula")}. Usar navegación por cámara: {usarNavegacionCamara}");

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

            CrearPunteroMenu();
            ShowMainPanel();
        }

        private void CrearPunteroMenu()
        {
            pointerObj = new GameObject("MainMenuPointer");
            TextMesh tm = pointerObj.AddComponent<TextMesh>();
            tm.text = "▶";
            tm.fontSize = 48; // Tamaño adecuado para world space
            tm.color = new Color(0.75f, 0.55f, 0.45f, 1f); // Color cobrizo/dorado retro
            tm.characterSize = 0.08f; // Escala adecuada para que no se vea gigante en world space
            tm.anchor = TextAnchor.MiddleRight;
            tm.alignment = TextAlignment.Right;

            MeshRenderer renderer = pointerObj.GetComponent<MeshRenderer>();
            if (renderer != null)
            {
                renderer.sortingOrder = 15; // Asegurar que dibuje sobre fondos e imágenes
            }
        }

        private void ActualizarPunteroMenu()
        {
            if (pointerObj == null) return;

            GameObject targetButton = null;
            if (targetY == yInicio)
            {
                pointerObj.SetActive(true);
                if (menuSelectedIndex == 0) targetButton = botonInicioJuego;
                else if (menuSelectedIndex == 1) targetButton = botonConfiguracion;
            }
            else
            {
                pointerObj.SetActive(true);
                targetButton = botonVolver;
            }

            if (targetButton != null)
            {
                Collider2D col = targetButton.GetComponent<Collider2D>();
                if (col != null)
                {
                    float leftBound = col.bounds.min.x;
                    float centerY = col.bounds.center.y;
                    pointerObj.transform.position = new Vector3(leftBound - 0.3f, centerY, targetButton.transform.position.z - 1f);
                }
                else
                {
                    pointerObj.transform.position = targetButton.transform.position + new Vector3(-1.5f, 0f, -1f);
                }
            }
            else
            {
                pointerObj.SetActive(false);
            }
        }

        private void Update()
        {
            // 1. Detectar Hover del Mouse para sincronizar con el teclado
            DetectarHoverMouse();

            // 2. Detectar clics para los colisionadores 2D
            if (Input.GetMouseButtonDown(0))
            {
                DetectarClicColisionador();
            }

            // 3. Procesar navegación por teclado
            ProcesarNavegacionTeclado();
        }

        private void DetectarHoverMouse()
        {
            if (camaraPrincipal == null) return;

            Vector3 mouseWorldPos = camaraPrincipal.ScreenToWorldPoint(Input.mousePosition);
            Vector2 mousePos2D = new Vector2(mouseWorldPos.x, mouseWorldPos.y);
            Collider2D hitCollider = Physics2D.OverlapPoint(mousePos2D);

            if (hitCollider != null)
            {
                GameObject hitObj = hitCollider.gameObject;

                if (targetY == yInicio)
                {
                    if (hitObj == botonInicioJuego || hitObj.name.ToLower().Contains("jugar") || hitObj.name.ToLower().Contains("play") || hitObj.name.ToLower().Contains("inicio"))
                    {
                        if (menuSelectedIndex != 0)
                        {
                            menuSelectedIndex = 0;
                            ActualizarPunteroMenu();
                        }
                    }
                    else if (hitObj == botonConfiguracion || hitObj.name.ToLower().Contains("config") || hitObj.name.ToLower().Contains("mecanico"))
                    {
                        if (menuSelectedIndex != 1)
                        {
                            menuSelectedIndex = 1;
                            ActualizarPunteroMenu();
                        }
                    }
                }
            }
        }

        private void ProcesarNavegacionTeclado()
        {
            if (targetY == yInicio)
            {
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
                {
                    menuSelectedIndex = (menuSelectedIndex - 1 + 2) % 2;
                    ActualizarPunteroMenu();
                }
                else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                {
                    menuSelectedIndex = (menuSelectedIndex + 1) % 2;
                    ActualizarPunteroMenu();
                }
                else if (Input.GetKeyDown(KeyCode.Return))
                {
                    if (menuSelectedIndex == 0)
                    {
                        PlayGame();
                    }
                    else if (menuSelectedIndex == 1)
                    {
                        OpenOptions();
                    }
                }
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace))
                {
                    ShowMainPanel();
                }
            }
        }

        private void DetectarClicColisionador()
        {
            if (camaraPrincipal == null)
            {
                Debug.LogWarning("[MainMenu] La cámara principal es nula, no se pueden detectar clics.");
                return;
            }

            Vector3 mouseWorldPos = camaraPrincipal.ScreenToWorldPoint(Input.mousePosition);
            Vector2 mousePos2D = new Vector2(mouseWorldPos.x, mouseWorldPos.y);
            Collider2D hitCollider = Physics2D.OverlapPoint(mousePos2D);

            Debug.Log($"[MainMenu] Clic detectado en pos pantalla: {Input.mousePosition} -> pos mundo: {mousePos2D}");

            if (hitCollider != null)
            {
                GameObject hitObj = hitCollider.gameObject;
                Debug.Log($"[MainMenu] Colisión detectada con: {hitObj.name}");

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
            targetY = yMecanico;
            if (usarNavegacionCamara)
            {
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
            ActualizarPunteroMenu();
        }

        /// <summary>
        /// Vuelve al menú principal.
        /// </summary>
        public void ShowMainPanel()
        {
            targetY = yInicio;
            if (usarNavegacionCamara)
            {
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
            ActualizarPunteroMenu();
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
