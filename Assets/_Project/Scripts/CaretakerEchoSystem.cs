using UnityEngine;

namespace CatacumbasWhitemore
{
    public class CaretakerEchoSystem : MonoBehaviour
    {
        [Header("Referencias de Entidades")]
        [Tooltip("Referencia al Transform del Jugador. Si se deja vacío, se buscará automáticamente en Start.")]
        [SerializeField] private Transform playerTransform;

        [Tooltip("Referencia al Transform del Cuidador (Enemigo). Si se deja vacío, se buscará automáticamente en Start.")]
        [SerializeField] private Transform caretakerTransform;

        [Header("Clips de Sonido (Inspector)")]
        [Tooltip("Ya no se utiliza (se deja vacío para omitir el sonido de golpe metálico).")]
        [SerializeField] private AudioClip[] sonidosLejanos;

        [Tooltip("Sonidos de pasos (se reproducirán en todo el rango con volumen dinámico).")]
        [SerializeField] private AudioClip[] sonidosMedios;

        [Tooltip("Sonidos de respiración (se reproducirán sólo cuando el enemigo esté muy cerca).")]
        [SerializeField] private AudioClip[] sonidosCercanos;

        [Header("Configuración de Distancias")]
        [Tooltip("Distancia máxima a la que se empiezan a escuchar los pasos lejanos.")]
        [SerializeField] private float distanciaLejana = 25f;

        [Tooltip("Distancia intermedia de referencia.")]
        [SerializeField] private float distanciaMedia = 14f;

        [Tooltip("Distancia crítica en la que se empieza a escuchar la respiración de cerca.")]
        [SerializeField] private float distanciaCercana = 6f;

        [Header("Configuración de Volumen")]
        [SerializeField] private float volumenMinimo = 0.12f;
        [SerializeField] private float volumenMaximo = 0.85f;

        [Header("Configuración de Tiempos (Intervalos)")]
        [Tooltip("Espera mínima en segundos entre pasos (cuando el enemigo está cerca).")]
        [SerializeField] private float intervaloMinimo = 2.2f;

        [Tooltip("Espera máxima en segundos entre pasos (cuando el enemigo está lejos).")]
        [SerializeField] private float intervaloMaximo = 7.0f;

        [Header("Comportamiento de Audio")]
        [Tooltip("Si está activo, evita reproducir un paso nuevo si el anterior sigue sonando (para audios largos).")]
        [SerializeField] private bool evitarSuperposicion = true;

        [Tooltip("¿Correr con Shift aumenta la frecuencia del sonido por la tensión y el ruido?")]
        [SerializeField] private bool tensionAlCorrer = true;

        [Header("Silenciar Audio Nativo del Enemigo")]
        [Tooltip("Si está activo, silenciará de forma constante los ruidos fuertes del enemigo para que no tapen los ecos.")]
        [SerializeField] private bool silenciarAudioNativoDelCuidador = true;

        [Tooltip("Volumen bajo (0 a 1) al que se mantendrá la música de terror de fondo del enemigo.")]
        [SerializeField] private float volumenMusicaNativaBajo = 0.12f;

        [Header("Configuración de Paneo Estéreo")]
        [Tooltip("Distancia en el eje X a partir de la cual el sonido se panea completamente a la izquierda o derecha.")]
        [SerializeField] private float rangoPaneoMaximo = 12f;

        [Header("Depuración")]
        [Tooltip("Activa para ver en la consola de Unity la distancia actual con el Cuidador y los sonidos reproducidos.")]
        [SerializeField] private bool modoDebug = true;

        private AudioSource pasosSource;
        private AudioSource respiracionSource;
        private PlayerController playerController;
        
        private float nextStepTime;
        private float nextBreathTime;
        private bool warningsEmitidos = false;

