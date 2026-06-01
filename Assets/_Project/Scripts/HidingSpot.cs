using UnityEngine;

namespace CatacumbasWhitemore
{
    [RequireComponent(typeof(Collider2D))]
    public class HidingSpot : MonoBehaviour
    {
        [Header("Ajustes de Escondite")]
        [Tooltip("Nombre descriptivo del escondite (ej. Ataúd, Caja, Columna).")]
        public string spotName = "Escondite";

        private void Awake()
        {
            // Asegurar que el collider esté configurado como Trigger
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }
    }
}
