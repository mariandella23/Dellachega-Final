using UnityEngine;
using UnityEngine.SceneManagement;

namespace CatacumbasWhitemore
{
    public class FinalSceneController : MonoBehaviour
    {
        [Header("Botones Físicos (Sprite Colliders)")]
        [SerializeField] private GameObject botonContinuar;
        [SerializeField] private GameObject botonMenuPrincipal;

        private Camera camaraPrincipal;

        private void Start()
        {
            camaraPrincipal = GetComponent<Camera>();
            if (camaraPrincipal == null) camaraPrincipal = Camera.main;
        }

        void Update()
        {
            // Reiniciar el juego al presionar Espacio, Enter o R
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R))
            {
                Continuar();
            }

            // Salir del juego al presionar Escape
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                Salir();
            }

            // Detectar clics del ratón para los botones
            if (Input.GetMouseButtonDown(0))
            {
                DetectarClic();
            }
        }

        private void DetectarClic()
        {
            if (camaraPrincipal == null) return;

            Vector3 mouseWorldPos = camaraPrincipal.ScreenToWorldPoint(Input.mousePosition);
            RaycastHit2D hit = Physics2D.Raycast(mouseWorldPos, Vector2.zero);

            if (hit.collider != null)
            {
                GameObject hitObj = hit.collider.gameObject;

                if (hitObj == botonContinuar || hitObj.name.ToLower().Contains("continuar") || hitObj.name.ToLower().Contains("cont"))
                {
                    Continuar();
                }
                else if (hitObj == botonMenuPrincipal || hitObj.name.ToLower().Contains("menu") || hitObj.name.ToLower().Contains("principal"))
                {
                    IrAlMenu();
                }
            }
        }

        public void Continuar()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("juego");
        }

        public void IrAlMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("Menu");
        }

        public void Salir()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