        private void Start()
        {
            // Creamos dos AudioSources independientes para reproducir pasos y respiración a la vez
            pasosSource = gameObject.AddComponent<AudioSource>();
            pasosSource.playOnAwake = false;
            pasosSource.loop = false;
            pasosSource.spatialBlend = 0f; // Controlado mediante panStereo manual para paneo 2D perfecto

            respiracionSource = gameObject.AddComponent<AudioSource>();
            respiracionSource.playOnAwake = false;
            respiracionSource.loop = false;
            respiracionSource.spatialBlend = 0f;

            // Cargar audios de forma automática desde la carpeta Resources si no están asignados en el Inspector
            if (sonidosMedios == null || sonidosMedios.Length == 0)
            {
                AudioClip clip = Resources.Load<AudioClip>("Heavy Footsteps in Hall  Horror Sound Effect  (Free)");
                if (clip != null)
                {
                    sonidosMedios = new AudioClip[] { clip };
                    if (modoDebug) Debug.Log("[CaretakerEchoSystem] Sonido de pasos cargado automáticamente desde Resources.");
                }
            }
            if (sonidosCercanos == null || sonidosCercanos.Length == 0)
            {
                AudioClip clip = Resources.Load<AudioClip>("Horror Breathing Sound Effect");
                if (clip != null)
                {
                    sonidosCercanos = new AudioClip[] { clip };
                    if (modoDebug) Debug.Log("[CaretakerEchoSystem] Sonido de respiración cargado automáticamente desde Resources.");
                }
            }

            BuscarReferencias();
            
            // Programar los primeros tiempos
            nextStepTime = Time.time + Random.Range(intervaloMinimo, intervaloMaximo);
            nextBreathTime = Time.time + Random.Range(3f, 6f);
        }

        private void Update()
        {
            if (playerTransform == null || caretakerTransform == null)
            {
                BuscarReferencias();
                return; // Reintentar en el próximo frame
            }

            // Anular los audios nativos molestos del enemigo
            if (silenciarAudioNativoDelCuidador)
            {
                SilenciarAudioNativoEnemigo();
            }

            // Actualizar el paneo estéreo (izquierdo / derecho) en tiempo real en base a la distancia en X
            float deltaX = caretakerTransform.position.x - playerTransform.position.x;
            float paneo = Mathf.Clamp(deltaX / rangoPaneoMaximo, -1f, 1f);
            
            pasosSource.panStereo = paneo;
            respiracionSource.panStereo = paneo;

            float distancia = Vector2.Distance(playerTransform.position, caretakerTransform.position);

            // Si el enemigo está dentro del rango general de audición (distanciaLejana)
            if (distancia <= distanciaLejana)
            {
                // 1. Manejar el ciclo de los PASOS
                if (Time.time >= nextStepTime)
                {
                    ProcesarPasos(distancia);
                }

                // 2. Manejar el ciclo de la RESPIRACIÓN (sólo si está en rango cercano)
                if (distancia <= distanciaCercana && Time.time >= nextBreathTime)
                {
                    ProcesarRespiracion();
                }
            }
        }

        private void BuscarReferencias()
        {
            if (playerTransform == null)
            {
                playerController = FindFirstObjectByType<PlayerController>();
                if (playerController != null)
                {
                    playerTransform = playerController.transform;
                    if (modoDebug) Debug.Log($"[CaretakerEchoSystem] Referencia de Player detectada automáticamente: {playerTransform.name}");
                }
            }
            else if (playerController == null)
            {
                playerController = playerTransform.GetComponent<PlayerController>();
            }

            if (caretakerTransform == null)
            {
                EnemyPatrol enemy = FindFirstObjectByType<EnemyPatrol>();
                if (enemy != null)
                {
                    caretakerTransform = enemy.transform;
                    if (modoDebug) Debug.Log($"[CaretakerEchoSystem] Referencia del Cuidador (EnemyPatrol) detectada automáticamente: {caretakerTransform.name}");
                }
            }

            if (silenciarAudioNativoDelCuidador && caretakerTransform != null)
            {
                SilenciarAudioNativoEnemigo();
            }
        }

