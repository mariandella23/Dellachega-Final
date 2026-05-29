using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace CatacumbasWhitemore.Editor
{
    public class AnimatorControllerGenerator
    {
        [MenuItem("Tools/Whitemore/Setup Player Animator")]
        public static void SetupPlayerAnimator()
        {
            string controllerPath = "Assets/_Project/Sprites/Player/EdmundGrey.controller";
            
            // Create the Animator Controller at the specified path
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            
            // Load the animation clips from the player folder
            AnimationClip idleClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Project/Sprites/Player/Player_Idle.anim");
            AnimationClip walkClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Project/Sprites/Player/Player_Walk.anim");
            AnimationClip runClip = AssetDatabase.LoadAssetAtPath<AnimationClip>("Assets/_Project/Sprites/Player/Player_Run.anim");

            if (idleClip == null) Debug.LogError("Player_Idle.anim not found at Assets/_Project/Sprites/Player/");
            if (walkClip == null) Debug.LogError("Player_Walk.anim not found at Assets/_Project/Sprites/Player/");
            if (runClip == null) Debug.LogError("Player_Run.anim not found at Assets/_Project/Sprites/Player/");

            if (idleClip == null || walkClip == null || runClip == null)
            {
                EditorUtility.DisplayDialog("Error", "No se encontraron todos los clips de animación necesarios (Player_Idle, Player_Walk, Player_Run) en 'Assets/_Project/Sprites/Player/'.", "OK");
                return;
            }

            // Retrieve the state machine from the base layer
            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            
            // Add states to the state machine with correct string names
            AnimatorState idleState = stateMachine.AddState("Player_Idle");
            idleState.motion = idleClip;

            AnimatorState walkState = stateMachine.AddState("Player_Walk");
            walkState.motion = walkClip;

            AnimatorState runState = stateMachine.AddState("Player_Run");
            runState.motion = runClip;

            // Set the entry state
            stateMachine.defaultState = idleState;

            // Save assets database
            AssetDatabase.SaveAssets();

            Debug.Log($"Animator Controller creado con éxito en: {controllerPath}");

            // Try to find the EdmundGrey GameObject in the active scene to auto-assign the controller
            GameObject playerObj = GameObject.Find("EdmundGrey");
            if (playerObj == null)
            {
                playerObj = GameObject.Find("Player");
            }

            if (playerObj != null)
            {
                Animator animator = playerObj.GetComponent<Animator>();
                if (animator != null)
                {
                    animator.runtimeAnimatorController = controller;
                    Selection.activeGameObject = playerObj;
                    Debug.Log($"Se asignó automáticamente '{controller.name}' al Animator de {playerObj.name}.");
                    EditorUtility.DisplayDialog("Éxito", $"¡Animator Controller creado y asignado a {playerObj.name} con éxito!", "Buenísimo");
                }
                else
                {
                    EditorUtility.DisplayDialog("Éxito", $"Animator Controller creado, pero {playerObj.name} no tiene un componente Animator.", "OK");
                }
            }
            else
            {
                EditorUtility.DisplayDialog("Éxito", "Animator Controller creado con éxito.\n\nNo se encontró ningún GameObject llamado 'EdmundGrey' o 'Player' en la escena para asignarlo automáticamente.", "Entendido");
            }
        }
    }
}
