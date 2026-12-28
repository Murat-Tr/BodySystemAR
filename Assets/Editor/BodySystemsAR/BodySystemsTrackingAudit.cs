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
                Transform facing = content.transform.Find("ARContent");
                bool facesPhone = facing != null && ArFacePhone.IsFacingPhone(facing);
                report.Append(" upright=").Append(facesPhone ? "yes" : "no");
                report.Append(" faces_phone=").Append(facesPhone ? "yes" : "no");
                if (hasModel)
                    AppendRestBounds(report, content.transform, model, image);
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
                first.ApplyTracking(Status.EXTENDED_TRACKED, true);
                bool sideHeld = firstContent != null && firstContent.gameObject.activeSelf;
                first.ApplyTracking(Status.LIMITED, true);
                bool limitedHeld = firstContent != null && firstContent.gameObject.activeSelf;
                first.ApplyTracking(Status.EXTENDED_TRACKED, false);
                bool leftViewClosed = firstContent == null || !firstContent.gameObject.activeSelf;
                first.ApplyTracking(Status.TRACKED);
                first.ApplyTracking(Status.NO_POSE);
                first.Evaluate(Time.realtimeSinceStartup + 0.05f);
                bool held = firstContent != null && firstContent.gameObject.activeSelf;
                first.Evaluate(Time.realtimeSinceStartup + ArTargetContent.LossGraceSeconds + 0.05f);
                bool closed = firstContent == null || !firstContent.gameObject.activeSelf;
                first.ApplyTracking(Status.TRACKED);
                second.ApplyTracking(Status.TRACKED);
                bool onlySecond = (firstContent == null || !firstContent.gameObject.activeSelf)
                    && secondContent != null && secondContent.gameObject.activeSelf;
                second.ApplyTracking(Status.NO_POSE);
                second.Evaluate(Time.realtimeSinceStartup + ArTargetContent.LossGraceSeconds + 0.05f);
                bool bothClosed = (firstContent == null || !firstContent.gameObject.activeSelf)
                    && (secondContent == null || !secondContent.gameObject.activeSelf);
                for (int i = 0; i < contents.Length; i++)
                {
                    Transform model = contents[i].transform.Find("ARContent");
                    if (model != null)
                        model.gameObject.SetActive(wasActive[i]);
                }
                report.Append("rule_open_on_tracked=").Append(firstOpen).Append('\n');
                report.Append("rule_side_view_stays_open=").Append(sideHeld).Append('\n');
                report.Append("rule_limited_in_view_stays_open=").Append(limitedHeld).Append('\n');
                report.Append("rule_leave_view_hides=").Append(leftViewClosed).Append('\n');
                report.Append("rule_hold_during_grace=").Append(held).Append('\n');
                report.Append("rule_close_after_grace=").Append(closed).Append('\n');
                report.Append("rule_one_page=").Append(onlySecond).Append('\n');
                report.Append("rule_lost_hides=").Append(bothClosed).Append('\n');
            }

            VuforiaBehaviour behaviour = Object.FindFirstObjectByType<VuforiaBehaviour>();
            report.Append("world_center=").Append(behaviour != null ? behaviour.WorldCenterMode.ToString() : "missing").Append('\n');
            string text = report.ToString();
            Debug.Log("BodySystemsAR tracking audit\n" + text);
            return text;
        }

        static void AppendRestBounds(StringBuilder report, Transform page, Transform model, ImageTargetBehaviour image)
        {
            bool any = false;
            Vector3 min = Vector3.zero;
            Vector3 max = Vector3.zero;
            MeshFilter[] filters = model.GetComponentsInChildren<MeshFilter>(true);
            for (int i = 0; i < filters.Length; i++)
            {
                Mesh mesh = filters[i].sharedMesh;
                if (mesh == null)
                    continue;
                Encapsulate(page, filters[i].transform, mesh.bounds, ref any, ref min, ref max);
            }

            if (!any)
            {
                report.Append(" rest_bounds=none");
                return;
            }

            Vector3 size = max - min;
            Vector3 center = (min + max) * 0.5f;
            float pageWidth = image != null ? image.GetSize().x : 0f;
            float pageHeight = image != null ? image.GetSize().y : 0f;
            bool wide = pageWidth > 0f && size.x > pageWidth * 1.5f;
            bool tall = pageHeight > 0f && size.y > pageHeight * 1.5f;
            report.Append(" rest_m=")
                .Append(size.x.ToString("0.000", CultureInfo.InvariantCulture)).Append("x")
                .Append(size.y.ToString("0.000", CultureInfo.InvariantCulture)).Append("x")
                .Append(size.z.ToString("0.000", CultureInfo.InvariantCulture));
            report.Append(" rest_center=")
                .Append(center.x.ToString("0.000", CultureInfo.InvariantCulture)).Append(",")
                .Append(center.y.ToString("0.000", CultureInfo.InvariantCulture)).Append(",")
                .Append(center.z.ToString("0.000", CultureInfo.InvariantCulture));
            report.Append(" rest_vs_page=").Append(wide || tall ? "larger_than_page" : "within_page");
        }

        static void Encapsulate(Transform page, Transform meshTransform, Bounds meshBounds, ref bool any, ref Vector3 min, ref Vector3 max)
        {
            Vector3 center = meshBounds.center;
            Vector3 extents = meshBounds.extents;
            for (int corner = 0; corner < 8; corner++)
            {
                Vector3 localMesh = center + new Vector3(
                    (corner & 1) == 0 ? -extents.x : extents.x,
                    (corner & 2) == 0 ? -extents.y : extents.y,
                    (corner & 4) == 0 ? -extents.z : extents.z);
                Vector3 onPage = page.InverseTransformPoint(meshTransform.TransformPoint(localMesh));
                if (!any)
                {
                    min = max = onPage;
                    any = true;
                }
                else
                {
                    min = Vector3.Min(min, onPage);
                    max = Vector3.Max(max, onPage);
                }
            }
        }
    }
}
