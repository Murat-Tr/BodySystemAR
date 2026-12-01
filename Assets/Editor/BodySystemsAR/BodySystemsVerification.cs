using System;
using System.IO;
using MCPForUnity.Editor.Services;
using UnityEditor;
using UnityEngine;

namespace BodySystemsAR.EditorTools
{
    public static class BodySystemsVerification
    {
        [InitializeOnLoadMethod]
        static void AfterCompile()
        {
            EditorApplication.delayCall += Run;
        }

        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                return;

            StartMcp();
            EnsureProbe();
            if (BodySystemsSceneBuilder.RepairMetadata())
            {
                UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
                Debug.Log("BodySystemsAR target metadata repaired.");
            }
            EnsureParticleTexture();
            CapturePreview();
        }

        static void EnsureParticleTexture()
        {
            string assetPath = "Assets/Materials/Circulation/BloodParticle.png";
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Assets", "Materials", "Circulation");
            string filePath = Path.Combine(folder, "BloodParticle.png");
            if (!File.Exists(filePath))
            {
                const int size = 64;
                Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x + 0.5f) / (size * 0.5f) - 1f;
                        float dy = (y + 0.5f) / (size * 0.5f) - 1f;
                        float distance = Mathf.Sqrt(dx * dx + dy * dy);
                        float alpha = Mathf.Clamp01(1f - distance);
                        alpha *= alpha;
                        texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                texture.Apply();
                File.WriteAllBytes(filePath, texture.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(assetPath);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer != null)
                {
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.SaveAndReimport();
                }
            }

            Texture2D particle = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            AssignParticleTexture("OxygenRich.mat", particle);
            AssignParticleTexture("OxygenPoor.mat", particle);
        }

        static void AssignParticleTexture(string materialName, Texture2D texture)
        {
            if (texture == null)
                return;
            Material material = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Circulation/" + materialName);
            if (material == null || material.GetTexture("_MainTex") == texture)
                return;
            material.SetTexture("_MainTex", texture);
            EditorUtility.SetDirty(material);
            AssetDatabase.SaveAssets();
        }

        static void StartMcp()
        {
            try
            {
                EditorPrefs.SetBool("MCPForUnity.AutoStartOnLoad", true);
                bool started = MCPServiceLocator.Server.StartLocalHttpServer(quiet: true);
                Debug.Log("BodySystemsAR MCP start requested: " + started);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("BodySystemsAR MCP start failed: " + exception.Message);
            }
        }

        static void EnsureProbe()
        {
            GameObject root = GameObject.Find("BodySystemsTargets");
            if (root == null || root.GetComponent<ArSessionProbe>() != null)
                return;
            root.AddComponent<ArSessionProbe>();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            UnityEditor.SceneManagement.EditorSceneManager.SaveOpenScenes();
            Debug.Log("BodySystemsAR tracking probe added.");
        }

        static void CapturePreview()
        {
            string folder = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "BodySystemsPreview");
            if (File.Exists(Path.Combine(folder, "front.png")))
                return;

            CirculationFlow flow = UnityEngine.Object.FindFirstObjectByType<CirculationFlow>();
            if (flow == null)
            {
                Debug.LogWarning("BodySystemsAR preview skipped: circulation model was not in the open scene.");
                return;
            }

            Transform heart = flow.transform.Find("Heart");
            Vector3 heartScale = heart != null ? heart.localScale : Vector3.one;
            flow.Preview(0.4f);
            MeshRenderer[] renderers = flow.GetComponentsInChildren<MeshRenderer>();
            if (renderers.Length == 0)
            {
                Debug.LogWarning("BodySystemsAR preview skipped: circulation meshes were not ready.");
                return;
            }

            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);

            Renderer[] hidden = HideOtherTargets(flow.transform);
            Directory.CreateDirectory(folder);
            SaveView(bounds, new Vector3(0f, 0.08f, 1f), "front.png", folder);
            SaveView(bounds, new Vector3(0.72f, 0.38f, 0.62f), "three-quarter.png", folder);
            SaveView(bounds, new Vector3(1f, 0.12f, 0.18f), "side.png", folder);
            RestoreRenderers(hidden);
            if (heart != null)
                heart.localScale = heartScale;
            DestroyPreviewObject(flow.transform, "PulmonaryFlow");
            DestroyPreviewObject(flow.transform, "SystemicFlow");
            Debug.Log("BodySystemsAR preview images written to " + folder);
        }

        static Renderer[] HideOtherTargets(Transform flow)
        {
            Transform target = flow.parent != null && flow.parent.parent != null ? flow.parent.parent : flow;
            Renderer[] renderers = UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var hidden = new System.Collections.Generic.List<Renderer>();
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || !renderers[i].enabled)
                    continue;
                if (renderers[i].transform == target || renderers[i].transform.IsChildOf(target))
                    continue;
                renderers[i].enabled = false;
                hidden.Add(renderers[i]);
            }
            return hidden.ToArray();
        }

        static void RestoreRenderers(Renderer[] hidden)
        {
            if (hidden == null)
                return;
            for (int i = 0; i < hidden.Length; i++)
            {
                if (hidden[i] != null)
                    hidden[i].enabled = true;
            }
        }

        static void DestroyPreviewObject(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child != null)
                UnityEngine.Object.DestroyImmediate(child.gameObject);
        }

        static void SaveView(Bounds bounds, Vector3 direction, string fileName, string folder)
        {
            GameObject cameraObject = new GameObject("BodySystemsPreviewCamera");
            cameraObject.hideFlags = HideFlags.HideAndDontSave;
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.93f, 0.94f, 0.95f, 1f);
            camera.nearClipPlane = 0.01f;
            camera.farClipPlane = 5f;
            camera.fieldOfView = 28f;
            Vector3 offset = direction.normalized * 0.42f;
            camera.transform.position = bounds.center + offset;
            camera.transform.LookAt(bounds.center, Vector3.up);

            RenderTexture texture = new RenderTexture(1280, 720, 24);
            camera.targetTexture = texture;
            camera.Render();
            RenderTexture.active = texture;
            Texture2D image = new Texture2D(texture.width, texture.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, texture.width, texture.height), 0, 0);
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
