using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace FateBastion.Editor.Heroes
{
    /// <summary>
    /// Tools > Heroes > Fix Hero Animator Transitions: Attack may no longer cut the Ultimate clip. Heroes keep attacking
    /// during the Ultimate (AttackModule), and an Any State → Attack transition replaced the 2 s Ultimate clip within
    /// the next attack. Attack now starts from every state except Ultimate (Idle, Spawn, Attack); Ultimate stays on Any State and is checked first.
    /// </summary>
    public static class HeroAnimatorTransitions
    {
        private const string AttackTrigger = "Attack";
        private const string UltimateTrigger = "Ultimate";
        private const float AttackBlend = 0.05f;

        [MenuItem("Tools/Heroes/Fix Hero Animator Transitions")]
        public static void ApplyFromMenu()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HeroModelSetup.BaseControllerPath);
            if (controller == null)
            {
                Debug.LogError($"[Hero Animator] {HeroModelSetup.BaseControllerPath} not found.");
                return;
            }

            Apply(controller);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Hero Animator] {HeroModelSetup.BaseControllerPath}: Attack no longer interrupts Ultimate.");
        }

        /// <summary>Rewires the base layer in place. Safe to run again: nothing is added twice.</summary>
        public static void Apply(AnimatorController controller)
        {
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState idle = Find(machine, "Idle");
            AnimatorState attack = Find(machine, "Attack");
            AnimatorState spawn = Find(machine, "Spawn");
            if (idle == null || attack == null || spawn == null)
            {
                Debug.LogError($"[Hero Animator] {controller.name}: Idle, Spawn or Attack state missing.", controller);
                return;
            }

            AnimatorStateTransition ultimate = null;
            foreach (AnimatorStateTransition transition in machine.anyStateTransitions)
            {
                if (transition.destinationState == attack) machine.RemoveAnyStateTransition(transition);
                else if (HasTrigger(transition, UltimateTrigger)) ultimate = transition;
            }

            // Any State transitions are checked in list order: Ultimate first, so a press is never lost to Spawn.
            if (ultimate != null)
            {
                AnimatorStateTransition[] any = machine.anyStateTransitions;
                int index = System.Array.IndexOf(any, ultimate);
                if (index > 0)
                {
                    for (int i = index; i > 0; i--) any[i] = any[i - 1];
                    any[0] = ultimate;
                    machine.anyStateTransitions = any;
                }
            }

            EnsureAttackTransition(idle, attack);
            EnsureAttackTransition(spawn, attack); // A hero placed next to enemies attacks during its spawn clip.
            EnsureAttackTransition(attack, attack); // Back-to-back hits restart the clip, as Any State did.
        }

        private static void EnsureAttackTransition(AnimatorState from, AnimatorState attack)
        {
            foreach (AnimatorStateTransition transition in from.transitions)
                if (transition.destinationState == attack && HasTrigger(transition, AttackTrigger)) return;

            AnimatorStateTransition added = from.AddTransition(attack);
            added.AddCondition(AnimatorConditionMode.If, 0f, AttackTrigger);
            added.hasExitTime = false;
            added.duration = AttackBlend;
        }

        private static bool HasTrigger(AnimatorStateTransition transition, string trigger)
        {
            foreach (AnimatorCondition condition in transition.conditions)
                if (condition.parameter == trigger) return true;
            return false;
        }

        private static AnimatorState Find(AnimatorStateMachine machine, string name)
        {
            foreach (ChildAnimatorState child in machine.states)
                if (child.state.name == name) return child.state;
            return null;
        }
    }
}
