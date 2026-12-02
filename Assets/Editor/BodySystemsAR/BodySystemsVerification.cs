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
                if (MCPServiceLocator.Server.IsLocalHttpServerReachable())
                    _ = MCPServiceLocator.Bridge.StartAsync();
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
        }
    }
}
