using UnityEditor;
using UnityEngine;
using System.IO;

namespace CatacumbasWhitemore.Editor
{
    public class Builder
    {
        [MenuItem("Tools/Whitemore/Export Game (D:\\GOOGLE-Y-YO-build)")]
        public static void BuildWindows()
        {
            Debug.Log("[Builder] Iniciando compilación del juego para Windows Standalone...");

            // Definir las escenas en el orden correcto de juego
            string[] scenes = new string[]
            {
                "Assets/Scenes/Menu.unity",
                "Assets/Scenes/juego.unity",
                "Assets/Scenes/Final.unity"
            };

            // Carpeta y ruta destino en el disco D
            string buildFolder = @"D:\GOOGLE-Y-YO-build";
            string buildPath = Path.Combine(buildFolder, "CatacumbasWhitemore.exe");

            // Crear directorio si no existe
            if (!Directory.Exists(buildFolder))
            {
                Directory.CreateDirectory(buildFolder);
            }

            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions();
            buildPlayerOptions.scenes = scenes;
            buildPlayerOptions.locationPathName = buildPath;
            buildPlayerOptions.target = BuildTarget.StandaloneWindows64;
            buildPlayerOptions.options = BuildOptions.None;

            Debug.Log($"[Builder] Compilando en: {buildPath}...");
            var report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            var summary = report.summary;

            if (summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.Log($"[Builder] ¡Compilación exitosa! Tamaño: {summary.totalSize / (1024 * 1024):F2} MB. Ubicación: {buildPath}");
                EditorUtility.RevealInFinder(buildPath);
                EditorUtility.DisplayDialog("Exportación Exitosa", 
                    $"El juego se ha compilado correctamente en:\n{buildPath}\n\nSe ha abierto la carpeta contenedora.", 
                    "¡Excelente!");
            }
            else if (summary.result == UnityEditor.Build.Reporting.BuildResult.Failed)
            {
                Debug.LogError($"[Builder] Falló la compilación. {summary.totalErrors} errores encontrados.");
                EditorUtility.DisplayDialog("Error de Exportación", 
                    $"La compilación falló con {summary.totalErrors} errores. Revisa la Consola de Unity para más detalles.", 
                    "Entendido");
            }
        }
    }
}
