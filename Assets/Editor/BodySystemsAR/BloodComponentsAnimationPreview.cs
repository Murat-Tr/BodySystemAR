using System.IO;
using UnityEditor;
using UnityEngine;

namespace BodySystemsAR.EditorTools
{
    /// <summary>
    /// Editor-only playback of the page 107 blood-component loop. This file is not in the Android player.
    /// </summary>
    public static class BloodComponentsAnimationPreview
    {
        [MenuItem("BodySystemsAR/Preview Blood Components")]
        public static void CaptureFromMenu()
        {
            Capture();
        }

        public static string Capture()
        {
            BloodComponentsFlow flow = Object.FindFirstObjectByType<BloodComponentsFlow>();
            if (flow == null)
                return "missing-flow";

            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "BloodPreview");
            string frames = Path.Combine(folder, "frames");
            Directory.CreateDirectory(frames);
            GameObject[] targets = HideOtherTargets(flow.transform);
            Renderer[] hidden = HideOthers(flow.transform);
            GameObject[] planes = HidePreviewPlanes(flow.transform);

            flow.Preview(0f);
            Bounds bounds = OrganBounds(flow);
            float[] samples = { 8f, 14f, 20f, 25f };
            for (int i = 0; i < samples.Length; i++)
            {
                flow.Preview(samples[i]);
                bounds.Encapsulate(OrganBounds(flow));
            }
            bounds.Expand(0.008f);
            Vector3 direction = flow.transform.TransformDirection(new Vector3(0.12f, 0.08f, 1f));
            float distance = bounds.extents.magnitude / Mathf.Sin(18f * Mathf.Deg2Rad * 0.5f);

            float[] times = { 2.5f, 8f, 14f, 20f, 25f, 28.5f };
            for (int i = 0; i < times.Length; i++)
            {
                flow.Preview(times[i]);
                SaveView(bounds, direction, flow.transform.up, "t" + (times[i] * 100f).ToString("0000") + ".png", folder, 1280, 720, distance);
            }

            const int frameCount = 200;
            for (int i = 0; i < frameCount; i++)
            {
                flow.Preview(i * 0.15f);
                SaveView(bounds, direction, flow.transform.up, i.ToString("000") + ".png", frames, 854, 480, distance);
            }

            flow.Preview(0f);
            RestoreRenderers(hidden);
            RestoreObjects(planes);
            RestoreObjects(targets);
            Debug.Log("BodySystemsAR blood preview written to " + folder);
            return folder;
        }

        static GameObject[] HideOtherTargets(Transform flow)
        {
            var hidden = new System.Collections.Generic.List<GameObject>();
            Transform target = flow;
            while (target.parent != null && target.parent.name != "BodySystemsTargets")
                target = target.parent;
            Transform root = target.parent;
            if (root == null)
                return hidden.ToArray();
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child == target || !child.gameObject.activeSelf)
                    continue;
                child.gameObject.SetActive(false);
                hidden.Add(child.gameObject);
            }
            return hidden.ToArray();
        }

        static GameObject[] HidePreviewPlanes(Transform flow)
        {
            var hidden = new System.Collections.Generic.List<GameObject>();
            Transform page = flow;
            while (page.parent != null && page.parent.name != "BodySystemsTargets")
                page = page.parent;
            if (page.parent != null)
            {
                for (int i = 0; i < page.childCount; i++)
                {
                    Transform child = page.GetChild(i);
                    if (child.name == "ARContent" || !child.gameObject.activeSelf)
                        continue;
                    child.gameObject.SetActive(false);
                    hidden.Add(child.gameObject);
                }
            }
            return hidden.ToArray();
        }

        static Bounds OrganBounds(BloodComponentsFlow flow)
        {
            MeshRenderer[] renderers = flow.GetComponentsInChildren<MeshRenderer>(true);
            Bounds bounds = new Bounds(flow.transform.position, Vector3.one * 0.04f);
            bool started = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled || !renderers[i].gameObject.activeInHierarchy)
                    continue;
                if (renderers[i].transform.lossyScale.sqrMagnitude < 0.01f)
                    continue;
                if (renderers[i].bounds.size.sqrMagnitude < 0.0000001f)
                    continue;
                if (!started)
                {
                    bounds = renderers[i].bounds;
                    started = true;
                }
                else
                    bounds.Encapsulate(renderers[i].bounds);
            }
            return bounds;
        }

        static Renderer[] HideOthers(Transform flow)
        {
            Renderer[] renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var hidden = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled)
                    continue;
                if (renderers[i].transform == flow || renderers[i].transform.IsChildOf(flow))
                    continue;
                renderers[i].enabled = false;
                hidden.Add(renderers[i]);
            }
            return hidden.ToArray();
        }

        static void RestoreObjects(GameObject[] hidden)
        {
            for (int i = 0; i < hidden.Length; i++)
            {
                if (hidden[i] != null)
                    hidden[i].SetActive(true);
            }
        }

        static void RestoreRenderers(Renderer[] hidden)
        {
            for (int i = 0; i < hidden.Length; i++)
            {
                if (hidden[i] != null)
                    hidden[i].enabled = true;
            }
        }

        static void SaveView(Bounds bounds, Vector3 direction, Vector3 up, string fileName, string folder, int width, int height, float distance)
        {
            GameObject cameraObject = new GameObject("BloodPreviewCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.94f, 0.95f, 0.96f, 1f);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 8f;
            camera.fieldOfView = 18f;
            camera.transform.position = bounds.center + direction.normalized * distance;
            camera.transform.LookAt(bounds.center, up);
            RenderTexture texture = new RenderTexture(width, height, 24);
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture.active = texture;
            Texture2D image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            File.WriteAllBytes(Path.Combine(folder, fileName), image.EncodeToPNG());
            RenderTexture.active = null;
            camera.targetTexture = null;
            Object.DestroyImmediate(texture);
            Object.DestroyImmediate(image);
            Object.DestroyImmediate(cameraObject);
        }
    }
}
