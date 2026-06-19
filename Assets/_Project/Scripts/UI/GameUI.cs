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

        [Header("Referencias de Stamina (Visual)")]
        [Tooltip("El componente Image de UI que mostrará la barra.")]
        [SerializeField] private Image staminaImage;

        [Tooltip("Arrastra aquí los recortes de tu barra (0 = vacía, el último = llena).")]
        [SerializeField] private Sprite[] staminaSprites;

        [Header("Referencias de UI con Imágenes")]
        [SerializeField] private Image[] keyImages;
        [SerializeField] private Image[] evidenceImages;
        [Tooltip("Desplazamiento del indicador respecto a la posición del jugador.")]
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

        [Header("Referencias de Cansancio (Stamina)")]
        [SerializeField] private Image staminaBarFill;

        [Header("Referencias de Peligro")]
        [SerializeField] private Image dangerVignette;

        private void Awake()
        {
            Debug.Log($"[GameUI DEBUG] Awake invocado en GameObject: '{gameObject.name}' (ID: {gameObject.GetEntityId()}), Instance actual: {(Instance != null ? $"'{Instance.gameObject.name}' (ID: {Instance.gameObject.GetEntityId()})" : "NULL")}");
            if (Instance == null)
            {
                Instance = this;
                Debug.Log($"[GameUI DEBUG] Instance asignado a '{gameObject.name}' (ID: {gameObject.GetEntityId()})");
            }
            else
            {
                Debug.Log($"[GameUI DEBUG] Duplicado detectado en '{gameObject.name}' (ID: {gameObject.GetEntityId()}). Desactivando y destruyendo.");
                enabled = false;
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            Debug.Log($"[GameUI DEBUG] Start invocado en GameObject: '{gameObject.name}' (ID: {gameObject.GetEntityId()}), enabled: {enabled}");
            if (!enabled) return;

            if (gameOverPanel != null)
            {
                gameOverPanel.SetActive(false);
            }

            if (feedbackText != null)
            {
                feedbackText.text = "";
            }

            if (InputIndicator != null)
            {
                if (InputIndicator2 != null) InputIndicator2.sprite = InputIndicator.sprite;
            }

            if (InputIndicator != null) InputIndicator.gameObject.SetActive(false);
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

                if (isExhausted)
                {
                    staminaImage.color = new Color(1f, 0.4f, 0.4f); 
                }
                else
                {
                    staminaImage.color = Color.white; 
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

                if (currentIndicatorImage != null)
                {
                    currentIndicatorImage.gameObject.SetActive(true);
                }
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
            Debug.Log($"[GameUI DEBUG] InitializeTreasureUI ejecutándose en '{gameObject.name}' (ID: {gameObject.GetEntityId()})");
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            
            if (canvas == null)
            {
                Debug.LogError("[GameUI DEBUG] No se encontró ningún Canvas en la escena para crear la interfaz de tesoros.");
                return;
            }
            Debug.Log($"[GameUI DEBUG] Canvas asociado encontrado: '{canvas.gameObject.name}' (ID: {canvas.gameObject.GetEntityId()})");

            int uiLayer = canvas.gameObject.layer;

            // 0. Vidas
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
                    rect.sizeDelta = new Vector2(160f, 80f); 
                    rect.localScale = Vector3.one; 
                    Debug.Log("[GameUI] LivesContainer posicionado.");
                }
            }

            // 1. Status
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
                rect.sizeDelta = new Vector2(120f, 75f);
            }
            else
            {
                Image existingBg = statusContainer.GetComponent<Image>();
                if (existingBg != null) Destroy(existingBg);

                RectTransform rect = statusContainer.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(1f, 1f);
                    rect.anchorMax = new Vector2(1f, 1f);
                    rect.pivot = new Vector2(1f, 1f);
                    rect.anchoredPosition = new Vector2(-20f, -20f);
                    rect.sizeDelta = new Vector2(120f, 75f);
                }
            }

            Transform keysLabel = statusContainer.Find("KeysLabel");
            if (keysLabel != null) Destroy(keysLabel.gameObject);
            
            Transform evidenceLabel = statusContainer.Find("EvidenceLabel");
            if (evidenceLabel != null) Destroy(evidenceLabel.gameObject);

            // 2. Llaves
            if (keyImages == null || keyImages.Length == 0)
            {
                keyImages = new Image[3];
                Sprite keySprite = Resources.Load<Sprite>("llave de tesoro");
                if (keySprite == null)
                {
                    Texture2D tex = Resources.Load<Texture2D>("llave de tesoro");
                    if (tex != null) keySprite = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), new Vector2(0.5f, 0.5f));
                }

                for (int i = 0; i < 3; i++)
                {
                    GameObject keyImgObj = new GameObject($"KeyImage_{i}");
                    keyImgObj.layer = uiLayer;
                    RectTransform r = keyImgObj.AddComponent<RectTransform>();
                    r.SetParent(statusContainer, false);
                    r.anchorMin = new Vector2(0f, 1f);
                    r.anchorMax = new Vector2(0f, 1f);
                    r.pivot = new Vector2(0.5f, 0.5f);
                    r.anchoredPosition = new Vector2(25f + i * 35f, -20f);
                    r.sizeDelta = new Vector2(25f, 25f);

                    Image img = keyImgObj.AddComponent<Image>();
                    img.sprite = keySprite;
                    img.preserveAspect = true;
                    img.color = new Color(1f, 1f, 1f, 0.2f); 
                    keyImages[i] = img;
                }
            }

            // 3. Cofres
            if (evidenceImages == null || evidenceImages.Length == 0)
            {
                evidenceImages = new Image[3];
                Sprite chestSprite = Resources.Load<Sprite>("cofre");
                if (chestSprite == null)
                {
                    Texture2D tex = Resources.Load<Texture2D>("cofre");
                    if (tex != null) chestSprite = Sprite.Create(tex, new Rect(0,0,tex.width,tex.height), new Vector2(0.5f, 0.5f));
                }

                for (int i = 0; i < 3; i++)
                {
                    GameObject chestImgObj = new GameObject($"ChestImage_{i}");
                    chestImgObj.layer = uiLayer;
                    RectTransform r = chestImgObj.AddComponent<RectTransform>();
                    r.SetParent(statusContainer, false);
                    r.anchorMin = new Vector2(0f, 1f);
                    r.anchorMax = new Vector2(0f, 1f);
                    r.pivot = new Vector2(0.5f, 0.5f);
                    r.anchoredPosition = new Vector2(25f + i * 35f, -55f);
                    r.sizeDelta = new Vector2(16f, 16f);

                    Image img = chestImgObj.AddComponent<Image>();
                    img.sprite = chestSprite;
                    img.preserveAspect = true;
                    img.color = new Color(1f, 1f, 1f, 0.2f); 
                    evidenceImages[i] = img;
                }
            }

            // 4. Panel de Cartas (Cofres)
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
                    
                    // Si quedó un botón viejo en la escena, lo destruimos
                    Transform btnTrans = cardPanel.transform.Find("SaveButton");
                    if (btnTrans != null) Destroy(btnTrans.gameObject);
                }
                else
                {
                    Debug.Log("[GameUI DEBUG] Creando nuevo CardPanel sin botones...");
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
                    
                    imgRect.anchorMin = new Vector2(0.5f, 0.5f);
                    imgRect.anchorMax = new Vector2(0.5f, 0.5f);
                    imgRect.pivot = new Vector2(0.5f, 0.5f);
                    imgRect.anchoredPosition = new Vector2(0f, 0f); // Centrado perfecto
                    imgRect.sizeDelta = new Vector2(340f, 410f); 
                }
            }

            cardPanel.SetActive(false); 

            // 5. Crear UI de Cansancio (Stamina)
            InitializeStaminaUI(canvas, uiLayer);

            // 6. Crear UI de Peligro (Vignette de humo rojo)
            InitializeDangerVignette(canvas, uiLayer);

            // 7. Configurar layout de CardPanel de forma robusta
            ConfigurarLayoutCardPanel();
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

        private void InitializeStaminaUI(Canvas canvas, int uiLayer)
        {
            Transform existing = canvas.transform.Find("StaminaContainer");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }
        }

        public void UpdateStaminaUI(float fillAmount)
        {
            if (staminaBarFill != null)
            {
                staminaBarFill.fillAmount = fillAmount;
            }
        }

        private void InitializeDangerVignette(Canvas canvas, int uiLayer)
        {
            Transform existing = canvas.transform.Find("DangerVignette");
            if (existing != null)
            {
                Destroy(existing.gameObject);
            }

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
            dangerVignette.sprite = LoadSpriteFromResources("red_smoke_vignette");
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

        // --- AHORA ES PÚBLICA PARA QUE EL JUGADOR LA LLAME CON 'R' ---
        public void SaveEvidence()
        {
            if (LevelManager.Instance != null)
            {
                LevelManager.Instance.AddEvidence();
            }
            
            if (cardPanel != null)
            {
                cardPanel.SetActive(false);
            }

            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                player.SetUIActive(false);
            }
        }

        public void ShowCard(int cardIndex)
        {
            currentCardIndex = cardIndex;
            
            string spriteName = "carta" + cardIndex;
            Sprite cardSprite = LoadSpriteFromResources(spriteName);
            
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

            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                player.SetUIActive(true);
            }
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
            if (keysText != null)
            {
                keysText.text = "Llaves: " + keys;
            }

            if (keyImages != null)
            {
                for (int i = 0; i < keyImages.Length; i++)
                {
                    if (keyImages[i] == null) continue;
                    if (i < keys)
                    {
                        keyImages[i].color = Color.white; 
                    }
                    else
                    {
                        keyImages[i].color = new Color(1f, 1f, 1f, 0.2f); 
                    }
                }
            }
        }

        public void UpdateEvidenceUI(int count)
        {
            if (evidenceText != null)
            {
                evidenceText.text = "Evidencia: " + count + "/3";
            }

            if (evidenceImages != null)
            {
                for (int i = 0; i < evidenceImages.Length; i++)
                {
                    if (evidenceImages[i] == null) continue;
                    if (i < count)
                    {
                        evidenceImages[i].color = Color.white; 
                    }
                    else
                    {
                        evidenceImages[i].color = new Color(1f, 1f, 1f, 0.2f); 
                    }
                }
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
                    lifeLanterns[i].color = Color.white;
                }
                else
                {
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

            bool hudActive = !show;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();

            if (canvas != null)
            {
                Transform livesContainer = canvas.transform.Find("LivesContainer");
                if (livesContainer != null) livesContainer.gameObject.SetActive(hudActive);

                Transform statusContainer = canvas.transform.Find("StatusContainer");
                if (statusContainer != null) statusContainer.gameObject.SetActive(hudActive);

                Transform staminaContainer = canvas.transform.Find("StaminaContainer");
                if (staminaContainer != null) staminaContainer.gameObject.SetActive(hudActive);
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

            if (messageCoroutine != null)
            {
                StopCoroutine(messageCoroutine);
            }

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