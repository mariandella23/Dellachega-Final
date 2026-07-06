using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace CatacumbasWhitemore
{
    /// <summary>
    /// Unifica la tipografía de toda la UI del juego (devolución de la rúbrica:
    /// "tipografías dispares y fuera de sistema").
    /// - Pirata One: títulos y encabezados.
    /// - IM Fell English: HUD, botones y mensajes.
    /// Las fuentes viven en Assets/Resources/Fonts y se aplican solas al cargar
    /// cada escena, sin tocar nada en el Inspector.
    /// </summary>
    public static class FontUnifier
    {
        private static Font titleFont;
        private static Font bodyFont;
        private static Font fallbackFont;
        private static bool loaded = false;

        public static Font TitleFont { get { LoadFonts(); return titleFont; } }
        public static Font BodyFont { get { LoadFonts(); return bodyFont; } }

        /// <summary>Fuente del sistema para símbolos (▶) que las góticas no traen.</summary>
        public static Font FallbackFont
        {
            get
            {
                if (fallbackFont == null)
                {
                    try { fallbackFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                    if (fallbackFont == null)
                    {
                        try { fallbackFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
                    }
                }
                return fallbackFont;
            }
        }

        private static void LoadFonts()
        {
            if (loaded) return;
            loaded = true;
            titleFont = Resources.Load<Font>("Fonts/PirataOne-Regular");
            bodyFont = Resources.Load<Font>("Fonts/IMFellEnglish-Regular");

            if (titleFont == null) Debug.LogWarning("[FontUnifier] No se encontró Fonts/PirataOne-Regular en Resources.");
            if (bodyFont == null) Debug.LogWarning("[FontUnifier] No se encontró Fonts/IMFellEnglish-Regular en Resources.");
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Init()
        {
            SceneManager.sceneLoaded += (scene, mode) => ApplyToScene();
            ApplyToScene();
        }

        /// <summary>
        /// Recorre todos los textos de la escena y les asigna la fuente del sistema.
        /// Los textos grandes o con "titulo"/"title" en el nombre usan la de títulos.
        /// </summary>
        public static void ApplyToScene()
        {
            LoadFonts();
            if (bodyFont == null) return;

            Text[] allTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (Text t in allTexts)
            {
                if (t == null) continue;

                // Los punteros ▶ usan un símbolo que estas fuentes no tienen
                if (t.text != null && t.text.Contains("▶")) continue;

                string n = t.name.ToLower();
                bool isTitle = t.fontSize >= 28 || n.Contains("titulo") || n.Contains("title") || n.Contains("header");

                Font target = (isTitle && titleFont != null) ? titleFont : bodyFont;
                if (t.font != target) t.font = target;
            }

            // Nota: los TextMesh (como el puntero ▶ del menú principal) se dejan como
            // están, porque estas fuentes no incluyen ese símbolo y desaparecería.
        }
    }
}
