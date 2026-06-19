using UnityEngine;
using System.IO;
using System.Collections.Generic;
using CatacumbasWhitemore;

/// <summary>
/// Permite dibujar la ruta de patrulla del enemigo directamente en tiempo de ejecución o en el editor.
/// Mantén presionado Ctrl Izquierdo y haz clic izquierdo con el ratón para colocar puntos secuenciales de la ruta.
/// Presiona Z para borrar el último punto o Delete para vaciar la ruta.
/// La ruta se guarda automáticamente de forma persistente en un archivo JSON.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class CreadorRutaEnemigoRuntime : MonoBehaviour
{
    [System.Serializable]
    public class RutaData
    {
        public List<Vector2> puntos = new List<Vector2>();
    }

    [Header("Configuración de Guardado")]
    [Tooltip("Nombre del archivo JSON donde se guardará la ruta de patrulla")]
    public string nombreArchivo = "ruta_enemigo.json";

    [Header("Aspecto Visual de la Ruta")]
    public Color colorLineaInicio = Color.cyan;
    public Color colorLineaFin = new Color(0f, 0.5f, 1f, 0.5f);
    public float grosorLinea = 0.08f;

    [HideInInspector]
    public List<Vector2> puntosRuta = new List<Vector2>();
    private LineRenderer lineRenderer;
    private string rutaArchivo;

    private string GetRutaArchivo()
    {
#if UNITY_EDITOR
        string dirResources = Path.Combine(Application.dataPath, "Resources");
        if (!Directory.Exists(dirResources))
        {
            Directory.CreateDirectory(dirResources);
        }
        return Path.Combine(dirResources, nombreArchivo);
#else
        return "";
#endif
    }

    void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        ConfigurarLineRenderer();
        rutaArchivo = GetRutaArchivo();
        CargarRuta();
    }

    void Start()
    {
        // Asegurar la sincronización en el inicio del juego
        CargarRuta();
    }

    private void ConfigurarLineRenderer()
    {
        if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.startWidth = grosorLinea;
        lineRenderer.endWidth = grosorLinea;
        lineRenderer.useWorldSpace = true;
        lineRenderer.sortingOrder = 4; // Dibujarse justo debajo de la ruta en tiempo real del enemigo

        Shader lineShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (lineShader == null) lineShader = Shader.Find("Sprites/Default");
        Material defaultMaterial = new Material(lineShader);
        lineRenderer.material = defaultMaterial;

        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(colorLineaInicio, 0.0f), new GradientColorKey(colorLineaFin, 1.0f) },
            new GradientAlphaKey[] { new GradientAlphaKey(0.8f, 0.0f), new GradientAlphaKey(0.3f, 1.0f) }
        );
        lineRenderer.colorGradient = gradient;
    }

    private bool UsarNuevoInput()
    {
#if UNITY_INPUT_SYSTEM
        return UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Mouse.current != null;
#else
        return false;
#endif
    }

    void Update()
    {
        // Solo permitir dibujar en tiempo de juego si se presiona la tecla Ctrl
        bool useNewInput = UsarNuevoInput();

        if (useNewInput)
        {
#if UNITY_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;

            if (keyboard != null && keyboard.leftCtrlKey.isPressed)
            {
                if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    Vector2 nuevoPunto = ObtenerPosicionRaton(true);
                    AñadirPuntoRuta(nuevoPunto);
                }

                if (keyboard.zKey.wasPressedThisFrame)
                {
                    BorrarUltimoPunto();
                }

                if (keyboard.deleteKey.wasPressedThisFrame)
                {
                    LimpiarRuta();
                }
            }
#endif
        }
        else
        {
            if (Input.GetKey(KeyCode.LeftControl))
            {
                if (Input.GetKeyDown(KeyCode.Mouse0))
                {
                    Vector2 nuevoPunto = ObtenerPosicionRaton(false);
                    AñadirPuntoRuta(nuevoPunto);
                }

                if (Input.GetKeyDown(KeyCode.Z))
                {
                    BorrarUltimoPunto();
                }

                if (Input.GetKeyDown(KeyCode.Delete))
                {
                    LimpiarRuta();
                }
            }
        }
    }

    Vector2 ObtenerPosicionRaton(bool useNewInput)
    {
        Vector2 mousePixelPos = Vector2.zero;
        if (useNewInput)
        {
#if UNITY_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Mouse.current != null)
            {
                mousePixelPos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
            }
#endif
        }
        else
        {
            mousePixelPos = Input.mousePosition;
        }

        if (Camera.main != null)
        {
            Vector3 posMundial = Camera.main.ScreenToWorldPoint(new Vector3(mousePixelPos.x, mousePixelPos.y, 0f));
            return new Vector2(posMundial.x, posMundial.y);
        }
        return Vector2.zero;
    }

    private void AñadirPuntoRuta(Vector2 punto)
    {
        puntosRuta.Add(punto);
        ActualizarVisualizacion();
        GuardarRuta();
        NotificarEnemigo();
    }

    private void BorrarUltimoPunto()
    {
        if (puntosRuta.Count > 0)
        {
            puntosRuta.RemoveAt(puntosRuta.Count - 1);
            ActualizarVisualizacion();
            GuardarRuta();
            NotificarEnemigo();
        }
    }

    private void LimpiarRuta()
    {
        puntosRuta.Clear();
        ActualizarVisualizacion();
        GuardarRuta();
        NotificarEnemigo();
    }

    public void ActualizarVisualizacion()
    {
        if (lineRenderer == null) ConfigurarLineRenderer();
        lineRenderer.positionCount = puntosRuta.Count;
        for (int i = 0; i < puntosRuta.Count; i++)
        {
            lineRenderer.SetPosition(i, new Vector3(puntosRuta[i].x, puntosRuta[i].y, 0f));
        }
    }

    private void NotificarEnemigo()
    {
        // Si el juego está corriendo, notificar al enemigo para que recargue la ruta inmediatamente
        if (Application.isPlaying)
        {
            var patrol = Object.FindFirstObjectByType<EnemyPatrol>();
            if (patrol != null)
            {
                patrol.CargarRutaPatrullaDesdeJson();
            }
        }
    }

    [ContextMenu("Guardar Ruta")]
    public void GuardarRuta()
    {
#if !UNITY_EDITOR
        return;
#else
        string path = GetRutaArchivo();
        if (string.IsNullOrEmpty(path)) return;

        RutaData data = new RutaData();
        data.puntos = new List<Vector2>(puntosRuta);

        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(path, json);
        UnityEditor.AssetDatabase.ImportAsset("Assets/Resources/" + nombreArchivo);
#endif
    }

    [ContextMenu("Cargar Ruta")]
    public void CargarRuta()
    {
        puntosRuta.Clear();
        string json = "";
        string path = GetRutaArchivo();

#if UNITY_EDITOR
        if (File.Exists(path))
        {
            json = File.ReadAllText(path);
        }
#else
        string nombreSinExtension = Path.GetFileNameWithoutExtension(nombreArchivo);
        TextAsset textAsset = Resources.Load<TextAsset>(nombreSinExtension);
        if (textAsset != null)
        {
            json = textAsset.text;
        }
#endif

        if (!string.IsNullOrEmpty(json))
        {
            RutaData data = JsonUtility.FromJson<RutaData>(json);
            if (data != null && data.puntos != null)
            {
                puntosRuta = new List<Vector2>(data.puntos);
            }
        }

        ActualizarVisualizacion();
    }

    public List<Vector2> ObtenerPuntosRuta()
    {
        return new List<Vector2>(puntosRuta);
    }
}
