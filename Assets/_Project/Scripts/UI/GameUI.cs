using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace CatacumbasWhitemore
{
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }

        [Header("Referencias de Vidas")]
        [Tooltip("Imágenes de las linternas de vida en el Canvas (índices 0, 1 y 2).")]
        [SerializeField] private Image[] lifeLanterns;
        
        [Tooltip("Color de la linterna cuando está apagada (vida perdida).")]
        [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.2f);

        [Header("Paneles de Juego")]
        [Tooltip("Objeto que contiene el panel de Game Over.")]
        [SerializeField] private GameObject gameOverPanel;

        [Header("Mensajes de Feedback")]
        [Tooltip("Texto para mostrar mensajes de advertencia o estado en pantalla.")]
        [SerializeField] private Text feedbackText;

        private Coroutine messageCoroutine;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            if (feedbackText != null)
            {
                feedbackText.text = "";
            }
        }

        public void UpdateLivesUI(int currentLives)
        {
            if (lifeLanterns == null) return;

            for (int i = 0; i < lifeLanterns.Length; i++)
            {
                if (lifeLanterns[i] == null) continue;

                if (i < currentLives)
                {
                    // Linterna encendida (blanco opaco)
                    lifeLanterns[i].color = Color.white;
                }
                else
                {
                    // Linterna apagada (opacidad baja)
                    lifeLanterns[i].color = inactiveColor;
                }
            }
        }

        public void ShowGameOverPanel(bool show)
        {
            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(show);
            }
        }

        public void ShowFeedbackMessage(string message, float duration = 3f)
        {
            if (feedbackText == null) return;

            if (messageCoroutine != null)
            {
                StopCoroutine(messageCoroutine);
            }

            messageCoroutine = StartCoroutine(DisplayMessageCoroutine(message, duration));
        }

        private IEnumerator DisplayMessageCoroutine(string message, float duration)
        {
            feedbackText.text = message;
            yield return new WaitForSecondsRealtime(duration); // Usar Realtime en caso de pausa del juego
            feedbackText.text = "";
        }
    }
}
