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
                bool repaired = RepairTargets();
                bool refreshed = RefreshCirculationModel();
                bool digested = RefreshDigestiveModel();
                bool breathed = RefreshRespiratoryModel();
                bool exchanged = RefreshLungStructureModel();
                bool filtered = RefreshUrinaryModel();
                bool vessels = RefreshVesselModel();
                bool blood = RefreshBloodModel();
                bool auxiliary = RefreshAuxiliaryModel();
                bool liver = RefreshLiverModel();
                bool nutrition = RefreshNutritionModel();
                if (repaired || refreshed || digested || breathed || exchanged || filtered || vessels || blood || auxiliary || liver || nutrition)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    Debug.Log(nutrition
                        ? "BodySystemsAR healthy nutrition added."
                        : liver
                        ? "BodySystemsAR liver and pancreas added."
                        : auxiliary
                        ? "BodySystemsAR auxiliary organs added."
                        : blood
                        ? "BodySystemsAR blood components added."
                        : vessels
                        ? "BodySystemsAR vessel model added."
                        : filtered
                        ? "BodySystemsAR urinary model added."
                        : exchanged
                        ? "BodySystemsAR lung structure model added."
                        : breathed
                        ? "BodySystemsAR respiration model added."
                        : digested
                        ? "BodySystemsAR digestion model added."
                        : refreshed
                        ? "BodySystemsAR circulation model refreshed."
                        : "BodySystemsAR target metadata repaired.");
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

            if (def.Name == "body_099_healthynutrition")
                BuildNutrition(content.transform, log);
            if (def.Name == "bodyr2_145_liverpancreas")
                BuildLiver(content.transform, log);
            if (def.Name == "bodyr2_133_auxiliaryorgans")
                BuildAuxiliary(content.transform, log);
            if (def.Name == "bodyr2_107_bloodcomponents")
                BuildBlood(content.transform, log);
            if (def.Name == "body_104_bloodvessels")
                BuildVessels(content.transform, log);
            if (def.Name == "body_105_circulation")
                BuildCirculation(content.transform, log);
            if (def.Name == "body_095_digestiveorgans")
                BuildDigestive(content.transform, log);
            if (def.Name == "body_121_respiratory")
                BuildRespiratory(content.transform, log);
            if (def.Name == "bodyr2_122_lungstructure")
                BuildLungStructure(content.transform, log);
            if (def.Name == "bodyr2_132_urinary")
                BuildUrinary(content.transform, log);

            ArFacePhone.Apply(content.transform);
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
                    SerializedProperty dataSet = serialized.FindProperty("mDataSetPath");
                    SerializedProperty width = serialized.FindProperty("mWidth");
                    SerializedProperty height = serialized.FindProperty("mHeight");
                    bool nameDiffers = trackable != null && trackable.stringValue != Targets[i].Name;
                    bool pathDiffers = dataSet != null && dataSet.stringValue != "Vuforia/BodySystemsAR.dat";
                    bool widthDiffers = width != null && Mathf.Abs(width.floatValue - Targets[i].Width) > 0.0001f;
                    bool heightDiffers = height != null && Mathf.Abs(height.floatValue - Targets[i].Height) > 0.0001f;
                    SerializedProperty upgrade = serialized.FindProperty("mTrackingOptimizationNeedsUpgrade");
                    SerializedProperty optimization = serialized.FindProperty("mTrackingOptimization");
                    SerializedProperty motion = serialized.FindProperty("mMotionHint");
                    bool trackingDiffers = (upgrade != null && upgrade.boolValue)
                        || (optimization != null && optimization.intValue != 0)
                        || (motion != null && motion.intValue != 1);
                    if (nameDiffers || pathDiffers || widthDiffers || heightDiffers || trackingDiffers)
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
            SetString(serialized, "mDataSetPath", "Vuforia/BodySystemsAR.dat");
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
            SerializedProperty motion = serialized.FindProperty("mMotionHint");
            if (motion != null)
                motion.intValue = 1;
            SerializedProperty optimization = serialized.FindProperty("mTrackingOptimization");
            if (optimization != null)
                optimization.intValue = 0;
            SerializedProperty upgrade = serialized.FindProperty("mTrackingOptimizationNeedsUpgrade");
            if (upgrade != null)
                upgrade.boolValue = false;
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

        static readonly string[] CirculationMeshes =
        {
            "RightAtrium", "LeftAtrium", "RightVentricle", "LeftVentricle",
            "AscendingAorta", "AorticArch", "ThoracicAorta",
            "PulmonaryTrunk", "RightPulmonaryArtery", "LeftPulmonaryArtery",
            "SuperiorVenaCava", "InferiorVenaCava", "RightPulmonaryVeins", "LeftPulmonaryVeins",
            "LungRight", "LungLeft"
        };

        public static bool RefreshCirculationModel()
        {
            GameObject content = GameObject.Find("body_105_circulation/ARContent");
            if (content == null)
                return false;
            Transform model = content.transform.Find("Model");
            bool current = model != null && model.Find("Heart/RightVentricle") != null && model.Find("LungRight") != null;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "RightVentricle.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(ModelDir + "LungRight.obj") != null;
            if (!assetsReady || current)
                return false;

            PrepareModels();
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildCirculation(content.transform, new StringBuilder());
            return true;
        }

        const string DigestiveDir = "Assets/Models/Digestive/";
        const string DigestiveMaterialDir = "Assets/Materials/Digestive/";

        static readonly string[] DigestiveMeshes =
        {
            "MouthJaws", "MouthSoft", "MouthTeeth", "Pharynx", "Esophagus", "Stomach", "Liver", "Gallbladder", "Pancreas",
            "Duodenum", "Jejunum", "Ileum",
            "Caecum", "Appendix", "AscendingColon", "TransverseColon",
            "DescendingColon", "SigmoidColon", "Rectum"
        };

        public static bool RefreshDigestiveModel()
        {
            GameObject content = GameObject.Find("body_095_digestiveorgans/ARContent");
            if (content == null)
                return false;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(DigestiveDir + "Stomach.obj") != null
                && AssetDatabase.LoadAssetAtPath<TextAsset>(DigestiveDir + "tract-path.txt") != null;
            Transform model = content.transform.Find("Model");
            bool current = model != null && model.Find("Stomach") != null && model.GetComponent<DigestionFlow>() != null;
            if (!assetsReady || current)
                return false;
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildDigestive(content.transform, new StringBuilder());
            return true;
        }

        static void BuildDigestive(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Digestive"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                AssetDatabase.CreateFolder("Assets/Materials", "Digestive");
            }

            PrepareDigestiveModels();
            Material jaws = DigestiveTissue("MouthJaws.mat", new Color(0.83f, 0.76f, 0.66f), 0.28f);
            Material soft = DigestiveTissue("MouthSoft.mat", new Color(0.76f, 0.45f, 0.46f), 0.34f);
            Material teeth = DigestiveTissue("MouthTeeth.mat", new Color(0.93f, 0.9f, 0.84f), 0.42f);
            Material pharynx = DigestiveTissue("Pharynx.mat", new Color(0.7f, 0.4f, 0.44f), 0.32f);
            Material esophagus = DigestiveTissue("Esophagus.mat", new Color(0.78f, 0.5f, 0.44f), 0.34f);
            Material stomach = DigestiveTissue("Stomach.mat", new Color(0.8f, 0.45f, 0.4f), 0.32f);
            Material liver = DigestiveTissue("Liver.mat", new Color(0.64f, 0.28f, 0.26f), 0.18f);
            Material gallbladder = DigestiveTissue("Gallbladder.mat", new Color(0.42f, 0.58f, 0.34f), 0.4f);
            Material pancreas = DigestiveTissue("Pancreas.mat", new Color(0.86f, 0.72f, 0.5f), 0.3f);
            Material small = DigestiveTissue("SmallIntestine.mat", new Color(0.8f, 0.56f, 0.48f), 0.34f);
            Material large = DigestiveTissue("LargeIntestine.mat", new Color(0.66f, 0.46f, 0.4f), 0.3f);
            Material food = DigestiveTissue("Food.mat", new Color(0.78f, 0.48f, 0.16f), 0.5f);
            Material nutrient = DigestiveTissue("Nutrient.mat", new Color(0.95f, 0.74f, 0.22f), 0.62f);

            var placements = new System.Collections.Generic.Dictionary<string, Vector3>();
            TextAsset path = AssetDatabase.LoadAssetAtPath<TextAsset>(DigestiveDir + "tract-path.txt");
            if (path != null)
                ReadPlacements(path.text, placements);

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);
            PlaceDigestive(model.transform, "MouthJaws", jaws, placements);
            PlaceDigestive(model.transform, "MouthSoft", soft, placements);
            PlaceDigestive(model.transform, "MouthTeeth", teeth, placements);
            PlaceDigestive(model.transform, "Pharynx", pharynx, placements);
            PlaceDigestive(model.transform, "Esophagus", esophagus, placements);
            PlaceDigestive(model.transform, "Stomach", stomach, placements);
            PlaceDigestive(model.transform, "Liver", liver, placements);
            PlaceDigestive(model.transform, "Gallbladder", gallbladder, placements);
            PlaceDigestive(model.transform, "Pancreas", pancreas, placements);
            PlaceDigestive(model.transform, "Duodenum", small, placements);
            PlaceDigestive(model.transform, "Jejunum", small, placements);
            PlaceDigestive(model.transform, "Ileum", small, placements);
            PlaceDigestive(model.transform, "Caecum", large, placements);
            PlaceDigestive(model.transform, "Appendix", large, placements);
            PlaceDigestive(model.transform, "AscendingColon", large, placements);
            PlaceDigestive(model.transform, "TransverseColon", large, placements);
            PlaceDigestive(model.transform, "DescendingColon", large, placements);
            PlaceDigestive(model.transform, "SigmoidColon", large, placements);
            PlaceDigestive(model.transform, "Rectum", large, placements);
            Transform pancreasTransform = model.transform.Find("Pancreas");
            if (pancreasTransform != null)
                pancreasTransform.localPosition += new Vector3(0.004f, -0.009f, 0.011f);

            LiftOffPage(model.transform);
            LiftAbovePage(model.transform);
            DigestionFlow flow = model.AddComponent<DigestionFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SerializedProperty pathProperty = serialized.FindProperty("pathAsset");
            SerializedProperty foodProperty = serialized.FindProperty("foodMaterial");
            SerializedProperty nutrientProperty = serialized.FindProperty("nutrientMaterial");
            if (pathProperty != null)
                pathProperty.objectReferenceValue = path;
            if (foodProperty != null)
                foodProperty.objectReferenceValue = food;
            if (nutrientProperty != null)
                nutrientProperty.objectReferenceValue = nutrient;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine("digestion placed " + placements.Count + " parts");
        }

        static void ReadPlacements(string text, System.Collections.Generic.Dictionary<string, Vector3> placements)
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string[] part = lines[i].Trim().Split(' ');
                if (part.Length < 5 || part[0] != "place")
                    continue;
                float x = float.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture);
                float y = float.Parse(part[3], System.Globalization.CultureInfo.InvariantCulture);
                float z = float.Parse(part[4], System.Globalization.CultureInfo.InvariantCulture);
                placements[part[1]] = new Vector3(x, y, z);
            }
        }

        static void PlaceDigestive(Transform parent, string assetName, Material material, System.Collections.Generic.Dictionary<string, Vector3> placements)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(DigestiveDir + assetName + ".obj");
            if (asset == null)
            {
                Debug.LogError("Missing digestive mesh " + assetName);
                return;
            }
            GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
            instance.name = assetName;
            Vector3 place;
            if (placements.TryGetValue(assetName, out place))
                instance.transform.localPosition = place;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static void PrepareDigestiveModels()
        {
            for (int i = 0; i < DigestiveMeshes.Length; i++)
            {
                string path = DigestiveDir + DigestiveMeshes[i] + ".obj";
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.indexFormat = ModelImporterIndexFormat.UInt16;
                importer.SaveAndReimport();
            }
        }

        static Material DigestiveTissue(string fileName, Color color, float gloss)
        {
            string assetPath = DigestiveMaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static void PrepareModels()
        {
            for (int i = 0; i < CirculationMeshes.Length; i++)
            {
                string path = ModelDir + CirculationMeshes[i] + ".obj";
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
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

            Material atria = Tissue("HeartAtria.mat", new Color(0.72f, 0.4f, 0.42f), 0.42f);
            Material ventricles = Tissue("HeartVentricles.mat", new Color(0.62f, 0.18f, 0.2f), 0.38f);
            Material aorta = Tissue("Aorta.mat", new Color(0.7f, 0.24f, 0.26f), 0.4f);
            Material pulmonary = Tissue("PulmonaryArtery.mat", new Color(0.66f, 0.3f, 0.34f), 0.38f);
            Material veins = Tissue("GreatVeins.mat", new Color(0.55f, 0.28f, 0.34f), 0.34f);
            Material lungs = Tissue("LungTissue.mat", new Color(0.84f, 0.68f, 0.7f), 0.46f);
            Material rich = ParticleMaterial("OxygenRich.mat", new Color(0.78f, 0.18f, 0.2f, 0.95f));
            Material poor = ParticleMaterial("OxygenPoor.mat", new Color(0.29f, 0.47f, 0.74f, 0.95f));
            Material vesselRich = VesselMaterial("VesselOxygenRich.mat", new Color(0.78f, 0.18f, 0.2f, 0.38f));
            Material vesselPoor = VesselMaterial("VesselOxygenPoor.mat", new Color(0.29f, 0.47f, 0.74f, 0.38f));

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);
            GameObject heart = new GameObject("Heart");
            heart.transform.SetParent(model.transform, false);
            heart.transform.localPosition = new Vector3(0.012f, -0.004f, 0.018f);

            PlaceMesh(heart.transform, "RightAtrium", atria);
            PlaceMesh(heart.transform, "LeftAtrium", atria);
            PlaceMesh(heart.transform, "RightVentricle", ventricles);
            PlaceMesh(heart.transform, "LeftVentricle", ventricles);
            PlaceMesh(heart.transform, "AscendingAorta", aorta);
            PlaceMesh(heart.transform, "AorticArch", aorta);
            PlaceMesh(heart.transform, "ThoracicAorta", aorta);
            PlaceMesh(heart.transform, "PulmonaryTrunk", pulmonary);
            PlaceMesh(heart.transform, "RightPulmonaryArtery", pulmonary);
            PlaceMesh(heart.transform, "LeftPulmonaryArtery", pulmonary);
            PlaceMesh(heart.transform, "SuperiorVenaCava", veins);
            PlaceMesh(heart.transform, "InferiorVenaCava", veins);
            PlaceMesh(heart.transform, "RightPulmonaryVeins", veins);
            PlaceMesh(heart.transform, "LeftPulmonaryVeins", veins);
            PlaceMesh(model.transform, "LungRight", lungs);
            PlaceMesh(model.transform, "LungLeft", lungs);

            LiftOffPage(model.transform);
            CirculationFlow flow = model.AddComponent<CirculationFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SerializedProperty richProperty = serialized.FindProperty("oxygenRichMaterial");
            SerializedProperty poorProperty = serialized.FindProperty("oxygenPoorMaterial");
            SerializedProperty vesselRichProperty = serialized.FindProperty("vesselRichMaterial");
            SerializedProperty vesselPoorProperty = serialized.FindProperty("vesselPoorMaterial");
            if (richProperty != null)
                richProperty.objectReferenceValue = rich;
            if (poorProperty != null)
                poorProperty.objectReferenceValue = poor;
            if (vesselRichProperty != null)
                vesselRichProperty.objectReferenceValue = vesselRich;
            if (vesselPoorProperty != null)
                vesselPoorProperty.objectReferenceValue = vesselPoor;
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

        static void LiftAbovePage(Transform model)
        {
            float minY = float.PositiveInfinity;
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
                            float localY = model.parent.InverseTransformPoint(corner).y;
                            if (localY < minY)
                                minY = localY;
                        }
                    }
                }
            }

            if (minY < float.PositiveInfinity)
                LiftBy(model, 0.01f - minY);
        }

        static void LiftAbovePage(Transform model, float clearance)
        {
            float minY = float.PositiveInfinity;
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
                            float localY = model.parent.InverseTransformPoint(corner).y;
                            if (localY < minY)
                                minY = localY;
                        }
                    }
                }
            }

            if (minY < float.PositiveInfinity)
                LiftBy(model, clearance - minY);
        }

        static void LiftBy(Transform model, float amount)
        {
            Vector3 position = model.localPosition;
            position.y += amount;
            model.localPosition = position;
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

        static Material Tissue(string fileName, Color color, float gloss)
        {
            string assetPath = MaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material VesselMaterial(string fileName, Color color)
        {
            string assetPath = MaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
            material.SetFloat("_Glossiness", 0.35f);
            material.SetFloat("_Metallic", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        const string RespiratoryDir = "Assets/Models/Respiratory/";
        const string RespiratoryMaterialDir = "Assets/Materials/Respiratory/";

        static readonly string[] RespiratoryMeshes =
        {
            "Nose", "Pharynx", "Larynx", "Hyoid", "Trachea", "BronchiRight", "BronchiLeft",
            "LungRight", "LungLeft", "Diaphragm"
        };

        public static bool RefreshRespiratoryModel()
        {
            GameObject content = GameObject.Find("body_121_respiratory/ARContent");
            if (content == null)
                return false;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(RespiratoryDir + "LungRight.obj") != null
                && AssetDatabase.LoadAssetAtPath<TextAsset>(RespiratoryDir + "airway-path.txt") != null;
            Transform model = content.transform.Find("Model");
            bool current = model != null && model.Find("Diaphragm") != null && model.GetComponent<RespirationFlow>() != null;
            if (!assetsReady || current)
                return false;
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildRespiratory(content.transform, new StringBuilder());
            return true;
        }

        static void BuildRespiratory(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Respiratory"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                AssetDatabase.CreateFolder("Assets/Materials", "Respiratory");
            }

            PrepareRespiratoryModels();
            Material nose = RespiratoryTissue("Nose.mat", new Color(0.96f, 0.68f, 0.62f), 0.22f, true);
            Material pharynx = RespiratoryTissue("Pharynx.mat", new Color(0.9f, 0.42f, 0.48f), 0.24f, true);
            Material larynx = RespiratoryTissue("Larynx.mat", new Color(0.97f, 0.84f, 0.64f), 0.28f, true);
            Material hyoid = RespiratoryTissue("Hyoid.mat", new Color(0.93f, 0.9f, 0.82f), 0.22f, true);
            Material trachea = RespiratoryTissue("Trachea.mat", new Color(0.95f, 0.74f, 0.6f), 0.26f, true);
            Material bronchi = RespiratoryTissue("Bronchi.mat", new Color(0.9f, 0.55f, 0.52f), 0.24f, true);
            Material lung = RespiratoryTissue("Lung.mat", new Color(0.96f, 0.56f, 0.62f), 0.08f, false);
            Material diaphragm = RespiratoryTissue("Diaphragm.mat", new Color(0.84f, 0.26f, 0.3f), 0.16f, false);
            Material air = RespiratoryTissue("Air.mat", new Color(0.5f, 0.88f, 1f), 0.42f, true);

            var placements = new System.Collections.Generic.Dictionary<string, Vector3>();
            TextAsset path = AssetDatabase.LoadAssetAtPath<TextAsset>(RespiratoryDir + "airway-path.txt");
            if (path != null)
                ReadPlacements(path.text, placements);

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);
            PlaceRespiratory(model.transform, "Nose", nose, placements);
            PlaceRespiratory(model.transform, "Pharynx", pharynx, placements);
            PlaceRespiratory(model.transform, "Larynx", larynx, placements);
            PlaceRespiratory(model.transform, "Hyoid", hyoid, placements);
            PlaceRespiratory(model.transform, "Trachea", trachea, placements);
            PlaceRespiratory(model.transform, "BronchiRight", bronchi, placements);
            PlaceRespiratory(model.transform, "BronchiLeft", bronchi, placements);
            Transform bronchiRight = model.transform.Find("BronchiRight");
            Transform bronchiLeft = model.transform.Find("BronchiLeft");
            if (bronchiRight != null)
            {
                bronchiRight.localScale = Vector3.one * 1.35f;
                bronchiRight.localPosition += new Vector3(0f, 0.004f, 0.012f);
            }
            if (bronchiLeft != null)
            {
                bronchiLeft.localScale = Vector3.one * 1.35f;
                bronchiLeft.localPosition += new Vector3(0f, 0.004f, 0.012f);
            }
            PlaceRespiratory(model.transform, "LungRight", lung, placements);
            PlaceRespiratory(model.transform, "LungLeft", lung, placements);
            PlaceRespiratory(model.transform, "Diaphragm", diaphragm, placements);
            Transform noseTransform = model.transform.Find("Nose");
            if (noseTransform != null)
                noseTransform.localScale = Vector3.one * 1.55f;
            LiftAbovePage(model.transform, 0.024f);

            RespirationFlow flow = model.AddComponent<RespirationFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SerializedProperty pathProperty = serialized.FindProperty("pathAsset");
            SerializedProperty airProperty = serialized.FindProperty("airMaterial");
            if (pathProperty != null)
                pathProperty.objectReferenceValue = path;
            if (airProperty != null)
                airProperty.objectReferenceValue = air;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine("respiration parts " + model.transform.childCount + " lift " + model.transform.localPosition.y.ToString("F3"));
        }

        static void PlaceRespiratory(Transform parent, string assetName, Material material, System.Collections.Generic.Dictionary<string, Vector3> placements)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(RespiratoryDir + assetName + ".obj");
            if (asset == null)
            {
                Debug.LogError("Missing respiratory mesh " + assetName);
                return;
            }
            GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
            instance.name = assetName;
            Vector3 place;
            if (placements.TryGetValue(assetName, out place))
                instance.transform.localPosition = place;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static void PrepareRespiratoryModels()
        {
            for (int i = 0; i < RespiratoryMeshes.Length; i++)
            {
                string path = RespiratoryDir + RespiratoryMeshes[i] + ".obj";
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.indexFormat = ModelImporterIndexFormat.UInt16;
                importer.SaveAndReimport();
            }
        }

        static Material RespiratoryTissue(string fileName, Color color, float gloss, bool highlights)
        {
            string assetPath = RespiratoryMaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", highlights ? 1f : 0f);
            material.SetFloat("_GlossyReflections", highlights ? 1f : 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        const string LungStructureDir = "Assets/Models/LungStructure/";
        const string LungStructureMaterialDir = "Assets/Materials/LungStructure/";

        public static bool RefreshLungStructureModel()
        {
            GameObject content = GameObject.Find("bodyr2_122_lungstructure/ARContent");
            if (content == null)
                return false;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(LungStructureDir + "Alveolus.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(RespiratoryDir + "LungRight.obj") != null
                && AssetDatabase.LoadAssetAtPath<TextAsset>(LungStructureDir + "exchange-layout.txt") != null;
            Transform model = content.transform.Find("Model");
            bool current = model != null && model.Find("Exchange/Capillary") != null && model.GetComponent<GasExchangeFlow>() != null;
            if (!assetsReady || current)
                return false;
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildLungStructure(content.transform, new StringBuilder());
            return true;
        }

        static void BuildLungStructure(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/LungStructure"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                AssetDatabase.CreateFolder("Assets/Materials", "LungStructure");
            }

            PrepareLungStructureModels();
            Material trachea = LungTissue("Trachea.mat", new Color(0.95f, 0.74f, 0.6f), 0.26f);
            Material bronchi = LungTissue("Bronchi.mat", new Color(0.9f, 0.55f, 0.52f), 0.24f);
            Material lung = LungTissue("Lung.mat", new Color(0.96f, 0.58f, 0.64f), 0.08f);
            Material bronchiole = LungTissue("Bronchiole.mat", new Color(0.78f, 0.42f, 0.4f), 0.2f);
            Material alveolus = LungTissue("Alveolus.mat", new Color(0.99f, 0.78f, 0.74f), 0.12f);
            Material capillary = LungTissue("Capillary.mat", new Color(0.78f, 0.15f, 0.18f, 0.4f), 0.15f);
            SetTransparent(capillary);
            Material oxygen = LungTissue("Oxygen.mat", new Color(0.35f, 0.9f, 1f), 0.35f);
            Material carbonDioxide = LungTissue("CarbonDioxide.mat", new Color(0.96f, 0.62f, 0.16f), 0.3f);
            Material redCell = LungTissue("RedCell.mat", new Color(0.78f, 0.08f, 0.1f), 0.28f);

            var placements = new System.Collections.Generic.Dictionary<string, Vector3>();
            TextAsset airway = AssetDatabase.LoadAssetAtPath<TextAsset>(RespiratoryDir + "airway-path.txt");
            if (airway != null)
                ReadPlacements(airway.text, placements);
            TextAsset layout = AssetDatabase.LoadAssetAtPath<TextAsset>(LungStructureDir + "exchange-layout.txt");

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);
            GameObject overview = new GameObject("Overview");
            overview.transform.SetParent(model.transform, false);
            overview.transform.localScale = Vector3.one * 1.28f;
            PlaceLungMesh(overview.transform, RespiratoryDir, "Trachea", trachea, placements);
            Transform tracheaMesh = overview.transform.Find("Trachea");
            if (tracheaMesh != null)
            {
                tracheaMesh.localScale = new Vector3(1.7f, 1.6f, 1.7f);
                tracheaMesh.localPosition += new Vector3(0f, -0.012f, 0.014f);
            }
            PlaceLungMesh(overview.transform, RespiratoryDir, "BronchiRight", bronchi, placements);
            PlaceLungMesh(overview.transform, RespiratoryDir, "BronchiLeft", bronchi, placements);
            Transform bronchiRight = overview.transform.Find("BronchiRight");
            Transform bronchiLeft = overview.transform.Find("BronchiLeft");
            if (bronchiRight != null)
            {
                bronchiRight.localScale = Vector3.one * 1.35f;
                bronchiRight.localPosition += new Vector3(0f, 0.004f, 0.012f);
            }
            if (bronchiLeft != null)
            {
                bronchiLeft.localScale = Vector3.one * 1.35f;
                bronchiLeft.localPosition += new Vector3(0f, 0.004f, 0.012f);
            }
            PlaceLungMesh(overview.transform, RespiratoryDir, "LungRight", lung, placements);
            PlaceLungMesh(overview.transform, RespiratoryDir, "LungLeft", lung, placements);

            GameObject exchange = new GameObject("Exchange");
            exchange.transform.SetParent(model.transform, false);
            exchange.transform.localPosition = new Vector3(-0.014f, -0.006f, 0.016f);
            exchange.transform.localRotation = Quaternion.Euler(22f, 8f, -42f);
            exchange.transform.localScale = Vector3.one * 0.26f;
            PlaceLungMesh(exchange.transform, LungStructureDir, "Bronchiole", bronchiole, null);
            PlaceLungMesh(exchange.transform, LungStructureDir, "Capillary", capillary, null);
            PlaceAlveoli(exchange.transform, layout, alveolus);

            LiftAbovePage(model.transform, 0.02f);
            GasExchangeFlow flow = model.AddComponent<GasExchangeFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SetObject(serialized, "layoutAsset", layout);
            SetObject(serialized, "redCellMesh", LoadFirstMesh(LungStructureDir + "RedCell.obj"));
            SetObject(serialized, "oxygenMaterial", oxygen);
            SetObject(serialized, "carbonDioxideMaterial", carbonDioxide);
            SetObject(serialized, "redCellMaterial", redCell);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine("lung structure parts " + model.transform.childCount + " lift " + model.transform.localPosition.y.ToString("F3"));
        }

        static void PlaceAlveoli(Transform parent, TextAsset layout, Material material)
        {
            if (layout == null)
                return;
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(LungStructureDir + "Alveolus.obj");
            if (asset == null)
                return;
            string[] lines = layout.text.Split('\n');
            int index = 0;
            for (int i = 0; i < lines.Length; i++)
            {
                string[] part = lines[i].Trim().Split(' ');
                if (part.Length < 5 || part[0] != "alveolus")
                    continue;
                float x = float.Parse(part[1], System.Globalization.CultureInfo.InvariantCulture);
                float y = float.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture);
                float z = float.Parse(part[3], System.Globalization.CultureInfo.InvariantCulture);
                float radius = float.Parse(part[4], System.Globalization.CultureInfo.InvariantCulture);
                GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
                instance.name = "Alveolus" + index;
                instance.transform.localPosition = new Vector3(x, y, z);
                instance.transform.localScale = Vector3.one * radius;
                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
                {
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
                index++;
            }
        }

        static void PlaceLungMesh(Transform parent, string folder, string assetName, Material material, System.Collections.Generic.Dictionary<string, Vector3> placements)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(folder + assetName + ".obj");
            if (asset == null)
            {
                Debug.LogError("Missing lung-structure mesh " + assetName);
                return;
            }
            GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
            instance.name = assetName;
            Vector3 place;
            if (placements != null && placements.TryGetValue(assetName, out place))
                instance.transform.localPosition = place;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static Mesh LoadFirstMesh(string assetPath)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            for (int i = 0; i < assets.Length; i++)
            {
                Mesh mesh = assets[i] as Mesh;
                if (mesh != null)
                    return mesh;
            }
            return null;
        }

        static void SetObject(SerializedObject serialized, string propertyName, UnityEngine.Object value)
        {
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
                property.objectReferenceValue = value;
        }

        static void PrepareLungStructureModels()
        {
            string[] names = { "Alveolus", "Bronchiole", "Capillary", "RedCell" };
            for (int i = 0; i < names.Length; i++)
            {
                string path = LungStructureDir + names[i] + ".obj";
                ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.indexFormat = ModelImporterIndexFormat.UInt16;
                importer.SaveAndReimport();
            }
        }

        static void SetTransparent(Material material)
        {
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
        }

        static Material LungTissue(string fileName, Color color, float gloss)
        {
            string assetPath = LungStructureMaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_GlossyReflections", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        const string UrinaryDir = "Assets/Models/Urinary/";
        const string UrinaryMaterialDir = "Assets/Materials/Urinary/";

        public static bool RefreshUrinaryModel()
        {
            GameObject content = GameObject.Find("bodyr2_132_urinary/ARContent");
            if (content == null)
                return false;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(UrinaryDir + "KidneyLeft.obj") != null
                && AssetDatabase.LoadAssetAtPath<TextAsset>(UrinaryDir + "urine-paths.txt") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(UrinaryDir + "Tubule.obj") != null;
            Transform model = content.transform.Find("Model");
            bool current = model != null
                && model.Find("Overview/Bladder") != null
                && model.Find("Overview/Section/Tubule") != null
                && model.GetComponent<UrineFlow>() != null;
            if (!assetsReady || current)
                return false;
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildUrinary(content.transform, new StringBuilder());
            return true;
        }

        static void BuildUrinary(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Urinary"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                AssetDatabase.CreateFolder("Assets/Materials", "Urinary");
            }

            PrepareUrinaryModels();
            Material kidney = UrinaryTissue("Kidney.mat", new Color(0.8f, 0.34f, 0.34f), 0.12f);
            Material artery = UrinaryTissue("Artery.mat", new Color(0.74f, 0.12f, 0.14f), 0.2f);
            Material vein = UrinaryTissue("Vein.mat", new Color(0.24f, 0.34f, 0.7f), 0.18f);
            Material ureter = UrinaryTissue("Ureter.mat", new Color(0.91f, 0.8f, 0.66f), 0.14f);
            Material bladder = UrinaryTissue("Bladder.mat", new Color(0.94f, 0.58f, 0.38f), 0.16f);
            Material urethra = UrinaryTissue("Urethra.mat", new Color(0.84f, 0.48f, 0.38f), 0.14f);
            Material afferent = UrinaryTissue("Afferent.mat", new Color(0.78f, 0.16f, 0.16f), 0.18f);
            Material efferent = UrinaryTissue("Efferent.mat", new Color(0.62f, 0.18f, 0.38f), 0.16f);
            Material tubule = UrinaryTissue("Tubule.mat", new Color(0.96f, 0.84f, 0.62f), 0.12f);
            Material glomerulus = UrinaryTissue("Glomerulus.mat", new Color(0.82f, 0.2f, 0.2f), 0.2f);
            Material capsule = UrinaryTissue("Capsule.mat", new Color(0.96f, 0.92f, 0.84f, 0.32f), 0.08f);
            SetTransparent(capsule);
            Material blood = UrinaryTissue("Blood.mat", new Color(0.8f, 0.1f, 0.12f), 0.24f);
            Material venous = UrinaryTissue("Venous.mat", new Color(0.26f, 0.38f, 0.78f), 0.22f);
            Material urine = UrinaryTissue("Urine.mat", new Color(0.96f, 0.74f, 0.2f), 0.28f);
            Material reabsorb = UrinaryTissue("Reabsorb.mat", new Color(0.42f, 0.8f, 0.58f), 0.2f);

            TextAsset layout = AssetDatabase.LoadAssetAtPath<TextAsset>(UrinaryDir + "urine-paths.txt");
            Vector3 hilum = ReadUrinaryPoint(layout, "hilum");
            Vector4 glomerulusPoint = ReadUrinaryPoint4(layout, "glomerulus");
            Vector4 capsulePoint = ReadUrinaryPoint4(layout, "capsule");

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);
            GameObject overview = new GameObject("Overview");
            overview.transform.SetParent(model.transform, false);
            overview.transform.localScale = Vector3.one * 0.72f;

            PlaceUrinaryMesh(overview.transform, "KidneyLeft", kidney);
            PlaceUrinaryMesh(overview.transform, "KidneyRight", kidney);
            PlaceUrinaryMesh(overview.transform, "Aorta", artery);
            PlaceUrinaryMesh(overview.transform, "VenaCava", vein);
            PlaceUrinaryMesh(overview.transform, "RenalArteryLeft", artery);
            PlaceUrinaryMesh(overview.transform, "RenalArteryRight", artery);
            PlaceUrinaryMesh(overview.transform, "RenalVeinLeft", vein);
            PlaceUrinaryMesh(overview.transform, "RenalVeinRight", vein);
            PlaceUrinaryMesh(overview.transform, "UreterLeft", ureter);
            PlaceUrinaryMesh(overview.transform, "UreterRight", ureter);
            PlaceUrinaryPivot(overview.transform, "Bladder", bladder);
            PlaceUrinaryMesh(overview.transform, "Urethra", urethra);

            GameObject section = new GameObject("Section");
            section.transform.SetParent(overview.transform, false);
            section.transform.localPosition = hilum + new Vector3(0.006f, 0.01f, 0.02f);
            section.transform.localRotation = Quaternion.Euler(12f, -24f, 8f);
            section.transform.localScale = Vector3.one * 0.16f;
            PlaceUrinaryMesh(section.transform, "Afferent", afferent);
            PlaceUrinaryMesh(section.transform, "Efferent", efferent);
            PlaceUrinaryMesh(section.transform, "Tubule", tubule);
            PlaceUrinarySphere(section.transform, "Glomerulus", glomerulus, glomerulusPoint);
            PlaceUrinarySphere(section.transform, "Capsule", capsule, capsulePoint);

            LiftAbovePage(model.transform, 0.02f);
            UrineFlow flow = model.AddComponent<UrineFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SetObject(serialized, "layoutAsset", layout);
            SetObject(serialized, "bloodMaterial", blood);
            SetObject(serialized, "venousMaterial", venous);
            SetObject(serialized, "urineMaterial", urine);
            SetObject(serialized, "reabsorbMaterial", reabsorb);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine("urinary lift " + model.transform.localPosition.y.ToString("F3"));
        }

        static void PlaceUrinaryMesh(Transform parent, string assetName, Material material)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(UrinaryDir + assetName + ".obj");
            if (asset == null)
            {
                Debug.LogError("Missing urinary mesh " + assetName);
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

        static void PlaceUrinaryPivot(Transform parent, string assetName, Material material)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(UrinaryDir + assetName + ".obj");
            if (asset == null)
                return;
            GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
            instance.name = assetName + "Mesh";
            Renderer renderer = instance.GetComponentInChildren<Renderer>();
            if (renderer == null)
                return;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Vector3 center = instance.transform.InverseTransformPoint(renderer.bounds.center);
            GameObject pivot = new GameObject(assetName);
            pivot.transform.SetParent(parent, false);
            pivot.transform.localPosition = center;
            instance.transform.SetParent(pivot.transform, false);
            instance.transform.localPosition = -center;
        }

        static void PlaceUrinarySphere(Transform parent, string assetName, Material material, Vector4 placement)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(UrinaryDir + "Glomerulus.obj");
            if (asset == null)
                return;
            GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
            instance.name = assetName;
            instance.transform.localPosition = new Vector3(placement.x, placement.y, placement.z);
            instance.transform.localScale = Vector3.one * placement.w;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static Vector3 ReadUrinaryPoint(TextAsset layout, string key)
        {
            Vector4 point = ReadUrinaryPoint4(layout, key);
            return new Vector3(point.x, point.y, point.z);
        }

        static Vector4 ReadUrinaryPoint4(TextAsset layout, string key)
        {
            if (layout == null)
                return Vector4.zero;
            string[] lines = layout.text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string[] part = lines[i].Trim().Split(' ');
                if (part.Length < 4 || part[0] != key)
                    continue;
                float x = float.Parse(part[1], System.Globalization.CultureInfo.InvariantCulture);
                float y = float.Parse(part[2], System.Globalization.CultureInfo.InvariantCulture);
                float z = float.Parse(part[3], System.Globalization.CultureInfo.InvariantCulture);
                float extra = part.Length > 4
                    ? float.Parse(part[4], System.Globalization.CultureInfo.InvariantCulture)
                    : 0f;
                return new Vector4(x, y, z, extra);
            }
            return Vector4.zero;
        }

        static void PrepareUrinaryModels()
        {
            string[] names = {
                "KidneyLeft", "KidneyRight", "Bladder", "UreterLeft", "UreterRight",
                "Aorta", "VenaCava", "RenalArteryLeft", "RenalArteryRight",
                "RenalVeinLeft", "RenalVeinRight", "Urethra",
                "Afferent", "Efferent", "Tubule", "Glomerulus"
            };
            for (int i = 0; i < names.Length; i++)
            {
                ModelImporter importer = AssetImporter.GetAtPath(UrinaryDir + names[i] + ".obj") as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.indexFormat = ModelImporterIndexFormat.UInt16;
                importer.SaveAndReimport();
            }
        }

        static Material UrinaryTissue(string fileName, Color color, float gloss)
        {
            string assetPath = UrinaryMaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_GlossyReflections", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        const string VesselDir = "Assets/Models/Vessels/";
        const string VesselMaterialDir = "Assets/Materials/Vessels/";

        public static bool RefreshVesselModel()
        {
            GameObject content = GameObject.Find("body_104_bloodvessels/ARContent");
            if (content == null)
                return false;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(VesselDir + "Arteries.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(VesselDir + "Skin.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(VesselDir + "CapillaryBed.obj") != null
                && AssetDatabase.LoadAssetAtPath<TextAsset>(VesselDir + "vessel-paths.txt") != null;
            Transform model = content.transform.Find("Model");
            bool current = model != null
                && model.Find("Overview/Arteries") != null
                && model.Find("Overview/Skin") != null
                && model.Find("Overview/Heart/LeftVentricle") != null
                && model.Find("Capillary/CapillaryBed") != null
                && model.Find("VeinSection/VeinTube") != null
                && model.Find("Compare/ArteryCut") != null
                && model.GetComponent<VesselFlow>() != null;
            if (!assetsReady || current)
                return false;
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildVessels(content.transform, new StringBuilder());
            return true;
        }

        static void BuildVessels(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Vessels"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                AssetDatabase.CreateFolder("Assets/Materials", "Vessels");
            }

            PrepareVesselModels();
            Material skin = VesselTissue("Skin.mat", new Color(0.95f, 0.83f, 0.75f, 0.2f), 0.08f);
            SetTransparent(skin);
            skin.SetInt("_Cull", (int)CullMode.Off);
            Material artery = VesselTissue("Artery.mat", new Color(0.74f, 0.12f, 0.14f), 0.18f);
            Material pulmonaryArtery = VesselTissue("PulmonaryArtery.mat", new Color(0.28f, 0.4f, 0.78f), 0.18f);
            Material vein = VesselTissue("Vein.mat", new Color(0.22f, 0.34f, 0.68f), 0.16f);
            Material pulmonaryVein = VesselTissue("PulmonaryVein.mat", new Color(0.78f, 0.16f, 0.18f), 0.16f);
            Material heart = VesselTissue("Heart.mat", new Color(0.8f, 0.22f, 0.24f), 0.16f);
            Material arteryWall = VesselTissue("ArteryWall.mat", new Color(0.7f, 0.2f, 0.22f), 0.14f);
            Material veinWall = VesselTissue("VeinWall.mat", new Color(0.58f, 0.66f, 0.8f), 0.12f);
            Material capillary = VesselTissue("Capillary.mat", new Color(0.93f, 0.58f, 0.6f), 0.1f);
            Material cusp = VesselTissue("Cusp.mat", new Color(0.96f, 0.93f, 0.86f), 0.1f);
            Material tissue = VesselTissue("Tissue.mat", new Color(0.96f, 0.78f, 0.74f, 0.28f), 0.06f);
            SetTransparent(tissue);
            tissue.SetInt("_Cull", (int)CullMode.Off);
            SetDoubleSided(arteryWall);
            SetDoubleSided(veinWall);
            SetDoubleSided(capillary);
            SetDoubleSided(cusp);
            Material oxygenated = VesselBlood("Oxygenated.mat", new Color(1f, 0.58f, 0.5f));
            Material deoxygenated = VesselBlood("Deoxygenated.mat", new Color(0.62f, 0.78f, 1f));
            Material leaving = VesselBlood("Leaving.mat", new Color(0.95f, 0.78f, 0.28f));
            Material arriving = VesselBlood("Arriving.mat", new Color(0.62f, 0.45f, 0.82f));

            TextAsset layout = AssetDatabase.LoadAssetAtPath<TextAsset>(VesselDir + "vessel-paths.txt");
            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);
            GameObject overview = new GameObject("Overview");
            overview.transform.SetParent(model.transform, false);
            overview.transform.localScale = Vector3.one * 0.13f;

            PlaceVesselMesh(overview.transform, "Skin", skin);
            PlaceVesselMesh(overview.transform, "Arteries", artery);
            PlaceVesselMesh(overview.transform, "PulmonaryArteries", pulmonaryArtery);
            PlaceVesselMesh(overview.transform, "Veins", vein);
            PlaceVesselMesh(overview.transform, "PulmonaryVeins", pulmonaryVein);
            GameObject heartRoot = new GameObject("Heart");
            heartRoot.transform.SetParent(overview.transform, false);
            PlaceVesselMesh(heartRoot.transform, "RightAtrium", heart);
            PlaceVesselMesh(heartRoot.transform, "RightVentricle", heart);
            PlaceVesselMesh(heartRoot.transform, "LeftAtrium", heart);
            PlaceVesselMesh(heartRoot.transform, "LeftVentricle", heart);

            GameObject capillaryRoot = new GameObject("Capillary");
            capillaryRoot.transform.SetParent(model.transform, false);
            capillaryRoot.transform.localRotation = Quaternion.Euler(12f, -32f, 8f);
            capillaryRoot.transform.localScale = Vector3.zero;
            PlaceVesselMesh(capillaryRoot.transform, "CapillaryBed", capillary);
            PlaceVesselMesh(capillaryRoot.transform, "Tissue", tissue);

            GameObject veinRoot = new GameObject("VeinSection");
            veinRoot.transform.SetParent(model.transform, false);
            veinRoot.transform.localRotation = Quaternion.Euler(0f, 26f, 0f);
            veinRoot.transform.localScale = Vector3.zero;
            PlaceVesselMesh(veinRoot.transform, "VeinTube", veinWall);
            PlaceCusp(veinRoot.transform, "HingeA0", new Vector3(0.41f, -0.28f, 0f), new Vector3(0f, 180f, 0f), cusp);
            PlaceCusp(veinRoot.transform, "HingeB0", new Vector3(-0.41f, -0.28f, 0f), Vector3.zero, cusp);
            PlaceCusp(veinRoot.transform, "HingeA1", new Vector3(0.41f, 0.42f, 0f), new Vector3(0f, 180f, 0f), cusp);
            PlaceCusp(veinRoot.transform, "HingeB1", new Vector3(-0.41f, 0.42f, 0f), Vector3.zero, cusp);

            GameObject compareRoot = new GameObject("Compare");
            compareRoot.transform.SetParent(model.transform, false);
            compareRoot.transform.localRotation = Quaternion.Euler(12f, 22f, 0f);
            compareRoot.transform.localScale = Vector3.zero;
            PlaceVesselMoved(compareRoot.transform, "ArteryCut", arteryWall, new Vector3(-1.05f, 0f, 0f));
            PlaceVesselMoved(compareRoot.transform, "CapillaryTube", capillary, Vector3.zero);
            PlaceVesselMoved(compareRoot.transform, "VeinCut", veinWall, new Vector3(1.05f, 0f, 0f));
            PlaceCusp(compareRoot.transform, "HingeCA", new Vector3(1.46f, 0f, 0f), new Vector3(0f, 180f, 0f), cusp);
            PlaceCusp(compareRoot.transform, "HingeCB", new Vector3(0.64f, 0f, 0f), Vector3.zero, cusp);

            LiftAbovePage(model.transform, 0.012f);
            VesselFlow flow = model.AddComponent<VesselFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SetObject(serialized, "layoutAsset", layout);
            SetObject(serialized, "oxygenatedMaterial", oxygenated);
            SetObject(serialized, "deoxygenatedMaterial", deoxygenated);
            SetObject(serialized, "leavingMaterial", leaving);
            SetObject(serialized, "arrivingMaterial", arriving);
            GameObject cellAsset = AssetDatabase.LoadAssetAtPath<GameObject>(VesselDir + "RedCell.obj");
            if (cellAsset != null)
            {
                MeshFilter cellFilter = cellAsset.GetComponentInChildren<MeshFilter>();
                if (cellFilter != null)
                    SetObject(serialized, "cellMesh", cellFilter.sharedMesh);
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            log.AppendLine("vessel lift " + model.transform.localPosition.y.ToString("F3"));
        }

        static void PlaceVesselMesh(Transform parent, string assetName, Material material)
        {
            PlaceVesselMoved(parent, assetName, material, Vector3.zero);
        }

        static void PlaceVesselMoved(Transform parent, string assetName, Material material, Vector3 localPosition)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(VesselDir + assetName + ".obj");
            if (asset == null)
            {
                Debug.LogError("Missing vessel mesh " + assetName);
                return;
            }
            GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
            instance.name = assetName;
            instance.transform.localPosition = localPosition;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
        }

        static void PlaceCusp(Transform parent, string name, Vector3 position, Vector3 euler, Material material)
        {
            GameObject hinge = new GameObject(name);
            hinge.transform.SetParent(parent, false);
            hinge.transform.localPosition = position;
            hinge.transform.localRotation = Quaternion.Euler(euler);
            PlaceVesselMesh(hinge.transform, "VeinCusp", material);
        }

        static void PrepareVesselModels()
        {
            string[] names = {
                "Skin", "Arteries", "PulmonaryArteries", "Veins", "PulmonaryVeins",
                "RightAtrium", "RightVentricle", "LeftAtrium", "LeftVentricle",
                "CapillaryBed", "Tissue", "VeinTube", "VeinCusp",
                "ArteryCut", "VeinCut", "CapillaryTube", "RedCell"
            };
            for (int i = 0; i < names.Length; i++)
            {
                ModelImporter importer = AssetImporter.GetAtPath(VesselDir + names[i] + ".obj") as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                importer.normalSmoothingAngle = 70f;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.indexFormat = ModelImporterIndexFormat.UInt32;
                importer.SaveAndReimport();
            }
        }

        static void SetDoubleSided(Material material)
        {
            material.SetInt("_Cull", (int)CullMode.Off);
            EditorUtility.SetDirty(material);
        }

        static Material VesselTissue(string fileName, Color color, float gloss)
        {
            string assetPath = VesselMaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_GlossyReflections", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material VesselBlood(string fileName, Color color)
        {
            Material material = VesselTissue(fileName, color, 0.24f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * 0.55f);
            EditorUtility.SetDirty(material);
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

        const string BloodDir = "Assets/Models/Blood/";
        const string BloodMaterialDir = "Assets/Materials/Blood/";

        public static bool RefreshBloodModel()
        {
            GameObject content = GameObject.Find("bodyr2_107_bloodcomponents/ARContent");
            if (content == null)
                return false;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(BloodDir + "TubeGlass.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(BloodDir + "RedCell.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(BloodDir + "WhiteCell.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(BloodDir + "Platelet.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(BloodDir + "Vessel.obj") != null;
            Transform model = content.transform.Find("Model");
            bool current = model != null
                && model.Find("Tube/Glass") != null
                && model.Find("Tube/Plasma") != null
                && model.Find("Oxygen/Vessel") != null
                && model.Find("Defense/WhiteCell/Nucleus") != null
                && model.Find("Repair/VesselNotch") != null
                && model.Find("Transport/PlasmaVolume") != null
                && model.GetComponent<BloodComponentsFlow>() != null;
            if (!assetsReady || current)
                return false;
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildBlood(content.transform, new StringBuilder());
            return true;
        }

        static void BuildBlood(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Blood"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                AssetDatabase.CreateFolder("Assets/Materials", "Blood");
            }

            PrepareBloodModels();
            Material glass = BloodMat("Glass.mat", new Color(0.9f, 0.95f, 0.97f, 0.16f), 0.2f, true);
            glass.renderQueue = 3020;
            Material plasma = BloodMat("Plasma.mat", new Color(1f, 0.72f, 0.12f, 1f), 0.18f, false);
            plasma.EnableKeyword("_EMISSION");
            plasma.SetColor("_EmissionColor", new Color(0.35f, 0.2f, 0.02f));
            Material buffy = BloodMat("Buffy.mat", new Color(0.98f, 0.94f, 0.86f, 0.96f), 0.08f, true);
            Material redLayer = BloodMat("RedLayer.mat", new Color(0.62f, 0.07f, 0.09f, 1f), 0.12f, false);
            redLayer.EnableKeyword("_EMISSION");
            redLayer.SetColor("_EmissionColor", new Color(0.18f, 0.02f, 0.02f));
            Material redCell = BloodMat("RedCell.mat", new Color(0.76f, 0.1f, 0.12f, 1f), 0.22f, false);
            redCell.EnableKeyword("_EMISSION");
            redCell.SetColor("_EmissionColor", new Color(0.28f, 0.03f, 0.03f));
            Material whiteCell = BloodMat("WhiteCell.mat", new Color(0.98f, 0.9f, 0.82f, 0.78f), 0.14f, true);
            whiteCell.SetInt("_Cull", (int)CullMode.Off);
            Material nucleus = BloodMat("Nucleus.mat", new Color(0.4f, 0.22f, 0.58f, 1f), 0.16f, false);
            Material platelet = BloodMat("Platelet.mat", new Color(0.94f, 0.76f, 0.38f, 1f), 0.14f, false);
            Material microbe = BloodMat("Microbe.mat", new Color(0.25f, 0.58f, 0.54f, 1f), 0.18f, false);
            Material vessel = BloodMat("Vessel.mat", new Color(0.96f, 0.78f, 0.76f, 0.34f), 0.1f, true);
            vessel.SetInt("_Cull", (int)CullMode.Off);
            Material plug = BloodMat("Plug.mat", new Color(0.94f, 0.74f, 0.66f, 0.92f), 0.1f, true);
            Material oxygen = BloodMat("Oxygen.mat", new Color(0.42f, 0.78f, 0.96f, 1f), 0.2f, false);
            oxygen.EnableKeyword("_EMISSION");
            oxygen.SetColor("_EmissionColor", new Color(0.18f, 0.36f, 0.48f));
            Material nutrient = BloodMat("Nutrient.mat", new Color(0.95f, 0.55f, 0.18f, 1f), 0.2f, false);
            nutrient.EnableKeyword("_EMISSION");
            nutrient.SetColor("_EmissionColor", new Color(0.32f, 0.16f, 0.04f));
            Material waste = BloodMat("Waste.mat", new Color(0.46f, 0.56f, 0.4f, 1f), 0.12f, false);
            Material plasmaVolume = BloodMat("PlasmaVolume.mat", new Color(1f, 0.74f, 0.16f, 0.62f), 0.12f, true);
            plasmaVolume.SetInt("_Cull", (int)CullMode.Off);
            plasmaVolume.EnableKeyword("_EMISSION");
            plasmaVolume.SetColor("_EmissionColor", new Color(0.4f, 0.26f, 0.04f));

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);
            GameObject tube = new GameObject("Tube");
            tube.transform.SetParent(model.transform, false);
            PlaceBlood(tube.transform, "TubeGlass", "Glass", glass, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceBlood(tube.transform, "RedFill", "Red", redLayer, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceBlood(tube.transform, "BuffyFill", "Buffy", buffy, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceBlood(tube.transform, "PlasmaFill", "Plasma", plasma, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceSampleCells(tube.transform, redCell, whiteCell, nucleus, platelet);

            GameObject oxygenScene = new GameObject("Oxygen");
            oxygenScene.transform.SetParent(model.transform, false);
            PlaceBlood(oxygenScene.transform, "Vessel", "Vessel", vessel, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceBlood(oxygenScene.transform, "RedCell", "CellTemplate", redCell, Vector3.zero, Quaternion.identity, Vector3.one * 0.02f);
            PlaceBlood(oxygenScene.transform, "Molecule", "DotTemplate", oxygen, Vector3.zero, Quaternion.identity, Vector3.one * 0.007f);

            GameObject defense = new GameObject("Defense");
            defense.transform.SetParent(model.transform, false);
            GameObject white = PlaceBlood(defense.transform, "WhiteCell", "WhiteCell", whiteCell, Vector3.zero, Quaternion.identity, Vector3.one * 0.056f);
            PlaceBlood(white.transform, "Nucleus", "Nucleus", nucleus, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceBlood(defense.transform, "Microbe", "Microbe", microbe, new Vector3(0.058f, 0.004f, 0.012f), Quaternion.identity, Vector3.one * 0.028f);

            GameObject repair = new GameObject("Repair");
            repair.transform.SetParent(model.transform, false);
            PlaceBlood(repair.transform, "VesselNotch", "VesselNotch", vessel, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceBlood(repair.transform, "Plug", "Plug", plug, new Vector3(0f, 0.024f, 0f), Quaternion.identity, Vector3.zero);
            PlaceBlood(repair.transform, "Platelet", "PlateletTemplate", platelet, Vector3.zero, Quaternion.identity, Vector3.one * 0.012f);

            GameObject transport = new GameObject("Transport");
            transport.transform.SetParent(model.transform, false);
            PlaceBlood(transport.transform, "Vessel", "Vessel", vessel, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceBlood(transport.transform, "PlasmaVolume", "PlasmaVolume", plasmaVolume, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceBlood(transport.transform, "Molecule", "NutrientTemplate", nutrient, Vector3.zero, Quaternion.identity, Vector3.one * 0.0065f);
            PlaceBlood(transport.transform, "Waste", "WasteTemplate", waste, Vector3.zero, Quaternion.identity, Vector3.one * 0.006f);

            oxygenScene.SetActive(false);
            defense.SetActive(false);
            repair.SetActive(false);
            transport.SetActive(false);
            oxygenScene.transform.Find("CellTemplate").gameObject.SetActive(false);
            oxygenScene.transform.Find("DotTemplate").gameObject.SetActive(false);
            repair.transform.Find("PlateletTemplate").gameObject.SetActive(false);
            transport.transform.Find("NutrientTemplate").gameObject.SetActive(false);
            transport.transform.Find("WasteTemplate").gameObject.SetActive(false);
            oxygenScene.SetActive(true);
            defense.SetActive(true);
            repair.SetActive(true);
            transport.SetActive(true);
            oxygenScene.transform.localScale = Vector3.zero;
            defense.transform.localScale = Vector3.zero;
            repair.transform.localScale = Vector3.zero;
            transport.transform.localScale = Vector3.zero;

            model.AddComponent<BloodComponentsFlow>();
            LiftAbovePage(model.transform, 0.012f);
            log.AppendLine("blood components " + model.transform.localPosition.y.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
        }

        static void PlaceSampleCells(Transform tube, Material redCell, Material whiteCell, Material nucleus, Material platelet)
        {
            Vector3[] reds =
            {
                new Vector3(-0.008f, 0.041f, 0.006f),
                new Vector3(0.006f, 0.040f, 0.008f),
                new Vector3(0.0f, 0.042f, -0.006f),
                new Vector3(-0.012f, 0.039f, -0.004f),
                new Vector3(0.012f, 0.041f, -0.002f)
            };
            for (int i = 0; i < reds.Length; i++)
                PlaceBlood(tube, "RedCell", "SampleRed" + i, redCell, reds[i], Quaternion.Euler(72f, i * 28f, 0f), Vector3.one * 0.013f);
            GameObject sampleWhite = PlaceBlood(tube, "WhiteCell", "SampleWhite", whiteCell, new Vector3(0.004f, 0.048f, 0.004f), Quaternion.identity, Vector3.one * 0.016f);
            PlaceBlood(sampleWhite.transform, "Nucleus", "Nucleus", nucleus, Vector3.zero, Quaternion.identity, Vector3.one);
            PlaceBlood(tube, "Platelet", "SamplePlatelet0", platelet, new Vector3(-0.01f, 0.049f, 0.006f), Quaternion.Euler(70f, 10f, 20f), Vector3.one * 0.008f);
            PlaceBlood(tube, "Platelet", "SamplePlatelet1", platelet, new Vector3(0.012f, 0.048f, -0.004f), Quaternion.Euler(60f, 40f, 10f), Vector3.one * 0.007f);
        }

        static GameObject PlaceBlood(Transform parent, string assetName, string objectName, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(BloodDir + assetName + ".obj");
            if (asset == null)
            {
                Debug.LogError("Missing blood mesh " + assetName);
                return new GameObject(objectName);
            }
            GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
            instance.name = objectName;
            instance.transform.localPosition = position;
            instance.transform.localRotation = rotation;
            instance.transform.localScale = scale;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return instance;
        }

        static void PrepareBloodModels()
        {
            string[] names =
            {
                "TubeGlass", "RedFill", "BuffyFill", "PlasmaFill", "RedCell", "WhiteCell", "Nucleus",
                "Platelet", "Microbe", "Vessel", "VesselNotch", "Plug", "Molecule", "Waste", "PlasmaVolume"
            };
            for (int i = 0; i < names.Length; i++)
            {
                ModelImporter importer = AssetImporter.GetAtPath(BloodDir + names[i] + ".obj") as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                importer.normalSmoothingAngle = 70f;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.indexFormat = ModelImporterIndexFormat.UInt16;
                importer.SaveAndReimport();
            }
        }

        static Material BloodMat(string fileName, Color color, float gloss, bool transparent)
        {
            string assetPath = BloodMaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_GlossyReflections", 0f);
            if (transparent)
                SetTransparent(material);
            else
            {
                material.SetFloat("_Mode", 0f);
                material.SetInt("_SrcBlend", (int)BlendMode.One);
                material.SetInt("_DstBlend", (int)BlendMode.Zero);
                material.SetInt("_ZWrite", 1);
                material.DisableKeyword("_ALPHABLEND_ON");
                material.renderQueue = -1;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        const string AuxiliaryDir = "Assets/Models/Auxiliary/";
        const string AuxiliaryMaterialDir = "Assets/Materials/Auxiliary/";
        static readonly Vector3 LungAnchor = new Vector3(0.001f, -0.064f, -0.008f);
        static readonly Vector3 ColonAnchor = new Vector3(0f, -0.080f, 0f);

        public static bool RefreshAuxiliaryModel()
        {
            GameObject content = GameObject.Find("bodyr2_133_auxiliaryorgans/ARContent");
            if (content == null)
                return false;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(AuxiliaryDir + "SweatGland.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(AuxiliaryDir + "Dermis.obj") != null
                && AssetDatabase.LoadAssetAtPath<TextAsset>(AuxiliaryDir + "auxiliary-paths.txt") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(RespiratoryDir + "LungRight.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(DigestiveDir + "Rectum.obj") != null;
            Transform model = content.transform.Find("Model");
            bool current = model != null
                && model.Find("Skin/SweatGland") != null
                && model.Find("Skin/Dermis") != null
                && model.Find("Lungs/LungRight") != null
                && model.Find("Lungs/Trachea") != null
                && model.Find("Colon/Rectum") != null
                && model.Find("Colon/TransverseColon") != null
                && model.GetComponent<AuxiliaryFlow>() != null;
            if (!assetsReady || current)
                return false;
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildAuxiliary(content.transform, new StringBuilder());
            return true;
        }

        static void BuildAuxiliary(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Auxiliary"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                AssetDatabase.CreateFolder("Assets/Materials", "Auxiliary");
            }

            PrepareAuxiliaryModels();
            Material fat = AuxMat("Fat.mat", new Color(0.97f, 0.78f, 0.28f, 1f), 0.16f, false);
            Material dermis = AuxMat("Dermis.mat", new Color(0.93f, 0.5f, 0.48f, 1f), 0.14f, false);
            Material epidermis = AuxMat("Epidermis.mat", new Color(0.78f, 0.55f, 0.36f, 1f), 0.18f, false);
            Material gland = AuxMat("Gland.mat", new Color(0.96f, 0.86f, 0.42f, 1f), 0.2f, false);
            Material hair = AuxMat("Hair.mat", new Color(0.28f, 0.16f, 0.1f, 1f), 0.22f, false);
            Material follicle = AuxMat("Follicle.mat", new Color(0.84f, 0.62f, 0.46f, 1f), 0.14f, false);
            Material capillary = AuxMat("Capillary.mat", new Color(0.78f, 0.16f, 0.18f, 1f), 0.18f, false);
            Material pore = AuxMat("Pore.mat", new Color(0.45f, 0.28f, 0.2f, 1f), 0.1f, false);
            Material sweat = AuxMat("Sweat.mat", new Color(0.55f, 0.84f, 0.98f, 0.82f), 0.45f, true);
            Material salt = AuxMat("Salt.mat", new Color(0.98f, 0.98f, 0.96f, 1f), 0.35f, false);
            Material lung = AuxMat("Lung.mat", new Color(0.96f, 0.55f, 0.62f, 1f), 0.1f, false);
            Material airway = AuxMat("Airway.mat", new Color(0.96f, 0.76f, 0.6f, 1f), 0.22f, false);
            Material alveolus = AuxMat("Alveolus.mat", new Color(0.98f, 0.72f, 0.74f, 1f), 0.16f, false);
            Material gas = AuxMat("Gas.mat", new Color(0.45f, 0.62f, 0.78f, 0.85f), 0.2f, true);
            Material vapor = AuxMat("Vapor.mat", new Color(0.88f, 0.95f, 0.99f, 0.75f), 0.2f, true);
            Material bowel = AuxMat("Bowel.mat", new Color(0.8f, 0.52f, 0.4f, 1f), 0.16f, false);
            Material food = AuxMat("Food.mat", new Color(0.62f, 0.4f, 0.2f, 1f), 0.2f, false);
            Material wave = AuxMat("Wave.mat", new Color(0.95f, 0.72f, 0.58f, 0.45f), 0.1f, true);

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);

            GameObject skin = new GameObject("Skin");
            skin.transform.SetParent(model.transform, false);
            skin.transform.localPosition = new Vector3(-0.055f, 0f, 0f);
            skin.transform.localScale = Vector3.one * 0.82f;
            PlaceAux(AuxiliaryDir, skin.transform, "Fat", "Fat", fat, Vector3.zero, Vector3.one);
            PlaceAux(AuxiliaryDir, skin.transform, "Dermis", "Dermis", dermis, Vector3.zero, Vector3.one);
            PlaceAux(AuxiliaryDir, skin.transform, "Epidermis", "Epidermis", epidermis, Vector3.zero, Vector3.one);
            PlaceAux(AuxiliaryDir, skin.transform, "SweatGland", "SweatGland", gland, Vector3.zero, Vector3.one);
            PlaceAux(AuxiliaryDir, skin.transform, "Pore", "Pore", pore, Vector3.zero, Vector3.one);
            PlaceAux(AuxiliaryDir, skin.transform, "PoreB", "PoreB", pore, Vector3.zero, Vector3.one);
            PlaceAux(AuxiliaryDir, skin.transform, "Hair", "Hair", hair, Vector3.zero, Vector3.one);
            PlaceAux(AuxiliaryDir, skin.transform, "Follicle", "Follicle", follicle, Vector3.zero, Vector3.one);
            PlaceAux(AuxiliaryDir, skin.transform, "Capillary", "Capillary", capillary, Vector3.zero, Vector3.one);
            PlaceAux(AuxiliaryDir, skin.transform, "Drop", "DropTemplate", sweat, Vector3.zero, Vector3.one * 0.009f);
            PlaceAux(AuxiliaryDir, skin.transform, "Drop", "SaltTemplate", salt, Vector3.zero, Vector3.one * 0.0035f);

            var lungPlaces = new System.Collections.Generic.Dictionary<string, Vector3>();
            TextAsset airwayFile = AssetDatabase.LoadAssetAtPath<TextAsset>(RespiratoryDir + "airway-path.txt");
            if (airwayFile != null)
                ReadPlacements(airwayFile.text, lungPlaces);
            GameObject lungs = new GameObject("Lungs");
            lungs.transform.SetParent(model.transform, false);
            lungs.transform.localScale = Vector3.one * 0.46f;
            PlaceAnchored(RespiratoryDir, lungs.transform, "Trachea", airway, lungPlaces, LungAnchor);
            PlaceAnchored(RespiratoryDir, lungs.transform, "BronchiRight", airway, lungPlaces, LungAnchor);
            PlaceAnchored(RespiratoryDir, lungs.transform, "BronchiLeft", airway, lungPlaces, LungAnchor);
            Transform bronchiRight = lungs.transform.Find("BronchiRight");
            Transform bronchiLeft = lungs.transform.Find("BronchiLeft");
            if (bronchiRight != null)
                bronchiRight.localPosition += new Vector3(0f, 0.002f, 0.016f);
            if (bronchiLeft != null)
                bronchiLeft.localPosition += new Vector3(0f, 0.002f, 0.016f);
            PlaceAnchored(RespiratoryDir, lungs.transform, "LungRight", lung, lungPlaces, LungAnchor);
            PlaceAnchored(RespiratoryDir, lungs.transform, "LungLeft", lung, lungPlaces, LungAnchor);
            PlaceAux(LungStructureDir, lungs.transform, "Alveolus", "AlveolusA", alveolus, new Vector3(-0.046f, 0.04f, 0.024f), Vector3.one * 0.011f);
            PlaceAux(LungStructureDir, lungs.transform, "Alveolus", "AlveolusB", alveolus, new Vector3(-0.036f, 0.03f, 0.026f), Vector3.one * 0.009f);
            PlaceAux(LungStructureDir, lungs.transform, "Alveolus", "AlveolusC", alveolus, new Vector3(-0.042f, 0.05f, 0.02f), Vector3.one * 0.008f);
            PlaceAux(AuxiliaryDir, lungs.transform, "Drop", "GasTemplate", gas, Vector3.zero, Vector3.one * 0.008f);
            PlaceAux(AuxiliaryDir, lungs.transform, "Drop", "VaporTemplate", vapor, Vector3.zero, Vector3.one * 0.007f);

            var colonPlaces = new System.Collections.Generic.Dictionary<string, Vector3>();
            TextAsset tract = AssetDatabase.LoadAssetAtPath<TextAsset>(DigestiveDir + "tract-path.txt");
            if (tract != null)
                ReadPlacements(tract.text, colonPlaces);
            GameObject bowelObject = new GameObject("Colon");
            bowelObject.transform.SetParent(model.transform, false);
            bowelObject.transform.localPosition = new Vector3(0.058f, 0f, 0f);
            bowelObject.transform.localScale = Vector3.one * 0.95f;
            string[] colonNames = { "Caecum", "AscendingColon", "TransverseColon", "DescendingColon", "SigmoidColon", "Rectum" };
            for (int i = 0; i < colonNames.Length; i++)
                PlaceAnchored(DigestiveDir, bowelObject.transform, colonNames[i], bowel, colonPlaces, ColonAnchor);
            PlaceAux(AuxiliaryDir, bowelObject.transform, "Food", "FoodTemplate", food, Vector3.zero, Vector3.one * 0.012f);
            GameObject waveObject = PlaceAux(AuxiliaryDir, bowelObject.transform, "Wave", "Wave", wave, Vector3.zero, Vector3.one);
            if (waveObject != null)
                waveObject.SetActive(false);

            HideTemplate(skin.transform, "DropTemplate");
            HideTemplate(skin.transform, "SaltTemplate");
            HideTemplate(lungs.transform, "GasTemplate");
            HideTemplate(lungs.transform, "VaporTemplate");
            HideTemplate(bowelObject.transform, "FoodTemplate");

            AuxiliaryFlow flow = model.AddComponent<AuxiliaryFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SerializedProperty layout = serialized.FindProperty("layoutAsset");
            if (layout != null)
                layout.objectReferenceValue = AssetDatabase.LoadAssetAtPath<TextAsset>(AuxiliaryDir + "auxiliary-paths.txt");
            serialized.ApplyModifiedPropertiesWithoutUndo();
            LiftAbovePage(model.transform, 0.012f);
            log.AppendLine("auxiliary lift " + model.transform.localPosition.y.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture));
        }

        static void PlaceAnchored(string directory, Transform parent, string assetName, Material material, System.Collections.Generic.Dictionary<string, Vector3> placements, Vector3 anchor)
        {
            Vector3 place;
            if (!placements.TryGetValue(assetName, out place))
                place = Vector3.zero;
            PlaceAux(directory, parent, assetName, assetName, material, place - anchor, Vector3.one);
        }

        static GameObject PlaceAux(string directory, Transform parent, string assetName, string objectName, Material material, Vector3 position, Vector3 scale)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(directory + assetName + ".obj");
            if (asset == null)
            {
                Debug.LogError("Missing auxiliary mesh " + directory + assetName);
                return null;
            }
            GameObject instance = UnityEngine.Object.Instantiate(asset, parent);
            instance.name = objectName;
            instance.transform.localPosition = position;
            instance.transform.localScale = scale;
            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
            }
            return instance;
        }

        static void HideTemplate(Transform parent, string name)
        {
            Transform template = parent.Find(name);
            if (template != null)
                template.gameObject.SetActive(false);
        }

        static void PrepareAuxiliaryModels()
        {
            string[] names =
            {
                "Fat", "Dermis", "Epidermis", "SweatGland", "Pore", "PoreB",
                "Hair", "Follicle", "Capillary", "Drop", "Food", "Wave"
            };
            for (int i = 0; i < names.Length; i++)
            {
                ModelImporter importer = AssetImporter.GetAtPath(AuxiliaryDir + names[i] + ".obj") as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                importer.normalSmoothingAngle = 70f;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.indexFormat = ModelImporterIndexFormat.UInt16;
                importer.SaveAndReimport();
            }
        }

        static Material AuxMat(string fileName, Color color, float gloss, bool transparent)
        {
            string assetPath = AuxiliaryMaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_GlossyReflections", 0f);
            if (transparent)
                SetTransparent(material);
            else
            {
                material.SetFloat("_Mode", 0f);
                material.SetInt("_ZWrite", 1);
                material.DisableKeyword("_ALPHABLEND_ON");
                material.renderQueue = -1;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        const string LiverDir = "Assets/Models/LiverPancreas/";
        const string LiverMaterialDir = "Assets/Materials/LiverPancreas/";

        // Page 145 only. The other Refresh methods stay responsible for their own pages.
        public static bool RefreshLiverModel()
        {
            GameObject content = GameObject.Find("bodyr2_145_liverpancreas/ARContent");
            if (content == null)
                return false;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(LiverDir + "BileDuct.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(LiverDir + "PancreaticDuct.obj") != null
                && AssetDatabase.LoadAssetAtPath<TextAsset>(LiverDir + "liver-paths.txt") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(DigestiveDir + "Liver.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(DigestiveDir + "Duodenum.obj") != null;
            Transform model = content.transform.Find("Model");
            bool current = model != null
                && model.Find("Anatomy/Liver") != null
                && model.Find("Anatomy/Gallbladder") != null
                && model.Find("Anatomy/Pancreas") != null
                && model.Find("Anatomy/Stomach") != null
                && model.Find("Anatomy/Duodenum") != null
                && model.Find("Anatomy/BileDuct") != null
                && model.Find("Anatomy/PancreaticDuct") != null
                && model.Find("Emulsion/LargeA") != null
                && model.GetComponent<LiverPancreasFlow>() != null;
            if (!assetsReady || current)
                return false;
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildLiver(content.transform, new StringBuilder());
            return true;
        }

        static void BuildLiver(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/LiverPancreas"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                AssetDatabase.CreateFolder("Assets/Materials", "LiverPancreas");
            }

            PrepareLiverModels();
            Material liver = LiverMat("Liver.mat", new Color(0.74f, 0.32f, 0.28f, 1f), 0.16f, false);
            Material gallbladder = LiverMat("Gallbladder.mat", new Color(0.46f, 0.66f, 0.30f, 1f), 0.28f, false);
            Material pancreas = LiverMat("Pancreas.mat", new Color(0.93f, 0.76f, 0.52f, 1f), 0.22f, false);
            Material stomach = LiverMat("Stomach.mat", new Color(0.86f, 0.50f, 0.44f, 1f), 0.2f, false);
            Material duodenum = LiverMat("Duodenum.mat", new Color(0.86f, 0.60f, 0.50f, 1f), 0.22f, false);
            Material bileDuct = LiverMat("BileDuct.mat", new Color(0.62f, 0.76f, 0.18f, 0.78f), 0.2f, true);
            Material pancreaticDuct = LiverMat("PancreaticDuct.mat", new Color(0.42f, 0.66f, 0.90f, 0.72f), 0.2f, true);
            Material bile = LiverMat("Bile.mat", new Color(0.70f, 0.82f, 0.16f, 0.9f), 0.35f, true);
            Material juice = LiverMat("Juice.mat", new Color(0.55f, 0.78f, 0.96f, 0.82f), 0.3f, true);
            Material carb = LiverMat("EnzymeCarb.mat", new Color(0.95f, 0.62f, 0.18f, 1f), 0.35f, false);
            Material protein = LiverMat("EnzymeProtein.mat", new Color(0.82f, 0.32f, 0.42f, 1f), 0.35f, false);
            Material lipase = LiverMat("EnzymeLipase.mat", new Color(0.95f, 0.86f, 0.42f, 1f), 0.35f, false);
            Material fat = LiverMat("FatDrop.mat", new Color(0.98f, 0.78f, 0.12f, 0.92f), 0.45f, true);
            Material food = LiverMat("Food.mat", new Color(0.62f, 0.40f, 0.20f, 1f), 0.18f, false);

            var placements = new System.Collections.Generic.Dictionary<string, Vector3>();
            TextAsset path = AssetDatabase.LoadAssetAtPath<TextAsset>(LiverDir + "liver-paths.txt");
            if (path != null)
                ReadPlacements(path.text, placements);

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);
            GameObject anatomyObject = new GameObject("Anatomy");
            anatomyObject.transform.SetParent(model.transform, false);
            anatomyObject.transform.localScale = Vector3.one * 1.45f;
            Transform anatomy = anatomyObject.transform;
            Vector3 liverPlace;
            Vector3 gallbladderPlace;
            Vector3 pancreasPlace;
            Vector3 stomachPlace;
            Vector3 duodenumPlace;
            if (!placements.TryGetValue("Liver", out liverPlace))
                liverPlace = Vector3.zero;
            if (!placements.TryGetValue("Gallbladder", out gallbladderPlace))
                gallbladderPlace = Vector3.zero;
            if (!placements.TryGetValue("Pancreas", out pancreasPlace))
                pancreasPlace = Vector3.zero;
            if (!placements.TryGetValue("Stomach", out stomachPlace))
                stomachPlace = Vector3.zero;
            if (!placements.TryGetValue("Duodenum", out duodenumPlace))
                duodenumPlace = Vector3.zero;
            PlaceAux(DigestiveDir, anatomy, "Liver", "Liver", liver, liverPlace, Vector3.one);
            PlaceAux(DigestiveDir, anatomy, "Gallbladder", "Gallbladder", gallbladder, gallbladderPlace, Vector3.one);
            PlaceAux(DigestiveDir, anatomy, "Pancreas", "Pancreas", pancreas, pancreasPlace, Vector3.one);
            PlaceAux(DigestiveDir, anatomy, "Stomach", "Stomach", stomach, stomachPlace, Vector3.one);
            PlaceAux(DigestiveDir, anatomy, "Duodenum", "Duodenum", duodenum, duodenumPlace, Vector3.one);
            PlaceAux(LiverDir, anatomy, "BileDuct", "BileDuct", bileDuct, Vector3.zero, Vector3.one);
            PlaceAux(LiverDir, anatomy, "PancreaticDuct", "PancreaticDuct", pancreaticDuct, Vector3.zero, Vector3.one);
            PlaceAux(LiverDir, anatomy, "Sphere", "BileTemplate", bile, Vector3.zero, Vector3.one * 0.0034f);
            PlaceAux(LiverDir, anatomy, "Sphere", "BileFlowTemplate", bile, Vector3.zero, Vector3.one * 0.0034f);
            PlaceAux(LiverDir, anatomy, "Sphere", "JuiceTemplate", juice, Vector3.zero, Vector3.one * 0.0032f);
            PlaceAux(LiverDir, anatomy, "Sphere", "EnzymeCarb", carb, Vector3.zero, Vector3.one * 0.0028f);
            PlaceAux(LiverDir, anatomy, "Sphere", "EnzymeProtein", protein, Vector3.zero, Vector3.one * 0.0028f);
            PlaceAux(LiverDir, anatomy, "Sphere", "EnzymeLipase", lipase, Vector3.zero, Vector3.one * 0.0028f);
            PlaceAux(LiverDir, anatomy, "Sphere", "FoodTemplate", food, Vector3.zero, Vector3.one * 0.0065f);
            HideTemplate(anatomy, "BileTemplate");
            HideTemplate(anatomy, "BileFlowTemplate");
            HideTemplate(anatomy, "JuiceTemplate");
            HideTemplate(anatomy, "EnzymeCarb");
            HideTemplate(anatomy, "EnzymeProtein");
            HideTemplate(anatomy, "EnzymeLipase");
            HideTemplate(anatomy, "FoodTemplate");

            GameObject emulsionObject = new GameObject("Emulsion");
            emulsionObject.transform.SetParent(model.transform, false);
            emulsionObject.transform.localPosition = new Vector3(0f, 0.02f, -0.04f);
            emulsionObject.transform.localScale = Vector3.one * 0.001f;
            Transform emulsion = emulsionObject.transform;
            PlaceAux(LiverDir, emulsion, "Sphere", "LargeA", fat, new Vector3(-0.012f, 0f, 0f), Vector3.one * 0.016f);
            PlaceAux(LiverDir, emulsion, "Sphere", "LargeB", fat, Vector3.zero, Vector3.one * 0.016f);
            PlaceAux(LiverDir, emulsion, "Sphere", "LargeC", fat, new Vector3(0.012f, 0f, 0f), Vector3.one * 0.016f);
            PlaceAux(LiverDir, emulsion, "Sphere", "SmallTemplate", fat, Vector3.zero, Vector3.one * 0.005f);
            PlaceAux(LiverDir, emulsion, "Sphere", "BileHint", bile, Vector3.zero, Vector3.one * 0.0065f);
            HideTemplate(emulsion, "SmallTemplate");
            HideTemplate(emulsion, "BileHint");

            LiverPancreasFlow flow = model.AddComponent<LiverPancreasFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SerializedProperty layout = serialized.FindProperty("layoutAsset");
            if (layout != null)
                layout.objectReferenceValue = path;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            LiftAbovePage(model.transform, 0.01f);
            log.AppendLine("liver pancreas placed");
        }

        static void PrepareLiverModels()
        {
            string[] names = { "BileDuct", "PancreaticDuct", "Sphere" };
            for (int i = 0; i < names.Length; i++)
            {
                ModelImporter importer = AssetImporter.GetAtPath(LiverDir + names[i] + ".obj") as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                importer.normalSmoothingAngle = 70f;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.indexFormat = ModelImporterIndexFormat.UInt16;
                importer.SaveAndReimport();
            }
        }

        static Material LiverMat(string fileName, Color color, float gloss, bool transparent)
        {
            string assetPath = LiverMaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_GlossyReflections", 0f);
            if (transparent)
                SetTransparent(material);
            else
            {
                material.SetFloat("_Mode", 0f);
                material.SetInt("_ZWrite", 1);
                material.DisableKeyword("_ALPHABLEND_ON");
                material.renderQueue = -1;
            }
            EditorUtility.SetDirty(material);
            return material;
        }

        const string NutritionDir = "Assets/Models/Nutrition/";
        const string NutritionMaterialDir = "Assets/Materials/Nutrition/";

        public static bool RefreshNutritionModel()
        {
            GameObject content = GameObject.Find("body_099_healthynutrition/ARContent");
            if (content == null)
                return false;
            bool assetsReady = AssetDatabase.LoadAssetAtPath<GameObject>(NutritionDir + "Apple.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(NutritionDir + "Tube.obj") != null
                && AssetDatabase.LoadAssetAtPath<TextAsset>(NutritionDir + "nutrition-paths.txt") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(DigestiveDir + "Stomach.obj") != null
                && AssetDatabase.LoadAssetAtPath<GameObject>(DigestiveDir + "Jejunum.obj") != null;
            Transform model = content.transform.Find("Model");
            bool current = model != null
                && model.Find("Foods/Apple") != null
                && model.Find("Foods/Glass") != null
                && model.Find("Tract/Stomach") != null
                && model.Find("Tract/Jejunum") != null
                && model.Find("Tract/DescendingColon") != null
                && model.Find("Section/TubeA") != null
                && model.Find("Dry/TubeA") != null
                && model.GetComponent<NutritionFlow>() != null;
            if (!assetsReady || current)
                return false;
            if (model != null)
                UnityEngine.Object.DestroyImmediate(model.gameObject);
            BuildNutrition(content.transform, new StringBuilder());
            return true;
        }

        static void BuildNutrition(Transform content, StringBuilder log)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Materials/Nutrition"))
            {
                if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                    AssetDatabase.CreateFolder("Assets", "Materials");
                AssetDatabase.CreateFolder("Assets/Materials", "Nutrition");
            }

            PrepareNutritionModels();
            Material apple = NutritionMat("Apple.mat", new Color(0.86f, 0.18f, 0.16f, 1f), 0.28f, false);
            Material leaf = NutritionMat("Leaf.mat", new Color(0.28f, 0.62f, 0.22f, 1f), 0.16f, false);
            Material carrot = NutritionMat("Carrot.mat", new Color(0.95f, 0.48f, 0.12f, 1f), 0.24f, false);
            Material carrotTop = NutritionMat("CarrotTop.mat", new Color(0.24f, 0.58f, 0.2f, 1f), 0.14f, false);
            Material bread = NutritionMat("Bread.mat", new Color(0.86f, 0.62f, 0.34f, 1f), 0.18f, false);
            Material seeds = NutritionMat("Seeds.mat", new Color(0.32f, 0.18f, 0.08f, 1f), 0.1f, false);
            Material glass = NutritionMat("Glass.mat", new Color(0.82f, 0.9f, 0.94f, 0.38f), 0.45f, true);
            Material water = NutritionMat("Water.mat", new Color(0.32f, 0.66f, 0.92f, 0.78f), 0.35f, true);
            Material stomach = NutritionMat("Stomach.mat", new Color(0.88f, 0.5f, 0.44f, 1f), 0.18f, false);
            Material bowel = NutritionMat("Bowel.mat", new Color(0.86f, 0.58f, 0.5f, 1f), 0.16f, false);
            Material colon = NutritionMat("Colon.mat", new Color(0.74f, 0.48f, 0.4f, 1f), 0.14f, false);
            Material mouth = NutritionMat("Mouth.mat", new Color(0.84f, 0.62f, 0.58f, 1f), 0.16f, false);
            Material tube = NutritionMat("Tube.mat", new Color(0.94f, 0.62f, 0.58f, 0.34f), 0.12f, true);
            Material dryTube = NutritionMat("DryTube.mat", new Color(0.78f, 0.66f, 0.56f, 0.62f), 0.06f, true);
            Material bite = NutritionMat("Bite.mat", new Color(0.8f, 0.46f, 0.22f, 1f), 0.2f, false);
            Material fiber = NutritionMat("Fiber.mat", new Color(0.32f, 0.64f, 0.24f, 1f), 0.16f, false);
            Material soft = NutritionMat("Soft.mat", new Color(0.66f, 0.44f, 0.24f, 1f), 0.14f, false);
            Material drop = NutritionMat("Drop.mat", new Color(0.4f, 0.72f, 0.94f, 0.8f), 0.3f, true);
            Material hard = NutritionMat("Hard.mat", new Color(0.38f, 0.26f, 0.16f, 1f), 0.05f, false);

            GameObject model = new GameObject("Model");
            model.transform.SetParent(content, false);

            GameObject foodsObject = new GameObject("Foods");
            foodsObject.transform.SetParent(model.transform, false);
            Transform foods = foodsObject.transform;
            PlaceAux(NutritionDir, foods, "Apple", "Apple", apple, new Vector3(-0.034f, 0.018f, 0f), Vector3.one);
            PlaceAux(NutritionDir, foods, "Leaf", "Leaf", leaf, new Vector3(-0.034f, 0.018f, 0f), Vector3.one);
            PlaceAux(NutritionDir, foods, "Carrot", "Carrot", carrot, new Vector3(-0.010f, 0.004f, 0f), Vector3.one);
            PlaceAux(NutritionDir, foods, "CarrotTop", "CarrotTop", carrotTop, new Vector3(-0.010f, 0.004f, 0f), Vector3.one);
            PlaceAux(NutritionDir, foods, "Bread", "Bread", bread, new Vector3(-0.034f, 0.046f, 0f), Vector3.one);
            PlaceAux(NutritionDir, foods, "Seeds", "Seeds", seeds, new Vector3(-0.034f, 0.046f, 0f), Vector3.one);
            PlaceAux(NutritionDir, foods, "Glass", "Glass", glass, new Vector3(-0.010f, 0.052f, 0f), Vector3.one);
            PlaceAux(NutritionDir, foods, "WaterFill", "Water", water, new Vector3(-0.010f, 0.052f, 0f), Vector3.one);

            GameObject tractObject = new GameObject("Tract");
            tractObject.transform.SetParent(model.transform, false);
            Transform tract = tractObject.transform;
            PlaceAux(DigestiveDir, tract, "MouthJaws", "MouthJaws", mouth, new Vector3(0.022f, 0.066f, 0f), Vector3.one * 0.62f);
            PlaceAux(DigestiveDir, tract, "MouthTeeth", "MouthTeeth", mouth, new Vector3(0.022f, 0.062f, 0.004f), Vector3.one * 0.62f);
            PlaceAux(DigestiveDir, tract, "Stomach", "Stomach", stomach, new Vector3(0.024f, 0.042f, 0f), Vector3.one * 0.82f);
            PlaceAux(DigestiveDir, tract, "Jejunum", "Jejunum", bowel, new Vector3(0.022f, 0.020f, 0f), Vector3.one * 0.62f);
            PlaceAux(DigestiveDir, tract, "AscendingColon", "AscendingColon", colon, new Vector3(0.008f, 0.018f, 0f), Vector3.one * 0.9f);
            PlaceAux(DigestiveDir, tract, "TransverseColon", "TransverseColon", colon, new Vector3(0.022f, 0.028f, 0.003f), Vector3.one * 0.7f);
            PlaceAux(DigestiveDir, tract, "DescendingColon", "DescendingColon", colon, new Vector3(0.036f, 0.018f, 0f), Vector3.one * 0.9f);

            Material[] sectionMaterials = { tube, tube, tube, tube };
            BuildTubeRow(model.transform, "Section", sectionMaterials, fiber, soft, drop, null);
            Material[] dryMaterials = { dryTube, dryTube, dryTube, dryTube };
            BuildTubeRow(model.transform, "Dry", dryMaterials, null, null, null, hard);
            Transform dryRoot = model.transform.Find("Dry");
            dryRoot.localScale = Vector3.one * 0.001f;
            Transform sectionRoot = model.transform.Find("Section");
            sectionRoot.localScale = Vector3.one * 0.001f;

            PlaceAux(NutritionDir, model.transform, "Sphere", "BiteTemplate", bite, Vector3.zero, Vector3.one * 0.006f);
            HideTemplate(model.transform, "BiteTemplate");

            TextAsset path = AssetDatabase.LoadAssetAtPath<TextAsset>(NutritionDir + "nutrition-paths.txt");
            NutritionFlow flow = model.AddComponent<NutritionFlow>();
            SerializedObject serialized = new SerializedObject(flow);
            SerializedProperty layout = serialized.FindProperty("layoutAsset");
            if (layout != null)
                layout.objectReferenceValue = path;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            LiftAbovePage(model.transform, 0.008f);
            log.AppendLine("nutrition placed");
        }

        static void BuildTubeRow(Transform model, string name, Material[] walls, Material fiber, Material soft, Material drop, Material hard)
        {
            GameObject rootObject = new GameObject(name);
            rootObject.transform.SetParent(model, false);
            Transform root = rootObject.transform;
            string[] labels = { "TubeA", "TubeB", "TubeC", "TubeD" };
            float[] xs = { -0.024f, -0.008f, 0.008f, 0.024f };
            for (int i = 0; i < labels.Length; i++)
                PlaceAux(NutritionDir, root, "Tube", labels[i], walls[i], new Vector3(xs[i], 0f, 0f), Vector3.one);
            if (fiber != null)
            {
                PlaceAux(NutritionDir, root, "Fiber", "FiberTemplate", fiber, Vector3.zero, Vector3.one);
                PlaceAux(NutritionDir, root, "Sphere", "SoftTemplate", soft, Vector3.zero, Vector3.one * 0.007f);
                PlaceAux(NutritionDir, root, "Sphere", "DropTemplate", drop, Vector3.zero, Vector3.one * 0.005f);
                HideTemplate(root, "FiberTemplate");
                HideTemplate(root, "SoftTemplate");
                HideTemplate(root, "DropTemplate");
            }
            if (hard != null)
            {
                PlaceAux(NutritionDir, root, "Sphere", "HardTemplate", hard, Vector3.zero, Vector3.one * 0.005f);
                HideTemplate(root, "HardTemplate");
            }
        }

        static void PrepareNutritionModels()
        {
            string[] names = { "Apple", "Leaf", "Carrot", "CarrotTop", "Bread", "Seeds", "Glass", "WaterFill", "Tube", "Fiber", "Sphere" };
            for (int i = 0; i < names.Length; i++)
            {
                ModelImporter importer = AssetImporter.GetAtPath(NutritionDir + names[i] + ".obj") as ModelImporter;
                if (importer == null)
                    continue;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.importNormals = ModelImporterNormals.Calculate;
                importer.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                importer.normalSmoothingAngle = 70f;
                importer.importTangents = ModelImporterTangents.None;
                importer.importCameras = false;
                importer.importLights = false;
                importer.meshCompression = ModelImporterMeshCompression.Off;
                importer.indexFormat = ModelImporterIndexFormat.UInt16;
                importer.SaveAndReimport();
            }
        }

        static Material NutritionMat(string fileName, Color color, float gloss, bool transparent)
        {
            string assetPath = NutritionMaterialDir + fileName;
            Material material = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Standard"));
                AssetDatabase.CreateAsset(material, assetPath);
            }
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_SpecularHighlights", 0f);
            material.SetFloat("_GlossyReflections", 0f);
            if (transparent)
                SetTransparent(material);
            else
            {
                material.SetFloat("_Mode", 0f);
                material.SetInt("_ZWrite", 1);
                material.DisableKeyword("_ALPHABLEND_ON");
                material.renderQueue = -1;
            }
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
