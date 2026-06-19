using UnityEngine;
using UnityEngine.UI;
using System.Collections;

namespace CatacumbasWhitemore
{
    public class GameUI : MonoBehaviour
    {
        public static GameUI Instance { get; private set; }

        [Header("Referencias de Vidas")]
        [SerializeField] private Image[] lifeLanterns;
        [SerializeField] private Color inactiveColor = new Color(1f, 1f, 1f, 0.2f);

        [Header("Paneles de Juego")]
        [SerializeField] private GameObject gameOverPanel;

        [Header("Mensajes de Feedback")]
        [SerializeField] private Text feedbackText;

        [SerializeField] private Image InputIndicator;
        [SerializeField] private Image InputIndicator1;
        [SerializeField] private Image InputIndicator2;
        [SerializeField] private Image InputIndicator3;

        [Header("Referencias de Stamina (Visual)")]
        [SerializeField] private Image staminaImage;
        [SerializeField] private Sprite[] staminaSprites;
        [SerializeField] private Image staminaBarFill;

        private Image panicBarFill;
        private Text panicText; 

        [Header("Minijuego de Respiración (Nuevos Assets)")]
        [Tooltip("Sprite del icono del pulmón.")]
        [SerializeField] private Sprite lungSprite;
        [Tooltip("Sprite del indicador de tecla (Ej. Barra espaciadora).")]
        [SerializeField] private Sprite spacebarSprite;
        [Tooltip("Sprite que indica CÓMO accionar la tecla (Ej. Mantener/Soltar o un marco rítmico).")]
        [SerializeField] private Sprite actionInstructionSprite;

        // Contenedores internos para la animación
        private GameObject breathingMinigameContainer;
        private Image lungImage;
        private Image spacebarImage;
        private Image actionInstructionImage; // <--- TERCER ASSET

        [Header("Referencias de UI con Imágenes")]
        [SerializeField] private Image[] keyImages;
        [SerializeField] private Image[] evidenceImages;
        [SerializeField] private Vector3 indicatorOffset = new Vector3(0f, -0.5f, 0f);

        public enum InteractType { Ninguno, Escondite, Llave, Cofre, FaltaLlave }
        private Image currentIndicatorImage;

        [Header("Referencias de Tesoros")]
        [SerializeField] private Text keysText;
        [SerializeField] private Text evidenceText;
        [SerializeField] private GameObject cardPanel;
        [SerializeField] private Image cardImage;

        private int currentCardIndex = -1;
        private Coroutine messageCoroutine;

        [Header("Referencias de Peligro")]
        [SerializeField] private Image dangerVignette;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else
            {
                enabled = false;
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            if (!enabled) return;
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (feedbackText != null) feedbackText.text = "";

            if (InputIndicator != null)
            {
                if (InputIndicator2 != null) InputIndicator2.sprite = InputIndicator.sprite;
                InputIndicator.gameObject.SetActive(false);
            }
            if (InputIndicator1 != null) InputIndicator1.gameObject.SetActive(false);
            if (InputIndicator2 != null) InputIndicator2.gameObject.SetActive(false);
            if (InputIndicator3 != null) InputIndicator3.gameObject.SetActive(false);

            InitializeTreasureUI();
        }

        public void UpdateStaminaUI(float fillPercentage, bool isExhausted)
        {
            if (staminaImage != null && staminaSprites != null && staminaSprites.Length > 0)
            {
                int index = Mathf.Clamp(Mathf.RoundToInt(fillPercentage * (staminaSprites.Length - 1)), 0, staminaSprites.Length - 1);
                staminaImage.sprite = staminaSprites[index];
                staminaImage.color = isExhausted ? new Color(1f, 0.4f, 0.4f) : Color.white; 
            }
            if (staminaBarFill != null) staminaBarFill.fillAmount = fillPercentage;
        }

