using UnityEngine;

namespace CatacumbasWhitemore
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class FootprintFade : MonoBehaviour
    {
        private SpriteRenderer spriteRenderer;
        private float tiempoDeVida;
        private float duracionFade;
        private float opacidadInicial;
        
        private float tiempoRestante;
        private float alphaActual;

        public void Inicializar(float vida, float fade, float opacidadMax)
        {
            tiempoDeVida = vida;
            duracionFade = fade;
            opacidadInicial = opacidadMax;
            
            tiempoRestante = tiempoDeVida + duracionFade;
            alphaActual = opacidadInicial;
            
            spriteRenderer = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            tiempoRestante -= Time.deltaTime;

            if (tiempoRestante <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            // Si entra en la fase de desvanecimiento
            if (tiempoRestante <= duracionFade)
            {
                // Mapear linealmente de opacidadInicial a 0
                alphaActual = Mathf.Lerp(0f, opacidadInicial, tiempoRestante / duracionFade);
            }
            else
            {
                alphaActual = opacidadInicial;
            }

            Color color = spriteRenderer.color;
            color.a = alphaActual;
            spriteRenderer.color = color;
        }
    }
}
