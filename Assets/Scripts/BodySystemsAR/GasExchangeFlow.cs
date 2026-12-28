using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;

namespace BodySystemsAR
{
    /// <summary>
    /// Page 122 lung structure. The whole airway is shown first, then a magnified
    /// alveolar sac shows oxygen entering the blood and carbon dioxide leaving it.
    /// </summary>
    public class GasExchangeFlow : MonoBehaviour
    {
        const float LoopSeconds = 22f;

        [SerializeField] TextAsset layoutAsset;
        [SerializeField] Mesh redCellMesh;
        [SerializeField] Material oxygenMaterial;
        [SerializeField] Material carbonDioxideMaterial;
        [SerializeField] Material redCellMaterial;

        readonly List<Vector3> capillary = new List<Vector3>();
        readonly List<Vector3> alveoli = new List<Vector3>();
        Transform overview;
        Transform exchange;
        Transform[] sacs;
        Vector3[] sacScale;
        Vector3 exchangeRest;
        Vector3 exchangeRestScale;
        Vector3 overviewRestScale;
        bool poseStored;
        Transform motion;
        Mesh sphere;
        Transform[] oxygen;
        Transform[] carbonDioxide;
        Transform[] redCells;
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
            if (ready && motion != null && exchange != null)
                return;
            Build();
        }

