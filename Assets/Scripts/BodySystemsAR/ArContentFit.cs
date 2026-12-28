using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Vuforia;

namespace BodySystemsAR
{
    /// <summary>
    /// Shrinks one image target's content when its rest pose or a magnified
    /// section grows past the page or the camera view. The content stays a
    /// child of the image target, and its center stays on the page.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public sealed class ArContentFit : MonoBehaviour
    {
        const float PageFactor = 1.5f;
        const float DepthFactor = 2.2f;
        const float ViewLimit = 0.8f;

        Vector3 authoredScale;
        Vector3 authoredPosition;
        bool stored;
        bool reported;
        readonly List<Renderer> renderers = new List<Renderer>(64);

        void OnEnable()
        {
            authoredScale = transform.localScale;
            authoredPosition = transform.localPosition;
            stored = true;
            reported = false;
        }

        void OnDisable()
        {
            if (!stored)
                return;
            transform.localScale = authoredScale;
            transform.localPosition = authoredPosition;
        }

        void LateUpdate()
        {
            if (!stored)
                return;
            transform.localScale = authoredScale;
            transform.localPosition = authoredPosition;

            Transform page = transform.parent;
            if (page == null)
                return;

            renderers.Clear();
            GetComponentsInChildren(false, renderers);
            if (!TryLocalBounds(page, out Bounds local))
                return;

            float factor = PageFit(local, PageSize(page));
            Camera camera = ViewCamera();
            if (camera != null && TryViewSpan(camera, out float spanX, out float spanY))
            {
                if (spanX > ViewLimit && spanX < 4f)
                    factor = Mathf.Min(factor, ViewLimit / spanX);
                if (spanY > ViewLimit && spanY < 4f)
                    factor = Mathf.Min(factor, ViewLimit / spanY);
            }

            factor = Mathf.Clamp(factor, 0.2f, 1f);
            if (factor > 0.995f)
                return;

            Vector3 center = page.TransformPoint(local.center);
            Vector3 pivot = transform.position;
            transform.localScale = authoredScale * factor;
            Vector3 shifted = pivot + (center - pivot) * factor;
            transform.position += center - shifted;

            if (!reported)
            {
                reported = true;
                ArSessionProbe.Note(
                    "content_fit " + page.name + " factor=" + factor.ToString("0.00", CultureInfo.InvariantCulture));
            }
        }

        bool TryLocalBounds(Transform page, out Bounds local)
        {
            bool any = false;
            Vector3 min = Vector3.zero;
            Vector3 max = Vector3.zero;
            for (int i = 0; i < renderers.Count; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                    continue;
                Bounds world = renderer.bounds;
                Vector3 extents = world.extents;
                Vector3 center = world.center;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = center + new Vector3(
                        (corner & 1) == 0 ? -extents.x : extents.x,
                        (corner & 2) == 0 ? -extents.y : extents.y,
                        (corner & 4) == 0 ? -extents.z : extents.z);
                    Vector3 onPage = page.InverseTransformPoint(point);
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

            local = any ? new Bounds((min + max) * 0.5f, max - min) : new Bounds();
            return any && local.size.sqrMagnitude > 0.0000001f;
        }

        static Vector2 PageSize(Transform page)
        {
            ImageTargetBehaviour image = page.GetComponent<ImageTargetBehaviour>();
            if (image == null)
                return new Vector2(0.12f, 0.16f);
            return image.GetSize();
        }

        static float PageFit(Bounds local, Vector2 page)
        {
            float limitX = Mathf.Max(page.x, 0.01f) * PageFactor;
            float limitZ = Mathf.Max(page.y, 0.01f) * PageFactor;
            float limitY = Mathf.Max(page.x, page.y) * DepthFactor;
            float factor = 1f;
            if (local.size.x > limitX)
                factor = Mathf.Min(factor, limitX / local.size.x);
            if (local.size.z > limitZ)
                factor = Mathf.Min(factor, limitZ / local.size.z);
            if (local.size.y > limitY)
                factor = Mathf.Min(factor, limitY / local.size.y);
            return factor;
        }

        static Camera ViewCamera()
        {
            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            if (behaviour != null)
            {
                Camera ar = behaviour.GetComponent<Camera>();
                if (ar != null)
                    return ar;
            }

            return Camera.main;
        }

        bool TryViewSpan(Camera camera, out float spanX, out float spanY)
        {
            spanX = 0f;
            spanY = 0f;
            bool any = false;
            float minX = 0f;
            float maxX = 0f;
            float minY = 0f;
            float maxY = 0f;
            for (int i = 0; i < renderers.Count; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || !renderer.enabled)
                    continue;
                Bounds world = renderer.bounds;
                Vector3 extents = world.extents;
                Vector3 center = world.center;
                for (int corner = 0; corner < 8; corner++)
                {
                    Vector3 point = center + new Vector3(
                        (corner & 1) == 0 ? -extents.x : extents.x,
                        (corner & 2) == 0 ? -extents.y : extents.y,
                        (corner & 4) == 0 ? -extents.z : extents.z);
                    Vector3 view = camera.WorldToViewportPoint(point);
                    if (view.z <= 0.01f)
                        continue;
                    if (!any)
                    {
                        minX = maxX = view.x;
                        minY = maxY = view.y;
                        any = true;
                    }
                    else
                    {
                        if (view.x < minX) minX = view.x;
                        if (view.x > maxX) maxX = view.x;
                        if (view.y < minY) minY = view.y;
                        if (view.y > maxY) maxY = view.y;
                    }
                }
            }

            if (!any)
                return false;
            spanX = maxX - minX;
            spanY = maxY - minY;
            return true;
        }
    }
}
