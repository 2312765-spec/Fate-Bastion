using System;
using UnityEngine;

namespace FateBastion.Player
{
    /// <summary>
    /// Added to the Ultimate state of AC_Hero_Base (Tools > Heroes > Add Ultimate Close-Up): tells CameraRig to close in
    /// on the hero when the Ultimate clip starts. Like AnimatorShakeBehaviour, the animator state is the hook because
    /// Core has no Ultimate event. Player-internal event, so it stays out of Core.
    /// </summary>
    public class UltimateCloseUpBehaviour : StateMachineBehaviour
    {
        /// <summary>Raised with the hero's position when an Ultimate clip starts.</summary>
        public static event Action<Vector3> UltimateStarted;

        public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
        {
            UltimateStarted?.Invoke(animator.transform.position);
        }
    }
}
