using UnityEngine;
using Vuforia;

namespace BodySystemsAR
{
    /// <summary>
    /// Sets the camera and device-pose options before Vuforia starts.
    /// Continuous focus is requested only when the device supports it.
    /// Engine 11.4.4 rejects MODE_OPTIMIZE_QUALITY (camera preset value 2), so the
    /// supported default camera mode is kept. Device pose tracking stays off so a
    /// page that leaves the camera is not extended-tracked.
    /// </summary>
    public static class ArCameraSetup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeforeScene()
        {
            VuforiaConfiguration config = VuforiaConfiguration.Instance;
            if (config != null)
            {
                config.Vuforia.CameraFocusMode = FocusMode.FOCUS_MODE_CONTINUOUSAUTO;
                config.Vuforia.CameraDeviceMode = CameraMode.MODE_DEFAULT;
                config.DeviceTracker.AutoInitAndStartTracker = false;
            }

            VuforiaApplication.Instance.OnVuforiaStarted += OnStarted;
            VuforiaApplication.Instance.OnVuforiaPaused += OnPaused;
        }

        static void OnStarted()
        {
            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            if (behaviour != null)
                behaviour.SetWorldCenter(WorldCenterMode.FIRST_TARGET, null);
            ApplySupportedCameraSettings();
        }

        static void OnPaused(bool paused)
        {
            if (!paused)
                ApplySupportedCameraSettings();
        }

        public static void ApplySupportedCameraSettings()
        {
            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            if (behaviour == null || behaviour.CameraDevice == null)
                return;

            CameraDevice camera = behaviour.CameraDevice;
            string focus = "unchanged";
            if (camera.IsFocusModeSupported(FocusMode.FOCUS_MODE_CONTINUOUSAUTO)
                && camera.SetFocusMode(FocusMode.FOCUS_MODE_CONTINUOUSAUTO))
                focus = "FOCUS_MODE_CONTINUOUSAUTO";

            string exposure = "unchanged";
            if (camera.IsExposureModeSupported(ExposureMode.EXPOSURE_MODE_CONTINUOUSAUTO)
                && camera.SetExposureMode(ExposureMode.EXPOSURE_MODE_CONTINUOUSAUTO))
                exposure = "EXPOSURE_MODE_CONTINUOUSAUTO";

            VideoModeData video = camera.GetVideoMode();
            ArSessionProbe.NoteCamera(
                camera.CameraMode.ToString(),
                focus,
                exposure,
                video.width,
                video.height,
                video.frameRate);
        }
    }
}
