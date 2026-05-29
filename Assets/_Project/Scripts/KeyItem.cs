using UnityEngine;

namespace CatacumbasWhitemore
{
    public enum KeyType
    {
        PrisonerKey,
        GuardianKey
    }

    [RequireComponent(typeof(Collider2D))]
    public class KeyItem : MonoBehaviour
    {
        [Header("Ajustes de Llave")]
        [Tooltip("Tipo de llave que representa este objeto.")]
        public KeyType keyType;

        private void Awake()
        {
            // Asegurar que el collider esté configurado como Trigger
            Collider2D col = GetComponent<Collider2D>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            // Detectar si colisiona con el jugador (debe tener el Tag "Player")
            if (other.CompareTag("Player"))
            {
                if (LevelManager.Instance != null)
                {
                    LevelManager.Instance.CollectKey(keyType);
                    gameObject.SetActive(false); // Desactivar la llave tras ser recolectada
                }
                else
                {
                    Debug.LogWarning("LevelManager no está inicializado en la escena.");
                }
            }
        }
    }
}
