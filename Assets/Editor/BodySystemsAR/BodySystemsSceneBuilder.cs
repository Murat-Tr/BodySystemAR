using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Vuforia;

namespace BodySystemsAR.EditorTools
{
    public static class BodySystemsSceneBuilder
    {
        const string ScenePath = "Assets/Scenes/GeoAR_MainScene.unity";
        const string RootName = "BodySystemsTargets";
        const string ModelDir = "Assets/Models/Circulation/";
        const string MaterialDir = "Assets/Materials/Circulation/";

        struct TargetDef
        {
            public string Name;
            public float Width;
            public float Height;
            public TargetDef(string name, float width, float height)
            {
                Name = name;
                Width = width;
                Height = height;
            }
        }

        // Widths are the database sizes in BodySystemsAR.xml. The printed lung-structure
        // measurement was 0.169 m; the imported database stores 0.165 m for that target.
        static readonly TargetDef[] Targets =
        {
            new TargetDef("body_095_digestiveorgans", 0.0760f, 0.108705f),
            new TargetDef("body_099_healthynutrition", 0.0531f, 0.044377f),
            new TargetDef("body_104_bloodvessels", 0.0467f, 0.097545f),
            new TargetDef("body_105_circulation", 0.0627f, 0.147400f),
            new TargetDef("bodyr2_107_bloodcomponents", 0.1580f, 0.090564f),
            new TargetDef("body_121_respiratory", 0.0733f, 0.089890f),
            new TargetDef("bodyr2_122_lungstructure", 0.1650f, 0.093329f),
            new TargetDef("bodyr2_132_urinary", 0.1710f, 0.179191f),
            new TargetDef("bodyr2_133_auxiliaryorgans", 0.1630f, 0.070535f),
            new TargetDef("bodyr2_145_liverpancreas", 0.0700f, 0.074242f)
        };

        [MenuItem("BodySystemsAR/Build Stage 1")]
        public static void BuildFromMenu()
        {
            Build(force: true);
        }

        public static bool RepairMetadata()
        {
            return RepairTargets();
        }

        [InitializeOnLoadMethod]
        static void AutoBuild()
        {
            EditorApplication.delayCall += () => Build(force: false);
        }

        static int importAttempts;

        static void Build(bool force)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                return;

            if (AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "HeartAtria.obj") == null)
            {
                AssetDatabase.ImportAsset(ModelDir + "HeartAtria.obj", ImportAssetOptions.ForceUpdate);
                if (importAttempts++ < 8)
                    EditorApplication.delayCall += () => Build(force);
                else
                    Debug.LogError("BodySystemsAR could not import HeartAtria.obj");
                return;
            }

            Scene scene;
            try
            {
                scene = SceneManager.GetActiveScene();
                if (scene.path != ScenePath)
                    scene = EditorSceneManager.OpenScene(ScenePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("BodySystemsAR scene open deferred: " + exception.Message);
                return;
            }

            GameObject existing = GameObject.Find(RootName);
            Transform circulation = existing != null
                ? existing.transform.Find("body_105_circulation/ARContent/Model")
                : null;
            if (!force && existing != null && existing.transform.childCount >= Targets.Length && circulation != null)
            {
                if (RepairTargets())
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log("BodySystemsAR target metadata repaired.");
                }
                return;
            }

            if (existing != null)
                UnityEngine.Object.DestroyImmediate(existing);

            RemoveLegacyTargets();
            PrepareModels();
            PrepareLighting();
            PlayerSettings.productName = "BodySystemsAR";

            GameObject root = new GameObject(RootName);
            StringBuilder log = new StringBuilder();
            for (int i = 0; i < Targets.Length; i++)
            {
                int column = i % 5;
                int row = i / 5;
                Vector3 position = new Vector3(column * 0.42f, 0f, row * 0.4f);
                GameObject target = CreateTarget(Targets[i], position, log);
                target.transform.SetParent(root.transform, true);
            }

