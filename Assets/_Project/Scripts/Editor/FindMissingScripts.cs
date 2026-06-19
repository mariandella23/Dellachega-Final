using UnityEngine;
using UnityEditor;

namespace CatacumbasWhitemore.Editor
{
    public class FindMissingScripts : EditorWindow
    {
        [MenuItem("Tools/Whitemore/Find Missing Scripts")]
        public static void FindMissing()
        {
            GameObject[] go = Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None);
            int missingCount = 0;

            foreach (GameObject g in go)
            {
                if (g == null) continue;
                Component[] components = g.GetComponents<Component>();
                for (int i = 0; i < components.Length; i++)
                {
                    if (components[i] == null)
                    {
                        missingCount++;
                        Debug.LogWarning($"[MissingScript] El GameObject '{g.name}' tiene un componente con script faltante en el índice {i}.", g);
                    }
                }
            }

            Debug.Log($"[FindMissingScripts] Diagnóstico terminado. Encontrados {missingCount} componentes con scripts perdidos en la escena.");
            
            if (missingCount > 0)
            {
                EditorUtility.DisplayDialog("Scripts Faltantes", 
                    $"Se encontraron {missingCount} componentes con scripts faltantes en la escena.\n\nRevisa la Consola de Unity para ver en qué GameObjects están y poder solucionarlos.", 
                    "Entendido");
            }
            else
            {
                EditorUtility.DisplayDialog("Felicidades", 
                    "No se encontraron componentes con scripts rotos en la escena activa.", 
                    "¡Excelente!");
            }
        }
    }
}
