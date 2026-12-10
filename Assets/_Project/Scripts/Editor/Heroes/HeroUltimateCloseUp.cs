using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using FateBastion.Player;

namespace FateBastion.Editor.Heroes
{
    /// <summary>
    /// Tools > Heroes > Add Ultimate Close-Up: puts UltimateCloseUpBehaviour on the Ultimate state of AC_Hero_Base, so
    /// CameraRig closes in on a Legendary hero when R is pressed. Safe to run again: added once.
    /// </summary>
    public static class HeroUltimateCloseUp
    {
        public const string UltimateStateName = "Ultimate";

        [MenuItem("Tools/Heroes/Add Ultimate Close-Up")]
        public static void ApplyFromMenu()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HeroModelSetup.BaseControllerPath);
            if (controller == null)
            {
                Debug.LogError($"[Hero Animator] {HeroModelSetup.BaseControllerPath} not found.");
                return;
            }

            if (Apply(controller))
            {
                EditorUtility.SetDirty(controller);
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"[Hero Animator] {HeroModelSetup.BaseControllerPath}: Ultimate state has the camera close-up.");
        }

        /// <summary>Adds the behaviour to the Ultimate state. Returns true when something was added.</summary>
        public static bool Apply(AnimatorController controller)
        {
            AnimatorState ultimate = null;
            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
                if (child.state.name == UltimateStateName) ultimate = child.state;
            if (ultimate == null)
            {
                Debug.LogError($"[Hero Animator] {controller.name}: no {UltimateStateName} state.", controller);
                return false;
            }

            foreach (StateMachineBehaviour behaviour in ultimate.behaviours)
                if (behaviour is UltimateCloseUpBehaviour) return false;

            ultimate.AddStateMachineBehaviour<UltimateCloseUpBehaviour>();
            return true;
        }
    }
}