            string logPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Temp", "bodysystems-build.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(logPath));
            File.WriteAllText(logPath, log.ToString());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("BodySystemsAR stage 1 scene saved. Details: " + logPath);
        }

        static void RemoveLegacyTargets()
        {
            ImageTargetBehaviour[] targets = UnityEngine.Object.FindObjectsByType<ImageTargetBehaviour>(FindObjectsSortMode.None);
            foreach (ImageTargetBehaviour target in targets)
            {
                bool keep = false;
                for (int i = 0; i < Targets.Length; i++)
                {
                    if (target.gameObject.name == Targets[i].Name)
                        keep = true;
                }
                if (!keep)
                    UnityEngine.Object.DestroyImmediate(target.gameObject);
            }
        }

        static GameObject CreateTarget(TargetDef def, Vector3 position, StringBuilder log)
        {
            GameObject go = new GameObject(def.Name);
            go.transform.position = position;
            ImageTargetBehaviour behaviour = go.AddComponent<ImageTargetBehaviour>();
            ConfigureTarget(behaviour, def, log);

            ArTargetContent tracker = go.AddComponent<ArTargetContent>();
            GameObject content = new GameObject("ARContent");
            content.transform.SetParent(go.transform, false);
            SerializedObject trackerObject = new SerializedObject(tracker);
            SerializedProperty contentProperty = trackerObject.FindProperty("content");
            if (contentProperty != null)
                contentProperty.objectReferenceValue = content.transform;
            trackerObject.ApplyModifiedPropertiesWithoutUndo();

            if (def.Name == "body_105_circulation")
                BuildCirculation(content.transform, log);

            return go;
        }

        static bool RepairTargets()
        {
            bool changed = false;
            ImageTargetBehaviour[] targets = UnityEngine.Object.FindObjectsByType<ImageTargetBehaviour>(FindObjectsSortMode.None);
            foreach (ImageTargetBehaviour target in targets)
            {
                for (int i = 0; i < Targets.Length; i++)
                {
                    if (target.gameObject.name != Targets[i].Name)
                        continue;
                    SerializedObject serialized = new SerializedObject(target);
                    SerializedProperty trackable = serialized.FindProperty("mTrackableName");
                    SerializedProperty width = serialized.FindProperty("mWidth");
                    SerializedProperty height = serialized.FindProperty("mHeight");
                    bool nameDiffers = trackable != null && trackable.stringValue != Targets[i].Name;
                    bool widthDiffers = width != null && Mathf.Abs(width.floatValue - Targets[i].Width) > 0.0001f;
                    bool heightDiffers = height != null && Mathf.Abs(height.floatValue - Targets[i].Height) > 0.0001f;
                    if (nameDiffers || widthDiffers || heightDiffers)
                    {
                        ConfigureTarget(target, Targets[i], new StringBuilder());
                        serialized.Update();
                        float stored = serialized.FindProperty("mHeight").floatValue;
                        if (Mathf.Abs(stored - Targets[i].Height) > 0.0005f)
                            Debug.LogWarning(Targets[i].Name + " height stayed " + stored.ToString("0.000000") + " after repair.");
                        changed = true;
                    }
                }
            }
            return changed;
        }

        static void ConfigureTarget(ImageTargetBehaviour behaviour, TargetDef def, StringBuilder log)
        {
            SerializedObject serialized = new SerializedObject(behaviour);
            SetString(serialized, "mTrackableName", def.Name);
            SetString(serialized, "mDataSetPath", "BodySystemsAR");
            SetFloat(serialized, "mWidth", def.Width);
            SetFloat(serialized, "mHeight", def.Height);
            if (def.Height > 0f)
                SetFloat(serialized, "mAspectRatio", def.Height / def.Width);
            SerializedProperty type = serialized.FindProperty("mImageTargetType");
            if (type != null)
                type.intValue = 0;
            SerializedProperty initialized = serialized.FindProperty("mInitializedInEditor");
            if (initialized != null)
                initialized.boolValue = true;
            SerializedProperty preview = serialized.FindProperty("mPreview");
            if (preview != null)
            {
                string texturePath = "Assets/Editor/Vuforia/ImageTargetTextures/BodySystemsAR/" + def.Name + "_scaled.jpg";
                preview.objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine(def.Name + " dataset=BodySystemsAR width=" + def.Width.ToString("0.0000"));
        }

        static void SetString(SerializedObject serialized, string propertyName, string value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
                property.stringValue = value;
        }

        static void SetFloat(SerializedObject serialized, string propertyName, float value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
                property.floatValue = value;
        }

        static void PrepareModels()
        {
            string[] names = { "HeartAtria", "HeartVentricles", "HeartVessels", "LungLeft", "LungRight" };
            foreach (string name in names)
            {
                string path = ModelDir + name + ".obj";
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Medium;
                importer.indexFormat = ModelImporterIndexFormat.UInt16;
                importer.SaveAndReimport();
            }
        }

        static void PrepareLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.48f, 0.50f, 0.53f);
            Light[] lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (Light sceneLight in lights)
            {
                sceneLight.shadows = LightShadows.None;
                if (sceneLight.gameObject.name == "Directional Light")
                    sceneLight.intensity = 1.05f;
            }

            if (GameObject.Find("Fill Light") == null)
            {
                GameObject fill = new GameObject("Fill Light");
                Light fillLight = fill.AddComponent<Light>();
                fillLight.type = LightType.Directional;
                fillLight.intensity = 0.45f;
                fillLight.color = new Color(0.86f, 0.91f, 1f);
                fillLight.shadows = LightShadows.None;
                fill.transform.rotation = Quaternion.Euler(18f, 210f, 0f);
            }
        }

        static void BuildCirculation(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Circulation"))
                AssetDatabase.CreateFolder("Assets/Materials", "Circulation");

            Material atria = Tissue("HeartAtria.mat", new Color(0.64f, 0.34f, 0.36f));
            Material ventricles = Tissue("HeartVentricles.mat", new Color(0.72f, 0.26f, 0.28f));
            Material vessels = Tissue("HeartVessels.mat", new Color(0.62f, 0.30f, 0.32f));
            Material lungs = Tissue("LungTissue.mat", new Color(0.80f, 0.66f, 0.68f));
            Material rich = ParticleMaterial("OxygenRich.mat", new Color(0.78f, 0.18f, 0.2f, 0.92f));
            Material poor = ParticleMaterial("OxygenPoor.mat", new Color(0.29f, 0.47f, 0.74f, 0.92f));

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);
            GameObject heart = new GameObject("Heart");
            heart.transform.SetParent(model.transform, false);
            heart.transform.localPosition = new Vector3(0.012f, -0.004f, 0.018f);

            PlaceMesh(heart.transform, "HeartAtria", atria);
            PlaceMesh(heart.transform, "HeartVentricles", ventricles);
            PlaceMesh(heart.transform, "HeartVessels", vessels);
            PlaceMesh(model.transform, "LungRight", lungs);
            PlaceMesh(model.transform, "LungLeft", lungs);

            LiftOffPage(model.transform);
            CirculationFlow flow = model.AddComponent<CirculationFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SerializedProperty richProperty = serialized.FindProperty("oxygenRichMaterial");
            SerializedProperty poorProperty = serialized.FindProperty("oxygenPoorMaterial");
            if (richProperty != null)
                richProperty.objectReferenceValue = rich;
            if (poorProperty != null)
                poorProperty.objectReferenceValue = poor;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Bounds bounds = new Bounds(model.transform.position, Vector3.zero);
            bool hasBounds = false;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }
            log.AppendLine("circulation bounds size " + bounds.size.ToString("F3"));
        }

        static void PlaceMesh(Transform parent, string assetName, Material material)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + assetName + ".obj");
            if (asset == null)
            {
                Debug.LogError("Missing circulation mesh " + assetName);
                return;
            }

            GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
            instance.name = assetName;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static void LiftOffPage(Transform model)
        {
            float minZ = float.PositiveInfinity;
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                Bounds bounds = renderer.bounds;
                Vector3 extent = bounds.extents;
                for (int x = -1; x <= 1; x += 2)
                {
                    for (int y = -1; y <= 1; y += 2)
                    {
                        for (int z = -1; z <= 1; z += 2)
                        {
                            Vector3 corner = bounds.center + Vector3.Scale(extent, new Vector3(x, y, z));
                            float localZ = model.parent.InverseTransformPoint(corner).z;
                            if (localZ < minZ)
                                minZ = localZ;
                        }
                    }
                }
            }

            if (minZ < float.PositiveInfinity)
            {
                Vector3 position = model.localPosition;
                position.z += 0.012f - minZ;
                model.localPosition = position;
            }
        }

        static Material Tissue(string fileName, Color color)
        {
            string assetPath = MaterialDir + fileName;
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
                return existing;

            Shader shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            material.SetFloat("_Glossiness", 0.32f);
            material.SetFloat("_Metallic", 0f);
            AssetDatabase.CreateAsset(material, assetPath);
            return material;
        }

        static Material ParticleMaterial(string fileName, Color color)
        {
            string assetPath = MaterialDir + fileName;
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
                return existing;

            Shader shader = Shader.Find("Legacy Shaders/Particles/Alpha Blended");
            if (shader == null)
                shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            Material material = new Material(shader);
            material.color = color;
            AssetDatabase.CreateAsset(material, assetPath);
            return material;
        }
    }
}
