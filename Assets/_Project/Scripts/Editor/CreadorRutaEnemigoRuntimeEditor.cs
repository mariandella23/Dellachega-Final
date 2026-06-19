using UnityEngine;
using UnityEditor;
using CatacumbasWhitemore;
using System.Collections.Generic;

[CustomEditor(typeof(CreadorRutaEnemigoRuntime))]
[InitializeOnLoad]
public class CreadorRutaEnemigoRuntimeEditor : Editor
{
    private bool modoDibujo = false;

    static CreadorRutaEnemigoRuntimeEditor()
    {
        EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
    }

    private static void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            var creadores = Object.FindObjectsByType<CreadorRutaEnemigoRuntime>(FindObjectsSortMode.None);
            foreach (var creador in creadores)
            {
                if (creador != null)
                {
                    creador.GuardarRuta();
                    Debug.Log($"[AutoSave] Ruta de enemigo de '{creador.name}' guardada automáticamente a JSON antes de Play Mode.");
                }
            }
        }
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        GUILayout.Space(15);

        // Toggle para activar el Modo Dibujo en la escena
        GUI.backgroundColor = modoDibujo ? new Color(0.2f, 0.8f, 0.4f) : Color.white;
        modoDibujo = GUILayout.Toggle(modoDibujo, "Modo Dibujo en Escena (Clic para dibujar)", "Button", GUILayout.Height(35));
        GUI.backgroundColor = Color.white;

        if (modoDibujo)
        {
            EditorGUILayout.HelpBox(
                "Modo Dibujo Activo:\n" +
                "- Haz Clic Izquierdo directamente en la ventana Scene para agregar nuevos puntos.\n" +
                "- Puedes arrastrar los cuadrados amarillos en la escena para mover los puntos existentes.\n" +
                "- Presiona Z para borrar el último punto o Delete para limpiar la ruta (en la ventana de juego o inspector).",
                MessageType.Info
            );
        }

        GUILayout.Space(15);

        // Botón azul para cargar ruta
        GUI.backgroundColor = new Color(0.2f, 0.5f, 0.85f);
        if (GUILayout.Button("Cargar Ruta desde JSON", GUILayout.Height(35)))
        {
            CreadorRutaEnemigoRuntime creador = (CreadorRutaEnemigoRuntime)target;
            if (creador != null)
            {
                creador.CargarRuta();
                if (!Application.isPlaying)
                {
                    EditorUtility.SetDirty(creador.gameObject);
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(creador.gameObject.scene);
                }
            }
        }

        GUILayout.Space(5);

        // Botón naranja para guardar ruta
        GUI.backgroundColor = new Color(0.85f, 0.35f, 0.2f);
        if (GUILayout.Button("Guardar Ruta a JSON", GUILayout.Height(35)))
        {
            CreadorRutaEnemigoRuntime creador = (CreadorRutaEnemigoRuntime)target;
            if (creador != null)
            {
                creador.GuardarRuta();
            }
        }

        GUI.backgroundColor = Color.white;
    }

    private void OnSceneGUI()
    {
        CreadorRutaEnemigoRuntime creador = (CreadorRutaEnemigoRuntime)target;
        if (creador == null) return;

        List<Vector2> puntos = creador.puntosRuta;
        Event e = Event.current;

        // 1. Dibujar tiradores y permitir mover los puntos existentes en la escena
        if (puntos != null && puntos.Count > 0)
        {
            Handles.color = Color.yellow;
            bool cambio = false;

            for (int i = 0; i < puntos.Count; i++)
            {
                Vector3 posPunto = new Vector3(puntos[i].x, puntos[i].y, 0f);

                // Dibujar un tirador de movimiento libre en cada punto de la ruta
                EditorGUI.BeginChangeCheck();
                
                // Usar FreeMoveHandle con un tamaño cómodo para 2D
                float size = HandleUtility.GetHandleSize(posPunto) * 0.15f;
                var fmh_114_21_639174166279427929 = Quaternion.identity; Vector3 nuevaPos = Handles.FreeMoveHandle(
                    posPunto,
                    size,
                    Vector3.zero,
                    Handles.RectangleHandleCap
                );

                if (EditorGUI.EndChangeCheck())
                {
                    Undo.RecordObject(creador, "Mover Punto de Ruta");
                    puntos[i] = new Vector2(nuevaPos.x, nuevaPos.y);
                    cambio = true;
                }

                // Dibujar la numeración del punto
                Handles.Label(posPunto + new Vector3(0.2f, 0.2f, 0f), $"Punto {i}", EditorStyles.boldLabel);
            }

            // Dibujar la línea de interconexión en el editor de escena para previsualización clara
            Vector3[] arrayPuntos = new Vector3[puntos.Count];
            for (int i = 0; i < puntos.Count; i++)
            {
                arrayPuntos[i] = new Vector3(puntos[i].x, puntos[i].y, 0f);
            }

            Handles.color = Color.cyan;
            Handles.DrawAAPolyLine(4f, arrayPuntos);

            if (cambio)
            {
                creador.ActualizarVisualizacion();
                creador.GuardarRuta();
                EditorUtility.SetDirty(creador);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(creador.gameObject.scene);
            }
        }

        // 2. Modo Dibujo: Capturar clics de ratón con Ctrl presionado en Edit Mode
        if (modoDibujo)
        {
            // Evitar la selección predeterminada de objetos en la Scene de Unity al hacer clic
            int controlID = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlID);

            if (e.type == EventType.MouseDown && e.button == 0)
            {
                // Convertir la posición de pantalla del ratón en coordenadas del mundo 2D
                Ray ray = HandleUtility.GUIPointToWorldRay(e.mousePosition);
                Vector2 posMundo = new Vector2(ray.origin.x, ray.origin.y);

                Undo.RecordObject(creador, "Añadir Punto de Ruta");
                puntos.Add(posMundo);
                creador.ActualizarVisualizacion();
                creador.GuardarRuta();

                EditorUtility.SetDirty(creador);
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(creador.gameObject.scene);

                e.Use(); // Consumir el evento para que Unity no intente seleccionar nada más
            }
        }
    }
}
