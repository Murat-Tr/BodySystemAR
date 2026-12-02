using System.IO;
using UnityEditor;
using UnityEngine;

namespace BodySystemsAR.EditorTools
{
    /// <summary>
    /// Editor-only playback of the page 122 gas-exchange loop. This file is not in the Android player.
    /// </summary>
    public static class LungStructureAnimationPreview
    {
        [MenuItem("BodySystemsAR/Preview Lung Structure Animation")]
        public static void CaptureFromMenu()
        {
            Capture();
        }

        public static string Capture()
        {
            GasExchangeFlow flow = Object.FindFirstObjectByType<GasExchangeFlow>();
            if (flow == null)
                return "missing-flow";

            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "LungStructurePreview");
            string frames = Path.Combine(folder, "frames");
            Directory.CreateDirectory(frames);
            GameObject[] targets = HideOtherTargets(flow.transform);
            Renderer[] hidden = HideOthers(flow.transform);
            GameObject[] planes = HidePreviewPlanes();
            Transform page = flow.transform;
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
                    System.Array.Resize(ref planes, planes.Length + 1);
                    planes[planes.Length - 1] = child.gameObject;
                }
            }
            flow.Preview(0f);
            flow.Preview(12f);
            Bounds bounds = OrganBounds(flow);
            flow.Preview(0f);
            bounds.Encapsulate(OrganBounds(flow));
            bounds.Expand(0.008f);
            Vector3 direction = flow.transform.TransformDirection(new Vector3(0.15f, 0.12f, 1f));
            float radius = bounds.extents.magnitude;
            float distance = radius / Mathf.Sin(20f * Mathf.Deg2Rad * 0.5f);

            float[] times = { 0f, 4f, 8f, 13f, 18f, 22f };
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

            flow.Preview(0f);
            RestoreRenderers(hidden);
            RestoreObjects(planes);
            RestoreObjects(targets);
            Debug.Log("BodySystemsAR lung structure preview written to " + folder);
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

        static Bounds OrganBounds(GasExchangeFlow flow)
        {
            MeshRenderer[] renderers = flow.GetComponentsInChildren<MeshRenderer>();
            Bounds bounds = new Bounds(flow.transform.position, Vector3.one * 0.05f);
            bool started = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled || renderers[i].bounds.size.sqrMagnitude < 0.0000001f)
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
            Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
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
            GameObject cameraObject = new GameObject("LungStructurePreviewCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.93f, 0.94f, 0.95f, 1f);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 8f;
            camera.fieldOfView = 20f;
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
