using UnityEngine;

namespace Radial.Radial.Scripts.Infrastructure.Services
{
    public static class AppSettings
    {
        public static void Apply()
        {
            Application.targetFrameRate = TargetFrameRate();
            QualitySettings.maxQueuedFrames = 1;
        }

        public static int TargetFrameRate() =>
            Mathf.Max(60, Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value));
    }
}
