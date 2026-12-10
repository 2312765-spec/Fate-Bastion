using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using FateBastion.Editor.Heroes;
using FateBastion.Player;

namespace FateBastion.Tests.EditMode.S0b
{
    /// <summary>AC_Hero_Base: the Ultimate state starts the camera close-up exactly once.</summary>
    public class HeroUltimateCloseUpTests
    {
        [Test]
        public void HeroBase_UltimateState_HasOneCloseUpBehaviour()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HeroModelSetup.BaseControllerPath);
            Assert.IsNotNull(controller);

            int found = 0;
            foreach (ChildAnimatorState child in controller.layers[0].stateMachine.states)
            {
                if (child.state.name != HeroUltimateCloseUp.UltimateStateName) continue;
                foreach (StateMachineBehaviour behaviour in child.state.behaviours)
                    if (behaviour is UltimateCloseUpBehaviour) found++;
            }

            Assert.AreEqual(1, found, "Run Tools > Heroes > Add Ultimate Close-Up.");
        }
    }
}
