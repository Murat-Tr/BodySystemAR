using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace BodySystemsAR
{
    /// <summary>
    /// Page 104 vessel types. Red and blue mark oxygen, not the kind of vessel.
    /// Arteries carry blood away from the heart; veins carry it back.
    /// A magnified capillary and a valved vein show the structural difference.
    /// </summary>
    public class VesselFlow : MonoBehaviour
    {
        const float LoopSeconds = 28f;
        const float RestScale = 0.13f;
        static readonly Vector3 HeartAnchor = new Vector3(0.01f, 1.34f, 0.02f);

        [SerializeField] TextAsset layoutAsset;
        [SerializeField] Material oxygenatedMaterial;
        [SerializeField] Material deoxygenatedMaterial;
        [SerializeField] Material leavingMaterial;
        [SerializeField] Material arrivingMaterial;
        [SerializeField] Mesh cellMesh;

        readonly Dictionary<string, List<Vector3>> paths = new Dictionary<string, List<Vector3>>();
        readonly Dictionary<string, float> sizes = new Dictionary<string, float>();
        Transform overview;
        Transform heart;
        Transform capillary;
        Transform veinSection;
        Transform compare;
        Transform motion;
        Transform capillaryMotion;
        Transform veinMotion;
        Transform arteryCutMotion;
        Transform veinCutMotion;
        Transform capillaryCutMotion;
        Transform[] artLegRight;
        Transform[] artLegLeft;
        Transform[] artArmRight;
        Transform[] artArmLeft;
        Transform[] artHeadRight;
        Transform[] artHeadLeft;
        Transform[] pulmonaryArtRight;
        Transform[] pulmonaryArtLeft;
        Transform[] veinLegRight;
        Transform[] veinLegLeft;
        Transform[] veinArmRight;
        Transform[] veinArmLeft;
        Transform[] veinHeadRight;
        Transform[] veinHeadLeft;
        Transform[] pulmonaryVeinRight;
        Transform[] pulmonaryVeinLeft;
        Transform[] capillaryCells;
        Transform[] leaving;
        Transform[] arriving;
        Transform[] veinDrops;
        Transform[] arteryDrops;
        Transform[] veinCutDrops;
        Transform[] capillaryCutCells;
        Transform hingeA0;
        Transform hingeB0;
        Transform hingeA1;
        Transform hingeB1;
        Transform hingeCA;
        Transform hingeCB;
        bool poseStored;
        [System.NonSerialized] bool ready;

        void Awake()
        {
            Ensure();
        }

        float shownAt;

        void OnEnable()
        {
            shownAt = ArLoopClock.Open(this);
        }

        void OnDisable()
        {
            ArLoopClock.Close(this, shownAt);
        }

        void Update()
        {
            Ensure();
            if (ready)
                Apply(Time.time - shownAt);
        }

        public void Preview(float seconds)
        {
            Ensure();
            if (ready)
                Apply(seconds);
        }

        void Ensure()
        {
            if (ready && motion != null && capillary != null)
                return;
            Build();
        }

        void Build()
        {
            ready = false;
            poseStored = false;
            paths.Clear();
            sizes.Clear();
            if (layoutAsset == null || !ReadLayout(layoutAsset.text))
                return;

            overview = transform.Find("Overview");
            heart = overview != null ? overview.Find("Heart") : null;
            capillary = transform.Find("Capillary");
            veinSection = transform.Find("VeinSection");
            compare = transform.Find("Compare");
            if (overview == null || capillary == null || veinSection == null || compare == null)
                return;

            if (oxygenatedMaterial == null)
                oxygenatedMaterial = Solid(new Color(0.86f, 0.08f, 0.1f));
            if (deoxygenatedMaterial == null)
                deoxygenatedMaterial = Solid(new Color(0.22f, 0.36f, 0.82f));
            if (leavingMaterial == null)
                leavingMaterial = Solid(new Color(0.95f, 0.78f, 0.28f));
            if (arrivingMaterial == null)
                arrivingMaterial = Solid(new Color(0.62f, 0.45f, 0.82f));
            if (cellMesh == null)
                cellMesh = RedCell();
            Mesh sphere = UvSphere(8, 12);

            ClearMotion(overview, "FlowMotion");
            ClearMotion(capillary, "FlowMotion");
            ClearMotion(veinSection, "FlowMotion");
            ClearMotion(compare.Find("ArteryCut"), "FlowMotion");
            ClearMotion(compare.Find("VeinCut"), "FlowMotion");
            ClearMotion(compare.Find("CapillaryTube"), "FlowMotion");
            motion = CreateMotion(overview, "FlowMotion");
            capillaryMotion = CreateMotion(capillary, "FlowMotion");
            veinMotion = CreateMotion(veinSection, "FlowMotion");
            arteryCutMotion = CreateMotion(compare.Find("ArteryCut"), "FlowMotion");
            veinCutMotion = CreateMotion(compare.Find("VeinCut"), "FlowMotion");
            capillaryCutMotion = CreateMotion(compare.Find("CapillaryTube"), "FlowMotion");

            artLegRight = MakeGroup(motion, "ArtLegR", 4, sphere, oxygenatedMaterial);
            artLegLeft = MakeGroup(motion, "ArtLegL", 4, sphere, oxygenatedMaterial);
            artArmRight = MakeGroup(motion, "ArtArmR", 3, sphere, oxygenatedMaterial);
            artArmLeft = MakeGroup(motion, "ArtArmL", 3, sphere, oxygenatedMaterial);
            artHeadRight = MakeGroup(motion, "ArtHeadR", 3, sphere, oxygenatedMaterial);
            artHeadLeft = MakeGroup(motion, "ArtHeadL", 3, sphere, oxygenatedMaterial);
            pulmonaryArtRight = MakeGroup(motion, "PulmArtR", 3, sphere, deoxygenatedMaterial);
            pulmonaryArtLeft = MakeGroup(motion, "PulmArtL", 3, sphere, deoxygenatedMaterial);
            veinLegRight = MakeGroup(motion, "VeinLegR", 4, sphere, deoxygenatedMaterial);
            veinLegLeft = MakeGroup(motion, "VeinLegL", 4, sphere, deoxygenatedMaterial);
            veinArmRight = MakeGroup(motion, "VeinArmR", 3, sphere, deoxygenatedMaterial);
            veinArmLeft = MakeGroup(motion, "VeinArmL", 3, sphere, deoxygenatedMaterial);
            veinHeadRight = MakeGroup(motion, "VeinHeadR", 3, sphere, deoxygenatedMaterial);
            veinHeadLeft = MakeGroup(motion, "VeinHeadL", 3, sphere, deoxygenatedMaterial);
            pulmonaryVeinRight = MakeGroup(motion, "PulmVeinR", 2, sphere, oxygenatedMaterial);
            pulmonaryVeinLeft = MakeGroup(motion, "PulmVeinL", 2, sphere, oxygenatedMaterial);
            capillaryCells = MakeGroup(capillaryMotion, "Cell", 5, cellMesh, oxygenatedMaterial);
            leaving = MakeGroup(capillaryMotion, "Leave", 3, sphere, leavingMaterial);
            arriving = MakeGroup(capillaryMotion, "Arrive", 2, sphere, arrivingMaterial);
            veinDrops = MakeGroup(veinMotion, "Drop", 4, sphere, deoxygenatedMaterial);
            arteryDrops = MakeGroup(arteryCutMotion, "Drop", 3, sphere, oxygenatedMaterial);
            veinCutDrops = MakeGroup(veinCutMotion, "Drop", 3, sphere, deoxygenatedMaterial);
            capillaryCutCells = MakeGroup(capillaryCutMotion, "Cell", 1, cellMesh, oxygenatedMaterial);

            hingeA0 = FindNamed(veinSection, "HingeA0");
            hingeB0 = FindNamed(veinSection, "HingeB0");
            hingeA1 = FindNamed(veinSection, "HingeA1");
            hingeB1 = FindNamed(veinSection, "HingeB1");
            hingeCA = FindNamed(compare, "HingeCA");
            hingeCB = FindNamed(compare, "HingeCB");
            poseStored = true;
            ready = paths.ContainsKey("art_leg_r") && paths.ContainsKey("vein_leg_r") && paths.ContainsKey("cap_lumen");
        }

        static void ClearMotion(Transform parent, string name)
        {
            if (parent == null)
                return;
            Transform old = parent.Find(name);
            if (old == null)
                return;
            if (Application.isPlaying)
                Destroy(old.gameObject);
            else
                DestroyImmediate(old.gameObject);
        }

        static Transform CreateMotion(Transform parent, string name)
        {
            if (parent == null)
                return null;
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.hideFlags = HideFlags.DontSave;
            return root.transform;
        }

        static Transform FindNamed(Transform root, string name)
        {
            if (root == null)
                return null;
            if (root.name == name)
                return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindNamed(root.GetChild(i), name);
                if (found != null)
                    return found;
            }
            return null;
        }

        bool ReadLayout(string text)
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#')
                    continue;
                string[] part = line.Split(' ');
                if (part.Length == 3 && part[0] == "size")
                {
                    sizes[part[1]] = Parse(part[2]);
                    continue;
                }
                if (part.Length < 4)
                    continue;
                List<Vector3> path;
                if (!paths.TryGetValue(part[0], out path))
                {
                    path = new List<Vector3>();
                    paths.Add(part[0], path);
                }
                path.Add(new Vector3(Parse(part[1]), Parse(part[2]), Parse(part[3])));
            }
            return paths.ContainsKey("art_leg_r") && paths.ContainsKey("cap_lumen");
        }

        static float Parse(string value)
        {
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        float FlowSize(string key, float fallback, float scale)
        {
            return Mathf.Max(SizeOf(key, fallback) * scale, 0.03f);
        }

        float SizeOf(string key, float fallback)
        {
            float value;
            if (sizes.TryGetValue(key, out value))
                return value;
            return fallback;
        }

        Transform[] MakeGroup(Transform parent, string name, int count, Mesh mesh, Material material)
        {
            if (parent == null || mesh == null)
                return null;
            Transform[] group = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject(name + i);
                go.transform.SetParent(parent, false);
                go.hideFlags = HideFlags.DontSave;
                MeshFilter filter = go.AddComponent<MeshFilter>();
                filter.sharedMesh = mesh;
                MeshRenderer renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                group[i] = go.transform;
            }
            return group;
        }

        void Apply(float seconds)
        {
            if (!poseStored)
                return;
            float time = Mathf.Repeat(seconds, LoopSeconds);
            float arterial = Window(time, 5f, 6.3f, 9.3f, 10.2f);
            float capillaryZoom = Window(time, 10.2f, 11.4f, 14.3f, 15.2f);
            float veinZoom = Window(time, 15.2f, 16.4f, 19.2f, 20.2f);
            float compareZoom = Window(time, 20.2f, 21.4f, 24.4f, 25.8f);
            float detail = Mathf.Max(capillaryZoom, Mathf.Max(veinZoom, compareZoom));

            float scale = RestScale;
            Vector3 anchorShift = Vector3.zero;
            if (arterial > 0f)
            {
                scale = Mathf.Lerp(RestScale, RestScale * 2.45f, arterial);
                anchorShift = HeartAnchor * (RestScale - scale) + new Vector3(0f, 0f, 0.028f * arterial);
            }
            else if (detail > 0f)
            {
                scale = Mathf.Lerp(RestScale, RestScale * 0.86f, detail);
                anchorShift = new Vector3(0f, 0f, -0.01f * detail);
            }
            overview.localScale = Vector3.one * scale;
            overview.localPosition = anchorShift;
            if (heart != null)
            {
                float beat = 1f + 0.06f * Mathf.Sin(time * 7.2f);
                heart.localScale = Vector3.one * beat;
            }

            PoseSection(capillary, new Vector3(0.01f, 0.16f, 0.04f), new Vector3(0.015f, 0.155f, 0.055f), 0.09f, capillaryZoom);
            PoseSection(veinSection, new Vector3(0f, 0.15f, 0.035f), new Vector3(0.03f, 0.15f, 0.05f), 0.07f, veinZoom);
            PoseSection(compare, new Vector3(0f, 0.15f, 0.035f), new Vector3(0f, 0.15f, 0.055f), 0.055f, compareZoom);
            MoveChild(compare, "ArteryCut", new Vector3(-0.55f, 0f, 0f));
            MoveChild(compare, "CapillaryTube", Vector3.zero);
            MoveChild(compare, "VeinCut", new Vector3(0.55f, 0f, 0f));
            PoseValves(time, veinZoom, compareZoom);

            bool showArteries = arterial > 0.18f;
            bool showVeins = veinZoom > 0.18f || (time >= 15.2f && time < 20.4f && compareZoom < 0.35f);
            Place(artLegRight, "art_leg_r", time, 4.8f, showArteries, FlowSize("art_leg_r", 0.006f, 1.9f), 0.014f);
            Place(artLegLeft, "art_leg_l", time + 0.6f, 4.8f, showArteries, FlowSize("art_leg_l", 0.006f, 1.35f), 0.014f);
            Place(artArmRight, "art_arm_r", time + 0.3f, 3.6f, showArteries, FlowSize("art_arm_r", 0.006f, 1.7f), 0.014f);
            Place(artArmLeft, "art_arm_l", time + 0.9f, 3.6f, showArteries, FlowSize("art_arm_l", 0.006f, 1.7f), 0.014f);
            Place(artHeadRight, "art_head_r", time + 0.2f, 2.8f, showArteries, FlowSize("art_head_r", 0.005f, 1.6f), 0.012f);
            Place(artHeadLeft, "art_head_l", time + 0.7f, 2.8f, showArteries, FlowSize("art_head_l", 0.005f, 1.6f), 0.012f);
            Place(pulmonaryArtRight, "pulm_art_r", time, 2.4f, showArteries, FlowSize("pulm_art_r", 0.006f, 1.7f), 0.012f);
            Place(pulmonaryArtLeft, "pulm_art_l", time + 0.4f, 2.4f, showArteries, FlowSize("pulm_art_l", 0.006f, 1.7f), 0.012f);
            Place(veinLegRight, "vein_leg_r", time, 5.2f, showVeins, FlowSize("vein_leg_r", 0.006f, 1.9f), 0.014f);
            Place(veinLegLeft, "vein_leg_l", time + 0.7f, 5.2f, showVeins, FlowSize("vein_leg_l", 0.006f, 1.35f), 0.014f);
            Place(veinArmRight, "vein_arm_r", time + 0.3f, 3.8f, showVeins, FlowSize("vein_arm_r", 0.006f, 1.7f), 0.014f);
            Place(veinArmLeft, "vein_arm_l", time + 0.8f, 3.8f, showVeins, FlowSize("vein_arm_l", 0.006f, 1.7f), 0.014f);
            Place(veinHeadRight, "vein_head_r", time + 0.2f, 3.0f, showVeins, FlowSize("vein_head_r", 0.005f, 1.6f), 0.012f);
            Place(veinHeadLeft, "vein_head_l", time + 0.5f, 3.0f, showVeins, FlowSize("vein_head_l", 0.005f, 1.6f), 0.012f);
            Place(pulmonaryVeinRight, "pulm_vein_r", time, 2.2f, showVeins, FlowSize("pulm_vein_r", 0.005f, 1.6f), 0.012f);
            Place(pulmonaryVeinLeft, "pulm_vein_l", time + 0.35f, 2.2f, showVeins, FlowSize("pulm_vein_l", 0.005f, 1.6f), 0.012f);

            bool showBed = capillaryZoom > 0.45f;
            PlaceCells(capillaryCells, "cap_lumen", time, 4.2f, showBed, SizeOf("cap_cell", 0.062f));
            Place(leaving, "cap_out_0", time, 2.4f, showBed, SizeOf("cap_exchange", 0.026f), 0f);
            Place(Slice(leaving, 1), "cap_out_1", time + 0.4f, 2.6f, showBed, SizeOf("cap_exchange", 0.026f), 0f);
            Place(Slice(leaving, 2), "cap_out_2", time + 0.8f, 2.5f, showBed, SizeOf("cap_exchange", 0.026f), 0f);
            Place(Slice(arriving, 0), "cap_in_0", time + 0.3f, 2.5f, showBed, SizeOf("cap_exchange", 0.026f), 0f);
            Place(Slice(arriving, 1), "cap_in_1", time + 0.7f, 2.7f, showBed, SizeOf("cap_exchange", 0.026f), 0f);

            bool showValve = veinZoom > 0.45f;
            Place(veinDrops, "vein_lumen", time, 3.2f, showValve, 0.08f, 0f);
            bool showCompare = compareZoom > 0.45f;
            Place(arteryDrops, "artery_lumen", time, 2.6f, showCompare, 0.08f, 0f);
            Place(veinCutDrops, "vein_cut", time + 0.4f, 3.0f, showCompare, 0.09f, 0f);
            PlaceCells(capillaryCutCells, "cap_cut", time, 2.4f, showCompare, 0.1f);
        }

        static void PoseSection(Transform section, Vector3 hidden, Vector3 focus, float focusScale, float zoom)
        {
            if (section == null)
                return;
            section.localPosition = Vector3.Lerp(hidden, focus, zoom);
            section.localScale = Vector3.one * Mathf.Lerp(0f, focusScale, zoom);
        }

        void PoseValves(float time, float veinZoom, float compareZoom)
        {
            float lower = Mathf.Sin(Mathf.Repeat(time * 0.42f, 1f) * Mathf.PI);
            float upper = Mathf.Sin(Mathf.Repeat(time * 0.42f + 0.38f, 1f) * Mathf.PI);
            float veinAmount = veinZoom > 0.35f ? 1f : 0f;
            SetHinge(hingeA0, new Vector3(0.1f, -0.35f, 0f), 180f, lower * 32f * veinAmount);
            SetHinge(hingeB0, new Vector3(-0.1f, -0.35f, 0f), 0f, -lower * 32f * veinAmount);
            SetHinge(hingeA1, new Vector3(0.1f, 0.4f, 0f), 180f, upper * 32f * veinAmount);
            SetHinge(hingeB1, new Vector3(-0.1f, 0.4f, 0f), 0f, -upper * 32f * veinAmount);
            float compareAmount = compareZoom > 0.35f ? 1f : 0f;
            SetHinge(hingeCA, new Vector3(0.66f, 0f, 0f), 180f, lower * 32f * compareAmount);
            SetHinge(hingeCB, new Vector3(0.44f, 0f, 0f), 0f, -lower * 32f * compareAmount);
        }

        static void SetHinge(Transform hinge, Vector3 position, float yaw, float open)
        {
            if (hinge == null)
                return;
            hinge.localPosition = position;
            hinge.localRotation = Quaternion.Euler(0f, yaw, open);
            Transform cusp = hinge.Find("VeinCusp");
            if (cusp != null)
                cusp.localScale = Vector3.one;
        }

        static Transform[] Slice(Transform[] group, int index)
        {
            if (group == null || index < 0 || index >= group.Length)
                return null;
            return new Transform[] { group[index] };
        }

        void Place(Transform[] group, string path, float time, float duration, bool visible, float size, float forward = 0.012f)
        {
            List<Vector3> line;
            if (group == null || !paths.TryGetValue(path, out line) || line.Count < 2)
                return;
            float scale = visible ? size : 0f;
            for (int i = 0; i < group.Length; i++)
            {
                if (group[i] == null)
                    continue;
                float u = Mathf.Repeat(time / duration + i / (float)group.Length, 1f);
                group[i].localPosition = Sample(line, u) + new Vector3(0f, 0f, forward);
                group[i].localScale = Vector3.one * scale;
            }
        }

        static void MoveChild(Transform parent, string name, Vector3 position)
        {
            if (parent == null)
                return;
            Transform child = parent.Find(name);
            if (child != null)
                child.localPosition = position;
        }

        void PlaceCells(Transform[] group, string path, float time, float duration, bool visible, float size)
        {
            List<Vector3> line;
            if (group == null || !paths.TryGetValue(path, out line) || line.Count < 2)
                return;
            Quaternion face = Quaternion.FromToRotation(Vector3.up, Vector3.forward);
            float scale = visible ? size : 0f;
            for (int i = 0; i < group.Length; i++)
            {
                if (group[i] == null)
                    continue;
                float u = Mathf.Repeat(time / duration + i / (float)group.Length, 1f);
                group[i].localPosition = Sample(line, u);
                group[i].localRotation = face * Quaternion.Euler(0f, 0f, 18f * Mathf.Sin(time * 3.4f + i));
                float pulse = visible ? 1f + 0.14f * Mathf.Sin(time * 7.2f + i * 0.4f) : 0f;
                group[i].localScale = Vector3.one * (scale * pulse);
            }
        }

        static Vector3 Sample(List<Vector3> line, float u)
        {
            float distance = 0f;
            for (int i = 1; i < line.Count; i++)
                distance += Vector3.Distance(line[i - 1], line[i]);
            float target = Mathf.Repeat(u, 1f) * distance;
            float walked = 0f;
            for (int i = 1; i < line.Count; i++)
            {
                float span = Vector3.Distance(line[i - 1], line[i]);
                if (walked + span >= target || i == line.Count - 1)
                {
                    float blend = span > 0.00001f ? Mathf.Clamp01((target - walked) / span) : 0f;
                    return Vector3.Lerp(line[i - 1], line[i], blend);
                }
                walked += span;
            }
            return line[line.Count - 1];
        }

        static float Window(float time, float start, float fade, float hold, float end)
        {
            if (time <= start || time >= end)
                return 0f;
            if (time < fade)
                return Smooth(Mathf.InverseLerp(start, fade, time));
            if (time < hold)
                return 1f;
            return Smooth(1f - Mathf.InverseLerp(hold, end, time));
        }

        static float Smooth(float value)
        {
            return value * value * (3f - 2f * value);
        }

        static Material Solid(Color color)
        {
            Shader shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            material.SetFloat("_Glossiness", 0.2f);
            material.SetFloat("_Metallic", 0f);
            return material;
        }

        static Mesh UvSphere(int lat, int lon)
        {
            Mesh mesh = new Mesh();
            mesh.name = "VesselSphere";
            Vector3[] vertices = new Vector3[(lat + 1) * lon];
            for (int i = 0; i <= lat; i++)
            {
                float phi = Mathf.PI * i / lat;
                for (int j = 0; j < lon; j++)
                {
                    float theta = 2f * Mathf.PI * j / lon;
                    vertices[i * lon + j] = new Vector3(
                        0.5f * Mathf.Sin(phi) * Mathf.Cos(theta),
                        0.5f * Mathf.Cos(phi),
                        0.5f * Mathf.Sin(phi) * Mathf.Sin(theta));
                }
            }
            List<int> triangles = new List<int>();
            for (int i = 0; i < lat; i++)
            {
                for (int j = 0; j < lon; j++)
                {
                    int a = i * lon + j;
                    int b = i * lon + (j + 1) % lon;
                    int c = (i + 1) * lon + (j + 1) % lon;
                    int d = (i + 1) * lon + j;
                    if (i > 0)
                    {
                        triangles.Add(a);
                        triangles.Add(d);
                        triangles.Add(b);
                    }
                    if (i < lat - 1)
                    {
                        triangles.Add(b);
                        triangles.Add(d);
                        triangles.Add(c);
                    }
                }
            }
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateNormals();
            return mesh;
        }

        static Mesh RedCell()
        {
            Mesh mesh = new Mesh();
            mesh.name = "VesselRedCell";
            const int segments = 16;
            const int rings = 8;
            List<Vector3> vertices = new List<Vector3>();
            vertices.Add(new Vector3(0f, 0.045f, 0f));
            vertices.Add(new Vector3(0f, -0.045f, 0f));
            int[,] top = new int[rings, segments];
            int[,] bottom = new int[rings, segments];
            for (int i = 0; i < rings; i++)
            {
                float radius = 0.5f * (i + 1) / rings;
                float height = 0.045f + 0.105f * Mathf.Pow(radius / 0.5f, 1.35f);
                for (int j = 0; j < segments; j++)
                {
                    float angle = 2f * Mathf.PI * j / segments;
                    float x = radius * Mathf.Cos(angle);
                    float z = radius * Mathf.Sin(angle);
                    top[i, j] = vertices.Count;
                    vertices.Add(new Vector3(x, height, z));
                    bottom[i, j] = vertices.Count;
                    vertices.Add(new Vector3(x, -height, z));
                }
            }
            List<int> triangles = new List<int>();
            for (int j = 0; j < segments; j++)
            {
                int nxt = (j + 1) % segments;
                triangles.Add(0);
                triangles.Add(top[0, j]);
                triangles.Add(top[0, nxt]);
                triangles.Add(1);
                triangles.Add(bottom[0, nxt]);
                triangles.Add(bottom[0, j]);
            }
            for (int i = 0; i < rings - 1; i++)
            {
                for (int j = 0; j < segments; j++)
                {
                    int nxt = (j + 1) % segments;
                    triangles.Add(top[i, j]);
                    triangles.Add(top[i + 1, j]);
                    triangles.Add(top[i, nxt]);
                    triangles.Add(top[i, nxt]);
                    triangles.Add(top[i + 1, j]);
                    triangles.Add(top[i + 1, nxt]);
                    triangles.Add(bottom[i, j]);
                    triangles.Add(bottom[i, nxt]);
                    triangles.Add(bottom[i + 1, j]);
                    triangles.Add(bottom[i, nxt]);
                    triangles.Add(bottom[i + 1, nxt]);
                    triangles.Add(bottom[i + 1, j]);
                }
            }
            int last = rings - 1;
            for (int j = 0; j < segments; j++)
            {
                int nxt = (j + 1) % segments;
                triangles.Add(top[last, j]);
                triangles.Add(bottom[last, j]);
                triangles.Add(top[last, nxt]);
                triangles.Add(top[last, nxt]);
                triangles.Add(bottom[last, j]);
                triangles.Add(bottom[last, nxt]);
            }
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
