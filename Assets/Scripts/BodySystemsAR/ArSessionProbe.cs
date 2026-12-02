using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using Vuforia;

namespace BodySystemsAR
{
    /// <summary>
    /// Records recognition, loss, recovery, content visibility, frame rate and camera mode.
    /// Physical trials are marked not_run until a phone test fills them in.
    /// </summary>
    public class ArSessionProbe : MonoBehaviour
    {
        static ArSessionProbe instance;
        static readonly StringBuilder early = new StringBuilder();
        static readonly Dictionary<string, Status> lastStatus = new Dictionary<string, Status>();

        float startedAt;
        float smoothedDelta = 0.033f;
        bool sawTracked;
        readonly StringBuilder pending = new StringBuilder();

        public static void Note(string line)
        {
            if (!Application.isPlaying)
                return;
            string row = line.EndsWith("\n") ? line : line + "\n";
            if (instance != null)
                instance.pending.Append(row);
            else
                early.Append(row);
        }

        public static void NoteStatus(string target, Status status, StatusInfo info)
        {
            float elapsed = instance == null ? 0f : Time.realtimeSinceStartup - instance.startedAt;
            Status previous;
            bool known = lastStatus.TryGetValue(target, out previous);
            lastStatus[target] = status;
            Note("t=" + elapsed.ToString("0.000", CultureInfo.InvariantCulture)
                + " target=" + target
                + " status=" + status
                + " info=" + info);
            if (status == Status.TRACKED && (!known || previous != Status.TRACKED))
            {
                if (instance != null && !instance.sawTracked)
                {
                    instance.sawTracked = true;
                    Note("first_track_s=" + elapsed.ToString("0.000", CultureInfo.InvariantCulture) + " target=" + target);
                }
                else if (known)
                    Note("reacquired target=" + target + " t=" + elapsed.ToString("0.000", CultureInfo.InvariantCulture));
                else
                    Note("acquired target=" + target + " t=" + elapsed.ToString("0.000", CultureInfo.InvariantCulture));
            }
            else if (known && previous == Status.TRACKED && status != Status.TRACKED)
                Note("lost target=" + target + " status=" + status + " t=" + elapsed.ToString("0.000", CultureInfo.InvariantCulture));
        }

        public static void NoteContent(string target, bool open)
        {
            float elapsed = instance == null ? 0f : Time.realtimeSinceStartup - instance.startedAt;
            Note("t=" + elapsed.ToString("0.000", CultureInfo.InvariantCulture)
                + " content=" + target
                + " visible=" + (open ? "open" : "closed"));
        }

        public static void NoteCamera(string mode, string focus, string exposure, int width, int height, float frameRate)
        {
            Note("camera_mode=" + mode
                + " focus=" + focus
                + " exposure=" + exposure
                + " width=" + width.ToString(CultureInfo.InvariantCulture)
                + " height=" + height.ToString(CultureInfo.InvariantCulture)
                + " camera_fps=" + frameRate.ToString("0.0", CultureInfo.InvariantCulture));
        }

        void Awake()
        {
            instance = this;
            startedAt = Time.realtimeSinceStartup;
            pending.AppendLine("utc=" + System.DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture));
            pending.AppendLine("database=Vuforia/BodySystemsAR.dat");
            pending.AppendLine("world_center=FIRST_TARGET");
            pending.AppendLine("device_tracker=off");
            pending.AppendLine("content_rule=TRACKED_ONLY grace_s=" + ArTargetContent.LossGraceSeconds.ToString("0.00", CultureInfo.InvariantCulture));
            pending.Append(early);
            early.Clear();
            WriteTrials();
            ObserverBehaviour[] observers = GetComponentsInChildren<ObserverBehaviour>(true);
            for (int i = 0; i < observers.Length; i++)
                observers[i].OnTargetStatusChanged += OnTargetStatusChanged;
        }

        static void WriteTrials()
        {
            Note("physical_trial pdf_full_page=not_run");
            Note("physical_trial pdf_zoomed=not_run");
            Note("physical_trial print=not_run");
            Note("physical_trial distance_20cm=not_run");
            Note("physical_trial distance_30cm=not_run");
            Note("physical_trial distance_40cm=not_run");
            Note("physical_trial distance_50cm=not_run");
            Note("physical_trial angle=not_run");
            Note("physical_trial leave_view=not_run");
            Note("physical_trial page_switch=not_run");
            Note("physical_trial repeat_same_target=not_run");
        }

        void OnDestroy()
        {
            Flush();
            if (instance == this)
                instance = null;
        }

        void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            Debug.Log("BodySystemsAR probe " + behaviour.TargetName + " " + status.Status + " " + status.StatusInfo);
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
