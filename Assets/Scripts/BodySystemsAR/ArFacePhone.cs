using UnityEngine;
using Vuforia;

namespace BodySystemsAR
{
    /// <summary>
    /// Stands page content up off the book and turns its front toward the phone.
    /// Vuforia image targets lie on the XZ plane, with +Y pointing out of the
    /// page and +Z toward the top of the printed picture. Organ models were
    /// authored Y-up, so the upright pose keeps +Y out of the page. The content
    /// then yaws so +Z faces the phone instead of lying flat on the page.
    /// </summary>
    public static class ArFacePhone
    {
        public const float PageClearance = 0.03f;

        public static bool IsFacingPhone(Transform content)
        {
            if (content == null || content.parent == null)
                return false;
            float upright = Vector3.Dot(content.up, content.parent.up);
            float flat = Mathf.Abs(Vector3.Dot(content.forward, content.parent.up));
            return upright > 0.85f && flat < 0.35f;
        }

        public static void Apply(Transform content)
        {
            if (content == null || content.parent == null)
                return;

            content.localRotation = Quaternion.identity;
            AlignBackAuthored(content);
            FaceDirection(content, DefaultPhoneDirection(content.parent));
            LiftOffPage(content);
        }

        public static void FaceCamera(Transform content, Camera camera)
        {
            if (content == null || content.parent == null || camera == null)
                return;

            Vector3 aim = camera.transform.position - content.position;
            FaceDirection(content, aim);
            LiftOffPage(content);
        }

        /// <summary>
        /// Direction, in the given transform's local space, that points out of
        /// the page toward the phone. Animation offsets that should stay visible
        /// use this instead of local +Z, because some organ meshes were authored
        /// with their anatomical front on -Z.
        /// </summary>
        public static Vector3 TowardPhone(Transform space)
        {
            if (space == null)
                return Vector3.up;

            Transform page = space;
            while (page.parent != null && page.GetComponent<Vuforia.ImageTargetBehaviour>() == null)
                page = page.parent;
            if (page.GetComponent<Vuforia.ImageTargetBehaviour>() == null)
                return Vector3.up;

            Vector3 local = space.InverseTransformDirection(page.up);
            if (local.sqrMagnitude < 0.0001f)
                return Vector3.up;
            return local.normalized;
        }

        static Vector3 DefaultPhoneDirection(Transform page)
        {
            return page.up * 0.55f - page.forward * 0.8f;
        }

        static void FaceDirection(Transform content, Vector3 worldDirection)
        {
            Transform page = content.parent;
            Vector3 up = page.up;
            Vector3 flat = Vector3.ProjectOnPlane(worldDirection, up);
            if (flat.sqrMagnitude < 0.0004f)
                flat = Vector3.ProjectOnPlane(DefaultPhoneDirection(page), up);
            if (flat.sqrMagnitude < 0.0004f)
                flat = -page.forward;
            content.rotation = Quaternion.LookRotation(flat.normalized, up);
        }

        static bool AlignBackAuthored(Transform content)
        {
            string page = content.parent.name;
            bool changed = false;
            if (page == "body_121_respiratory" || page == "bodyr2_122_lungstructure")
                changed |= YawFront(content.Find("Model"));
            if (page == "bodyr2_133_auxiliaryorgans")
            {
                Transform model = content.Find("Model");
                if (model != null)
                    changed |= YawFront(model.Find("Lungs"));
            }
            return changed;
        }

        static bool YawFront(Transform target)
        {
            if (target == null)
                return false;
            if (Mathf.Abs(Mathf.DeltaAngle(target.localEulerAngles.y, 180f)) < 1f)
                return false;
            target.localRotation = Quaternion.Euler(0f, 180f, 0f) * target.localRotation;
            return true;
        }

        public static void LiftOffPage(Transform content)
        {
            SeatOnPage(content);
        }

        public static void SeatOnPage(Transform content)
        {
            Transform page = content.parent;
            if (page == null)
                return;

            Renderer[] renderers = content.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
                return;

            bool any = false;
            float minY = 0f;
            Vector3 min = Vector3.zero;
            Vector3 max = Vector3.zero;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null)
                    continue;
                Bounds bounds = renderer.bounds;
                Vector3 extents = bounds.extents;
                Vector3 center = bounds.center;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 world = center + new Vector3(
                        (corner & 1) == 0 ? -extents.x : extents.x,
                        (corner & 2) == 0 ? -extents.y : extents.y,
                        (corner & 4) == 0 ? -extents.z : extents.z);
                    Vector3 local = page.InverseTransformPoint(world);
                    if (!any)
                    {
                        min = max = local;
                        minY = local.y;
                        any = true;
                    }
                    else
                    {
                        min = Vector3.Min(min, local);
                        max = Vector3.Max(max, local);
                        if (local.y < minY)
                            minY = local.y;
                    }
                }
            }

            if (!any)
                return;

            Vector3 shift = new Vector3(
                -(min.x + max.x) * 0.5f,
                PageClearance - minY,
                -(min.z + max.z) * 0.5f);
            content.localPosition += shift;
        }
    }
}
