using System.IO;
using UnityEditor;
using UnityEngine;

namespace BodySystemsAR.EditorTools
{
    /// <summary>
    /// Editor-only playback of the page 121 respiratory loop. This file is not in the Android player.
    /// </summary>
    public static class RespiratoryAnimationPreview
    {
        [MenuItem("BodySystemsAR/Preview Respiration Animation")]
        public static void CaptureFromMenu()
        {
            Capture();
        }

        public static string Capture()
        {
            RespirationFlow flow = UnityEngine.Object.FindFirstObjectByType<RespirationFlow>();
            if (flow == null)
                return "missing-flow";

            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "RespiratoryPreview");
            string frames = Path.Combine(folder, "frames");
            Directory.CreateDirectory(frames);
            GameObject[] targets = HideOtherTargets(flow.transform);
            Renderer[] hidden = HideOthers(flow.transform);
            GameObject[] planes = HidePreviewPlanes();
            flow.Preview(0f);
            Bounds bounds = OrganBounds(flow);
            bounds.Expand(0.004f);
            Vector3 direction = flow.transform.TransformDirection(new Vector3(0.42f, 0.1f, 1f));
            float radius = bounds.extents.magnitude;
            float distance = radius / Mathf.Sin(18f * Mathf.Deg2Rad * 0.5f);

            float[] times = { 0f, 2.75f, 5.5f, 11f, 16.5f, 22f };
            for (int i = 0; i < times.Length; i++)
            {
                flow.Preview(times[i]);
                SaveView(bounds, direction, flow.transform.up, "t" + (times[i] * 100f).ToString("0000") + ".png", folder, 1280, 720, distance);
            }

            const int frameCount = 176;
            for (int i = 0; i < frameCount; i++)
            {
                flow.Preview(i * 0.125f);
                SaveView(bounds, direction, flow.transform.up, i.ToString("000") + ".png", frames, 854, 480, distance);
            }

            RestoreRenderers(hidden);
            RestoreObjects(planes);
            RestoreObjects(targets);
            Debug.Log("BodySystemsAR respiration preview written to " + folder);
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

        static Bounds OrganBounds(RespirationFlow flow)
        {
            MeshRenderer[] renderers = flow.GetComponentsInChildren<MeshRenderer>();
            Bounds bounds = new Bounds(flow.transform.position, Vector3.one * 0.05f);
            bool started = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled)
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
            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var hidden = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled)
                    continue;
                if (renderers[i].gameObject.name.Contains("ImageTargetPreview")
                    || renderers[i].transform == flow
                    || renderers[i].transform.IsChildOf(flow))
                {
                    if (renderers[i].gameObject.name.Contains("ImageTargetPreview"))
                    {
                        renderers[i].enabled = false;
                        hidden.Add(renderers[i]);
                    }
                    continue;
                }
                renderers[i].enabled = false;
                hidden.Add(renderers[i]);
            }
            return hidden.ToArray();
        }

        static GameObject[] HidePreviewPlanes()
        {
            Transform[] transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var hidden = new System.Collections.Generic.List<GameObject>();
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] == null || !transforms[i].gameObject.activeSelf)
                    continue;
                if (!transforms[i].name.Contains("ImageTargetPreview"))
                    continue;
                transforms[i].gameObject.SetActive(false);
                hidden.Add(transforms[i].gameObject);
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
            GameObject cameraObject = new GameObject("RespiratoryPreviewCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.93f, 0.94f, 0.95f, 1f);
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
            UnityEngine.Object.DestroyImmediate(texture);
            UnityEngine.Object.DestroyImmediate(image);
            UnityEngine.Object.DestroyImmediate(cameraObject);
        }
    }
}
