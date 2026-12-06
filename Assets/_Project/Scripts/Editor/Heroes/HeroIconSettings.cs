using UnityEngine;

namespace FateBastion.Editor.Heroes
{
    /// <summary>
    /// Camera and light setup shared by every icon of Tools > Render Hero Icons so the 9 icons look consistent (S0b).
    /// Editor-only: lives in Data/Settings but nothing at runtime references it.
    /// </summary>
    [CreateAssetMenu(menuName = "Fate Bastion/Settings/Hero Icon Settings", fileName = "HeroIconSettings")]
    public class HeroIconSettings : ScriptableObject
    {
        [Tooltip("Icon width and height in pixels (S0b: 256).")]
        public int size = 256;

        [Header("Camera")]
        [Tooltip("Rotation around the hero, degrees. 0 = camera in front of the hero looking at its face (hero faces +Z).")]
        public float yaw = 20f;

        [Tooltip("Camera tilt down, degrees.")]
        public float pitch = 12f;

        public float fieldOfView = 25f;

        [Tooltip("1 = the hero's drawn silhouette touches the icon edge on its longer side; larger leaves more margin.")]
        public float distanceMultiplier = 1.08f;

        [Tooltip("Aim point as a fraction of the model height (0 = feet, 1 = top).")]
        [Range(0f, 1f)] public float lookAtHeight = 0.55f;

        [Tooltip("Part of the drawn silhouette kept, from the top: 1 = full body, 0.55 = head and torso (portrait). " +
                 "Small deck slots read a portrait far better than a tall full-body figure.")]
        [Range(0.3f, 1f)] public float portraitFraction = 1f;

        [Header("Outline")]
        [Tooltip("Light rim drawn around the silhouette, in pixels at the icon size; 0 = none. Keeps dark heroes " +
                 "readable on the dark leather UI.")]
        [Min(0)] public int outlineWidth = 0;

        public Color outlineColor = new Color(1f, 0.94f, 0.78f, 1f);

        [Header("Lights")]
        public Vector3 keyLightEuler = new Vector3(40f, -30f, 0f);
        public float keyLightIntensity = 1.2f;
        public Vector3 fillLightEuler = new Vector3(340f, 160f, 0f);
        public float fillLightIntensity = 0.5f;
    }
}
