using UnityEngine;
using System.IO;
using System.Collections.Generic;

/// <summary>
/// Permite dibujar paredes de colisión invisibles directamente en tiempo de ejecución
/// manteniendo presionado Shift Izquierdo y arrastrando el mouse. Las colisiones
/// se guardan automáticamente en un archivo JSON en tu proyecto de forma persistente.
/// </summary>
public class CreadorColisionesRuntime : MonoBehaviour
{
    [System.Serializable]
    public class MuroData
    {
        // Compatibilidad antigua
        public Vector2 posicion;
        public Vector2 tamano;
        public float rotacion;

        // Nuevos campos locales
        public bool usaDatosLocales;
        public Vector2 localPosicion;
        public Vector2 localScale;
        public float localRotacion;
        public Vector2 colSize;
        public Vector2 colOffset;
    }

    [System.Serializable]
    public class ListaMuros
    {
        public List<MuroData> muros = new List<MuroData>();
    }

    [Header("Configuración de Guardado")]
    [Tooltip("Nombre del archivo JSON donde se guardarán las colisiones en Assets/")]
    public string nombreArchivo = "paredes_invisibles.json";

    private Vector2 puntoInicio;
    private bool dibujando = false;
    private string rutaArchivo;
    private List<GameObject> murosCreados = new List<GameObject>();
    private Texture2D texturaLinea;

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
        rutaArchivo = GetRutaArchivo();
        CargarMuros();
    }

    private bool UsarNuevoInput()
    {
#if UNITY_INPUT_SYSTEM
        // Retorna true solo si el nuevo Input System está activo y los dispositivos están inicializados
        return UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Mouse.current != null;
#else
        return false;
#endif
    }

    void Update()
    {
        bool useNewInput = UsarNuevoInput();

        if (useNewInput)
        {
#if UNITY_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;

            if (keyboard != null && keyboard.leftShiftKey.isPressed)
            {
                // Iniciar dibujo (Clic Izquierdo)
                if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                {
                    puntoInicio = ObtenerPosicionRaton(true);
                    dibujando = true;
                }

                // Confirmar dibujo
                if (dibujando && mouse != null && mouse.leftButton.wasReleasedThisFrame)
                {
                    dibujando = false;
                    Vector2 puntoFin = ObtenerPosicionRaton(true);
                    CrearMuroDesdePuntos(puntoInicio, puntoFin);
                    GuardarMuros();
                }

                // Eliminar un muro específico haciendo Clic Derecho sobre él
                if (mouse != null && mouse.rightButton.wasPressedThisFrame)
                {
                    EliminarMuroBajoRaton();
                }

                // Borrar el último muro con la tecla Z
                if (keyboard.zKey.wasPressedThisFrame)
                {
                    BorrarUltimoMuro();
                }

                // Limpiar todo con la tecla Delete
                if (keyboard.deleteKey.wasPressedThisFrame)
                {
                    LimpiarTodosLosMuros();
                }
            }
#endif
        }
        else
        {
            // Viejo Input Manager
            if (Input.GetKey(KeyCode.LeftShift))
            {
                // Iniciar dibujo (Clic Izquierdo)
                if (Input.GetKeyDown(KeyCode.Mouse0))
                {
                    puntoInicio = ObtenerPosicionRaton(false);
                    dibujando = true;
                }

                // Confirmar dibujo
                if (dibujando && Input.GetKeyUp(KeyCode.Mouse0))
                {
                    dibujando = false;
                    Vector2 puntoFin = ObtenerPosicionRaton(false);
                    CrearMuroDesdePuntos(puntoInicio, puntoFin);
                    GuardarMuros();
                }

                // Eliminar un muro específico haciendo Clic Derecho sobre él
                if (Input.GetKeyDown(KeyCode.Mouse1))
                {
                    EliminarMuroBajoRaton();
                }

                // Borrar el último muro con la tecla Z
                if (Input.GetKeyDown(KeyCode.Z))
                {
                    BorrarUltimoMuro();
                }

                // Limpiar todo con la tecla Delete
                if (Input.GetKeyDown(KeyCode.Delete))
                {
                    LimpiarTodosLosMuros();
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

    void CrearMuroDesdePuntos(Vector2 p1, Vector2 p2)
    {
        Vector2 centro = (p1 + p2) / 2f;
        Vector2 tamano = new Vector2(Mathf.Abs(p1.x - p2.x), Mathf.Abs(p1.y - p2.y));

        // Evitar crear muros invisibles extremadamente pequeños
        if (tamano.x < 0.05f || tamano.y < 0.05f) return;

        InstanciarMuroFisicoMundial(centro, tamano);
    }

    public void InstanciarMuroFisico(Vector2 posicion, Vector2 tamano, float rotacion = 0f)
    {
        InstanciarMuroFisicoMundial(posicion, tamano, rotacion);
    }

    void InstanciarMuroFisicoLocal(Vector2 localPosicion, Vector2 localScale, float localRotacion, Vector2 colSize, Vector2 colOffset)
    {
        GameObject nuevoMuro = new GameObject("Muro_Invisible_Interno");
        nuevoMuro.transform.parent = this.transform;
        nuevoMuro.transform.localPosition = localPosicion;
        nuevoMuro.transform.localScale = new Vector3(localScale.x, localScale.y, 1f);
        nuevoMuro.transform.localRotation = Quaternion.Euler(0f, 0f, localRotacion);

        BoxCollider2D collider = nuevoMuro.AddComponent<BoxCollider2D>();
        collider.size = colSize;
        collider.offset = colOffset;

        nuevoMuro.AddComponent<MuroColisionHelper>();
        murosCreados.Add(nuevoMuro);
    }

    void InstanciarMuroFisicoMundial(Vector2 posicion, Vector2 tamano, float rotacion = 0f)
    {
        GameObject nuevoMuro = new GameObject("Muro_Invisible_Interno");
        nuevoMuro.transform.position = posicion;
        nuevoMuro.transform.rotation = Quaternion.Euler(0f, 0f, rotacion);
        nuevoMuro.transform.localScale = Vector3.one;

        nuevoMuro.transform.SetParent(this.transform, true);

        BoxCollider2D collider = nuevoMuro.AddComponent<BoxCollider2D>();
        collider.size = tamano;
        collider.offset = Vector2.zero;

        nuevoMuro.AddComponent<MuroColisionHelper>();
        murosCreados.Add(nuevoMuro);
    }

    void EliminarMuroBajoRaton()
    {
        Vector2 mouseWorldPos = ObtenerPosicionRaton(UsarNuevoInput());
        Collider2D[] hits = Physics2D.OverlapPointAll(mouseWorldPos);

        foreach (var hit in hits)
        {
            if (hit != null && hit.gameObject.name == "Muro_Invisible_Interno" && hit.transform.parent == this.transform)
            {
                murosCreados.Remove(hit.gameObject);
                Destroy(hit.gameObject);
                GuardarMuros();
                Debug.Log("CreadorColisionesRuntime: Muro específico eliminado con clic derecho.");
                break; // Eliminar solo uno a la vez
            }
        }
    }

    void BorrarUltimoMuro()
    {
        if (murosCreados.Count > 0)
        {
            GameObject ultimo = murosCreados[murosCreados.Count - 1];
            murosCreados.RemoveAt(murosCreados.Count - 1);
            Destroy(ultimo);
            GuardarMuros();
            Debug.Log("CreadorColisionesRuntime: Último muro eliminado.");
        }
    }

    void LimpiarTodosLosMuros()
    {
        foreach (var muro in murosCreados)
        {
            if (muro != null) Destroy(muro);
        }
        murosCreados.Clear();
        GuardarMuros();
        Debug.Log("CreadorColisionesRuntime: Todos los muros internos han sido eliminados.");
    }

    [ContextMenu("Guardar Muros")]
    public void GuardarMuros()
    {
#if !UNITY_EDITOR
        // En build no guardamos para evitar excepciones (Application.dataPath no suele ser escribible)
        return;
#else
        string path = GetRutaArchivo();
        if (string.IsNullOrEmpty(path)) return;

        ListaMuros lista = new ListaMuros();
        
        // Buscar dinámicamente en los hijos de este transform en lugar de usar la lista en memoria
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform hijo = transform.GetChild(i);
            if (hijo.gameObject.name == "Muro_Invisible_Interno")
            {
                BoxCollider2D col = hijo.GetComponent<BoxCollider2D>();
                if (col != null)
                {
                    MuroData data = new MuroData();
                    // Compatibilidad antigua
                    data.posicion = hijo.position;
                    data.tamano = col.size * (Vector2)hijo.localScale;
                    data.rotacion = hijo.eulerAngles.z;

                    // Nuevos campos locales
                    data.usaDatosLocales = true;
                    data.localPosicion = hijo.localPosition;
                    data.localScale = hijo.localScale;
                    data.localRotacion = hijo.localRotation.eulerAngles.z;
                    data.colSize = col.size;
                    data.colOffset = col.offset;

                    lista.muros.Add(data);
                }
            }
        }

        string json = JsonUtility.ToJson(lista, true);
        File.WriteAllText(path, json);
        UnityEditor.AssetDatabase.ImportAsset("Assets/Resources/" + nombreArchivo);
#endif
    }

    [ContextMenu("Cargar Muros")]
    public void CargarMuros()
    {
        // Encontrar y destruir todos los hijos llamados "Muro_Invisible_Interno" de forma segura tanto en Play como en Edit Mode
        List<GameObject> aDestruir = new List<GameObject>();
        for (int i = 0; i < transform.childCount; i++)
        {
            GameObject hijo = transform.GetChild(i).gameObject;
            if (hijo.name == "Muro_Invisible_Interno")
            {
                aDestruir.Add(hijo);
            }
        }

        foreach (var hijo in aDestruir)
        {
            if (Application.isPlaying)
                Destroy(hijo);
            else
                DestroyImmediate(hijo);
        }
        murosCreados.Clear();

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
        else
        {
            Debug.LogError("CreadorColisionesRuntime: ¡No se encontró el archivo de colisiones " + nombreSinExtension + " en Resources!");
        }
#endif

        if (!string.IsNullOrEmpty(json))
        {
            ListaMuros lista = JsonUtility.FromJson<ListaMuros>(json);
            if (lista != null && lista.muros != null)
            {
                foreach (var data in lista.muros)
                {
                    if (data.usaDatosLocales)
                    {
                        InstanciarMuroFisicoLocal(data.localPosicion, data.localScale, data.localRotacion, data.colSize, data.colOffset);
                    }
                    else
                    {
                        InstanciarMuroFisicoMundial(data.posicion, data.tamano, data.rotacion);
                    }
                }
                Debug.Log("CreadorColisionesRuntime: Cargadas " + lista.muros.Count + " paredes interiores invisibles.");
            }
        }
    }

    // Dibujar la caja roja de previsualización en tiempo real
    void OnGUI()
    {
        if (dibujando)
        {
            Vector3 posInicioScreen = Camera.main != null ? Camera.main.WorldToScreenPoint(puntoInicio) : Vector3.zero;
            Vector2 mousePixelPos = Vector2.zero;

            if (UsarNuevoInput())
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

            float x1 = posInicioScreen.x;
            float y1 = Screen.height - posInicioScreen.y;
            float x2 = mousePixelPos.x;
            float y2 = Screen.height - mousePixelPos.y;

            Rect rect = new Rect(Mathf.Min(x1, x2), Mathf.Min(y1, y2), Mathf.Abs(x1 - x2), Mathf.Abs(y1 - y2));

            if (texturaLinea == null)
            {
                texturaLinea = new Texture2D(1, 1);
                texturaLinea.SetPixel(0, 0, new Color(1f, 0f, 0f, 0.4f)); // Rojo semitransparente
                texturaLinea.Apply();
            }

            GUI.skin.box.normal.background = texturaLinea;
            GUI.Box(rect, "");
        }
    }
}
