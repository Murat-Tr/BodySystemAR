using UnityEngine;

namespace BodySystemsAR.EditorTools
{
    /// <summary>
    /// Editor preview cameras look from the phone side of the page.
    /// </summary>
    public static class PhonePreview
    {
        public static Vector3 Direction(Transform flow)
        {
            if (flow == null)
                return Vector3.up;

            Transform page = flow;
            while (page.parent != null && page.GetComponent<Vuforia.ImageTargetBehaviour>() == null)
                page = page.parent;
            if (page.GetComponent<Vuforia.ImageTargetBehaviour>() == null)
                return flow.forward;

            Vector3 direction = page.up * 0.62f - page.forward * 0.74f + page.right * 0.16f;
            if (direction.sqrMagnitude < 0.0001f)
                return page.up;
            return direction.normalized;
        }
    }
}
