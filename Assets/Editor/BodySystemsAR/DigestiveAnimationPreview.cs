using System.IO;
using UnityEditor;
using UnityEngine;

namespace BodySystemsAR.EditorTools
{
    /// <summary>
    /// Editor-only playback of the page 95 digestive loop. This file is not in the Android player.
    /// </summary>
    public static class DigestiveAnimationPreview
    {
        [MenuItem("BodySystemsAR/Preview Digestion Animation")]
        public static void CaptureFromMenu()
        {
            Capture();
        }

        public static string Capture()
        {
            DigestionFlow flow = UnityEngine.Object.FindFirstObjectByType<DigestionFlow>();
            if (flow == null)
                return "missing-flow";

            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "DigestivePreview");
            string frames = Path.Combine(folder, "frames");
            Directory.CreateDirectory(frames);
            Renderer[] hidden = HideOthers(flow.transform);
            GameObject[] planes = HidePreviewPlanes();
            flow.Preview(0f);
            Bounds bounds = OrganBounds(flow);
            bounds.Expand(0.01f);
            Vector3 direction = flow.transform.TransformDirection(new Vector3(1.05f, -0.28f, 0.9f));
            float radius = bounds.extents.magnitude;
            float distance = radius / Mathf.Sin(24f * Mathf.Deg2Rad * 0.5f);

            float[] times = { 0f, 7f, 14f, 21f, 28f };
            for (int i = 0; i < times.Length; i++)
            {
                flow.Preview(times[i]);
                SaveView(bounds, direction, flow.transform.up, "t" + times[i].ToString("00") + ".png", folder, 1280, 720, distance);
            }

            const int frameCount = 224;
            for (int i = 0; i < frameCount; i++)
            {
                flow.Preview(i * 0.125f);
                SaveView(bounds, direction, flow.transform.up, i.ToString("000") + ".png", frames, 854, 480, distance);
            }

            RestoreRenderers(hidden);
            RestoreObjects(planes);
            Debug.Log("BodySystemsAR digestion preview written to " + folder);
            return folder;
        }

        static Bounds OrganBounds(DigestionFlow flow)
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
                string objectName = transforms[i].name;
                if (!objectName.Contains("ImageTargetPreview"))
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
            GameObject cameraObject = new GameObject("DigestivePreviewCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.93f, 0.94f, 0.95f, 1f);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 8f;
            camera.fieldOfView = 24f;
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
