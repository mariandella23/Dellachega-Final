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
        public Vector2 posicion;
        public Vector2 tamano;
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

    void Awake()
    {
        rutaArchivo = Path.Combine(Application.dataPath, nombreArchivo);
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

        InstanciarMuroFisico(centro, tamano);
    }

    void InstanciarMuroFisico(Vector2 posicion, Vector2 tamano)
    {
        GameObject nuevoMuro = new GameObject("Muro_Invisible_Interno");
        nuevoMuro.transform.parent = this.transform;
        nuevoMuro.transform.position = posicion;

        BoxCollider2D collider = nuevoMuro.AddComponent<BoxCollider2D>();
        collider.size = tamano;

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

    void GuardarMuros()
    {
        ListaMuros lista = new ListaMuros();
        foreach (var muro in murosCreados)
        {
            if (muro == null) continue;
            BoxCollider2D col = muro.GetComponent<BoxCollider2D>();
            if (col != null)
            {
                MuroData data = new MuroData();
                data.posicion = muro.transform.position;
                data.tamano = col.size;
                lista.muros.Add(data);
            }
        }

        string json = JsonUtility.ToJson(lista, true);
        File.WriteAllText(rutaArchivo, json);
    }

    void CargarMuros()
    {
        foreach (var muro in murosCreados)
        {
            if (muro != null) Destroy(muro);
        }
        murosCreados.Clear();

        if (File.Exists(rutaArchivo))
        {
            string json = File.ReadAllText(rutaArchivo);
            ListaMuros lista = JsonUtility.FromJson<ListaMuros>(json);
            if (lista != null && lista.muros != null)
            {
                foreach (var data in lista.muros)
                {
                    InstanciarMuroFisico(data.posicion, data.tamano);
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
