using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(CreadorColisionesRuntime))]
[CanEditMultipleObjects]
[InitializeOnLoad]
public class CreadorColisionesRuntimeEditor : Editor
{
    static CreadorColisionesRuntimeEditor()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            var creadores = Object.FindObjectsByType<CreadorColisionesRuntime>(FindObjectsSortMode.None);
            foreach (var creador in creadores)
            {
                if (creador != null)
                {
                    creador.GuardarMuros();
                    Debug.Log($"[AutoSave] Muros de '{creador.name}' guardados automáticamente a JSON antes de Play Mode.");
                }
            }
        }
    }

    public override void OnInspectorGUI()
    {
        // Dibuja los campos por defecto del script (como Nombre Archivo)
        DrawDefaultInspector();

        GUILayout.Space(15);

        // Botón verde para cargar muros
        GUI.backgroundColor = new Color(0.2f, 0.7f, 0.3f);
        if (GUILayout.Button("Cargar Muros desde JSON", GUILayout.Height(35)))
        {
            foreach (var t in targets)
            {
                CreadorColisionesRuntime creador = (CreadorColisionesRuntime)t;
                if (creador != null)
                {
                    creador.CargarMuros();
                    if (!Application.isPlaying)
                    {
                        EditorUtility.SetDirty(creador.gameObject);
                        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(creador.gameObject.scene);
                    }
                }
            }
        }

        GUILayout.Space(5);

        // Botón naranja para guardar muros
        GUI.backgroundColor = new Color(0.85f, 0.35f, 0.2f);
        if (GUILayout.Button("Guardar Muros a JSON", GUILayout.Height(35)))
        {
            foreach (var t in targets)
            {
                CreadorColisionesRuntime creador = (CreadorColisionesRuntime)t;
                if (creador != null)
                {
                    creador.GuardarMuros();
                }
            }
        }
        
        // Reset color
        GUI.backgroundColor = Color.white;
    }
}
