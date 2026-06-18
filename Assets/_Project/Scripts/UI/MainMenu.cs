using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatacumbasWhitemore
{
    public class MainMenu : MonoBehaviour
    {
        [Header("Configuración de Escenas")]
        [Tooltip("Nombre de la escena del juego a la que queremos ir.")]
        [SerializeField] private string gameSceneName = "SampleScene";

        [Header("Paneles de la Interfaz (Opcional)")]
        [Tooltip("Panel principal del menú.")]
        [SerializeField] private GameObject mainPanel;
        
        [Tooltip("Panel de opciones/configuración.")]
        [SerializeField] private GameObject optionsPanel;

        private void Start()
        {
            // Nos aseguramos de mostrar el panel principal y ocultar las opciones al inicio
            ShowMainPanel();
        }

        /// <summary>
        /// Inicia el juego cargando la escena correspondiente.
        /// </summary>
        public void PlayGame()
        {
            if (!string.IsNullOrEmpty(gameSceneName))
            {
                SceneManager.LoadScene(gameSceneName);
            }
            else
            {
                // Cargar la siguiente escena en el orden de compilación
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex + 1);
            }
        }

        /// <summary>
        /// Abre el panel de opciones y oculta el menú principal.
        /// </summary>
        public void OpenOptions()
        {
            if (mainPanel != null) mainPanel.SetActive(false);
            if (optionsPanel != null) optionsPanel.SetActive(true);
        }

        /// <summary>
        /// Vuelve al menú principal desde las opciones.
        /// </summary>
        public void ShowMainPanel()
        {
            if (mainPanel != null) mainPanel.SetActive(true);
            if (optionsPanel != null) optionsPanel.SetActive(false);
        }

        /// <summary>
        /// Cierra la aplicación (solo funciona en el juego exportado).
        /// </summary>
        public void QuitGame()
        {
            Debug.Log("Saliendo del juego...");
            Application.Quit();
        }
    }
}