        private void SilenciarAudioNativoEnemigo()
        {
            if (caretakerTransform == null) return;
            AudioSource[] enemySources = caretakerTransform.GetComponents<AudioSource>();
            foreach (var source in enemySources)
            {
                if (source != null)
                {
                    // Si tiene música de fondo (contiene "Dead" o "Nightfall")
                    if (source.clip != null && (source.clip.name.Contains("Dead") || source.clip.name.Contains("Nightfall")))
                    {
                        // Mantener la música pero con un volumen muy bajo
                        if (source.volume != volumenMusicaNativaBajo || source.mute)
                        {
                            source.volume = volumenMusicaNativaBajo;
                            source.mute = false;
                        }
                    }
                    else
                    {
                        // Silenciar ruidos/gritos de alerta de cercanía ("Enemigo Cerca")
                        if (source.volume > 0f || !source.mute)
                        {
                            source.volume = 0f;
                            source.mute = true;
                        }
                    }
                }
            }
        }

        private void ProcesarPasos(float distancia)
        {
            if (evitarSuperposicion && pasosSource.isPlaying)
            {
                nextStepTime = Time.time + 0.5f; // Re-evaluar rápido para no perder ritmo
                return;
            }

            AudioClip clipPaso = ObtenerClipAleatorio(sonidosMedios, "Pasos");
            if (clipPaso == null) return;

            // Calcular volumen dinámico continuo (más lejos = más bajo, más cerca = más alto)
            float tDist = Mathf.InverseLerp(distanciaLejana, 0f, distancia);
            float volumen = Mathf.Lerp(volumenMinimo, volumenMaximo, tDist);

            bool estaCorriendo = playerController != null && playerController.IsSprinting;
            if (estaCorriendo && tensionAlCorrer)
            {
                volumen = Mathf.Min(volumen * 1.15f, 1.0f);
            }

            pasosSource.PlayOneShot(clipPaso, volumen);

            if (modoDebug)
            {
                Debug.Log($"[CaretakerEchoSystem] PASOS reproducidos. Distancia: {distancia:F2} unidades, Volumen: {volumen:F2}");
            }

            // Calcular próximo intervalo (más cerca = pasos más seguidos y rápidos)
            float factorIntervalo = Mathf.InverseLerp(0f, distanciaLejana, distancia);
            float intervaloBase = Mathf.Lerp(intervaloMinimo, intervaloMaximo, factorIntervalo);

            if (estaCorriendo && tensionAlCorrer && distancia <= distanciaMedia)
            {
                intervaloBase *= 0.6f; // Acelerar el paso un 40% al correr
            }

            nextStepTime = Time.time + Random.Range(intervaloBase * 0.85f, intervaloBase * 1.15f);
        }

        private void ProcesarRespiracion()
        {
            if (evitarSuperposicion && respiracionSource.isPlaying)
            {
                nextBreathTime = Time.time + 0.8f;
                return;
            }

            AudioClip clipRespiracion = ObtenerClipAleatorio(sonidosCercanos, "Respiración");
            if (clipRespiracion == null) return;

            // Reproducir respiración a volumen alto de tensión
            respiracionSource.PlayOneShot(clipRespiracion, volumenMaximo);

            if (modoDebug)
            {
                Debug.Log($"[CaretakerEchoSystem] RESPIRACIÓN reproducida (Cercano).");
            }

            nextBreathTime = Time.time + Random.Range(4.5f, 8.5f);
        }

        private AudioClip ObtenerClipAleatorio(AudioClip[] lista, string nombreCategoria)
        {
            if (lista == null || lista.Length == 0)
            {
                if (!warningsEmitidos)
                {
                    Debug.LogWarning($"[CaretakerEchoSystem] Falta asignar clips de audio para la categoría '{nombreCategoria}' en el inspector.");
                    warningsEmitidos = true;
                }
                return null;
            }
            int randomIndex = Random.Range(0, lista.Length);
            return lista[randomIndex];
        }
    }
}
