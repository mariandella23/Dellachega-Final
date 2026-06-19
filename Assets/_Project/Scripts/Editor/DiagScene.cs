using UnityEngine;
using UnityEditor;

namespace CatacumbasWhitemore.Editor
{
    public class DiagWhitemore
    {
        [MenuItem("Tools/Whitemore/Diagnose Scene GameObjects")]
        public static void DiagnoseScene()
        {
            Debug.Log("=== INICIANDO DIAGNÓSTICO DE LA ESCENA ===");

            // 1. Buscar jugador
            GameObject player = GameObject.Find("EdmundGrey");
            if (player == null) player = GameObject.Find("Player");

            if (player != null)
            {
                Debug.Log($"[Jugador] Encontrado: '{player.name}'");
                Debug.Log($" - Padre (Parent): {(player.transform.parent != null ? player.transform.parent.name : "NINGUNO (Raíz)")}");
                Debug.Log($" - Posición: {player.transform.position}");
                Debug.Log($" - Escala local: {player.transform.localScale}");
                
                SpriteRenderer sr = player.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    Debug.Log($" - SpriteRenderer activo: {sr.enabled}");
                    if (sr.sprite != null)
                    {
                        Debug.Log($"   - Sprite: {sr.sprite.name} (PPU: {sr.sprite.pixelsPerUnit}, Rect: {sr.sprite.rect})");
                    }
                    else
                    {
                        Debug.LogWarning("   - ¡No tiene sprite asignado!");
                    }
                }
                else
                {
                    Debug.LogError(" - ¡No tiene SpriteRenderer!");
                }

                Animator anim = player.GetComponent<Animator>();
                if (anim != null)
                {
                    Debug.Log($" - Animator activo: {anim.enabled}");
                    Debug.Log($"   - Controller: {(anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "NINGUNO")}");
                }
                else
                {
                    Debug.LogError(" - ¡No tiene Animator!");
                }

                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    Debug.Log($" - Rigidbody2D: BodyType={rb.bodyType}, Simated={rb.simulated}");
                }
                else
                {
                    Debug.LogError(" - ¡No tiene Rigidbody2D!");
                }

                CameraFollow pFollow = player.GetComponent<CameraFollow>();
                if (pFollow != null)
                {
                    Debug.LogError(" - ¡¡ALERTA!! EdmundGrey tiene el script 'CameraFollow' adjunto. Esto causará un bucle de movimiento infinito.");
                }
            }
            else
            {
                Debug.LogError("[Jugador] ¡NO SE ENCONTRÓ ningún GameObject llamado 'EdmundGrey' o 'Player'!");
            }

            // 2. Buscar enemigo
            GameObject enemy = GameObject.Find("Enemy");
            if (enemy != null)
            {
                Debug.Log($"[Enemigo] Encontrado: '{enemy.name}'");
                Debug.Log($" - Padre (Parent): {(enemy.transform.parent != null ? enemy.transform.parent.name : "NINGUNO (Raíz)")}");
                Debug.Log($" - Posición: {enemy.transform.position}");
                Debug.Log($" - Escala local: {enemy.transform.localScale}");
                Debug.Log($" - Tag: '{enemy.tag}'");

                SpriteRenderer sr = enemy.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    Debug.Log($" - SpriteRenderer activo: {sr.enabled}");
                    if (sr.sprite != null)
                    {
                        Debug.Log($"   - Sprite: {sr.sprite.name} (PPU: {sr.sprite.pixelsPerUnit}, Rect: {sr.sprite.rect})");
                    }
                    else
                    {
                        Debug.LogWarning("   - ¡No tiene sprite asignado!");
                    }
                }
                else
                {
                    Debug.LogError(" - ¡No tiene SpriteRenderer!");
                }

                Animator anim = enemy.GetComponent<Animator>();
                if (anim != null)
                {
                    Debug.Log($" - Animator activo: {anim.enabled}");
                    Debug.Log($"   - Controller: {(anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "NINGUNO")}");
                }
                else
                {
                    Debug.LogError(" - ¡No tiene Animator!");
                }

