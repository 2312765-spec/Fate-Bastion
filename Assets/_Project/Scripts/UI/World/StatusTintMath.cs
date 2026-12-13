using UnityEngine;

namespace FateBastion.UI.World
{
    /// <summary>Body tint of an enemy by its status (C-09): burn orange, slow icy blue, both blended, none black.</summary>
    public static class StatusTintMath
    {
        public static Color Get(bool isBurning, bool isSlowed, Color burnColor, Color slowColor)
        {
            if (isBurning && isSlowed) return Color.LerpUnclamped(burnColor, slowColor, 0.5f);
            if (isBurning) return burnColor;
            if (isSlowed) return slowColor;
            return Color.black;
        }
    }
}
