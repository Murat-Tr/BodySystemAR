using UnityEngine;
using Vuforia;

namespace BodySystemsAR
{
    /// <summary>
    /// Sets the camera and device-pose options before Vuforia starts.
    /// Continuous focus is requested only when the device supports it.
    /// Startup stays on MODE_DEFAULT. On Android, MODE_OPTIMIZE_QUALITY is used
    /// only when the engine accepts it and its video mode is at least 30 fps.
    /// Device pose tracking stays on so a page can keep its pose from a side
    /// angle, a partial view, or a small printed target. Content still hides
    /// when the page leaves the camera view.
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
                config.Vuforia.MaxSimultaneousImageTargets = 1;
                config.DeviceTracker.AutoInitAndStartTracker = true;
            }

            VuforiaApplication.Instance.OnVuforiaStarted -= OnStarted;
            VuforiaApplication.Instance.OnVuforiaStarted += OnStarted;
            VuforiaApplication.Instance.OnVuforiaPaused -= OnPaused;
            VuforiaApplication.Instance.OnVuforiaPaused += OnPaused;
            ApplyOrientation();
            EnsureWatch();
        }

        static void OnStarted()
        {
            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            if (behaviour != null)
                behaviour.SetWorldCenter(WorldCenterMode.DEVICE, null);
            StartDevicePose();
            ApplyTargetTracking();
            ApplySupportedCameraSettings();
            ApplyOrientation();
        }

        static void StartDevicePose()
        {
            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            DevicePoseBehaviour pose = behaviour != null ? behaviour.DevicePoseBehaviour : null;
            if (pose == null && behaviour != null)
                pose = behaviour.gameObject.AddComponent<DevicePoseBehaviour>();
            if (pose != null && !pose.enabled)
                pose.enabled = true;

            DevicePoseBehaviour[] poses = Object.FindObjectsByType<DevicePoseBehaviour>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < poses.Length; i++)
            {
                if (poses[i] != null && !poses[i].enabled)
                    poses[i].enabled = true;
            }
            ArSessionProbe.Note("device_pose_behaviours=" + poses.Length.ToString());
        }

        static void ApplyTargetTracking()
        {
            ImageTargetBehaviour[] images = Object.FindObjectsByType<ImageTargetBehaviour>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            int applied = 0;
            for (int i = 0; i < images.Length; i++)
            {
                if (images[i] != null && images[i].SetTrackingOptimization(TrackingOptimization.DEFAULT))
                    applied++;
            }
            ArSessionProbe.Note("tracking_optimization_applied=" + applied.ToString());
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

            string mode = SelectCameraMode(camera);
            VideoModeData video = camera.GetVideoMode();
            ArSessionProbe.NoteCamera(
                mode,
                focus,
                exposure,
                video.width,
                video.height,
                video.frameRate);
            ArSessionProbe.Note("recommended_fps=" + camera.GetRecommendedFPS().ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
        }

        /// <summary>
        /// Quality mode is a higher-resolution preset. It is applied only on Android,
        /// and only when Vuforia accepts it at 30 fps or more. The startup configuration
        /// stays on the default preset so an unsupported mode cannot stop the engine.
        /// </summary>
        static string SelectCameraMode(CameraDevice camera)
        {
            if (Application.platform != RuntimePlatform.Android)
                return camera.CameraMode + "_quality_not_forced";

            if (!camera.SetCameraMode(CameraMode.MODE_OPTIMIZE_QUALITY))
                return camera.CameraMode + "_quality_rejected";

            VideoModeData quality = camera.GetVideoMode();
            if (quality.frameRate > 0f && quality.frameRate < 30f)
            {
                camera.SetCameraMode(CameraMode.MODE_DEFAULT);
                return "MODE_DEFAULT_quality_below_30fps";
            }

            return camera.CameraMode.ToString();
        }

        /// <summary>
        /// Portrait, landscape left and landscape right follow the phone sensor.
        /// Upside-down stays off. This does not restart Vuforia.
        /// </summary>
        public static void ApplyOrientation()
        {
            if (Application.platform != RuntimePlatform.Android)
                return;
            Screen.autorotateToPortrait = true;
            Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = true;
            Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
        }

        static void EnsureWatch()
        {
            ArOrientationWatch[] existing = Object.FindObjectsByType<ArOrientationWatch>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (existing.Length > 0)
                return;
            GameObject watcher = new GameObject("ArOrientationWatch");
            watcher.hideFlags = HideFlags.HideAndDontSave;
            Object.DontDestroyOnLoad(watcher);
            watcher.AddComponent<ArOrientationWatch>();
        }

        /// <summary>
        /// Keeps the AR camera's aspect matched to the new screen so the
        /// Vuforia video background is not stretched after a rotation.
        /// </summary>
        public static void OnScreenSizeChanged()
        {
            ApplyOrientation();
            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            Camera camera = behaviour != null ? behaviour.GetComponent<Camera>() : Camera.main;
            if (camera != null)
                camera.ResetAspect();

            string rect = "unavailable";
            if (behaviour != null && behaviour.CameraDevice != null)
            {
                Rect view = behaviour.CameraDevice.GetVideoBackgroundRectInViewPort();
                rect = view.x.ToString("0.00") + "," + view.y.ToString("0.00") + ","
                    + view.width.ToString("0.00") + "," + view.height.ToString("0.00");
            }

            ArSessionProbe.Note(
                "screen " + Screen.orientation
                + " " + Screen.width.ToString() + "x" + Screen.height.ToString()
                + " video_rect=" + rect);
        }
    }
}
