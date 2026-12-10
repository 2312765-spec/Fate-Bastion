using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using FateBastion.Editor.Heroes;

namespace FateBastion.Tests.EditMode.S0b
{
    /// <summary>AC_Hero_Base: a basic attack must not cut the Ultimate clip short.</summary>
    public class HeroAnimatorTransitionsTests
    {
        [Test]
        public void HeroBase_AttackTrigger_NeverLeavesUltimate()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HeroModelSetup.BaseControllerPath);
            Assert.IsNotNull(controller);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            foreach (AnimatorStateTransition any in machine.anyStateTransitions)
                Assert.AreNotEqual("Attack", any.destinationState.name, "Any State → Attack would interrupt Ultimate.");
            Assert.IsTrue(UsesTrigger(machine.anyStateTransitions[0], "Ultimate"), "Ultimate is checked first.");

            foreach (ChildAnimatorState child in machine.states)
            {
                if (child.state.name != "Ultimate") continue;
                foreach (AnimatorStateTransition transition in child.state.transitions)
                    Assert.IsFalse(UsesTrigger(transition, "Attack"));
            }

            Assert.IsTrue(HasAttackFrom(machine, "Idle"));
            Assert.IsTrue(HasAttackFrom(machine, "Spawn"));
            Assert.IsTrue(HasAttackFrom(machine, "Attack"));
        }

        private static bool HasAttackFrom(AnimatorStateMachine machine, string stateName)
        {
            foreach (ChildAnimatorState child in machine.states)
            {
                if (child.state.name != stateName) continue;
                foreach (AnimatorStateTransition transition in child.state.transitions)
                    if (transition.destinationState.name == "Attack" && UsesTrigger(transition, "Attack")) return true;
            }

            return false;
        }

        private static bool UsesTrigger(AnimatorStateTransition transition, string trigger)
        {
            foreach (AnimatorCondition condition in transition.conditions)
                if (condition.parameter == trigger) return true;
            return false;
        }
    }
}
