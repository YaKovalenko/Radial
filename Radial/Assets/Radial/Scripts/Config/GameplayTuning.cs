using UnityEngine;

namespace Radial
{
    /// <summary>Shared feel parameters of the gameplay scene. Edit the asset in the Inspector; values apply on the next frame.</summary>
    [CreateAssetMenu(menuName = "Radial/Gameplay Tuning", fileName = "GameplayTuning")]
    public class GameplayTuning : ScriptableObject
    {
        [Header("Balloon")]
        [Min(0.1f)] public float riseSpeed = 2.1f;

        [Header("Drag")]
        [Tooltip("Hole movement per unit of finger movement (1 = moves exactly with the finger).")]
        [Range(0.5f, 2f)] public float dragSensitivity = 1f;
        [Tooltip("Time to catch up with the finger, seconds. 0 = the hole stays exactly under the finger (default).")]
        [Range(0f, 0.15f)] public float dragSmoothing = 0f;
        [Tooltip("Shows the hole this far ahead along the finger's current motion, seconds, to hide the display latency of the phone (touch -> frame on screen). 0 = off. Fades out as soon as the finger stops.")]
        [Range(0f, 0.05f)] public float dragPrediction = 0.024f;
        public float horizontalLimit = 4.2f;
        public float verticalMargin = 0.8f;

        [Header("Capture")]
        [Tooltip("Capture zone radius. The visible rim of the hole is scaled to match it.")]
        [Range(0.5f, 2f)] public float captureRadius = 1.05f;
        [Tooltip("Max distance between swept samples, as a fraction of the capture radius.")]
        [Range(0.05f, 0.5f)] public float sweepStep = 0.2f; // kept for old assets: the swept test is exact now

        [Header("Swallow animation")]
        [Tooltip("Pull toward the centre (1/s, exponential). Stronger than the swirl: a short arc inward.")]
        [Min(0f)] public float pullSpeed = 22f;
        [Tooltip("Tangential swirl around the centre and own spin, degrees per second. Weaker than the pull.")]
        public float swirlSpeed = 320f;
        [Tooltip("Time from capture to disappearing in the centre, seconds (start tuning at 0.12-0.20).")]
        [Range(0.05f, 1f)] public float swallowDuration = 0.16f;
    }
}