        void Build()
        {
            ready = false;
            poseStored = false;
            capillary.Clear();
            alveoli.Clear();
            if (layoutAsset == null || !ReadLayout(layoutAsset.text))
                return;

            overview = transform.Find("Overview");
            exchange = transform.Find("Exchange");
            if (exchange == null)
                return;
            CollectSacs();
            if (oxygenMaterial == null)
                oxygenMaterial = Solid(new Color(0.35f, 0.9f, 1f), 0.35f);
            if (carbonDioxideMaterial == null)
                carbonDioxideMaterial = Solid(new Color(0.96f, 0.62f, 0.16f), 0.3f);
            if (redCellMaterial == null)
                redCellMaterial = Solid(new Color(0.78f, 0.08f, 0.1f), 0.28f);
            if (sphere == null)
                sphere = UvSphere(12, 16);

            Transform old = exchange.Find("GasMotion");
            if (old != null)
            {
                if (Application.isPlaying)
                    Destroy(old.gameObject);
                else
                    DestroyImmediate(old.gameObject);
            }

            GameObject root = new GameObject("GasMotion");
            root.transform.SetParent(exchange, false);
            root.hideFlags = HideFlags.DontSave;
            motion = root.transform;
            oxygen = new Transform[5];
            carbonDioxide = new Transform[5];
            redCells = new Transform[6];
            for (int i = 0; i < oxygen.Length; i++)
                oxygen[i] = MakeParticle("Oxygen" + i, sphere, 0.011f, oxygenMaterial);
            for (int i = 0; i < carbonDioxide.Length; i++)
                carbonDioxide[i] = MakeParticle("CarbonDioxide" + i, sphere, 0.011f, carbonDioxideMaterial);
            Mesh cell = redCellMesh != null ? redCellMesh : sphere;
            float cellScale = redCellMesh != null ? 1.15f : 0.0072f;
            for (int i = 0; i < redCells.Length; i++)
                redCells[i] = MakeParticle("RedCell" + i, cell, cellScale, redCellMaterial);
            ready = true;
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
                if (part.Length < 4)
                    continue;
                Vector3 point = new Vector3(Parse(part[1]), Parse(part[2]), Parse(part[3]));
                if (part[0] == "alveolus")
                    alveoli.Add(point);
                else if (part[0] == "cap")
                    capillary.Add(point);
            }
            return alveoli.Count > 0 && capillary.Count > 4;
        }

        static float Parse(string value)
        {
            return float.Parse(value, CultureInfo.InvariantCulture);
        }

        Transform MakeParticle(string name, Mesh mesh, float scale, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(motion, false);
            go.hideFlags = HideFlags.DontSave;
            go.transform.localScale = Vector3.one * scale;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        void Apply(float seconds)
        {
            float loop = Mathf.Repeat(seconds, LoopSeconds) / LoopSeconds;
            float zoom = Zoom(loop);
            if (!poseStored && exchange != null)
            {
                exchangeRest = exchange.localPosition;
                exchangeRestScale = exchange.localScale;
                overviewRestScale = overview != null ? overview.localScale : Vector3.one;
                poseStored = true;
            }

            if (overview != null)
                overview.localScale = Vector3.Lerp(overviewRestScale, overviewRestScale * 0.9f, zoom);
            if (exchange != null)
            {
                Vector3 towardPhone = ArFacePhone.TowardPhone(transform);
                exchange.localPosition = Vector3.Lerp(exchangeRest, exchangeRest + new Vector3(-0.016f, -0.004f, 0f) + towardPhone * 0.05f, zoom);
                exchange.localScale = Vector3.Lerp(exchangeRestScale, Vector3.one * 1.08f, zoom);
            }

            Vector3 sac = alveoli[0];
            Vector3 intoBlood = Sample(capillary, 0.42f);
            Vector3 fromBlood = Sample(capillary, 0.72f);
            Vector3 leaving = sac + (intoBlood - sac).normalized * 0.0125f;
            Vector3 arriving = sac + (fromBlood - sac).normalized * 0.0125f;
            BreatheSacs(seconds, zoom);
            bool showGas = zoom > 0.62f;
            for (int i = 0; i < oxygen.Length; i++)
            {
                float phase = Mathf.Repeat(loop * 2.4f + i * 0.18f, 1f);
                oxygen[i].localPosition = Vector3.Lerp(leaving, intoBlood, Smooth(phase));
                float fade = Mathf.Sin(phase * Mathf.PI);
                oxygen[i].localScale = showGas ? Vector3.one * (0.016f * Mathf.Max(0.25f, fade)) : Vector3.zero;
            }
            for (int i = 0; i < carbonDioxide.Length; i++)
            {
                float phase = Mathf.Repeat(loop * 2.4f + 0.45f + i * 0.18f, 1f);
                carbonDioxide[i].localPosition = Vector3.Lerp(fromBlood, arriving, Smooth(phase));
                float fade = Mathf.Sin(phase * Mathf.PI);
                carbonDioxide[i].localScale = showGas ? Vector3.one * (0.016f * Mathf.Max(0.25f, fade)) : Vector3.zero;
            }
            bool showCells = zoom > 0.55f;
            Vector3 face = exchange.InverseTransformDirection(transform.TransformDirection(ArFacePhone.TowardPhone(transform)));
            Quaternion cellFacing = face.sqrMagnitude > 0.0001f
                ? Quaternion.FromToRotation(Vector3.up, face)
                : Quaternion.identity;
            Vector3 cellLift = exchange.InverseTransformDirection(transform.TransformDirection(ArFacePhone.TowardPhone(transform))) * 0.0024f;
            for (int i = 0; i < redCells.Length; i++)
            {
                float along = Mathf.Repeat(seconds / 5.2f + i / (float)redCells.Length, 1f);
                redCells[i].localPosition = Sample(capillary, along) + cellLift;
                redCells[i].localRotation = cellFacing * Quaternion.Euler(0f, 0f, 12f * Mathf.Sin(seconds * 2.2f + i));
                float size = redCellMesh != null ? 1.22f : 0.008f;
                redCells[i].localScale = showCells ? Vector3.one * size : Vector3.zero;
            }
        }

        void CollectSacs()
        {
            var found = new List<Transform>();
            if (exchange != null)
                CollectNamed(exchange, "Alveol", found);
            sacs = found.ToArray();
            sacScale = new Vector3[sacs.Length];
            for (int i = 0; i < sacs.Length; i++)
                sacScale[i] = sacs[i].localScale;
        }

        static void CollectNamed(Transform root, string prefix, List<Transform> found)
        {
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name.StartsWith(prefix))
                    found.Add(child);
                CollectNamed(child, prefix, found);
            }
        }

        void BreatheSacs(float seconds, float zoom)
        {
            if (sacs == null)
                return;
            float breath = zoom > 0.4f ? 1f + 0.07f * Mathf.Sin(seconds * 2.3f) : 1f;
            for (int i = 0; i < sacs.Length; i++)
            {
                if (sacs[i] == null)
                    continue;
                float local = breath * (1f + 0.025f * Mathf.Sin(seconds * 2.3f + i * 0.6f));
                sacs[i].localScale = sacScale[i] * local;
            }
        }

        static float Zoom(float loop)
        {
            if (loop < 0.18f)
                return 0f;
            if (loop < 0.40f)
                return Smooth((loop - 0.18f) / 0.22f);
            if (loop < 0.82f)
                return 1f;
            return 1f - Smooth((loop - 0.82f) / 0.18f);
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

        static Material Solid(Color color, float gloss)
        {
            Shader shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            material.SetFloat("_Glossiness", gloss);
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
            var mesh = new Mesh { name = "GasSphere" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.hideFlags = HideFlags.DontSave;
            return mesh;
        }
    }
}