        public void UpdatePanicUI(float fillAmount)
        {
            if (panicBarFill != null) panicBarFill.fillAmount = fillAmount;
            
            if (panicText != null)
            {
                int panicValue = Mathf.RoundToInt(fillAmount * 100f);
                panicText.text = $"Pánico: {panicValue}%";
                
                if (panicValue >= 75) panicText.color = new Color(1f, 0.3f, 0.3f);
                else panicText.color = Color.white;
            }
        }

        // Muestra u oculta todo el contenedor del minijuego
        public void ShowRhythmIndicator(bool show)
        {
            if (breathingMinigameContainer != null) breathingMinigameContainer.SetActive(show);
        }

        // Anima los 3 assets en base a la fase de respiración enviada por el PlayerController
        public void UpdateBreathingIndicator(bool isHoldPhase, float timer, float targetTime)
        {
            if (breathingMinigameContainer != null && breathingMinigameContainer.activeInHierarchy)
            {
                float progress = Mathf.Clamp01(timer / targetTime);
                
                // 1. Animación del Pulmón (Crece inhalando, se achica exhalando)
                if (lungImage != null)
                {
                    float currentScale = isHoldPhase ? Mathf.Lerp(0.8f, 1.2f, progress) : Mathf.Lerp(1.2f, 0.8f, progress);
                    Color currentColor = isHoldPhase ? Color.Lerp(new Color(1f, 1f, 1f, 0.3f), new Color(1f, 1f, 1f, 1f), progress) : Color.Lerp(new Color(1f, 1f, 1f, 1f), new Color(1f, 1f, 1f, 0.3f), progress);
                    
                    lungImage.transform.localScale = new Vector3(currentScale, currentScale, 1f);
                    lungImage.color = currentColor;
                }

                // 2. Animación de la Tecla (Brilla y crece levemente cuando debes mantener)
                if (spacebarImage != null)
                {
                    float spaceScale = isHoldPhase ? 1.2f : 1.0f;
                    Color spaceColor = isHoldPhase ? Color.white : new Color(1f, 1f, 1f, 0.4f);

                    spacebarImage.transform.localScale = Vector3.Lerp(spacebarImage.transform.localScale, new Vector3(spaceScale, spaceScale, 1f), Time.deltaTime * 10f);
                    spacebarImage.color = Color.Lerp(spacebarImage.color, spaceColor, Time.deltaTime * 10f);
                }

                // 3. Animación de la Instrucción (El TERCER asset)
                if (actionInstructionImage != null)
                {
                    // Lo hacemos brillar igual que la tecla para que se destaque
                    Color actionColor = isHoldPhase ? Color.white : new Color(1f, 1f, 1f, 0.4f);
                    actionInstructionImage.color = Color.Lerp(actionInstructionImage.color, actionColor, Time.deltaTime * 10f);
                }
            }
        }

        public void ShowIndicator(InteractType type, bool show)
        {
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

                if (currentIndicatorImage != null) currentIndicatorImage.gameObject.SetActive(true);
            }
        }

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
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            int uiLayer = canvas.gameObject.layer;

