using System.IO;
using UnityEditor;
using UnityEngine;

namespace BodySystemsAR.EditorTools
{
    /// <summary>
    /// Editor-only playback of the page 105 loop. This file lives under Assets/Editor,
    /// so it is not included in the Android player.
    /// </summary>
    public static class BodySystemsAnimationPreview
    {
        [MenuItem("BodySystemsAR/Preview Circulation Animation")]
        public static void CaptureFromMenu()
        {
            Capture();
        }

        public static string Capture()
        {
            CirculationFlow flow = UnityEngine.Object.FindFirstObjectByType<CirculationFlow>();
            if (flow == null)
                return "missing-flow";

            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "BodySystemsPreview");
            string frames = Path.Combine(folder, "frames");
            Directory.CreateDirectory(frames);
            Renderer[] hidden = HideOtherTargets(flow.transform);
            GameObject[] hiddenObjects = HidePreviewPlanes();
            flow.Preview(0f);
            Bounds bounds = OrganBounds(flow);
            bounds.Expand(0.012f);
            Vector3 direction = PhonePreview.Direction(flow.transform);

            float[] times = { 0f, 5f, 10f, 15f, 20f };
            for (int i = 0; i < times.Length; i++)
            {
                flow.Preview(times[i]);
                SaveView(bounds, direction, flow.transform, "t" + times[i].ToString("00") + ".png", folder, 1280, 720, 0.34f);
            }

            const int frameCount = 80;
            for (int i = 0; i < frameCount; i++)
            {
                flow.Preview(i * 0.1f);
                SaveView(bounds, direction, flow.transform, i.ToString("000") + ".png", frames, 854, 480, 0.34f);
            }

            RestoreRenderers(hidden);
            RestoreObjects(hiddenObjects);
            Debug.Log("BodySystemsAR circulation preview written to " + folder);
            return folder;
        }

        static Bounds OrganBounds(CirculationFlow flow)
        {
            MeshRenderer[] renderers = flow.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
                return new Bounds(flow.transform.position, Vector3.one * 0.1f);
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        static Renderer[] HideOtherTargets(Transform flow)
        {
            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var hidden = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled)
                    continue;
                if (renderers[i].gameObject.name.Contains("ImageTargetPreview"))
                {
                    renderers[i].enabled = false;
                    hidden.Add(renderers[i]);
                    continue;
                }
                if (renderers[i].transform == flow || renderers[i].transform.IsChildOf(flow))
                    continue;
                renderers[i].enabled = false;
                hidden.Add(renderers[i]);
            }
            return hidden.ToArray();
        }

        static GameObject[] HidePreviewPlanes()
        {
            var transforms = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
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

        static void SaveView(Bounds bounds, Vector3 direction, Transform flow, string fileName, string folder, int width, int height, float distance)
        {
            GameObject cameraObject = new GameObject("BodySystemsPreviewCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.93f, 0.94f, 0.95f, 1f);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 5f;
            camera.fieldOfView = 28f;
            camera.transform.position = bounds.center + direction.normalized * distance;
            Vector3 up = flow != null ? flow.up : Vector3.up;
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
