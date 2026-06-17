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

        [SerializeField] private Image InputIndicator;
        [SerializeField] private Image InputIndicator1;
        [SerializeField] private Image InputIndicator2;
        [SerializeField] private Image InputIndicator3;
        [Tooltip("Desplazamiento del indicador respecto a la posición del jugador.")]
        [SerializeField] private Vector3 indicatorOffset = new Vector3(0f, -0.5f, 0f);

        public enum InteractType { Ninguno, Escondite, Llave, Cofre, FaltaLlave }
        private Image currentIndicatorImage;

        [Header("Referencias de Tesoros")]
        [SerializeField] private Text keysText;
        [SerializeField] private Text evidenceText;
        [SerializeField] private GameObject cardPanel;
        [SerializeField] private Image cardImage;
        [SerializeField] private Button cardSaveButton;

        private int currentCardIndex = -1;
        private Coroutine messageCoroutine;

        private void Awake()
        {
            Debug.Log($"[GameUI DEBUG] Awake invocado en GameObject: '{gameObject.name}' (ID: {gameObject.GetInstanceID()}), Instance actual: {(Instance != null ? $"'{Instance.gameObject.name}' (ID: {Instance.gameObject.GetInstanceID()})" : "NULL")}");
            if (Instance == null)
            {
                Instance = this;
                Debug.Log($"[GameUI DEBUG] Instance asignado a '{gameObject.name}' (ID: {gameObject.GetInstanceID()})");
            }
            else
            {
                Debug.Log($"[GameUI DEBUG] Duplicado detectado en '{gameObject.name}' (ID: {gameObject.GetInstanceID()}). Desactivando y destruyendo.");
                enabled = false;
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            Debug.Log($"[GameUI DEBUG] Start invocado en GameObject: '{gameObject.name}' (ID: {gameObject.GetInstanceID()}), enabled: {enabled}");
            if (!enabled) return;

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            if (feedbackText != null)
            {
                feedbackText.text = "";
            }

            if (InputIndicator != null) InputIndicator.gameObject.SetActive(false);
            if (InputIndicator1 != null) InputIndicator1.gameObject.SetActive(false);
            if (InputIndicator2 != null) InputIndicator2.gameObject.SetActive(false);
            if (InputIndicator3 != null) InputIndicator3.gameObject.SetActive(false);

            InitializeTreasureUI();
        }

        // NUEVO MÉTODO: Enciende la imagen correspondiente y apaga las demás
        public void ShowIndicator(InteractType type, bool show)
        {
            // Apagamos todos por seguridad
            if (InputIndicator != null) InputIndicator.gameObject.SetActive(false);
            if (InputIndicator1 != null) InputIndicator1.gameObject.SetActive(false);
            if (InputIndicator2 != null) InputIndicator2.gameObject.SetActive(false);
            if (InputIndicator3 != null) InputIndicator3.gameObject.SetActive(false);

            currentIndicatorImage = null;

            if (show)
            {
                switch (type)
                {
                    case InteractType.Escondite: currentIndicatorImage = InputIndicator; break;
                    case InteractType.Llave: currentIndicatorImage = InputIndicator1; break;
                    case InteractType.Cofre: currentIndicatorImage = InputIndicator2; break;
                    case InteractType.FaltaLlave: currentIndicatorImage = InputIndicator3; break;
                }

                if (currentIndicatorImage != null)
                {
                    currentIndicatorImage.gameObject.SetActive(true);
                }
            }
        }

        // MODIFICADO: Ahora mueve únicamente la imagen que esté activa en ese momento
        public void UpdateIndicatorPosition(Vector3 playerWorldPosition)
        {
            if (currentIndicatorImage != null && Camera.main != null)
            {
                Vector3 screenPos = Camera.main.WorldToScreenPoint(playerWorldPosition + indicatorOffset);
                currentIndicatorImage.transform.position = screenPos;
            }
        }

        private void InitializeTreasureUI()
        {
            Debug.Log($"[GameUI DEBUG] InitializeTreasureUI ejecutándose en '{gameObject.name}' (ID: {gameObject.GetInstanceID()})");
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = FindObjectOfType<Canvas>();
            }
            if (canvas == null)
            {
                Debug.LogError("[GameUI DEBUG] No se encontró ningún Canvas en la escena para crear la interfaz de tesoros.");
                return;
            }
            Debug.Log($"[GameUI DEBUG] Canvas asociado encontrado: '{canvas.gameObject.name}' (ID: {canvas.gameObject.GetInstanceID()})");

            int uiLayer = canvas.gameObject.layer;

            // 1. Intentar buscar o crear un contenedor para los textos de estado
            Transform statusContainer = canvas.transform.Find("StatusContainer");
            if (statusContainer == null)
            {
                GameObject containerObj = new GameObject("StatusContainer");
                containerObj.layer = uiLayer;
                
                RectTransform rect = containerObj.AddComponent<RectTransform>();
                statusContainer = rect;
                statusContainer.SetParent(canvas.transform, false);

                rect.anchorMin = new Vector2(1f, 1f);
                rect.anchorMax = new Vector2(1f, 1f);
                rect.pivot = new Vector2(1f, 1f);
                rect.anchoredPosition = new Vector2(-20f, -20f);
                rect.sizeDelta = new Vector2(250f, 100f);

                // Agregar un panel de fondo elegante semi-transparente para que la UI se vea bien en cualquier fondo
                Image bgImg = containerObj.AddComponent<Image>();
                bgImg.color = new Color(0f, 0f, 0f, 0.6f);
            }

            // 2. Crear keysText si no está asignado
            if (keysText == null)
            {
                Transform existing = statusContainer.Find("KeysText");
                if (existing != null)
                {
                    keysText = existing.GetComponent<Text>();
                }
                else
                {
                    GameObject kObj = new GameObject("KeysText");
                    kObj.layer = uiLayer;
                    
                    RectTransform r = kObj.AddComponent<RectTransform>();
                    r.SetParent(statusContainer, false);

                    keysText = kObj.AddComponent<Text>();
                    keysText.font = FindDefaultFont();
                    keysText.fontSize = 20;
                    keysText.color = Color.yellow;
                    keysText.alignment = TextAnchor.MiddleRight;
                    keysText.text = "Llaves: 0";
                    
                    r.anchorMin = new Vector2(0f, 1f);
                    r.anchorMax = new Vector2(1f, 1f);
                    r.pivot = new Vector2(0.5f, 1f);
                    r.anchoredPosition = new Vector2(-15f, -15f);
                    r.sizeDelta = new Vector2(-30f, 30f);
                }
            }

            // 3. Crear evidenceText si no está asignado
            if (evidenceText == null)
            {
                Transform existing = statusContainer.Find("EvidenceText");
                if (existing != null)
                {
                    evidenceText = existing.GetComponent<Text>();
                }
                else
                {
                    GameObject eObj = new GameObject("EvidenceText");
                    eObj.layer = uiLayer;

                    RectTransform r = eObj.AddComponent<RectTransform>();
                    r.SetParent(statusContainer, false);

                    evidenceText = eObj.AddComponent<Text>();
                    evidenceText.font = FindDefaultFont();
                    evidenceText.fontSize = 20;
                    evidenceText.color = Color.cyan;
                    evidenceText.alignment = TextAnchor.MiddleRight;
                    evidenceText.text = "Evidencia: 0/3";

                    r.anchorMin = new Vector2(0f, 1f);
                    r.anchorMax = new Vector2(1f, 1f);
                    r.pivot = new Vector2(0.5f, 1f);
                    r.anchoredPosition = new Vector2(-15f, -50f);
                    r.sizeDelta = new Vector2(-30f, 30f);
                }
            }

            // 4. Crear cardPanel si no está asignado
            Debug.Log($"[GameUI DEBUG] Inicializando CardPanel. cardPanel inicial: {(cardPanel != null ? cardPanel.name : "NULL")}");
            if (cardPanel == null)
            {
                Transform existing = canvas.transform.Find("CardPanel");
                Debug.Log($"[GameUI DEBUG] Búsqueda de CardPanel existente en canvas: {(existing != null ? "ENCONTRADO" : "NULL")}");
                if (existing != null)
                {
                    cardPanel = existing.gameObject;
                    Transform imgTrans = cardPanel.transform.Find("CardImage");
                    cardImage = imgTrans != null ? imgTrans.GetComponent<Image>() : null;
                    Transform btnTrans = cardPanel.transform.Find("SaveButton");
                    cardSaveButton = btnTrans != null ? btnTrans.GetComponent<Button>() : null;
                    Debug.Log($"[GameUI DEBUG] Asignado existente. cardImage: {(cardImage != null ? "VÁLIDO" : "NULL")}, cardSaveButton: {(cardSaveButton != null ? "VÁLIDO" : "NULL")}");
                }
                else
                {
                    Debug.Log("[GameUI DEBUG] Creando nuevo CardPanel y componentes...");
                    // Crear Panel de Fondo a pantalla completa
                    cardPanel = new GameObject("CardPanel");
                    cardPanel.layer = uiLayer;
                    
                    RectTransform panelRect = cardPanel.AddComponent<RectTransform>();
                    panelRect.SetParent(canvas.transform, false);
                    panelRect.anchorMin = Vector2.zero;
                    panelRect.anchorMax = Vector2.one;
                    panelRect.sizeDelta = Vector2.zero;
                    
                    Image panelImg = cardPanel.AddComponent<Image>();
                    panelImg.color = new Color(0f, 0f, 0f, 0.85f); // Fondo semitransparente oscuro

                    // Crear el contenedor de la Carta (Imagen de la carta)
                    GameObject imgObj = new GameObject("CardImage");
                    imgObj.layer = uiLayer;
                    
                    RectTransform imgRect = imgObj.AddComponent<RectTransform>();
                    imgRect.SetParent(cardPanel.transform, false);
                    
                    cardImage = imgObj.AddComponent<Image>();
                    cardImage.preserveAspect = true;
                    
                    imgRect.anchorMin = new Vector2(0.5f, 0.5f);
                    imgRect.anchorMax = new Vector2(0.5f, 0.5f);
                    imgRect.pivot = new Vector2(0.5f, 0.5f);
                    imgRect.anchoredPosition = new Vector2(0f, 50f);
                    imgRect.sizeDelta = new Vector2(500f, 600f);

                    // Crear Botón "Guardar"
                    GameObject btnObj = new GameObject("SaveButton");
                    btnObj.layer = uiLayer;
                    
                    RectTransform btnRect = btnObj.AddComponent<RectTransform>();
                    btnRect.SetParent(cardPanel.transform, false);
                    
                    cardSaveButton = btnObj.AddComponent<Button>();
                    
                    Image btnImg = btnObj.AddComponent<Image>();
                    btnImg.color = new Color(0.2f, 0.6f, 0.2f); // Verde botón

                    btnRect.anchorMin = new Vector2(0.5f, 0f);
                    btnRect.anchorMax = new Vector2(0.5f, 0f);
                    btnRect.pivot = new Vector2(0.5f, 0f);
                    btnRect.anchoredPosition = new Vector2(0f, 60f);
                    btnRect.sizeDelta = new Vector2(180f, 50f);

                    // Texto del Botón
                    GameObject btnTextObj = new GameObject("Text");
                    btnTextObj.layer = uiLayer;
                    
                    RectTransform txtRect = btnTextObj.AddComponent<RectTransform>();
                    txtRect.SetParent(btnObj.transform, false);
                    
                    Text btnText = btnTextObj.AddComponent<Text>();
                    btnText.text = "Guardar";
                    btnText.font = FindDefaultFont();
                    btnText.fontSize = 22;
                    btnText.color = Color.white;
                    btnText.alignment = TextAnchor.MiddleCenter;

                    txtRect.anchorMin = Vector2.zero;
                    txtRect.anchorMax = Vector2.one;
                    txtRect.sizeDelta = Vector2.zero;

                    // Listener del Botón
                    cardSaveButton.onClick.AddListener(SaveCardClicked);
                }
            }

            cardPanel.SetActive(false); // Ocultar por defecto
        }

        private void SaveCardClicked()
        {
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.AddEvidence();
            }
            
            if (cardPanel != null)
            {
                cardPanel.SetActive(false);
            }

            // Avisar al PlayerController que el UI ya no está activo
            var player = FindObjectOfType<PlayerController>();
            if (player != null)
            {
                player.SetUIActive(false);
            }
        }

        public void ShowCard(int cardIndex)
        {
            currentCardIndex = cardIndex;
            
            // Intentar cargar la carta correspondiente de forma segura (soporta Texture2D como fallback)
            string spriteName = "carta" + cardIndex;
            Sprite cardSprite = LoadSpriteFromResources(spriteName);
            
            // Log de diagnóstico
            Debug.Log($"[Tesoros] ShowCard invocado - spriteName: {spriteName}, cardSprite: {(cardSprite != null ? cardSprite.name : "NULL")}, cardImage: {(cardImage != null ? "VÁLIDO" : "NULL")}");

            if (cardSprite != null && cardImage != null)
            {
                cardImage.sprite = cardSprite;
            }
            else
            {
                Debug.LogError("No se pudo cargar el sprite de la carta: " + spriteName + " (cardSprite es null o cardImage es null)");
            }

            if (cardPanel != null)
            {
                cardPanel.SetActive(true);
            }

            // Bloquear la entrada del jugador
            var player = FindObjectOfType<PlayerController>();
            if (player != null)
            {
                player.SetUIActive(true);
            }
        }

        private Sprite LoadSpriteFromResources(string resourcePath)
        {
            // 1. Intentar cargar como Sprite único directamente
            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;

            // 2. Si es tipo "Multiple" (hoja de sprites), intentar cargar todos los sprites y devolver el primero
            Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
            if (sprites != null && sprites.Length > 0)
            {
                return sprites[0];
            }

            // 3. Si la importación es tipo Textura por defecto, cargar como Texture2D y convertir a Sprite en runtime
            Texture2D texture = Resources.Load<Texture2D>(resourcePath);
            if (texture != null)
            {
                return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            }

            return null;
        }

        private Font FindDefaultFont()
        {
            if (feedbackText != null && feedbackText.font != null)
            {
                return feedbackText.font;
            }

            // Buscar cualquier componente Text en la escena para tomar su fuente
            Text[] allTexts = FindObjectsOfType<Text>();
            foreach (var t in allTexts)
            {
                if (t != null && t.font != null)
                {
                    return t.font;
                }
            }

            // Fallbacks
            Font arial = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (arial != null) return arial;

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public void UpdateTreasureKeysUI(int keys)
        {
            if (keysText != null)
            {
                keysText.text = "Llaves: " + keys;
            }
        }

        public void UpdateEvidenceUI(int count)
        {
            if (evidenceText != null)
            {
                evidenceText.text = "Evidencia: " + count + "/3";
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
