using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace BodySystemsAR
{
    /// <summary>
    /// Page 132 urinary system. Blood reaches both kidneys and mostly returns
    /// by the veins. A magnified nephron shows filtration, reabsorption, and the
    /// smaller stream that becomes urine.
    /// </summary>
    public class UrineFlow : MonoBehaviour
    {
        const float LoopSeconds = 28f;

        [SerializeField] TextAsset layoutAsset;
        [SerializeField] Material bloodMaterial;
        [SerializeField] Material venousMaterial;
        [SerializeField] Material urineMaterial;
        [SerializeField] Material reabsorbMaterial;

        readonly Dictionary<string, List<Vector3>> paths = new Dictionary<string, List<Vector3>>();
        Transform overview;
        Transform section;
        Transform bladder;
        Transform kidneyLeft;
        Transform kidneyRight;
        Vector3 kidneyLeftScale = Vector3.one;
        Vector3 kidneyRightScale = Vector3.one;
        Vector3 sectionRest;
        Vector3 sectionRestScale;
        Vector3 overviewRestScale;
        bool poseStored;
        Transform overviewMotion;
        Transform sectionMotion;
        Mesh sphere;
        Transform[] bloodLeft;
        Transform[] bloodRight;
        Transform[] venousLeft;
        Transform[] venousRight;
        Transform[] urineLeft;
        Transform[] urineRight;
        Transform[] urethraDrops;
        Transform[] filtrate;
        Transform[] nephronBlood;
        Transform[] reabsorbed;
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
            if (ready && overviewMotion != null && section != null)
                return;
            Build();
        }

        void Build()
        {
            ready = false;
            poseStored = false;
            paths.Clear();
            if (layoutAsset == null || !ReadLayout(layoutAsset.text))
                return;

            overview = transform.Find("Overview");
            section = overview != null ? overview.Find("Section") : null;
            bladder = overview != null ? overview.Find("Bladder") : null;
            kidneyLeft = overview != null ? overview.Find("KidneyLeft") : null;
            kidneyRight = overview != null ? overview.Find("KidneyRight") : null;
            if (kidneyLeft != null)
                kidneyLeftScale = kidneyLeft.localScale;
            if (kidneyRight != null)
                kidneyRightScale = kidneyRight.localScale;
            if (overview == null || section == null)
                return;

            if (bloodMaterial == null)
                bloodMaterial = Solid(new Color(0.8f, 0.1f, 0.12f));
            if (venousMaterial == null)
                venousMaterial = Solid(new Color(0.26f, 0.38f, 0.78f));
            if (urineMaterial == null)
                urineMaterial = Solid(new Color(0.96f, 0.74f, 0.2f));
            if (reabsorbMaterial == null)
                reabsorbMaterial = Solid(new Color(0.42f, 0.8f, 0.58f));
            if (sphere == null)
                sphere = UvSphere(12, 16);

            ClearMotion(overview, "FlowMotion");
            ClearMotion(section, "FlowMotion");
            overviewMotion = CreateMotion(overview, "FlowMotion");
            sectionMotion = CreateMotion(section, "FlowMotion");

            bloodLeft = MakeGroup(overviewMotion, "BloodL", 6, sphere, 0.009f, bloodMaterial);
            bloodRight = MakeGroup(overviewMotion, "BloodR", 6, sphere, 0.009f, bloodMaterial);
            venousLeft = MakeGroup(overviewMotion, "VenousL", 6, sphere, 0.009f, venousMaterial);
            venousRight = MakeGroup(overviewMotion, "VenousR", 6, sphere, 0.009f, venousMaterial);
            urineLeft = MakeGroup(overviewMotion, "UrineL", 5, sphere, 0.008f, urineMaterial);
            urineRight = MakeGroup(overviewMotion, "UrineR", 5, sphere, 0.008f, urineMaterial);
            urethraDrops = MakeGroup(overviewMotion, "Urethra", 4, sphere, 0.008f, urineMaterial);
            nephronBlood = MakeGroup(sectionMotion, "NephronBlood", 6, sphere, 0.0065f, bloodMaterial);
            filtrate = MakeGroup(sectionMotion, "Filtrate", 4, sphere, 0.0055f, urineMaterial);
            reabsorbed = MakeGroup(sectionMotion, "Reabsorb", 4, sphere, 0.005f, reabsorbMaterial);

            sectionRest = section.localPosition;
            sectionRestScale = section.localScale;
            overviewRestScale = overview.localScale;
            poseStored = true;
            ready = true;
        }

        static void ClearMotion(Transform parent, string name)
        {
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
            GameObject root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.hideFlags = HideFlags.DontSave;
            return root.transform;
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
                if (part.Length < 4 || part[0] == "hilum" || part[0] == "glomerulus" || part[0] == "capsule")
                    continue;
                List<Vector3> path;
                if (!paths.TryGetValue(part[0], out path))
                {
                    path = new List<Vector3>();
                    paths.Add(part[0], path);
                }
                path.Add(new Vector3(Parse(part[1]), Parse(part[2]), Parse(part[3])));
            }
            if (paths.ContainsKey("afferent") && paths.ContainsKey("efferent"))
            {
                List<Vector3> loop = new List<Vector3>(paths["afferent"]);
                List<Vector3> onward = paths["efferent"];
                for (int i = 0; i < onward.Count; i++)
                    loop.Add(onward[i]);
                paths["nephron_blood"] = loop;
            }
            return paths.ContainsKey("blood_in_l") && paths.ContainsKey("urine_l") && paths.ContainsKey("tubule") && paths.ContainsKey("nephron_blood");
        }

        static float Parse(string value)
        {
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        Transform[] MakeGroup(Transform parent, string name, int count, Mesh mesh, float scale, Material material)
        {
            Transform[] group = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject(name + i);
                go.transform.SetParent(parent, false);
                go.hideFlags = HideFlags.DontSave;
                go.transform.localScale = Vector3.one * scale;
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
            float time = Mathf.Repeat(seconds, LoopSeconds);
            float zoom = Zoom(time);
            if (poseStored)
            {
                if (overview != null)
                    overview.localScale = Vector3.Lerp(overviewRestScale, overviewRestScale * 0.9f, zoom);
                if (section != null)
                {
                    section.localPosition = Vector3.Lerp(sectionRest, sectionRest + new Vector3(0.03f, 0.016f, 0.09f), zoom);
                    section.localScale = Vector3.Lerp(sectionRestScale, Vector3.one * 2.05f, zoom);
                }
            }

            bool showBlood = time >= 5f && time < 12f && zoom < 0.82f;
            float kidneyPulse = showBlood ? 1f + 0.04f * Mathf.Sin(seconds * 2.4f) : 1f;
            if (kidneyLeft != null)
                kidneyLeft.localScale = kidneyLeftScale * kidneyPulse;
            if (kidneyRight != null)
                kidneyRight.localScale = kidneyRightScale * kidneyPulse;
            PlaceGroup(bloodLeft, paths["blood_in_l"], time, 4.6f, showBlood, 0.016f, 0.016f);
            PlaceGroup(bloodRight, paths["blood_in_r"], time, 4.6f, showBlood, 0.016f, 0.016f);
            PlaceGroup(venousLeft, paths["blood_out_l"], time + 0.6f, 4.8f, showBlood, 0.016f, 0.016f);
            PlaceGroup(venousRight, paths["blood_out_r"], time + 0.6f, 4.8f, showBlood, 0.016f, 0.016f);

            bool showUrine = time >= 17f;
            PlaceGroup(urineLeft, paths["urine_l"], time - 17f, 5.5f, showUrine, 0.013f, 0.007f);
            PlaceGroup(urineRight, paths["urine_r"], time - 17f, 5.5f, showUrine, 0.013f, 0.007f);
            bool showOutlet = time >= 23f;
            PlaceGroup(urethraDrops, paths["urethra"], time - 23f, 3.4f, showOutlet, 0.013f, 0.006f);

            bool showNephron = zoom > 0.55f;
            PlaceGroup(nephronBlood, paths["nephron_blood"], time, 3.8f, showNephron, 0.0065f, 0.004f);
            PlaceGroup(filtrate, paths["tubule"], time, 4.4f, showNephron, 0.0055f, 0.004f);
            PlaceGroup(reabsorbed, paths["reabsorb"], time + 0.4f, 2.6f, showNephron, 0.005f, 0.003f);

            if (bladder != null)
            {
                float fill = 0f;
                if (time >= 17f && time < 23f)
                    fill = Smooth((time - 17f) / 6f);
                else if (time >= 23f)
                    fill = 1f - Smooth((time - 23f) / 5f);
                bladder.localScale = Vector3.one * Mathf.Lerp(1f, 1.14f, fill);
            }
        }

        static void PlaceGroup(Transform[] group, List<Vector3> path, float time, float duration, bool visible, float size, float forward)
        {
            if (group == null || path == null || path.Count < 2)
                return;
            for (int i = 0; i < group.Length; i++)
            {
                float phase = Mathf.Repeat(time / duration + i / (float)group.Length, 1f);
                float pulse = 1f + 0.08f * Mathf.Sin(phase * Mathf.PI * 2f + i);
                group[i].localPosition = Sample(path, phase) + new Vector3(0f, 0f, forward);
                group[i].localScale = visible ? Vector3.one * (size * pulse) : Vector3.zero;
            }
        }

        static float Zoom(float time)
        {
            if (time < 10f)
                return 0f;
            if (time < 12f)
                return Smooth((time - 10f) / 2f);
            if (time < 15.5f)
                return 1f;
            if (time < 17f)
                return 1f - Smooth((time - 15.5f) / 1.5f);
            return 0f;
        }

        static float Smooth(float value)
        {
            float t = Mathf.Clamp01(value);
            return t * t * (3f - 2f * t);
        }

        static Vector3 Sample(List<Vector3> path, float amount)
        {
            float scaled = Mathf.Repeat(amount, 1f) * (path.Count - 1);
            int index = Mathf.Min(path.Count - 2, Mathf.FloorToInt(scaled));
            float fraction = scaled - index;
            return Vector3.Lerp(path[index], path[index + 1], fraction);
        }

        static Material Solid(Color color)
        {
            Material material = new Material(Shader.Find("Standard"));
            material.color = color;
            material.SetFloat("_Glossiness", 0.2f);
            material.SetFloat("_Metallic", 0f);
            material.hideFlags = HideFlags.DontSave;
            return material;
        }

        static Mesh UvSphere(int stacks, int slices)
        {
            int vertexCount = (stacks + 1) * (slices + 1);
            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var triangles = new int[stacks * slices * 6];
            int vertex = 0;
            for (int stack = 0; stack <= stacks; stack++)
            {
                float phi = stack / (float)stacks * Mathf.PI;
                for (int slice = 0; slice <= slices; slice++)
                {
                    float theta = slice / (float)slices * Mathf.PI * 2f;
                    Vector3 normal = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    normals[vertex] = normal;
                    vertices[vertex] = normal * 0.5f;
                    vertex++;
                }
            }
            int cursor = 0;
            for (int stack = 0; stack < stacks; stack++)
            {
                for (int slice = 0; slice < slices; slice++)
                {
                    int a = stack * (slices + 1) + slice;
                    int b = a + slices + 1;
                    triangles[cursor++] = a;
                    triangles[cursor++] = b;
                    triangles[cursor++] = a + 1;
                    triangles[cursor++] = a + 1;
                    triangles[cursor++] = b;
                    triangles[cursor++] = b + 1;
                }
            }
            var mesh = new Mesh { name = "UrineSphere" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.hideFlags = HideFlags.DontSave;
            return mesh;
        }
    }
}
