using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Vuforia;

namespace BodySystemsAR
{
    /// <summary>
    /// Records frame rate, time until the first tracked image, and tracking changes.
    /// No buttons or on-screen interface. A phone test is still required before these
    /// numbers can be treated as results.
    /// </summary>
    public class ArSessionProbe : MonoBehaviour
    {
        const string PageImage = "SourceMaterials/BodyImageTargets/Body_105_Circulation.jpg";
        const float PageWidthMeters = 0.0627f;

        float startedAt;
        float smoothedDelta = 0.033f;
        bool sawTracked;
        readonly StringBuilder pending = new StringBuilder();

        void Awake()
        {
            startedAt = Time.realtimeSinceStartup;
            pending.AppendLine("utc=" + System.DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
            pending.AppendLine("page105=" + PageImage + " width_m=" + PageWidthMeters.ToString("0.0000", CultureInfo.InvariantCulture));
            pending.AppendLine("database=Vuforia/BodySystemsAR.dat");
            ObserverBehaviour[] observers = GetComponentsInChildren<ObserverBehaviour>(true);
            foreach (ObserverBehaviour observer in observers)
                observer.OnTargetStatusChanged += OnTargetStatusChanged;
        }

        void OnDestroy()
        {
            Flush();
        }

        void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            Debug.Log("BodySystemsAR probe " + behaviour.TargetName + " " + status.Status + " " + status.StatusInfo);
            float elapsed = Time.realtimeSinceStartup - startedAt;
            pending.AppendLine(
                "t=" + elapsed.ToString("0.000", CultureInfo.InvariantCulture)
                + " target=" + behaviour.TargetName
                + " status=" + status.Status
                + " info=" + status.StatusInfo);
            if (!sawTracked && (status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED))
            {
                sawTracked = true;
                pending.AppendLine("first_track_s=" + elapsed.ToString("0.000", CultureInfo.InvariantCulture));
            }
        }

        void Update()
        {
            smoothedDelta = Mathf.Lerp(smoothedDelta, Time.unscaledDeltaTime, 0.05f);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused)
                Flush();
        }

        void Flush()
        {
            float fps = smoothedDelta > 0.0001f ? 1f / smoothedDelta : 0f;
            pending.AppendLine("smoothed_fps=" + fps.ToString("0.0", CultureInfo.InvariantCulture));
            pending.AppendLine("tracked=" + sawTracked.ToString());
            string path = Path.Combine(Application.persistentDataPath, "BodySystemsAR-probe.txt");
            File.AppendAllText(path, pending.ToString());
            pending.Clear();
        }
    }
}
