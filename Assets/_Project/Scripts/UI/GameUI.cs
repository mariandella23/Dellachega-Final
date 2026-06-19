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
        [SerializeField] private Button cardSaveButton;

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

            // Forzar a que todos los indicadores de interacción usen la tecla E (excepto InputIndicator1 que usa R)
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

        // Añadimos un parámetro 'isExhausted' para saber si el jugador se quedó sin aire
        public void UpdateStaminaUI(float fillPercentage, bool isExhausted)
        {
            if (staminaImage != null && staminaSprites != null && staminaSprites.Length > 0)
            {
                // Calculamos qué imagen usar en base al porcentaje (0.0 a 1.0)
                int index = Mathf.Clamp(Mathf.RoundToInt(fillPercentage * (staminaSprites.Length - 1)), 0, staminaSprites.Length - 1);
                
                // Cambiamos el sprite por el correspondiente
                staminaImage.sprite = staminaSprites[index];

                // Efecto visual: Si está exhausto, teñimos la barra de un color rojo/naranja
                if (isExhausted)
                {
                    staminaImage.color = new Color(1f, 0.4f, 0.4f); // Rojo claro
                }
                else
                {
                    staminaImage.color = Color.white; // Color original
                }
            }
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
            Debug.Log($"[GameUI DEBUG] InitializeTreasureUI ejecutándose en '{gameObject.name}' (ID: {gameObject.GetEntityId()})");
            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null)
            {
                canvas = FindFirstObjectByType<Canvas>();
            }
            if (canvas == null)
            {
                Debug.LogError("[GameUI DEBUG] No se encontró ningún Canvas en la escena para crear la interfaz de tesoros.");
                return;
            }
            Debug.Log($"[GameUI DEBUG] Canvas asociado encontrado: '{canvas.gameObject.name}' (ID: {canvas.gameObject.GetEntityId()})");

            int uiLayer = canvas.gameObject.layer;

            // 0. Posicionar el LivesContainer en la esquina superior izquierda si existe
            Transform livesContainer = canvas.transform.Find("LivesContainer");
            if (livesContainer != null)
            {
                RectTransform rect = livesContainer.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0f, 1f); // Top-left
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(10f, -20f); // Un toque más a la izquierda
                    rect.sizeDelta = new Vector2(160f, 80f); // Más angosto para evitar superposición
                    rect.localScale = Vector3.one; // Forzar escala a 1.0 para achicar las linternas gigantes
                    Debug.Log("[GameUI] LivesContainer posicionado en la esquina superior izquierda y escala reseteada a 1.0.");
                }
            }

            // 1. Intentar buscar o crear un contenedor para los textos/imágenes de estado (Top-Right)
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
                
                // NO agregamos el Image component para que sea transparente sin rectángulo de fondo
            }
            else
            {
                // Si existe el Image component (rectángulo de fondo), lo removemos para que sea completamente transparente
                Image existingBg = statusContainer.GetComponent<Image>();
                if (existingBg != null)
                {
                    Destroy(existingBg);
                }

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

            // Eliminar etiquetas de texto previas ("Llaves" y "Cofres") si existen para limpiar la UI
            Transform keysLabel = statusContainer.Find("KeysLabel");
            if (keysLabel != null) Destroy(keysLabel.gameObject);
            
            Transform evidenceLabel = statusContainer.Find("EvidenceLabel");
            if (evidenceLabel != null) Destroy(evidenceLabel.gameObject);

            // 2. Crear las imágenes de llaves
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
                    img.color = new Color(1f, 1f, 1f, 0.2f); // Empezar transparente/apagado
                    keyImages[i] = img;
                }
            }

            // 3. Crear las imágenes de evidencias (cofres)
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
                    img.color = new Color(1f, 1f, 1f, 0.2f); // Empezar transparente/apagado
                    evidenceImages[i] = img;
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
                    imgRect.anchoredPosition = new Vector2(0f, 30f);
                    imgRect.sizeDelta = new Vector2(340f, 410f); // Más compacto para que quepa en pantallas chicas

                    // Crear Botón "Guardar"
                    GameObject btnObj = new GameObject("SaveButton");
                    btnObj.layer = uiLayer;
                    
                    RectTransform btnRect = btnObj.AddComponent<RectTransform>();
                    // Emparentar a cardImage para que se desplace con el pergamino
                    btnRect.SetParent(cardImage.transform, false);
                    
                    cardSaveButton = btnObj.AddComponent<Button>();
                    
                    Image btnImg = btnObj.AddComponent<Image>();
                    btnImg.color = new Color(0.2f, 0.6f, 0.2f); // Verde botón

                    btnRect.anchorMin = new Vector2(0.5f, 0f);
                    btnRect.anchorMax = new Vector2(0.5f, 0f);
                    btnRect.pivot = new Vector2(0.5f, 0.5f);
                    btnRect.anchoredPosition = new Vector2(0f, -30f); // Justo abajo del pergamino, visible
                    btnRect.sizeDelta = new Vector2(140f, 35f); // Botón compacto y estético

                    // Texto del Botón
                    GameObject btnTextObj = new GameObject("Text");
                    btnTextObj.layer = uiLayer;
                    
                    RectTransform txtRect = btnTextObj.AddComponent<RectTransform>();
                    txtRect.SetParent(btnObj.transform, false);
                    
                    Text btnText = btnTextObj.AddComponent<Text>();
                    btnText.text = "Guardar";
                    btnText.font = FindDefaultFont();
                    btnText.fontSize = 16; // Ajustar fuente al tamaño de botón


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
                    imgRect.anchoredPosition = new Vector2(0f, 30f);
                    imgRect.sizeDelta = new Vector2(340f, 410f); // Forzar tamaño compacto en ejecución
                }
            }

            if (cardSaveButton != null && cardImage != null)
            {
                RectTransform btnRect = cardSaveButton.GetComponent<RectTransform>();
                if (btnRect != null)
                {
                    // Forzar que el botón sea hijo de cardImage para que se mueva con ella
                    btnRect.SetParent(cardImage.transform, false);
                    btnRect.anchorMin = new Vector2(0.5f, 0f);
                    btnRect.anchorMax = new Vector2(0.5f, 0f);
                    btnRect.pivot = new Vector2(0.5f, 0.5f);
                    btnRect.anchoredPosition = new Vector2(0f, -30f); // Colocado abajo, visible fuera del pergamino
                    btnRect.sizeDelta = new Vector2(140f, 35f);
                }

                Text btnText = cardSaveButton.GetComponentInChildren<Text>();
                if (btnText != null)
                {
                    btnText.fontSize = 16;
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

            GameObject staminaContainerObj = new GameObject("StaminaContainer");
            staminaContainerObj.layer = uiLayer;
            RectTransform containerRect = staminaContainerObj.AddComponent<RectTransform>();
            containerRect.SetParent(canvas.transform, false);

            // Centrado arriba
            containerRect.anchorMin = new Vector2(0.5f, 1f);
            containerRect.anchorMax = new Vector2(0.5f, 1f);
            containerRect.pivot = new Vector2(0.5f, 1f);
            containerRect.anchoredPosition = new Vector2(0f, -20f); // 20px abajo
            containerRect.sizeDelta = new Vector2(250f, 35f);

            // Cargar los sprites de forma segura
            Sprite frameSprite = LoadSpriteFromResources("cansancio 1"); // El marco/borde vacío
            Sprite fillSprite = LoadSpriteFromResources("cansancio");     // La barra de color original

            // 1. Crear el fondo de color de la barra (detrás de todo, sirve como fondo cuando se vacía)
            GameObject bgObj = new GameObject("StaminaBackground");
            bgObj.layer = uiLayer;
            RectTransform bgRect = bgObj.AddComponent<RectTransform>();
            bgRect.SetParent(containerRect, false);
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            // Padding para que la barra de color encaje perfectamente dentro del área transparente de cansancio 1
            bgRect.offsetMin = new Vector2(16f, 5f);
            bgRect.offsetMax = new Vector2(-16f, -5f);

            Image bgImg = bgObj.AddComponent<Image>();
            if (fillSprite != null)
            {
                bgImg.sprite = fillSprite;
                // Color oscuro apagado para simular la barra vacía
                bgImg.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
            }
            else
            {
                bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
            }

            // 2. Crear el Fill de la barra (la parte con el color brillante que disminuye)
            GameObject fillObj = new GameObject("StaminaBarFill");
            fillObj.layer = uiLayer;
            RectTransform fillRect = fillObj.AddComponent<RectTransform>();
            fillRect.SetParent(bgRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero; // Cubre exactamente al fondo bgRect

            staminaBarFill = fillObj.AddComponent<Image>();
            staminaBarFill.type = Image.Type.Filled;
            staminaBarFill.fillMethod = Image.FillMethod.Horizontal;
            staminaBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;

            if (fillSprite != null)
            {
                staminaBarFill.sprite = fillSprite;
                staminaBarFill.color = Color.white; // Usar color e iluminación original del asset cansancio
            }
            else
            {
                // Fallback de color ámbar si no carga la imagen
                staminaBarFill.color = new Color(0.9f, 0.65f, 0.05f, 1f);
            }

            // 3. Crear el Marco/Borde encima de todo (StaminaFrame) para que tape los bordes del relleno
            GameObject frameObj = new GameObject("StaminaFrame");
            frameObj.layer = uiLayer;
            RectTransform frameRect = frameObj.AddComponent<RectTransform>();
            frameRect.SetParent(containerRect, false);
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero; // Llena todo el contenedor

            Image frameImg = frameObj.AddComponent<Image>();
            if (frameSprite != null)
            {
                frameImg.sprite = frameSprite;
                frameImg.color = Color.white;
            }

            // Añadir un texto que diga "CANSANCIO" encima de la barra
            GameObject labelObj = new GameObject("StaminaLabel");
            labelObj.layer = uiLayer;
            RectTransform labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.SetParent(containerRect, false);
            labelRect.anchorMin = new Vector2(0.5f, 1f);
            labelRect.anchorMax = new Vector2(0.5f, 1f);
            labelRect.pivot = new Vector2(0.5f, 1f);
            labelRect.anchoredPosition = new Vector2(0f, 12f);
            labelRect.sizeDelta = new Vector2(200f, 20f);

            Text labelText = labelObj.AddComponent<Text>();
            labelText.text = "CANSANCIO";
            labelText.font = FindDefaultFont();
            labelText.fontSize = 11;
            labelText.color = new Color(0.9f, 0.9f, 0.9f, 0.9f);
            labelText.alignment = TextAnchor.MiddleCenter;
            
            var outline = labelObj.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1f, -1f);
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
            dangerVignette.color = new Color(1f, 0.1f, 0.1f, 0f); // Rojo, transparente al inicio
            dangerVignette.raycastTarget = false; // Importante para no bloquear clics

            // Colocar detrás del HUD para no tapar los textos
            vignetteObj.transform.SetAsFirstSibling();
        }

        public void UpdateDangerVignette(float intensity)
        {
            if (dangerVignette != null)
            {
                // Limitar intensidad entre 0 y 0.85 (para no tapar el centro de la pantalla del todo)
                float alpha = Mathf.Clamp(intensity, 0f, 0.85f);
                dangerVignette.color = new Color(1f, 0.1f, 0.1f, alpha);
            }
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
            var player = FindFirstObjectByType<PlayerController>();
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
            var player = FindFirstObjectByType<PlayerController>();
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
            Text[] allTexts = FindObjectsByType<Text>(FindObjectsSortMode.None);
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

            if (keyImages != null)
            {
                for (int i = 0; i < keyImages.Length; i++)
                {
                    if (keyImages[i] == null) continue;
                    if (i < keys)
                    {
                        keyImages[i].color = Color.white; // Opaco / colorido
                    }
                    else
                    {
                        keyImages[i].color = new Color(1f, 1f, 1f, 0.2f); // Semi-transparente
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
                        evidenceImages[i].color = Color.white; // Opaco / colorido
                    }
                    else
                    {
                        evidenceImages[i].color = new Color(1f, 1f, 1f, 0.2f); // Semi-transparente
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
