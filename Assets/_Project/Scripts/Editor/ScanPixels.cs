using UnityEngine;
using UnityEditor;
using System.IO;

namespace CatacumbasWhitemore.Editor
{
    public class ScanPixels
    {
        [MenuItem("Tools/Whitemore/Scan Sprite Pixels")]
        public static void Scan()
        {
            string texturePath = "Assets/_Project/Sprites/Enemy/Enemy_Walk.png";
            byte[] fileData = File.ReadAllBytes(texturePath);
            Texture2D tex = new Texture2D(2, 2);
            tex.LoadImage(fileData);
            int width = tex.width;
            int height = tex.height;

            Debug.Log($"=== ESCANEO DE PIXELES: {texturePath} ===");
            Debug.Log($"Dimensiones de la imagen: {width} x {height}");

            Color[] pixels = tex.GetPixels();
            
            // Contar cuántos píxeles con alpha > 0.05 hay en cada fila
            int[] rowCounts = new int[height];
            int totalActive = 0;
            
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color p = pixels[y * width + x];
                    if (p.a > 0.05f)
                    {
                        rowCounts[y]++;
                        totalActive++;
                    }
                }
            }

            Debug.Log($"Total de píxeles activos (alpha > 0.05): {totalActive}");

            // Encontrar el primer y último índice con píxeles activos significativos
            int firstActiveRow = -1;
            int lastActiveRow = -1;
            
            for (int y = 0; y < height; y++)
            {
                if (rowCounts[y] > 0)
                {
                    if (firstActiveRow == -1) firstActiveRow = y;
                    lastActiveRow = y;
                }
            }

            Debug.Log($"Fila activa inferior detectada (con al menos 1 píxel): {firstActiveRow}");
            Debug.Log($"Fila activa superior detectada (con al menos 1 píxel): {lastActiveRow}");

            // Buscar filas que tengan más de 5 píxeles activos (para ignorar ruido/líneas de 1px)
            int firstSigRow = -1;
            int lastSigRow = -1;
            for (int y = 0; y < height; y++)
            {
                if (rowCounts[y] > 5)
                {
                    if (firstSigRow == -1) firstSigRow = y;
                    lastSigRow = y;
                }
            }
            
            Debug.Log($"Fila activa SIGNIFICATIVA inferior (más de 5 px): {firstSigRow}");
            Debug.Log($"Fila activa SIGNIFICATIVA superior (más de 5 px): {lastSigRow}");

            // Imprimir una pequeña muestra de las filas con más píxeles activos
            Debug.Log("Muestra de filas activas:");
            for (int y = 0; y < height; y += 100)
            {
                if (rowCounts[y] > 0)
                {
                    Debug.Log($"Fila Y={y}: {rowCounts[y]} píxeles con color.");
                }
            }

            Object.DestroyImmediate(tex);
            Debug.Log("=== FIN DEL ESCANEO ===");
        }
    }
}