                Collider2D col = enemy.GetComponent<Collider2D>();
                if (col != null)
                {
                    Debug.Log($" - Collider: Tipo={col.GetType().Name}, IsTrigger={col.isTrigger}");
                }
                else
                {
                    Debug.LogError(" - ¡No tiene Collider!");
                }

                EnemyPatrol patrol = enemy.GetComponent<EnemyPatrol>();
                if (patrol != null)
                {
                    Debug.Log($" - EnemyPatrol script activo: {patrol.enabled}");
                    Debug.Log($"   - PointA: {patrol.pointA}, PointB: {patrol.pointB}, Speed: {patrol.speed}");
                }
                else
                {
                    Debug.LogError(" - ¡No tiene el script EnemyPatrol!");
                }

                CameraFollow eFollow = enemy.GetComponent<CameraFollow>();
                if (eFollow != null)
                {
                    Debug.LogError(" - ¡¡ALERTA!! El Enemigo tiene el script 'CameraFollow' adjunto.");
                }
            }
            else
            {
                Debug.LogError("[Enemigo] ¡NO SE ENCONTRÓ ningún GameObject llamado 'Enemy'!");
            }

            // 3. Buscar Cámara
            Camera cam = Camera.main;
            if (cam != null)
            {
                Debug.Log($"[Cámara] Encontrada: '{cam.name}'");
                Debug.Log($" - Padre (Parent): {(cam.transform.parent != null ? cam.transform.parent.name : "NINGUNO (Raíz)")}");
                Debug.Log($" - Posición: {cam.transform.position}");
                Debug.Log($" - Tamaño Ortográfico: {cam.orthographicSize}");
                
                CameraFollow follow = cam.GetComponent<CameraFollow>();
                if (follow != null)
                {
                    Debug.Log($" - CameraFollow script activo: {follow.enabled}");
                    SerializedObject soCam = new SerializedObject(follow);
                    var targetProp = soCam.FindProperty("target");
                    var offsetProp = soCam.FindProperty("offset");
                    var speedProp = soCam.FindProperty("smoothSpeed");
                    
                    Debug.Log($"   - Objetivo (Target): {(targetProp.objectReferenceValue != null ? targetProp.objectReferenceValue.name : "NINGUNO")}");
                    Debug.Log($"   - Offset: {offsetProp.vector3Value}");
                    Debug.Log($"   - Velocidad (SmoothSpeed): {speedProp.floatValue}");
                }
                else
                {
                    Debug.LogWarning(" - ¡No tiene el script CameraFollow!");
                }
            }
            else
            {
                Debug.LogError("[Cámara] ¡NO SE ENCONTRÓ ninguna cámara principal!");
            }

            // 4. Buscar TODOS los CameraFollow en la escena
            CameraFollow[] allFollows = Object.FindObjectsByType<CameraFollow>(FindObjectsSortMode.None);
            Debug.Log($"[CameraFollow] Encontrados {allFollows.Length} scripts en la escena:");
            foreach (var f in allFollows)
            {
                Debug.Log($" - Adjunto en GameObject: '{f.gameObject.name}' (Activo: {f.enabled})");
            }

            // 5. Analizar colisiones del Jugador en su posición actual
            if (player != null)
            {
                Collider2D pCol = player.GetComponent<Collider2D>();
                if (pCol != null)
                {
                    Collider2D[] overlaps = Physics2D.OverlapBoxAll(player.transform.position, pCol.bounds.size, 0f);
                    Debug.Log($"[Físicas] Colisionadores solapados con el Jugador ({overlaps.Length}):");
                    foreach (var ov in overlaps)
                    {
                        if (ov.gameObject != player)
                        {
                            Debug.Log($" - Solapado con: '{ov.gameObject.name}' (Tag: {ov.gameObject.tag}, Trigger: {ov.isTrigger})");
                        }
                    }
                }
            }

            Debug.Log("=== FIN DEL DIAGNÓSTICO ===");
        }
    }
}
