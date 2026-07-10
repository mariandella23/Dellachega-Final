using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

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
        private Image oilBarFill;
        private GameObject oilContainerObj; 
        private Image InputIndicatorOil; 

        [Header("Minijuego de Zona Segura (Timing Bar)")]
        [SerializeField] private Sprite lungSprite;
        [SerializeField] private Sprite spacebarSprite;

        // Referencias internas del Timing Bar
        private GameObject breathingMinigameContainer;   // Contenedor principal
        private RectTransform timingBarSafeZoneRect;     // La zona verde que se achica
        private RectTransform timingBarCursorRect;       // El cursor que se mueve
        private Image timingBarFeedbackImage;             // Flash verde/rojo al apretar
        private Coroutine feedbackFlashCoroutine;

        // Referencias de los iconos
        private RectTransform lungIconRect;
        private Image lungIconImg;
        private RectTransform spacebarIconRect;
        private Image spacebarIconImg;

        [Header("Referencias de UI con Imágenes")]
        [SerializeField] private Image[] keyImages;
        [SerializeField] private Image[] evidenceImages;
        [SerializeField] private Vector3 indicatorOffset = new Vector3(0f, 1.8f, 0f); // Mostrado sobre la cabeza del jugador

        public enum InteractType { Ninguno, Escondite, Llave, Cofre, FaltaLlave, Aceite }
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

        [Header("Pausa")]
        private bool isPaused = false;
        private GameObject pausePanelObj;
        private GameObject pauseMenuContainer;
        private GameObject pauseSettingsPanel;
        private GameObject pausePointerObj;
        private int pauseSelectedIndex = 0;
        private Image[] pauseButtonImages;
        private GameObject panicContainerObj;

        [Header("Referencias de Notas Nuevas")]
        private GameObject notesPanelObj;
        private Image notesImage;
        private CanvasGroup notesCanvasGroup;
        private System.Action notesCallback;
        private Coroutine notesFadeCoroutine;

        [Header("Ajustes del Botón de Continuar en Notas")]
        [Tooltip("Anclaje horizontal mínimo (0 a 1)")]
        [SerializeField] private float noteButtonAnchorMinX = 0.36f;
        [Tooltip("Anclaje horizontal máximo (0 a 1)")]
        [SerializeField] private float noteButtonAnchorMaxX = 0.64f;
        [Tooltip("Anclaje vertical mínimo (0 a 1)")]
        [SerializeField] private float noteButtonAnchorMinY = 0.15f;
        [Tooltip("Anclaje vertical máximo (0 a 1)")]
        [SerializeField] private float noteButtonAnchorMaxY = 0.27f;
        [Tooltip("Si se activa, el botón de continuar se volverá verde semi-transparente en el juego para poder ver su tamaño y posición exacta para pruebas.")]
        [SerializeField] private bool testShowNoteButtonArea = false;

        private void Awake()
        {
            indicatorOffset = new Vector3(0f, 2.2f, 0f); // Forzar por código para ignorar el guardado de Unity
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

        private void Update()
        {
            // 1. Tecla ESCAPE para Pausar / Despausar / Volver de configuración
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (gameOverPanel != null && gameOverPanel.activeSelf) return;

                if (isPaused)
                {
                    if (pauseSettingsPanel != null && pauseSettingsPanel.activeSelf)
                    {
                        // Si está en configuración, volver al menú de pausa principal
                        MostrarConfiguracionPausa(false);
                    }
                    else
                    {
                        // Si está en el menú de pausa principal, reanudar
                        TogglePauseMenu();
                    }
                }
                else
                {
                    TogglePauseMenu();
                }
            }

            // 2. Tecla ENTER para Seleccionar / Confirmar / Guardar evidencia
            if (Input.GetKeyDown(KeyCode.Return))
            {
                if (gameOverPanel != null && gameOverPanel.activeSelf) return;

                if (isPaused)
                {
                    if (pauseSettingsPanel != null && pauseSettingsPanel.activeSelf)
                    {
                        // Confirmar y salir de configuración
                        MostrarConfiguracionPausa(false);
                    }
                    else
                    {
                        // Ejecutar la opción del menú de pausa seleccionada
                        EjecutarSeleccionPausa();
                    }
                }
                else
                {
                    if (cardPanel != null && cardPanel.activeSelf)
                    {
                        SaveEvidence();
                    }
                }
            }

            // Navegación con teclado (Flechas o W/S) al estar pausado
            if (isPaused && (pauseSettingsPanel == null || !pauseSettingsPanel.activeSelf))
            {
                if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W))
                {
                    pauseSelectedIndex = (pauseSelectedIndex - 1 + 3) % 3;
                    ActualizarSeleccionVisualPausa();
                }
                else if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S))
                {
                    pauseSelectedIndex = (pauseSelectedIndex + 1) % 3;
                    ActualizarSeleccionVisualPausa();
                }
            }
        }

        public void UpdateStaminaUI(float fillPercentage, bool isExhausted)
        {
            if (staminaImage != null && staminaSprites != null && staminaSprites.Length > 0)
            {
                int index = Mathf.Clamp(Mathf.RoundToInt(fillPercentage * (staminaSprites.Length - 1)), 0, staminaSprites.Length - 1);
                staminaImage.sprite = staminaSprites[index];
                staminaImage.color = isExhausted ? new Color(1f, 0.4f, 0.4f) : Color.white; 
            }
            if (staminaBarFill != null)
            {
                staminaBarFill.fillAmount = fillPercentage;
                staminaBarFill.color = isExhausted ? new Color(1f, 0.4f, 0.4f) : Color.white;
            }
        }

        public void UpdatePanicUI(float fillAmount)
        {
            if (panicBarFill != null)
            {
                panicBarFill.fillAmount = fillAmount;
                float panicValue = fillAmount * 100f;
                if (panicValue < 30f)
                {
                    panicBarFill.color = new Color(0.15f, 0.85f, 0.35f); // Verde
                }
                else if (panicValue < 60f)
                {
                    panicBarFill.color = new Color(0.9f, 0.85f, 0.1f); // Amarillo
                }
                else if (panicValue < 85f)
                {
                    panicBarFill.color = new Color(1f, 0.5f, 0.1f); // Naranja
                }
                else
                {
                    panicBarFill.color = new Color(0.9f, 0.15f, 0.15f); // Rojo
                }
            }
            
            if (panicText != null)
            {
                int panicValue = Mathf.RoundToInt(fillAmount * 100f);
                panicText.text = $"Pánico: {panicValue}%";
                
                if (panicValue >= 85) panicText.color = new Color(1f, 0.3f, 0.3f); // Rojo si es crítico
                else panicText.color = Color.white;
            }
        }

        // Muestra u oculta el contenedor del minijuego de zona segura
        public void ShowRhythmIndicator(bool show)
        {
            if (breathingMinigameContainer != null) breathingMinigameContainer.SetActive(show);
        }

        // Actualiza la posición del cursor y el ancho de la zona segura cada frame
        public void UpdateTimingBar(float cursorPos, float safeZoneCenter, float safeZoneWidth)
        {
            if (breathingMinigameContainer == null || !breathingMinigameContainer.activeInHierarchy) return;

            // Mover cursor (0 a 1 mapeado al ancho de la barra)
            if (timingBarCursorRect != null)
            {
                float barWidth = 280f; // Ancho total de la barra en pixels
                float cursorX = Mathf.Lerp(-barWidth * 0.5f, barWidth * 0.5f, cursorPos);
                timingBarCursorRect.anchoredPosition = new Vector2(cursorX, 0f);
            }

            // Actualizar zona segura: posición y ancho
            if (timingBarSafeZoneRect != null)
            {
                float barWidth = 280f;
                float zoneWidth = safeZoneWidth * barWidth;
                float zoneCenterX = Mathf.Lerp(-barWidth * 0.5f, barWidth * 0.5f, safeZoneCenter);
                timingBarSafeZoneRect.sizeDelta = new Vector2(zoneWidth, timingBarSafeZoneRect.sizeDelta.y);
                timingBarSafeZoneRect.anchoredPosition = new Vector2(zoneCenterX - barWidth * 0.5f + zoneWidth * 0.5f - barWidth * 0.5f + barWidth * 0.5f, 0f);
                // Simplificado: centrar la zona en su posición
                timingBarSafeZoneRect.anchoredPosition = new Vector2(zoneCenterX, 0f);
            }

            // ── Micro-animación del Pulmón: Latido/respiración senoidal ──
            if (lungIconRect != null)
            {
                float scale = 1.0f + Mathf.Sin(Time.time * 6f) * 0.08f;
                lungIconRect.localScale = new Vector3(scale, scale, 1f);
            }

            // ── Micro-animación de la Barra Espaciadora: Parpadeo de opacidad suave ──
            if (spacebarIconImg != null)
            {
                float alpha = 0.65f + Mathf.PingPong(Time.time * 2f, 0.35f);
                spacebarIconImg.color = new Color(spacebarIconImg.color.r, spacebarIconImg.color.g, spacebarIconImg.color.b, alpha);
            }
        }

        // Flash rápido de feedback: verde = acertó, rojo = falló
        public void ShowTimingFeedback(bool success)
        {
            if (timingBarFeedbackImage == null) return;
            if (feedbackFlashCoroutine != null) StopCoroutine(feedbackFlashCoroutine);
            feedbackFlashCoroutine = StartCoroutine(FlashFeedback(success));
        }

        private IEnumerator FlashFeedback(bool success)
        {
            timingBarFeedbackImage.color = success
                ? new Color(0.2f, 1f, 0.4f, 0.7f)   // Verde brillante
                : new Color(1f, 0.2f, 0.2f, 0.7f);   // Rojo
            yield return new WaitForSeconds(0.15f);
            timingBarFeedbackImage.color = new Color(0f, 0f, 0f, 0f);
        }

        public void ShowIndicator(InteractType type, bool show)
        {
            if (InputIndicator != null) InputIndicator.gameObject.SetActive(false);
            if (InputIndicator1 != null) InputIndicator1.gameObject.SetActive(false);
            if (InputIndicator2 != null) InputIndicator2.gameObject.SetActive(false);
            if (InputIndicator3 != null) InputIndicator3.gameObject.SetActive(false);
            if (InputIndicatorOil != null) InputIndicatorOil.gameObject.SetActive(false);

            currentIndicatorImage = null;

            if (show)
            {
                switch (type)
                {
                    case InteractType.Escondite: currentIndicatorImage = InputIndicator; break;
                    case InteractType.Llave: currentIndicatorImage = InputIndicator1; break;
                    case InteractType.Cofre: currentIndicatorImage = InputIndicator2; break;
                    case InteractType.FaltaLlave: currentIndicatorImage = InputIndicator3; break;
                    case InteractType.Aceite: currentIndicatorImage = InputIndicatorOil; break; // Mostrar Artboard9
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
            // Cargar los sprites de respirar dinámicamente si no están asignados en el inspector
            if (lungSprite == null || spacebarSprite == null)
            {
                Sprite[] respirarSprites = Resources.LoadAll<Sprite>("respirar anim");
                if (respirarSprites != null)
                {
                    foreach (Sprite s in respirarSprites)
                    {
                        if (s.name == "respirar anim_0" && lungSprite == null) lungSprite = s;
                        if (s.name == "respirar anim_1" && spacebarSprite == null) spacebarSprite = s;
                    }
                }
            }

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            int uiLayer = canvas.gameObject.layer;

            // Eliminar la barra vieja de cuadraditos (StaminaBarImage o similar)
            Transform oldStaminaBar = canvas.transform.Find("StaminaBarImage");
            if (oldStaminaBar != null) Destroy(oldStaminaBar.gameObject);
            
            Transform oldStaminaBar2 = transform.Find("StaminaBarImage");
            if (oldStaminaBar2 != null) Destroy(oldStaminaBar2.gameObject);

            if (staminaImage != null)
            {
                staminaImage.gameObject.SetActive(false);
            }

            // 0. Vidas (Linternas) - Esquina Superior Izquierda
            Transform livesContainer = canvas.transform.Find("LivesContainer");
            if (livesContainer == null)
            {
                GameObject livesObj = new GameObject("LivesContainer");
                livesObj.layer = uiLayer;
                RectTransform rect = livesObj.AddComponent<RectTransform>();
                livesContainer = rect;
                livesContainer.SetParent(canvas.transform, false);
            }
            
            if (livesContainer != null)
            {
                RectTransform rect = livesContainer.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0f, 1f); // Top-left
                    rect.anchorMax = new Vector2(0f, 1f);
                    rect.pivot = new Vector2(0f, 1f);
                    rect.anchoredPosition = new Vector2(20f, -20f); 
                    rect.sizeDelta = new Vector2(220f, 80f);
                    rect.localScale = Vector3.one;
                }

                // Limpiar elementos de linternas viejas si existieran para evitar duplicados
                for (int i = livesContainer.childCount - 1; i >= 0; i--)
                {
                    Destroy(livesContainer.GetChild(i).gameObject);
                }

                // Crear las 3 linternas de vida (ahora más grandes)
                lifeLanterns = new Image[3];
                Sprite lanternSprite = Resources.Load<Sprite>("vida");
                
                for (int i = 0; i < 3; i++)
                {
                    GameObject lanternObj = new GameObject($"Linterna_{i + 1}");
                    lanternObj.layer = uiLayer;
                    RectTransform latRect = lanternObj.AddComponent<RectTransform>();
                    latRect.SetParent(livesContainer, false);
                    
                    latRect.anchorMin = new Vector2(0f, 0.5f);
                    latRect.anchorMax = new Vector2(0f, 0.5f);
                    latRect.pivot = new Vector2(0f, 0.5f);
                    latRect.anchoredPosition = new Vector2(i * 65f, 0f);
                    latRect.sizeDelta = new Vector2(50f, 70f);

                    Image img = lanternObj.AddComponent<Image>();
                    img.sprite = lanternSprite;
                    img.preserveAspect = true;
                    lifeLanterns[i] = img;
                }
            }

            // 1. Llaves y Cofres - Esquina Superior Derecha
            Transform statusContainer = canvas.transform.Find("StatusContainer");
            if (statusContainer == null)
            {
                GameObject containerObj = new GameObject("StatusContainer");
                containerObj.layer = uiLayer;
                RectTransform rect = containerObj.AddComponent<RectTransform>();
                statusContainer = rect;
                statusContainer.SetParent(canvas.transform, false);
            }
            
            if (statusContainer != null)
            {
                RectTransform rect = statusContainer.GetComponent<RectTransform>();
                if (rect != null)
                {
                    rect.anchorMin = new Vector2(0f, 0f); // Margen inferior izquierdo
                    rect.anchorMax = new Vector2(0f, 0f);
                    rect.pivot = new Vector2(0f, 0f);
                    rect.anchoredPosition = new Vector2(20f, 20f);
                    rect.sizeDelta = new Vector2(150f, 80f);
                }

                // Limpiar elementos viejos si existieran
                for (int i = statusContainer.childCount - 1; i >= 0; i--)
                {
                    Destroy(statusContainer.GetChild(i).gameObject);
                }

                // Cargar sprites
                Sprite keySprite = Resources.Load<Sprite>("llave de tesoro");
                Sprite chestSprite = Resources.Load<Sprite>("cofre");

                // Crear las 3 imágenes de llaves
                keyImages = new Image[3];
                for (int i = 0; i < 3; i++)
                {
                    GameObject keyImgObj = new GameObject($"KeyImage_{i}");
                    keyImgObj.layer = uiLayer;
                    RectTransform r = keyImgObj.AddComponent<RectTransform>();
                    r.SetParent(statusContainer, false);
                    r.anchorMin = new Vector2(0f, 0f);
                    r.anchorMax = new Vector2(0f, 0f);
                    r.pivot = new Vector2(0f, 0.5f);
                    r.anchoredPosition = new Vector2(15f + i * 35f, 58f);
                    r.sizeDelta = new Vector2(25f, 25f);

                    Image img = keyImgObj.AddComponent<Image>();
                    img.sprite = keySprite;
                    img.preserveAspect = true;
                    img.color = new Color(1f, 1f, 1f, 0.2f); // Traslúcido / Fantasma
                    keyImages[i] = img;
                }

                // Crear las 3 imágenes de evidencias (cofres)
                evidenceImages = new Image[3];
                for (int i = 0; i < 3; i++)
                {
                    GameObject chestImgObj = new GameObject($"ChestImage_{i}");
                    chestImgObj.layer = uiLayer;
                    RectTransform r = chestImgObj.AddComponent<RectTransform>();
                    r.SetParent(statusContainer, false);
                    r.anchorMin = new Vector2(0f, 0f);
                    r.anchorMax = new Vector2(0f, 0f);
                    r.pivot = new Vector2(0f, 0.5f);
                    r.anchoredPosition = new Vector2(15f + i * 35f, 23f);
                    r.sizeDelta = new Vector2(25f, 25f);

                    Image img = chestImgObj.AddComponent<Image>();
                    img.sprite = chestSprite;
                    img.preserveAspect = true;
                    img.color = new Color(1f, 1f, 1f, 0.2f); // Traslúcido / Fantasma
                    evidenceImages[i] = img;
                }

                // Contadores numéricos al lado de cada fila de íconos (x0, x1, x2...)
                keyCountLabel = CrearContadorHUD("KeyCountLabel", new Vector2(122f, 58f), uiLayer, statusContainer);
                evidenceCountLabel = CrearContadorHUD("EvidenceCountLabel", new Vector2(122f, 23f), uiLayer, statusContainer);
            }

            // 2. Barra de Estamina / Cansancio - Centro Superior
            Transform existingStamina = canvas.transform.Find("StaminaContainer");
            if (existingStamina != null) Destroy(existingStamina.gameObject);

            GameObject staminaContainerObj = new GameObject("StaminaContainer");
            staminaContainerObj.layer = uiLayer;
            RectTransform containerRect = staminaContainerObj.AddComponent<RectTransform>();
            containerRect.SetParent(canvas.transform, false);

            containerRect.anchorMin = new Vector2(0.5f, 1f); // Top-center
            containerRect.anchorMax = new Vector2(0.5f, 1f);
            containerRect.pivot = new Vector2(0.5f, 1f);
            // -34 para que la etiqueta "CANSANCIO" (que sobresale 12px por arriba)
            // quede con el mismo margen de ~20px que el resto del HUD
            containerRect.anchoredPosition = new Vector2(0f, -34f);
            containerRect.sizeDelta = new Vector2(250f, 35f);

            Sprite frameSprite = Resources.Load<Sprite>("cansancio 1"); // El marco/borde vacío
            Sprite fillSprite = Resources.Load<Sprite>("cansancio");     // Relleno de color

            // 2.1 Crear el fondo oscuro de la barra
            GameObject bgObj = new GameObject("StaminaBackground");
            bgObj.layer = uiLayer;
            RectTransform bgRect = bgObj.AddComponent<RectTransform>();
            bgRect.SetParent(containerRect, false);
            bgRect.anchorMin = Vector2.zero;
            bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = new Vector2(16f, 5f);
            bgRect.offsetMax = new Vector2(-16f, -5f);

            Image bgImg = bgObj.AddComponent<Image>();
            if (fillSprite != null)
            {
                bgImg.sprite = fillSprite;
                bgImg.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
            }
            else
            {
                bgImg.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
            }

            // 2.2 Crear el Fill de la barra
            GameObject fillObj = new GameObject("StaminaBarFill");
            fillObj.layer = uiLayer;
            RectTransform fillRect = fillObj.AddComponent<RectTransform>();
            fillRect.SetParent(bgRect, false);
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.sizeDelta = Vector2.zero;

            staminaBarFill = fillObj.AddComponent<Image>();
            staminaBarFill.type = Image.Type.Filled;
            staminaBarFill.fillMethod = Image.FillMethod.Horizontal;
            staminaBarFill.fillOrigin = (int)Image.OriginHorizontal.Left;

            if (fillSprite != null)
            {
                staminaBarFill.sprite = fillSprite;
                staminaBarFill.color = Color.white;
            }
            else
            {
                staminaBarFill.color = new Color(0.9f, 0.65f, 0.05f, 1f);
            }

            // 2.3 Crear el Marco/Borde (cansancio 1)
            GameObject frameObj = new GameObject("StaminaFrame");
            frameObj.layer = uiLayer;
            RectTransform frameRect = frameObj.AddComponent<RectTransform>();
            frameRect.SetParent(containerRect, false);
            frameRect.anchorMin = Vector2.zero;
            frameRect.anchorMax = Vector2.one;
            frameRect.offsetMin = Vector2.zero;
            frameRect.offsetMax = Vector2.zero;

            Image frameImg = frameObj.AddComponent<Image>();
            if (frameSprite != null)
            {
                frameImg.sprite = frameSprite;
                frameImg.color = Color.white;
            }

            // 2.4 Texto de Cansancio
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
            
            Outline outline = labelObj.AddComponent<Outline>();
            outline.effectColor = Color.black;
            outline.effectDistance = new Vector2(1f, -1f);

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
            
            // Buscar y apagar/destruir cualquier objeto viejo de pánico para evitar que aparezca al inicio
            for (int i = canvas.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = canvas.transform.GetChild(i);
                if (child.name.ToLower().Contains("panic"))
                {
                    child.gameObject.SetActive(false);
                    Destroy(child.gameObject);
                }
            }
            // --- BARRA DE PÁNICO SEPARADA (Vuelve a ser independiente) ---
            GameObject panicObj = new GameObject("PanicContainer");
            panicObj.layer = uiLayer;
            RectTransform pRect = panicObj.AddComponent<RectTransform>();
            pRect.SetParent(canvas.transform, false);
            this.panicContainerObj = panicObj;
            pRect.anchorMin = new Vector2(0.5f, 0f); 
            pRect.anchorMax = new Vector2(0.5f, 0f);
            pRect.pivot = new Vector2(0.5f, 0.5f);
            pRect.anchoredPosition = new Vector2(0f, 35f); // Colocada abajo de la barra de respiración
            pRect.sizeDelta = new Vector2(180f, 10f); 

            Image bg = panicObj.AddComponent<Image>();
            bg.color = new Color(0.1f, 0.05f, 0.15f, 0.9f); 

            GameObject panicFillObj = new GameObject("PanicFill");
            panicFillObj.layer = uiLayer;
            RectTransform fRect = panicFillObj.AddComponent<RectTransform>();
            fRect.SetParent(panicObj.transform, false);
            fRect.anchorMin = Vector2.zero;
            fRect.anchorMax = Vector2.one;
            fRect.offsetMin = Vector2.zero;
            fRect.offsetMax = Vector2.zero;

            panicBarFill = panicFillObj.AddComponent<Image>();
            panicBarFill.type = Image.Type.Filled;
            panicBarFill.fillMethod = Image.FillMethod.Horizontal;
            panicBarFill.fillAmount = 0f;
            panicBarFill.color = new Color(0.15f, 0.85f, 0.35f); 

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
            if (panicText.font == null) panicText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            panicText.fontSize = 12;
            panicText.color = Color.white;
            panicText.alignment = TextAnchor.MiddleCenter;
            panicText.text = "Pánico: 0%";

            Outline outlinePanic = textObj.AddComponent<Outline>();
            outlinePanic.effectColor = Color.black;
            outlinePanic.effectDistance = new Vector2(1f, -1f);

            // --- MINIJUEGO DE RESPIRACIÓN (Solo barra oscura, bloque verde y cursor blanco) ---
            Transform existingBreath = canvas.transform.Find("BreathingMinigame");
            if (existingBreath != null) Destroy(existingBreath.gameObject);

            breathingMinigameContainer = new GameObject("BreathingMinigame");
            breathingMinigameContainer.layer = uiLayer;
            RectTransform breathRect = breathingMinigameContainer.AddComponent<RectTransform>();
            breathRect.SetParent(canvas.transform, false);
            breathRect.anchorMin = new Vector2(0.5f, 0f);
            breathRect.anchorMax = new Vector2(0.5f, 0f);
            breathRect.pivot    = new Vector2(0.5f, 0f);
            breathRect.anchoredPosition = new Vector2(0f, 65f); // Centrado-inferior, arriba de la barra de pánico
            breathRect.sizeDelta = new Vector2(300f, 120f);

            // 1. Icono del pulmón
            GameObject lungIconObj = new GameObject("LungIcon");
            lungIconObj.layer = uiLayer;
            lungIconRect = lungIconObj.AddComponent<RectTransform>();
            lungIconRect.SetParent(breathingMinigameContainer.transform, false);
            lungIconRect.anchorMin = new Vector2(0.5f, 0f);
            lungIconRect.anchorMax = new Vector2(0.5f, 0f);
            lungIconRect.pivot     = new Vector2(0.5f, 0.5f);
            lungIconRect.anchoredPosition = new Vector2(-45f, 65f);
            lungIconRect.sizeDelta = new Vector2(40f, 40f);
            lungIconImg = lungIconObj.AddComponent<Image>();
            if (lungSprite != null)
            {
                lungIconImg.sprite = lungSprite;
                lungIconImg.preserveAspect = true;
            }
            else
            {
                Sprite loadedSp = Resources.Load<Sprite>("pulmon");
                if (loadedSp != null) { lungIconImg.sprite = loadedSp; lungIconImg.preserveAspect = true; }
                else lungIconImg.color = new Color(0.75f, 0.3f, 0.85f, 0.9f);
            }

            // 2. Icono de la barra espaciadora
            GameObject spaceIconObj = new GameObject("SpacebarIcon");
            spaceIconObj.layer = uiLayer;
            spacebarIconRect = spaceIconObj.AddComponent<RectTransform>();
            spacebarIconRect.SetParent(breathingMinigameContainer.transform, false);
            spacebarIconRect.anchorMin = new Vector2(0.5f, 0f);
            spacebarIconRect.anchorMax = new Vector2(0.5f, 0f);
            spacebarIconRect.pivot     = new Vector2(0.5f, 0.5f);
            spacebarIconRect.anchoredPosition = new Vector2(35f, 65f);
            spacebarIconRect.sizeDelta = new Vector2(70f, 26f);
            spacebarIconImg = spaceIconObj.AddComponent<Image>();
            if (spacebarSprite != null)
            {
                spacebarIconImg.sprite = spacebarSprite;
                spacebarIconImg.preserveAspect = true;
            }
            else
            {
                spacebarIconImg.color = Color.white;
            }

            // 3. Fondo de la barra
            GameObject barBgObj = new GameObject("TimingBarBG");
            barBgObj.layer = uiLayer;
            RectTransform barBgRect = barBgObj.AddComponent<RectTransform>();
            barBgRect.SetParent(breathingMinigameContainer.transform, false);
            barBgRect.anchorMin = new Vector2(0.5f, 0f);
            barBgRect.anchorMax = new Vector2(0.5f, 0f);
            barBgRect.pivot     = new Vector2(0.5f, 0f);
            barBgRect.anchoredPosition = new Vector2(0f, 0f);
            barBgRect.sizeDelta = new Vector2(280f, 28f);
            Image barBgImg = barBgObj.AddComponent<Image>();
            barBgImg.color = new Color(0.08f, 0.06f, 0.12f, 0.95f);

            // 4. Zona Segura (verde semitransparente)
            GameObject safeZoneObj = new GameObject("SafeZone");
            safeZoneObj.layer = uiLayer;
            RectTransform safeRect = safeZoneObj.AddComponent<RectTransform>();
            safeRect.SetParent(barBgRect, false);
            safeRect.anchorMin = new Vector2(0.5f, 0f);
            safeRect.anchorMax = new Vector2(0.5f, 1f);
            safeRect.pivot     = new Vector2(0.5f, 0.5f);
            safeRect.anchoredPosition = new Vector2(0f, 0f);
            safeRect.sizeDelta = new Vector2(140f, 0f);
            Image safeImg = safeZoneObj.AddComponent<Image>();
            safeImg.color = new Color(0.15f, 0.85f, 0.35f, 0.55f); // Verde semitransparente original
            timingBarSafeZoneRect = safeRect;

            // 5. Cursor (línea blanca vertical que se mueve)
            GameObject cursorObj = new GameObject("Cursor");
            cursorObj.layer = uiLayer;
            RectTransform cursorRect = cursorObj.AddComponent<RectTransform>();
            cursorRect.SetParent(barBgRect, false);
            cursorRect.anchorMin = new Vector2(0.5f, 0f);
            cursorRect.anchorMax = new Vector2(0.5f, 1f);
            cursorRect.pivot     = new Vector2(0.5f, 0.5f);
            cursorRect.anchoredPosition = new Vector2(-140f, 0f);
            cursorRect.sizeDelta = new Vector2(5f, 0f);
            Image cursorImg = cursorObj.AddComponent<Image>();
            cursorImg.color = Color.white; // Blanco
            timingBarCursorRect = cursorRect;

            // 6. Flash de feedback
            GameObject flashObj = new GameObject("FeedbackFlash");
            flashObj.layer = uiLayer;
            RectTransform flashRect = flashObj.AddComponent<RectTransform>();
            flashRect.SetParent(barBgObj.transform, false);
            flashRect.anchorMin = Vector2.zero;
            flashRect.anchorMax = Vector2.one;
            flashRect.offsetMin = Vector2.zero;
            flashRect.offsetMax = Vector2.zero;
            timingBarFeedbackImage = flashObj.AddComponent<Image>();
            timingBarFeedbackImage.color = new Color(0f, 0f, 0f, 0f);
            timingBarFeedbackImage.raycastTarget = false;

            // 7. Texto E para salir (arriba)
            GameObject exitTextObj = new GameObject("ExitInstructionText");
            exitTextObj.layer = uiLayer;
            RectTransform exitTextRect = exitTextObj.AddComponent<RectTransform>();
            exitTextRect.SetParent(breathingMinigameContainer.transform, false);
            exitTextRect.anchorMin = new Vector2(0.5f, 0f);
            exitTextRect.anchorMax = new Vector2(0.5f, 0f);
            exitTextRect.pivot     = new Vector2(0.5f, 0.5f);
            exitTextRect.anchoredPosition = new Vector2(0f, 105f);
            exitTextRect.sizeDelta = new Vector2(280f, 20f);

            Text exitText = exitTextObj.AddComponent<Text>();
            exitText.font = FindDefaultFont();
            if (exitText.font == null) exitText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            exitText.fontSize = 12;
            exitText.color = new Color(0.9f, 0.8f, 0.6f, 0.9f);
            exitText.alignment = TextAnchor.MiddleCenter;
            exitText.text = "Toca E para salir";
            
            Outline outlineExit = exitTextObj.AddComponent<Outline>();
            outlineExit.effectColor = Color.black;
            outlineExit.effectDistance = new Vector2(1f, -1f);

            breathingMinigameContainer.SetActive(false);

            InitializeDangerVignette(canvas, uiLayer);
            InitializePauseUI(canvas, uiLayer);
            InitializeNotesUI(canvas, uiLayer);
            ShowPanicUI(false);

            // Crear dinámicamente el indicador flotante para el aceite (Artboard9_0 arriba y Artboard9_1 abajo)
            GameObject oilIndObj = new GameObject("OilInputIndicator");
            oilIndObj.layer = uiLayer;
            RectTransform oilIndRect = oilIndObj.AddComponent<RectTransform>();
            oilIndRect.SetParent(canvas.transform, false);
            oilIndRect.anchorMin = new Vector2(0.5f, 0.5f);
            oilIndRect.anchorMax = new Vector2(0.5f, 0.5f);
            oilIndRect.pivot = new Vector2(0.5f, 0.5f);
            oilIndRect.sizeDelta = new Vector2(60f, 95f); // Contenedor vertical más alto

            InputIndicatorOil = oilIndObj.AddComponent<Image>();
            InputIndicatorOil.color = new Color(0f, 0f, 0f, 0f); // Contenedor transparente
            InputIndicatorOil.raycastTarget = false;

            // Cargar los sub-sprites de Artboard9
            Sprite[] artboardSprites = Resources.LoadAll<Sprite>("Artboard9");
            Sprite oilPromptTopSprite = null;
            Sprite oilPromptBottomSprite = null;

            if (artboardSprites != null)
            {
                foreach (var s in artboardSprites)
                {
                    if (s.name == "Artboard9_0") oilPromptTopSprite = s;
                    if (s.name == "Artboard9_1") oilPromptBottomSprite = s;
                }
            }

            // 1. Imagen superior: Artboard9_0 (Llenar linterna)
            GameObject topImgObj = new GameObject("OilPromptTop");
            topImgObj.layer = uiLayer;
            RectTransform topRect = topImgObj.AddComponent<RectTransform>();
            topRect.SetParent(oilIndObj.transform, false);
            topRect.anchorMin = new Vector2(0.5f, 1f);
            topRect.anchorMax = new Vector2(0.5f, 1f);
            topRect.pivot = new Vector2(0.5f, 1f);
            topRect.anchoredPosition = new Vector2(0f, 0f); // Alineado al tope superior
            topRect.sizeDelta = new Vector2(52f, 52f);

            Image topImg = topImgObj.AddComponent<Image>();
            if (oilPromptTopSprite != null)
            {
                topImg.sprite = oilPromptTopSprite;
                topImg.preserveAspect = true;
            }
            else
            {
                // Fallback si no encuentra el sub-sprite
                Sprite mainSprite = Resources.Load<Sprite>("Artboard9");
                if (mainSprite != null)
                {
                    topImg.sprite = mainSprite;
                    topImg.preserveAspect = true;
                }
                else
                {
                    topImg.color = new Color(0.9f, 0.6f, 0.1f, 0.8f);
                }
            }

            // 2. Imagen inferior: Tecla E (Artboard9_1)
            GameObject bottomImgObj = new GameObject("OilKeyBottom");
            bottomImgObj.layer = uiLayer;
            RectTransform bottomRect = bottomImgObj.AddComponent<RectTransform>();
            bottomRect.SetParent(oilIndObj.transform, false);
            bottomRect.anchorMin = new Vector2(0.5f, 0f);
            bottomRect.anchorMax = new Vector2(0.5f, 0f);
            bottomRect.pivot = new Vector2(0.5f, 0f);
            bottomRect.anchoredPosition = new Vector2(0f, 0f); // Alineado al fondo inferior
            bottomRect.sizeDelta = new Vector2(35f, 35f);

            Image bottomImg = bottomImgObj.AddComponent<Image>();
            if (oilPromptBottomSprite != null)
            {
                bottomImg.sprite = oilPromptBottomSprite;
                bottomImg.preserveAspect = true;
            }
            else
            {
                // Fallback cargando el sprite asignado a InputIndicator
                if (InputIndicator != null)
                {
                    bottomImg.sprite = InputIndicator.sprite;
                    bottomImg.preserveAspect = true;
                }
                else
                {
                    bottomImg.color = Color.white;
                }
            }

            InputIndicatorOil.gameObject.SetActive(false);

            InitializeOilUI(canvas, uiLayer);
        }

        private void InitializeOilUI(Canvas canvas, int uiLayer)
        {
            Transform existing = canvas.transform.Find("OilContainer");
            if (existing != null) Destroy(existing.gameObject);

            oilContainerObj = new GameObject("OilContainer");
            oilContainerObj.layer = uiLayer;
            RectTransform containerRect = oilContainerObj.AddComponent<RectTransform>();
            containerRect.SetParent(canvas.transform, false);

            containerRect.anchorMin = new Vector2(1f, 1f); // Margen superior derecho
            containerRect.anchorMax = new Vector2(1f, 1f);
            containerRect.pivot = new Vector2(1f, 1f);
            containerRect.anchoredPosition = new Vector2(-20f, -20f);
            containerRect.sizeDelta = new Vector2(190f, 56f);
            containerRect.localScale = Vector3.one;

            // 1. Texto que dice "ACEITE"
            GameObject labelObj = new GameObject("OilLabel");
            labelObj.layer = uiLayer;
            RectTransform labelRect = labelObj.AddComponent<RectTransform>();
            labelRect.SetParent(containerRect, false);
            labelRect.anchorMin = new Vector2(1f, 1f);
            labelRect.anchorMax = new Vector2(1f, 1f);
            labelRect.pivot = new Vector2(1f, 1f);
            labelRect.anchoredPosition = new Vector2(0f, 0f);
            labelRect.sizeDelta = new Vector2(150f, 18f);

            Text labelText = labelObj.AddComponent<Text>();
            labelText.text = "ACEITE";
            labelText.font = FindDefaultFont();
            labelText.fontSize = 13;
            labelText.color = new Color(0.75f, 0.55f, 0.45f, 1f); // Color cobrizo/dorado
            labelText.alignment = TextAnchor.MiddleCenter; // Centrado sobre la barra

            Outline outlineLabel = labelObj.AddComponent<Outline>();
            outlineLabel.effectColor = Color.black;
            outlineLabel.effectDistance = new Vector2(1f, -1f);

            // Cargar los sub-sprites ordenados de la barra de stamina
            Sprite[] loadedSprites = Resources.LoadAll<Sprite>("barra de stamina");
            oilSprites = new Sprite[9];
            if (loadedSprites != null)
            {
                foreach (var s in loadedSprites)
                {
                    for (int i = 0; i < 9; i++)
                    {
                        if (s.name == "barra de stamina_" + i)
                        {
                            oilSprites[i] = s;
                            break;
                        }
                    }
                }
            }

            // 2. Imagen de la barra (Utiliza sprite-swapping)
            GameObject barObj = new GameObject("OilBarImage");
            barObj.layer = uiLayer;
            RectTransform barRect = barObj.AddComponent<RectTransform>();
            barRect.SetParent(containerRect, false);
            barRect.anchorMin = new Vector2(1f, 0f);
            barRect.anchorMax = new Vector2(1f, 0f);
            barRect.pivot = new Vector2(1f, 0f);
            barRect.anchoredPosition = new Vector2(0f, 5f);
            barRect.sizeDelta = new Vector2(150f, 34f); // Ratio 577/130 = 4.43 -> 150 / 4.43 = 33.9f

            oilBarFill = barObj.AddComponent<Image>();
            if (oilSprites != null && oilSprites[8] != null)
            {
                oilBarFill.sprite = oilSprites[8]; // Inicia llena (stamina_8 es llena)
                oilBarFill.color = Color.white;
            }
            else
            {
                oilBarFill.color = new Color(0.9f, 0.6f, 0.1f, 1f);
            }
        }

        // Sub-sprites: _8 = lleno (8 bloques), _0 = vacío (0 bloques)
        private Sprite[] oilSprites;

        public void UpdateOilUI(float currentOil, float maxOil)
        {
            if (oilBarFill != null && oilSprites != null && oilSprites.Length > 8)
            {
                // currentOil va de 0 a 8
                int blocksRemaining = Mathf.Clamp(Mathf.RoundToInt(currentOil), 0, 8);
                int spriteIndex = blocksRemaining; // _8 es llena, _0 es vacía
                
                if (oilSprites[spriteIndex] != null)
                {
                    oilBarFill.sprite = oilSprites[spriteIndex];
                }
            }
        }

        private void ConfigurarLayoutCardPanel()
        {
            if (cardPanel == null) return;

            int uiLayer = cardPanel.layer;

            if (cardImage != null)
            {
                RectTransform imgRect = cardImage.GetComponent<RectTransform>();
                if (imgRect != null)
                {
                    imgRect.anchorMin = new Vector2(0.5f, 0.5f);
                    imgRect.anchorMax = new Vector2(0.5f, 0.5f);
                    imgRect.pivot = new Vector2(0.5f, 0.5f);
                    imgRect.anchoredPosition = new Vector2(0f, 25f); // Centrado levemente arriba
                    imgRect.sizeDelta = new Vector2(280f, 340f); // Achicado para que no se corte por los bordes
                }
            }

            // Crear o buscar el botón de Continuar
            Transform btnTrans = cardPanel.transform.Find("Button_Continue");
            if (btnTrans == null)
            {
                GameObject btnObj = new GameObject("Button_Continue");
                btnObj.layer = uiLayer;
                RectTransform btnRect = btnObj.AddComponent<RectTransform>();
                btnRect.SetParent(cardPanel.transform, false);
                btnRect.anchorMin = new Vector2(0.5f, 0.5f);
                btnRect.anchorMax = new Vector2(0.5f, 0.5f);
                btnRect.pivot = new Vector2(0.5f, 0.5f);
                btnRect.sizeDelta = new Vector2(160f, 40f);
                btnRect.anchoredPosition = new Vector2(0f, -170f); // Posicionado justo debajo de la carta achicada

                // Imagen de fondo del botón (Estilo retro)
                Image btnImg = btnObj.AddComponent<Image>();
                btnImg.color = new Color(0.16f, 0.15f, 0.18f, 1f); // Mismo fondo oscuro de la pausa (#29262d)

                // Borde/Outline del botón
                Outline outline = btnObj.AddComponent<Outline>();
                outline.effectColor = new Color(0.75f, 0.55f, 0.45f, 1f); // Color cobrizo/dorado
                outline.effectDistance = new Vector2(2f, -2f);

                // Componente Button
                Button btn = btnObj.AddComponent<Button>();
                Navigation nav = new Navigation();
                nav.mode = Navigation.Mode.None;
                btn.navigation = nav;

                ColorBlock cb = btn.colors;
                cb.normalColor = new Color(0.16f, 0.15f, 0.18f, 1f);
                cb.highlightedColor = new Color(0.25f, 0.23f, 0.28f, 1f); // Brillar un poco en hover
                cb.pressedColor = new Color(0.1f, 0.09f, 0.11f, 1f);
                cb.selectedColor = new Color(0.16f, 0.15f, 0.18f, 1f);
                btn.colors = cb;

                // Texto del botón
                GameObject txtObj = new GameObject("Text");
                txtObj.layer = uiLayer;
                RectTransform txtRect = txtObj.AddComponent<RectTransform>();
                txtRect.SetParent(btnObj.transform, false);
                txtRect.anchorMin = Vector2.zero;
                txtRect.anchorMax = Vector2.one;
                txtRect.offsetMin = Vector2.zero;
                txtRect.offsetMax = Vector2.zero;

                Text txt = txtObj.AddComponent<Text>();
                txt.text = "CONTINUAR";
                txt.font = FindDefaultFont();
                txt.fontSize = 14;
                txt.color = new Color(0.9f, 0.8f, 0.7f, 1f); // Texto claro / beige
                txt.alignment = TextAnchor.MiddleCenter;

                btn.onClick.AddListener(() => {
                    SaveEvidence();
                });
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

            if (LevelManager.Instance != null && LevelManager.Instance.EvidenceCount >= 3)
            {
                ShowNote("escapar");
            }
            else
            {
                // Reanudar el tiempo del juego al cerrar la carta/pista
                Time.timeScale = 1f;

                var player = FindFirstObjectByType<PlayerController>();
                if (player != null) player.SetUIActive(false);
            }
        }

        public void ShowCard(int cardIndex)
        {
            currentCardIndex = cardIndex;
            string spriteName = "carta" + cardIndex;
            Sprite cardSprite = Resources.Load<Sprite>(spriteName);
            
            if (cardSprite != null && cardImage != null) cardImage.sprite = cardSprite;

            if (cardPanel != null) cardPanel.SetActive(true);

            // Pausar el juego para que el villano no pueda moverse/matarnos
            Time.timeScale = 0f;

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
            // Fuente unificada del sistema visual (IM Fell English)
            if (FontUnifier.BodyFont != null) return FontUnifier.BodyFont;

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

        // Contadores numéricos junto a los íconos de llaves y cofres
        private Text keyCountLabel;
        private Text evidenceCountLabel;

        private Text CrearContadorHUD(string name, Vector2 pos, int uiLayer, Transform parent)
        {
            GameObject obj = new GameObject(name);
            obj.layer = uiLayer;
            RectTransform r = obj.AddComponent<RectTransform>();
            r.SetParent(parent, false);
            r.anchorMin = new Vector2(0f, 0f);
            r.anchorMax = new Vector2(0f, 0f);
            r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(45f, 26f);

            Text t = obj.AddComponent<Text>();
            t.text = "x0";
            t.font = FindDefaultFont();
            t.fontSize = 18;
            t.color = new Color(0.9f, 0.8f, 0.7f, 1f); // Beige claro, como el resto del HUD
            t.alignment = TextAnchor.MiddleLeft;

            Outline o = obj.AddComponent<Outline>();
            o.effectColor = Color.black;
            o.effectDistance = new Vector2(1f, -1f);

            return t;
        }

        public void UpdateTreasureKeysUI(int currentKeys)
        {
            if (keysText != null)
            {
                keysText.text = currentKeys.ToString();
            }
            if (keyImages != null)
            {
                for (int i = 0; i < keyImages.Length; i++)
                {
                    if (keyImages[i] == null) continue;
                    keyImages[i].color = i < currentKeys ? Color.white : new Color(1f, 1f, 1f, 0.2f);
                }
            }
            if (keyCountLabel != null) keyCountLabel.text = "x" + currentKeys;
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
            if (evidenceCountLabel != null) evidenceCountLabel.text = "x" + count;
        }

        public void ShowPanicUI(bool show)
        {
            if (panicContainerObj != null)
            {
                panicContainerObj.SetActive(show);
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

                Transform oilContainer = canvas.transform.Find("OilContainer");
                if (oilContainer != null) oilContainer.gameObject.SetActive(hudActive);

                Transform statusContainer = canvas.transform.Find("StatusContainer");
                if (statusContainer != null) statusContainer.gameObject.SetActive(hudActive);

                Transform panicContainer = canvas.transform.Find("PanicContainer");
                if (panicContainer != null)
                {
                    var player = FindFirstObjectByType<PlayerController>();
                    bool shouldBeActive = hudActive && (player != null && player.IsHiding);
                    panicContainer.gameObject.SetActive(shouldBeActive);
                }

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

        private void InitializePauseUI(Canvas canvas, int uiLayer)
        {
            // 3. Crear Panel de Pausa
            Transform existingPause = canvas.transform.Find("PausePanel");
            if (existingPause != null) Destroy(existingPause.gameObject);

            GameObject pPanelObj = new GameObject("PausePanel");
            pPanelObj.layer = uiLayer;
            RectTransform pausePanelRect = pPanelObj.AddComponent<RectTransform>();
            pausePanelRect.SetParent(canvas.transform, false);
            pausePanelRect.anchorMin = Vector2.zero;
            pausePanelRect.anchorMax = Vector2.one;
            pausePanelRect.offsetMin = Vector2.zero;
            pausePanelRect.offsetMax = Vector2.zero;
            
            Image pausePanelImg = pPanelObj.AddComponent<Image>();
            pausePanelImg.color = new Color(0f, 0f, 0f, 0.75f); // Fondo oscuro traslúcido
            pausePanelImg.raycastTarget = true;
            this.pausePanelObj = pPanelObj;

            // 3.1 Contenedor de Botones de Pausa (Estilo Retro RPG usando la imagen marco_pausa)
            GameObject menuContainerObj = new GameObject("PauseMenuContainer");
            menuContainerObj.layer = uiLayer;
            RectTransform menuContainerRect = menuContainerObj.AddComponent<RectTransform>();
            menuContainerRect.SetParent(pPanelObj.transform, false);
            menuContainerRect.anchorMin = new Vector2(0.5f, 0.5f);
            menuContainerRect.anchorMax = new Vector2(0.5f, 0.5f);
            menuContainerRect.pivot = new Vector2(0.5f, 0.5f);
            menuContainerRect.sizeDelta = new Vector2(450f, 250f); // Tamaño óptimo para la imagen marco_pausa
            this.pauseMenuContainer = menuContainerObj;

            // Fondo del contenedor usando el Sprite cargado desde Assets/Resources/marco_pausa.png
            Image containerImg = menuContainerObj.AddComponent<Image>();
            containerImg.sprite = LoadSpriteFromResources("marco_pausa");
            containerImg.color = Color.white;
            containerImg.preserveAspect = true;

            // Sombra para darle profundidad
            Shadow containerShadow = menuContainerObj.AddComponent<Shadow>();
            containerShadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            containerShadow.effectDistance = new Vector2(5f, -5f);

            // Parche/Cover para tapar la flecha selectora dibujada por defecto en la imagen de fondo
            GameObject coverObj = new GameObject("PointerCover");
            coverObj.layer = uiLayer;
            RectTransform coverRect = coverObj.AddComponent<RectTransform>();
            coverRect.SetParent(menuContainerObj.transform, false);
            coverRect.anchorMin = new Vector2(0.5f, 0.5f);
            coverRect.anchorMax = new Vector2(0.5f, 0.5f);
            coverRect.pivot = new Vector2(0.5f, 0.5f);
            coverRect.anchoredPosition = new Vector2(-92f, 15f); // Tapar exactamente la flecha original
            coverRect.sizeDelta = new Vector2(24f, 24f);

            Image coverImg = coverObj.AddComponent<Image>();
            // Color sólido de fondo de la imagen marco_pausa (#29262d)
            coverImg.color = new Color(0.161f, 0.149f, 0.176f, 1f); 

            // Puntero dinámico (El triángulo selector que se mueve con el mouse)
            GameObject pointerObj = new GameObject("DynamicPointer");
            pointerObj.layer = uiLayer;
            RectTransform pointerRect = pointerObj.AddComponent<RectTransform>();
            pointerRect.SetParent(menuContainerObj.transform, false);
            pointerRect.anchorMin = new Vector2(0.5f, 0.5f);
            pointerRect.anchorMax = new Vector2(0.5f, 0.5f);
            pointerRect.pivot = new Vector2(0.5f, 0.5f);
            pointerRect.sizeDelta = new Vector2(16f, 16f);

            Text pointerTxt = pointerObj.AddComponent<Text>();
            pointerTxt.text = "▶";
            // Fuente del sistema: las góticas del FontUnifier no incluyen el símbolo ▶
            pointerTxt.font = (FontUnifier.FallbackFont != null) ? FontUnifier.FallbackFont : FindDefaultFont();
            pointerTxt.fontSize = 12;
            pointerTxt.color = new Color(0.75f, 0.55f, 0.45f, 1f); // Color cobrizo/dorado
            pointerTxt.alignment = TextAnchor.MiddleCenter;

            this.pausePointerObj = pointerObj;
            pointerObj.SetActive(false); // Inactivo por defecto

            pauseButtonImages = new Image[3];

            // Botones invisibles que se sitúan sobre las opciones dibujadas en la imagen
            pauseButtonImages[0] = CrearBotonPausaInvisible("Button_Resume", new Vector2(0f, 15f), menuContainerObj.transform, () => {
                TogglePauseMenu();
            }, 0, uiLayer);

            pauseButtonImages[1] = CrearBotonPausaInvisible("Button_Config", new Vector2(0f, -25f), menuContainerObj.transform, () => {
                MostrarConfiguracionPausa(true);
            }, 1, uiLayer);

            pauseButtonImages[2] = CrearBotonPausaInvisible("Button_Exit", new Vector2(0f, -65f), menuContainerObj.transform, () => {
                Time.timeScale = 1f; // Restaurar antes de cambiar escena
                SceneManager.LoadScene("Menu");
            }, 2, uiLayer);



            // 3.2 Panel de Configuración de Pausa (Oculto al inicio)
            GameObject settingsPanelObj = new GameObject("PauseSettingsPanel");
            settingsPanelObj.layer = uiLayer;
            RectTransform settingsRect = settingsPanelObj.AddComponent<RectTransform>();
            settingsRect.SetParent(pPanelObj.transform, false);
            settingsRect.anchorMin = Vector2.zero;
            settingsRect.anchorMax = Vector2.one;
            settingsRect.offsetMin = Vector2.zero;
            settingsRect.offsetMax = Vector2.zero;
            this.pauseSettingsPanel = settingsPanelObj;

            // Imagen del fondo del panel de configuración
            Image settingsBg = settingsPanelObj.AddComponent<Image>();
            settingsBg.color = new Color(0.05f, 0.05f, 0.05f, 0.95f);

            // Cargar el sprite "mecanico"
            Sprite mecanicoSprite = Resources.Load<Sprite>("mecanico");
            GameObject tutorialImgObj = new GameObject("TutorialImage");
            tutorialImgObj.layer = uiLayer;
            RectTransform tutRect = tutorialImgObj.AddComponent<RectTransform>();
            tutRect.SetParent(settingsPanelObj.transform, false);
            
            // Ocupa exactamente toda la pantalla completa (1920x1080)
            tutRect.anchorMin = Vector2.zero; 
            tutRect.anchorMax = Vector2.one;
            tutRect.pivot = new Vector2(0.5f, 0.5f);
            tutRect.offsetMin = Vector2.zero;
            tutRect.offsetMax = Vector2.zero;

            Image tutImg = tutorialImgObj.AddComponent<Image>();
            tutImg.sprite = mecanicoSprite;
            tutImg.preserveAspect = false; // Permitir que llene completamente los 1920x1080 px

            // Botón interactivo transparente alineado exactamente sobre el botón "VOLVER AL MENÚ ANTERIOR" dibujado en la imagen
            GameObject backBtnObj = new GameObject("Button_Back_Invisible");
            backBtnObj.layer = uiLayer;
            RectTransform backRect = backBtnObj.AddComponent<RectTransform>();
            backRect.SetParent(settingsPanelObj.transform, false);
            backRect.anchorMin = new Vector2(0.5f, 0.13f); // Alrededor del 13% de la altura de la pantalla
            backRect.anchorMax = new Vector2(0.5f, 0.13f);
            backRect.pivot = new Vector2(0.5f, 0.5f);
            backRect.sizeDelta = new Vector2(240f, 40f);
            backRect.anchoredPosition = Vector2.zero;

            Image backImg = backBtnObj.AddComponent<Image>();
            backImg.color = new Color(1f, 1f, 1f, 0f); // Transparente por defecto

            Button backBtn = backBtnObj.AddComponent<Button>();
            Navigation backNav = new Navigation();
            backNav.mode = Navigation.Mode.None;
            backBtn.navigation = backNav;

            ColorBlock backCb = backBtn.colors;
            backCb.normalColor = new Color(1f, 1f, 1f, 0f);
            backCb.highlightedColor = new Color(1f, 1f, 1f, 0.15f); // Brillo sutil al pasar el mouse
            backCb.pressedColor = new Color(0f, 0f, 0f, 0.3f);      // Oscurece al hacer clic
            backCb.selectedColor = new Color(1f, 1f, 1f, 0f);
            backBtn.colors = backCb;

            backBtn.onClick.AddListener(() => {
                MostrarConfiguracionPausa(false);
            });

            // Empezar inactivo
            settingsPanelObj.SetActive(false);
            pPanelObj.SetActive(false);
        }

        private Image CrearBotonPausaInvisible(
            string name, 
            Vector2 anchoredPos, 
            Transform parent, 
            System.Action onClickAction, 
            int index,
            int uiLayer)
        {
            GameObject optObj = new GameObject(name);
            optObj.layer = uiLayer;
            RectTransform rect = optObj.AddComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = new Vector2(280f, 32f);

            Image img = optObj.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0f); // Invisible

            Button btn = optObj.AddComponent<Button>();
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            ColorBlock cb = btn.colors;
            cb.normalColor = new Color(0f, 0f, 0f, 0f);
            cb.highlightedColor = new Color(1f, 1f, 1f, 0.05f); // Hover sutil
            cb.pressedColor = new Color(0f, 0f, 0f, 0.1f);
            cb.selectedColor = new Color(0f, 0f, 0f, 0f);
            btn.colors = cb;

            btn.onClick.AddListener(() => onClickAction?.Invoke());

            EventTrigger trigger = optObj.AddComponent<EventTrigger>();

            EventTrigger.Entry entryEnter = new EventTrigger.Entry();
            entryEnter.eventID = EventTriggerType.PointerEnter;
            entryEnter.callback.AddListener((data) => {
                pauseSelectedIndex = index;
                ActualizarSeleccionVisualPausa();
            });
            trigger.triggers.Add(entryEnter);

            EventTrigger.Entry entryExit = new EventTrigger.Entry();
            entryExit.eventID = EventTriggerType.PointerExit;
            entryExit.callback.AddListener((data) => {
                // Se mantiene activo en la última selección para estilo retro
            });
            trigger.triggers.Add(entryExit);

            return img;
        }

        private void ActualizarSeleccionVisualPausa()
        {
            if (pausePointerObj == null) return;

            pausePointerObj.SetActive(true);
            RectTransform pRect = pausePointerObj.GetComponent<RectTransform>();
            if (pRect != null)
            {
                float targetY = 15f;
                if (pauseSelectedIndex == 0) targetY = 15f;
                else if (pauseSelectedIndex == 1) targetY = -25f;
                else if (pauseSelectedIndex == 2) targetY = -65f;

                pRect.anchoredPosition = new Vector2(-92f, targetY);
            }

            // Iluminar la opción seleccionada con un brillo suave dorado/naranja retro
            if (pauseButtonImages != null)
            {
                for (int i = 0; i < pauseButtonImages.Length; i++)
                {
                    if (pauseButtonImages[i] != null)
                    {
                        pauseButtonImages[i].color = (i == pauseSelectedIndex) ? new Color(0.9f, 0.75f, 0.6f, 0.18f) : new Color(0f, 0f, 0f, 0f);
                    }
                }
            }
        }

        private void EjecutarSeleccionPausa()
        {
            if (pauseSelectedIndex == 0)
            {
                TogglePauseMenu();
            }
            else if (pauseSelectedIndex == 1)
            {
                MostrarConfiguracionPausa(true);
            }
            else if (pauseSelectedIndex == 2)
            {
                Time.timeScale = 1f; // Restaurar antes de cambiar escena
                SceneManager.LoadScene("Menu");
            }
        }

        private void MostrarConfiguracionPausa(bool show)
        {
            if (pauseMenuContainer != null) pauseMenuContainer.SetActive(!show);
            if (pauseSettingsPanel != null) pauseSettingsPanel.SetActive(show);
            if (pausePointerObj != null) pausePointerObj.SetActive(!show);

            if (!show)
            {
                pauseSelectedIndex = 1; // Volver señalando Configuración
                ActualizarSeleccionVisualPausa();
            }
        }

        public void TogglePauseMenu()
        {
            if (pausePanelObj == null) return;

            isPaused = !isPaused;
            pausePanelObj.SetActive(isPaused);

            if (isPaused)
            {
                MostrarConfiguracionPausa(false);
                pauseSelectedIndex = 0; // Empezar en Reanudar
                ActualizarSeleccionVisualPausa();
            }
            else
            {
                if (pausePointerObj != null) pausePointerObj.SetActive(false);
            }

            Time.timeScale = (isPaused || (cardPanel != null && cardPanel.activeSelf)) ? 0f : 1f;

            var player = FindFirstObjectByType<PlayerController>();
            if (player != null)
            {
                if (isPaused)
                {
                    player.SetUIActive(true);
                }
                else
                {
                    if (cardPanel != null && cardPanel.activeSelf)
                    {
                        player.SetUIActive(true);
                    }
                    else
                    {
                        player.SetUIActive(false);
                    }
                }
            }
        }

        private void InitializeNotesUI(Canvas canvas, int uiLayer)
        {
            Transform existing = canvas.transform.Find("NotesOverlayPanel");
            if (existing != null) Destroy(existing.gameObject);

            notesPanelObj = new GameObject("NotesOverlayPanel");
            notesPanelObj.layer = uiLayer;
            RectTransform panelRect = notesPanelObj.AddComponent<RectTransform>();
            panelRect.SetParent(canvas.transform, false);
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.sizeDelta = Vector2.zero;
            
            Image panelImg = notesPanelObj.AddComponent<Image>();
            panelImg.color = new Color(0f, 0f, 0f, 0.85f); // Fondo oscuro semitransparente

            // Agregar CanvasGroup para control de alpha (fade-in)
            notesCanvasGroup = notesPanelObj.AddComponent<CanvasGroup>();
            notesCanvasGroup.alpha = 0f;

            // Imagen de la nota
            GameObject imgObj = new GameObject("NoteImage");
            imgObj.layer = uiLayer;
            RectTransform imgRect = imgObj.AddComponent<RectTransform>();
            imgRect.SetParent(notesPanelObj.transform, false);
            imgRect.anchorMin = new Vector2(0.5f, 0.5f);
            imgRect.anchorMax = new Vector2(0.5f, 0.5f);
            imgRect.pivot = new Vector2(0.5f, 0.5f);
            imgRect.anchoredPosition = new Vector2(0f, 30f); // Centrado y ligeramente hacia arriba
            imgRect.sizeDelta = new Vector2(500f, 350f); // Tamaño apropiado para la nota

            notesImage = imgObj.AddComponent<Image>();
            notesImage.preserveAspect = true;
            notesImage.raycastTarget = false;

            // Botón de continuar (invisible, se vuelve bloque verde al pasar el cursor)
            GameObject btnObj = new GameObject("Button_NoteContinue");
            btnObj.layer = uiLayer;
            RectTransform btnRect = btnObj.AddComponent<RectTransform>();
            btnRect.SetParent(notesImage.rectTransform, false);
            btnRect.anchorMin = new Vector2(noteButtonAnchorMinX, noteButtonAnchorMinY);
            btnRect.anchorMax = new Vector2(noteButtonAnchorMaxX, noteButtonAnchorMaxY);
            btnRect.pivot = new Vector2(0.5f, 0.5f);
            btnRect.offsetMin = Vector2.zero;
            btnRect.offsetMax = Vector2.zero;

            Image btnImg = btnObj.AddComponent<Image>();
            // Si la opción de prueba está activa, se muestra de color verde semi-transparente
            if (testShowNoteButtonArea)
            {
                btnImg.color = new Color(0f, 1f, 0f, 0.4f);
            }
            else
            {
                btnImg.color = new Color(1f, 1f, 1f, 0f); // Totalmente transparente
            }
            btnImg.raycastTarget = true;

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            btn.transition = Selectable.Transition.None; // Sin transición visual (siempre transparente)
            Navigation nav = new Navigation();
            nav.mode = Navigation.Mode.None;
            btn.navigation = nav;

            btn.onClick.AddListener(OnNotesContinueClicked);

            notesPanelObj.SetActive(false);
        }

        public void ShowNote(string noteSpriteName, System.Action callback = null)
        {
            // Asegurar que el panel esté creado e inicializado
            if (notesPanelObj == null)
            {
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas == null) canvas = FindFirstObjectByType<Canvas>();
                if (canvas != null)
                {
                    InitializeNotesUI(canvas, canvas.gameObject.layer);
                }
            }

            Sprite noteSprite = Resources.Load<Sprite>(noteSpriteName);
            if (noteSprite == null)
            {
                Debug.LogError($"[GameUI] No se pudo cargar el sprite de la nota: {noteSpriteName} en Resources.");
                return;
            }

            if (notesImage != null) notesImage.sprite = noteSprite;
            notesCallback = callback;

            if (notesPanelObj != null && notesImage != null)
            {
                Image panelImg = notesPanelObj.GetComponent<Image>();
                RectTransform imgRect = notesImage.rectTransform;

                if (noteSpriteName == "esconder")
                {
                    // Nota pequeña para esconderse: se ve el fondo del juego detrás
                    if (panelImg != null)
                    {
                        panelImg.color = new Color(0f, 0f, 0f, 0.75f);
                        panelImg.raycastTarget = true;
                    }
                    imgRect.anchorMin = new Vector2(0.5f, 0.5f);
                    imgRect.anchorMax = new Vector2(0.5f, 0.5f);
                    imgRect.pivot = new Vector2(0.5f, 0.5f);
                    imgRect.anchoredPosition = new Vector2(0f, 30f);
                    imgRect.sizeDelta = new Vector2(500f, 350f);
                    imgRect.localScale = Vector3.one; // Escala normal
                }
                else
                {
                    // Notas a pantalla completa (mision, escapar, continuar)
                    if (panelImg != null)
                    {
                        panelImg.color = new Color(0f, 0f, 0f, 1f); // Fondo negro sólido para tapar completamente la escena
                        panelImg.raycastTarget = true;
                    }
                    imgRect.anchorMin = Vector2.zero;
                    imgRect.anchorMax = Vector2.one;
                    imgRect.pivot = new Vector2(0.5f, 0.5f);
                    imgRect.anchoredPosition = Vector2.zero;
                    imgRect.sizeDelta = Vector2.zero;
                    imgRect.localScale = new Vector3(1.08f, 1.08f, 1.08f); // 8% más grande para que tape toda la escena
                }
            }

            if (notesPanelObj != null)
            {
                notesPanelObj.SetActive(true);
                notesPanelObj.transform.SetAsLastSibling(); // Llevar al frente de todo el Canvas
            }

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(null);
            }

            Time.timeScale = 0f;

            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.SetUIActive(true);

            // Detener cualquier animación previa de fade
            if (notesFadeCoroutine != null) StopCoroutine(notesFadeCoroutine);
            notesFadeCoroutine = StartCoroutine(FadeInNotesPanel(1.5f)); // 1.5s fade-in (efecto de disolver)
        }

        private System.Collections.IEnumerator FadeInNotesPanel(float duration)
        {
            if (notesCanvasGroup == null) yield break;

            float elapsed = 0f;
            notesCanvasGroup.alpha = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                notesCanvasGroup.alpha = Mathf.Clamp01(elapsed / duration);
                yield return null;
            }

            notesCanvasGroup.alpha = 1f;
        }

        private void OnNotesContinueClicked()
        {
            if (notesPanelObj != null) notesPanelObj.SetActive(false);

            Time.timeScale = 1f;

            var player = FindFirstObjectByType<PlayerController>();
            if (player != null) player.SetUIActive(false);

            if (notesCallback != null)
            {
                System.Action cb = notesCallback;
                notesCallback = null;
                cb.Invoke();
            }
        }
    }
}