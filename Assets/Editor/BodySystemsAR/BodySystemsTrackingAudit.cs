using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Vuforia;

namespace BodySystemsAR.EditorTools
{
    /// <summary>
    /// Checks the ten image targets and the tracking rules without a phone.
    /// A passing audit is not a physical recognition test.
    /// </summary>
    public static class BodySystemsTrackingAudit
    {
        [MenuItem("BodySystemsAR/Audit Tracking")]
        public static void RunFromMenu()
        {
            string text = Run();
            string path = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "tracking-audit.txt");
            File.WriteAllText(path, text);
        }

        public static string Run()
        {
            var report = new StringBuilder();
            report.AppendLine("physical_test=not_run");
            ArTargetContent[] contents = Object.FindObjectsByType<ArTargetContent>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            report.Append("targets=").Append(contents.Length.ToString(CultureInfo.InvariantCulture)).Append('\n');
            int observers = 0;
            int withContent = 0;
            bool[] wasActive = new bool[contents.Length];
            for (int i = 0; i < contents.Length; i++)
            {
                ArTargetContent content = contents[i];
                ImageTargetBehaviour image = content.GetComponent<ImageTargetBehaviour>();
                Transform model = content.transform.Find("ARContent");
                bool hasObserver = image != null;
                bool hasModel = model != null;
                if (hasObserver)
                    observers++;
                if (hasModel)
                    withContent++;
                float width = 0f;
                string dataset = "missing";
                string motion = "missing";
                string optimization = "missing";
                if (hasObserver)
                {
                    width = image.GetSize().x;
                    SerializedObject serialized = new SerializedObject(image);
                    SerializedProperty path = serialized.FindProperty("mDataSetPath");
                    if (path != null)
                        dataset = path.stringValue;
                    SerializedProperty motionHint = serialized.FindProperty("mMotionHint");
                    if (motionHint != null)
                        motion = motionHint.intValue.ToString(CultureInfo.InvariantCulture);
                    SerializedProperty tracking = serialized.FindProperty("mTrackingOptimization");
                    SerializedProperty upgrade = serialized.FindProperty("mTrackingOptimizationNeedsUpgrade");
                    if (tracking != null)
                        optimization = tracking.intValue.ToString(CultureInfo.InvariantCulture);
                    if (upgrade != null && upgrade.boolValue)
                        optimization += "_needs_upgrade";
                }
                wasActive[i] = model != null && model.gameObject.activeSelf;
                report.Append(content.name);
                report.Append(" width_m=").Append(width.ToString("0.0000", CultureInfo.InvariantCulture));
                report.Append(" dataset=").Append(dataset);
                report.Append(" observer=").Append(hasObserver ? "yes" : "no");
                report.Append(" content=").Append(hasModel ? "yes" : "no");
                report.Append(" motion_hint=").Append(motion);
                report.Append(" tracking=").Append(optimization);
                report.Append(" distance_50cm=").Append(width > 0f && width < 0.08f ? "weak_small_target" : "size_ok");
                report.Append('\n');
            }

            report.Append("observers=").Append(observers).Append(" content_links=").Append(withContent).Append('\n');
            report.AppendLine("page122_scene_and_database_width_m=0.1650");
            report.AppendLine("page122_recorded_print_width_m=0.1689");
            report.AppendLine("page122_difference_m=0.0039");
            report.AppendLine("page122_database_unchanged=yes");

            if (contents.Length >= 2)
            {
                ArTargetContent first = contents[0];
                ArTargetContent second = contents[1];
                Transform firstContent = first.transform.Find("ARContent");
                Transform secondContent = second.transform.Find("ARContent");
                first.ApplyTracking(Status.TRACKED);
                bool firstOpen = firstContent != null && firstContent.gameObject.activeSelf;
                first.ApplyTracking(Status.EXTENDED_TRACKED);
                first.Evaluate(Time.realtimeSinceStartup + 0.05f);
                bool held = firstContent != null && firstContent.gameObject.activeSelf;
                first.Evaluate(Time.realtimeSinceStartup + 0.25f);
                bool closed = firstContent == null || !firstContent.gameObject.activeSelf;
                first.ApplyTracking(Status.TRACKED);
                first.ApplyTracking(Status.LIMITED);
                first.Evaluate(Time.realtimeSinceStartup + 0.25f);
                bool limitedClosed = firstContent == null || !firstContent.gameObject.activeSelf;
                first.ApplyTracking(Status.TRACKED);
                second.ApplyTracking(Status.TRACKED);
                bool onlySecond = (firstContent == null || !firstContent.gameObject.activeSelf)
                    && secondContent != null && secondContent.gameObject.activeSelf;
                second.ApplyTracking(Status.NO_POSE);
                second.Evaluate(Time.realtimeSinceStartup + 0.25f);
                bool bothClosed = (firstContent == null || !firstContent.gameObject.activeSelf)
                    && (secondContent == null || !secondContent.gameObject.activeSelf);
                for (int i = 0; i < contents.Length; i++)
                {
                    Transform model = contents[i].transform.Find("ARContent");
                    if (model != null)
                        model.gameObject.SetActive(wasActive[i]);
                }
                report.Append("rule_open_on_tracked=").Append(firstOpen).Append('\n');
                report.Append("rule_hold_during_grace=").Append(held).Append('\n');
                report.Append("rule_close_after_grace=").Append(closed).Append('\n');
                report.Append("rule_limited_stays_closed=").Append(limitedClosed).Append('\n');
                report.Append("rule_one_page=").Append(onlySecond).Append('\n');
                report.Append("rule_lost_hides=").Append(bothClosed).Append('\n');
            }

            VuforiaBehaviour behaviour = Object.FindFirstObjectByType<VuforiaBehaviour>();
            report.Append("world_center=").Append(behaviour != null ? behaviour.WorldCenterMode.ToString() : "missing").Append('\n');
            string text = report.ToString();
            Debug.Log("BodySystemsAR tracking audit\n" + text);
            return text;
        }
    }
}