            Transform livesContainer = canvas.transform.Find("LivesContainer");
            if (livesContainer != null)
            {
                RectTransform rect = livesContainer.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0f, 1f); 
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(10f, -20f); 
                }
            }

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
            }

            if (cardPanel == null)
            {
                Transform existing = canvas.transform.Find("CardPanel");
                if (existing != null)
                {
                    cardPanel = existing.gameObject;
                    Transform imgTrans = cardPanel.transform.Find("CardImage");
                    cardImage = imgTrans != null ? imgTrans.GetComponent<Image>() : null;
                }
                else
                {
                    cardPanel = new GameObject("CardPanel");
                    cardPanel.layer = uiLayer;
                    RectTransform panelRect = cardPanel.AddComponent<RectTransform>();
                    panelRect.SetParent(canvas.transform, false);
                    panelRect.anchorMin = Vector2.zero;
                    panelRect.anchorMax = Vector2.one;
                    panelRect.sizeDelta = Vector2.zero;
                    Image panelImg = cardPanel.AddComponent<Image>();
                    panelImg.color = new Color(0f, 0f, 0f, 0.85f); 

                    GameObject imgObj = new GameObject("CardImage");
                    imgObj.layer = uiLayer;
                    RectTransform imgRect = imgObj.AddComponent<RectTransform>();
                    imgRect.SetParent(cardPanel.transform, false);
                    cardImage = imgObj.AddComponent<Image>();
                    cardImage.preserveAspect = true;
                }
            }
            cardPanel.SetActive(false); 
            ConfigurarLayoutCardPanel();
            
            Transform existingPanic = canvas.transform.Find("PanicContainer");
            if (existingPanic != null) Destroy(existingPanic.gameObject);

            GameObject panicObj = new GameObject("PanicContainer");
            panicObj.layer = uiLayer;
            RectTransform pRect = panicObj.AddComponent<RectTransform>();
            pRect.SetParent(canvas.transform, false);
            pRect.anchorMin = new Vector2(0.5f, 0f); 
            pRect.anchorMax = new Vector2(0.5f, 0f);
            pRect.pivot = new Vector2(0.5f, 0f);
            pRect.anchoredPosition = new Vector2(0f, 60f); 
            pRect.sizeDelta = new Vector2(180f, 10f); 

            Image bg = panicObj.AddComponent<Image>();
            bg.color = new Color(0.1f, 0.05f, 0.15f, 0.9f); 

            GameObject fillObj = new GameObject("PanicFill");
            fillObj.layer = uiLayer;
            RectTransform fRect = fillObj.AddComponent<RectTransform>();
            fRect.SetParent(panicObj.transform, false);
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = Vector2.zero;
            fRect.offsetMax = Vector2.zero;

            panicBarFill = fillObj.AddComponent<Image>();
            panicBarFill.type = Image.Type.Filled;
            panicBarFill.fillMethod = Image.FillMethod.Horizontal;
            panicBarFill.fillAmount = 0f;
            panicBarFill.color = new Color(0.6f, 0.1f, 0.8f); 

            GameObject textObj = new GameObject("PanicText");
            textObj.layer = uiLayer;
            RectTransform tRect = textObj.AddComponent<RectTransform>();
            tRect.SetParent(panicObj.transform, false);
            tRect.anchorMin = new Vector2(0.5f, 0.5f);
            tRect.anchorMax = new Vector2(0.5f, 0.5f);
            tRect.pivot = new Vector2(0.5f, 0.5f);
            tRect.anchoredPosition = new Vector2(0f, 18f); 
            tRect.sizeDelta = new Vector2(200f, 30f);

            panicText = textObj.AddComponent<Text>();
            panicText.font = FindDefaultFont();
            panicText.fontSize = 14;
            panicText.color = Color.white;
            panicText.alignment = TextAnchor.MiddleCenter;
            panicText.text = "Pánico: 0%";

            // --- NUEVO CONTENEDOR DEL MINIJUEGO DE RESPIRACIÓN ---
            Transform existingBreath = canvas.transform.Find("BreathingMinigame");
            if (existingBreath != null) Destroy(existingBreath.gameObject);
            
            breathingMinigameContainer = new GameObject("BreathingMinigame");
            breathingMinigameContainer.layer = uiLayer;
            RectTransform breathRect = breathingMinigameContainer.AddComponent<RectTransform>();
            breathRect.SetParent(canvas.transform, false);
            breathRect.anchorMin = new Vector2(0.5f, 0.5f);
            breathRect.anchorMax = new Vector2(0.5f, 0.5f);
            breathRect.pivot = new Vector2(0.5f, 0.5f);
            breathRect.anchoredPosition = new Vector2(0f, -20f); 
            breathRect.sizeDelta = new Vector2(100f, 150f); // Ampliado para caber los 3 iconos

            // 1. Objeto del Pulmón (Arriba)
            GameObject lungObj = new GameObject("LungIcon");
            lungObj.layer = uiLayer;
            RectTransform lungRect = lungObj.AddComponent<RectTransform>();
            lungRect.SetParent(breathingMinigameContainer.transform, false);
            lungRect.anchorMin = new Vector2(0.5f, 0.5f);
            lungRect.anchorMax = new Vector2(0.5f, 0.5f);
            lungRect.pivot = new Vector2(0.5f, 0.5f);
            lungRect.anchoredPosition = new Vector2(0f, 35f); 
            lungRect.sizeDelta = new Vector2(60f, 60f);

            lungImage = lungObj.AddComponent<Image>();
            if (lungSprite != null) lungImage.sprite = lungSprite;
            lungImage.color = new Color(1f, 1f, 1f, 0f); 

            // 2. Objeto de la Tecla Espaciadora (Medio)
            GameObject spacebarObj = new GameObject("SpacebarIcon");
            spacebarObj.layer = uiLayer;
            RectTransform spaceRect = spacebarObj.AddComponent<RectTransform>();
            spaceRect.SetParent(breathingMinigameContainer.transform, false);
            spaceRect.anchorMin = new Vector2(0.5f, 0.5f);
            spaceRect.anchorMax = new Vector2(0.5f, 0.5f);
            spaceRect.pivot = new Vector2(0.5f, 0.5f);
            spaceRect.anchoredPosition = new Vector2(0f, -25f); 
            spaceRect.sizeDelta = new Vector2(80f, 30f);

            spacebarImage = spacebarObj.AddComponent<Image>();
            if (spacebarSprite != null) spacebarImage.sprite = spacebarSprite;
            spacebarImage.color = new Color(1f, 1f, 1f, 0f); 

    
            breathingMinigameContainer.SetActive(false);
            // -------------------------------------------------------------

            InitializeDangerVignette(canvas, uiLayer);
        }

        private void ConfigurarLayoutCardPanel()
        {
            if (cardImage != null)
            {
                RectTransform imgRect = cardImage.GetComponent<RectTransform>();
                if (imgRect != null)
                {
                    imgRect.anchorMin = new Vector2(0.5f, 0.5f);
                    imgRect.anchorMax = new Vector2(0.5f, 0.5f);
                    imgRect.pivot = new Vector2(0.5f, 0.5f);
                    imgRect.anchoredPosition = new Vector2(0f, 0f); 
                    imgRect.sizeDelta = new Vector2(340f, 410f); 
                }
            }
        }

        private void InitializeDangerVignette(Canvas canvas, int uiLayer)
        {
            Transform existing = canvas.transform.Find("DangerVignette");
            if (existing != null) Destroy(existing.gameObject);

            GameObject vignetteObj = new GameObject("DangerVignette");
            vignetteObj.layer = uiLayer;
            RectTransform rect = vignetteObj.AddComponent<RectTransform>();
            rect.SetParent(canvas.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            dangerVignette = vignetteObj.AddComponent<Image>();
            dangerVignette.sprite = Resources.Load<Sprite>("red_smoke_vignette");
            dangerVignette.color = new Color(1f, 0.1f, 0.1f, 0f); 
            dangerVignette.raycastTarget = false; 

            vignetteObj.transform.SetAsFirstSibling();
        }

        public void UpdateDangerVignette(float intensity)
        {
            if (dangerVignette != null)
            {
                float alpha = Mathf.Clamp(intensity, 0f, 0.85f);
                dangerVignette.color = new Color(1f, 0.1f, 0.1f, alpha);
            }
        }

        public void SaveEvidence()
        {
            if (LevelManager.Instance != null) LevelManager.Instance.AddEvidence();
            if (cardPanel != null) cardPanel.SetActive(false);

            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.SetUIActive(false);
        }

        public void ShowCard(int cardIndex)
        {
            currentCardIndex = cardIndex;
            string spriteName = "carta" + cardIndex;
            Sprite cardSprite = Resources.Load<Sprite>(spriteName);
            
            if (cardSprite != null && cardImage != null) cardImage.sprite = cardSprite;

            if (cardPanel != null) cardPanel.SetActive(true);

            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.SetUIActive(true);
        }

        private Sprite LoadSpriteFromResources(string resourcePath)
        {
            Sprite sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;

            Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
            if (sprites != null && sprites.Length > 0)
            {
                return sprites[0];
            }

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

            Text[] allTexts = FindObjectsByType<Text>(FindObjectsSortMode.None);
            foreach (var t in allTexts)
            {
                if (t != null && t.font != null)
                {
                    return t.font;
                }
            }

            Font arial = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (arial != null) return arial;

            return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public void UpdateTreasureKeysUI(int keys)
        {
            if (keysText != null) keysText.text = "Llaves: " + keys;
            if (keyImages != null)
            {
                for (int i = 0; i < keyImages.Length; i++)
                {
                    if (keyImages[i] == null) continue;
                    keyImages[i].color = i < keys ? Color.white : new Color(1f, 1f, 1f, 0.2f); 
                }
            }
        }

        public void UpdateEvidenceUI(int count)
        {
            if (evidenceText != null) evidenceText.text = "Evidencia: " + count + "/3";
            if (evidenceImages != null)
            {
                for (int i = 0; i < evidenceImages.Length; i++)
                {
                    if (evidenceImages[i] == null) continue;
                    evidenceImages[i].color = i < count ? Color.white : new Color(1f, 1f, 1f, 0.2f); 
                }
            }
        }

        public void UpdateLivesUI(int currentLives)
        {
            if (lifeLanterns == null) return;
            for (int i = 0; i < lifeLanterns.Length; i++)
            {
                if (lifeLanterns[i] == null) continue;
                lifeLanterns[i].color = i < currentLives ? Color.white : inactiveColor;
            }
        }

        public void ShowGameOverPanel(bool show)
        {
            if (gameOverPanel != null) gameOverPanel.SetActive(show);

            bool hudActive = !show;
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();

            if (canvas != null)
            {
                Transform livesContainer = canvas.transform.Find("LivesContainer");
                if (livesContainer != null) livesContainer.gameObject.SetActive(hudActive);

                Transform statusContainer = canvas.transform.Find("StatusContainer");
                if (statusContainer != null) statusContainer.gameObject.SetActive(hudActive);

                Transform panicContainer = canvas.transform.Find("PanicContainer");
                if (panicContainer != null) panicContainer.gameObject.SetActive(hudActive);

                Transform breathContainer = canvas.transform.Find("BreathingMinigame");
                if (breathContainer != null) breathContainer.gameObject.SetActive(false); 
            }

            Transform staminaBarManual = transform.Find("StaminaBarImage");
            if (staminaBarManual != null) staminaBarManual.gameObject.SetActive(hudActive);
            if (staminaImage != null) staminaImage.gameObject.SetActive(hudActive);
            if (dangerVignette != null) dangerVignette.gameObject.SetActive(hudActive);

            if (show)
            {
                ShowIndicator(InteractType.Ninguno, false);
                if (feedbackText != null) feedbackText.text = "";
            }
        }

        public void ShowFeedbackMessage(string message, float duration = 3f)
        {
            if (feedbackText == null) return;
            if (messageCoroutine != null) StopCoroutine(messageCoroutine);
            messageCoroutine = StartCoroutine(DisplayMessageCoroutine(message, duration));
        }

        private IEnumerator DisplayMessageCoroutine(string message, float duration)
        {
            feedbackText.text = message;
            yield return new WaitForSecondsRealtime(duration); 
            feedbackText.text = "";
        }
    }
}