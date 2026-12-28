using System.Collections.Generic;
using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Food moving through the page 95 digestive tract.
    /// One loop is 28 seconds: mouth, peristalsis, stomach mixing, absorption, large intestine.
    /// </summary>
    public class DigestionFlow : MonoBehaviour
    {
        const float LoopSeconds = 28f;

        static readonly string[] RegionOrder = { "mouth", "pharynx", "esophagus", "stomach", "small", "large" };
        static readonly float[] RegionEnd = { 0.08f, 0.13f, 0.34f, 0.54f, 0.84f, 1f };
        static readonly string[] GutNames =
        {
            "Duodenum", "Jejunum", "Ileum", "Caecum", "AscendingColon",
            "TransverseColon", "DescendingColon", "SigmoidColon", "Rectum"
        };

        [SerializeField] TextAsset pathAsset;
        [SerializeField] Material foodMaterial;
        [SerializeField] Material nutrientMaterial;

        readonly List<Vector3> points = new List<Vector3>();
        readonly List<string> regions = new List<string>();
        readonly List<Transform> esophagus = new List<Transform>();
        readonly List<Transform> gut = new List<Transform>();
        readonly List<Vector3> gutScale = new List<Vector3>();
        Transform stomach;
        Transform wave;
        Vector3 liver;
        Transform motion;
        Mesh sphere;
        Transform[] food;
        Transform[] nutrients;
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
            if (ready && motion != null)
                return;
            Build();
        }

        void Build()
        {
            ready = false;
            points.Clear();
            regions.Clear();
            esophagus.Clear();
            if (pathAsset == null || !ReadPath(pathAsset.text))
                return;

            stomach = transform.Find("Stomach");
            CollectEsophagus();
            CollectGut();
            if (foodMaterial == null)
                foodMaterial = Solid(new Color(0.78f, 0.48f, 0.16f), 0.5f);
            if (nutrientMaterial == null)
                nutrientMaterial = Solid(new Color(0.95f, 0.74f, 0.22f), 0.62f);
            if (sphere == null)
                sphere = UvSphere(12, 16);

            Transform old = transform.Find("DigestiveMotion");
            if (old != null)
            {
                if (Application.isPlaying)
                    Destroy(old.gameObject);
                else
                    DestroyImmediate(old.gameObject);
            }

            GameObject root = new GameObject("DigestiveMotion");
            root.transform.SetParent(transform, false);
            root.hideFlags = HideFlags.DontSave;
            motion = root.transform;
            food = new Transform[3];
            for (int i = 0; i < food.Length; i++)
                food[i] = MakeSphere("Food" + i, 0.0074f, foodMaterial);
            wave = MakeSphere("Peristalsis", 0.009f, Solid(new Color(0.72f, 0.32f, 0.36f), 0.42f));
            wave.GetComponent<MeshFilter>().sharedMesh = Torus(22, 14);
            nutrients = new Transform[10];
            for (int i = 0; i < nutrients.Length; i++)
                nutrients[i] = MakeSphere("Nutrient" + i, 0.0032f, nutrientMaterial);
            ready = true;
        }

        bool ReadPath(string text)
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0)
                    continue;
                string[] part = line.Split(' ');
                if (part[0] == "point" && part.Length >= 5)
                {
                    points.Add(new Vector3(Parse(part[1]), Parse(part[2]), Parse(part[3])));
                    regions.Add(part[4]);
                }
                else if (part[0] == "liver" && part.Length >= 4)
                {
                    liver = new Vector3(Parse(part[1]), Parse(part[2]), Parse(part[3]));
                }
            }
            return points.Count > 8;
        }

        static float Parse(string value)
        {
            return float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
        }

        void CollectEsophagus()
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform child = transform.GetChild(i);
                if (child.name.StartsWith("Esophagus"))
                    esophagus.Add(child);
            }
            esophagus.Sort((a, b) => b.localPosition.y.CompareTo(a.localPosition.y));
        }

        void CollectGut()
        {
            gut.Clear();
            gutScale.Clear();
            for (int i = 0; i < GutNames.Length; i++)
            {
                Transform segment = transform.Find(GutNames[i]);
                if (segment == null)
                    continue;
                gut.Add(segment);
                gutScale.Add(segment.localScale);
            }
        }

        Transform MakeSphere(string name, float radius, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(motion, false);
            go.hideFlags = HideFlags.DontSave;
            go.transform.localScale = Vector3.one * radius;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = sphere;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return go.transform;
        }

        void Apply(float seconds)
        {
            float loop = Mathf.Repeat(seconds, LoopSeconds) / LoopSeconds;
            Vector3 towardPhone = ArFacePhone.TowardPhone(transform);
            for (int i = 0; i < food.Length; i++)
            {
                float travel = Mathf.Repeat(loop + i / (float)food.Length, 1f);
                Vector3 position = Travel(travel, out string region, out float local);
                if (region == "stomach" && stomach != null)
                {
                    float spin = seconds * 2.4f + i * 2.1f;
                    position = stomach.localPosition + towardPhone * 0.013f;
                    position += Vector3.right * Mathf.Cos(spin) * 0.009f;
                    position += Vector3.up * Mathf.Sin(spin) * 0.006f;
                }
                else
                {
                    float anterior = region == "mouth" ? 0.0028f : region == "esophagus" || region == "pharynx" ? 0.0042f : 0.0072f;
                    position += towardPhone * anterior;
                }
                food[i].localPosition = position;
                float radius = region == "mouth" ? 0.0054f : 0.0074f;
                float chew = region == "mouth" ? 1f + 0.08f * Mathf.Sin(seconds * 9f + i) : 1f;
                food[i].localScale = new Vector3(radius * 1.15f * chew, radius * 0.82f, radius * chew);
                food[i].localRotation = Quaternion.Euler(seconds * 46f + i * 28f, seconds * 31f + i * 17f, 12f * Mathf.Sin(seconds * 3.2f + i));
            }

            PinchEsophagus(seconds, loop);
            ChurnStomach(seconds, loop);
            SqueezeGut(seconds);
            Absorb(seconds, loop);
        }

        void PinchEsophagus(float seconds, float loop)
        {
            if (wave == null)
                return;
            float travel = Mathf.Repeat(seconds / 1.7f, 1f);
            float bolus = RegionLocal(loop, "esophagus");
            if (bolus >= 0f)
                travel = bolus;
            Vector3 position = TravelRegion("esophagus", travel) + ArFacePhone.TowardPhone(transform) * 0.0022f;
            wave.localPosition = position;
            float squeeze = 0.68f + 0.32f * (0.5f + 0.5f * Mathf.Sin(seconds * 7.2f));
            wave.localScale = new Vector3(0.013f * squeeze, 0.0052f, 0.013f * squeeze);
        }

        void SqueezeGut(float seconds)
        {
            for (int i = 0; i < gut.Count; i++)
            {
                Transform segment = gut[i];
                if (segment == null)
                    continue;
                float wave = Mathf.Sin(seconds * 3.6f - i * 0.72f);
                float squeeze = 1f - 0.055f * Mathf.Max(0f, wave);
                Vector3 rest = gutScale[i];
                segment.localScale = new Vector3(rest.x * squeeze, rest.y * (1f + 0.03f * wave), rest.z * squeeze);
            }
        }

        void ChurnStomach(float seconds, float loop)
        {
            if (stomach == null)
                return;
            bool occupied = RegionLocal(loop, "stomach") >= 0f || RegionLocal(Mathf.Repeat(loop + 0.5f, 1f), "stomach") >= 0f;
            float amount = occupied ? 0.1f : 0.045f;
            float rock = Mathf.Sin(seconds * 2.4f);
            stomach.localScale = new Vector3(1f + amount * rock, 1f - amount * 0.55f * rock, 1f + amount * Mathf.Sin(seconds * 2.4f + 1.1f));
            stomach.localRotation = Quaternion.Euler(6f * Mathf.Sin(seconds * 1.6f), 0f, 9f * Mathf.Sin(seconds * 1.35f));
        }

        void Absorb(float seconds, float loop)
        {
            bool active = RegionLocal(loop, "small") >= 0f || RegionLocal(Mathf.Repeat(loop + 0.5f, 1f), "small") >= 0f;
            for (int i = 0; i < nutrients.Length; i++)
            {
                if (!active)
                {
                    nutrients[i].localScale = Vector3.zero;
                    continue;
                }
                float phase = Mathf.Repeat(seconds * 0.42f + i * 0.125f, 1f);
                float along = Mathf.Repeat(0.18f + i * 0.09f, 1f);
                Vector3 origin = TravelRegion("small", along);
                Vector3 position = Vector3.Lerp(origin, liver, phase * 0.72f) + ArFacePhone.TowardPhone(transform) * 0.009f;
                nutrients[i].localPosition = position;
                float sparkle = 0.0062f * (1f - phase) * (0.85f + 0.15f * Mathf.Sin(seconds * 8f + i));
                nutrients[i].localScale = Vector3.one * sparkle;
            }
        }

        Vector3 Travel(float loop, out string region, out float local)
        {
            for (int i = 0; i < RegionOrder.Length; i++)
            {
                float start = i == 0 ? 0f : RegionEnd[i - 1];
                if (loop <= RegionEnd[i] || i == RegionOrder.Length - 1)
                {
                    region = RegionOrder[i];
                    local = Mathf.InverseLerp(start, RegionEnd[i], loop);
                    return TravelRegion(region, local);
                }
            }
            region = "large";
            local = 1f;
            return TravelRegion(region, 1f);
        }

        float RegionLocal(float loop, string region)
        {
            for (int i = 0; i < RegionOrder.Length; i++)
            {
                if (RegionOrder[i] != region)
                    continue;
                float start = i == 0 ? 0f : RegionEnd[i - 1];
                if (loop < start || loop > RegionEnd[i])
                    return -1f;
                return Mathf.InverseLerp(start, RegionEnd[i], loop);
            }
            return -1f;
        }

        Vector3 TravelRegion(string region, float u)
        {
            int first = -1;
            int last = -1;
            for (int i = 0; i < regions.Count; i++)
            {
                if (regions[i] != region)
                    continue;
                if (first < 0)
                    first = i;
                last = i;
            }
            if (first < 0)
                return Vector3.zero;
            if (first == last)
                return points[first];
            float scaled = Mathf.Clamp01(u) * (last - first);
            int index = Mathf.Min(first + Mathf.FloorToInt(scaled), last - 1);
            float t = scaled - (index - first);
            Vector3 p0 = points[Mathf.Max(index - 1, first)];
            Vector3 p1 = points[index];
            Vector3 p2 = points[Mathf.Min(index + 1, last)];
            Vector3 p3 = points[Mathf.Min(index + 2, last)];
            return Catmull(p0, p1, p2, p3, t);
        }

        static Vector3 Catmull(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                2f * p1 +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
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

        static Mesh Torus(int segments, int sides)
        {
            float major = 0.5f;
            float minor = 0.16f;
            var vertices = new Vector3[(segments + 1) * (sides + 1)];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[segments * sides * 6];
            int vertex = 0;
            for (int segment = 0; segment <= segments; segment++)
            {
                float u = segment / (float)segments * Mathf.PI * 2f;
                Vector3 center = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u)) * major;
                Vector3 side = new Vector3(Mathf.Cos(u), 0f, Mathf.Sin(u));
                for (int ring = 0; ring <= sides; ring++)
                {
                    float v = ring / (float)sides * Mathf.PI * 2f;
                    Vector3 normal = side * Mathf.Cos(v) + Vector3.up * Mathf.Sin(v);
                    normals[vertex] = normal.normalized;
                    vertices[vertex] = center + normal * minor;
                    vertex++;
                }
            }
            int cursor = 0;
            for (int segment = 0; segment < segments; segment++)
            {
                for (int ring = 0; ring < sides; ring++)
                {
                    int a = segment * (sides + 1) + ring;
                    int b = a + sides + 1;
                    triangles[cursor++] = a;
                    triangles[cursor++] = b;
                    triangles[cursor++] = a + 1;
                    triangles[cursor++] = a + 1;
                    triangles[cursor++] = b;
                    triangles[cursor++] = b + 1;
                }
            }
            var mesh = new Mesh { name = "PeristalsisRing" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.hideFlags = HideFlags.DontSave;
            return mesh;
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
                float v = stack / (float)stacks;
                float phi = v * Mathf.PI;
                for (int slice = 0; slice <= slices; slice++)
                {
                    float u = slice / (float)slices;
                    float theta = u * Mathf.PI * 2f;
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
            var mesh = new Mesh { name = "FoodSphere" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.hideFlags = HideFlags.DontSave;
            return mesh;
        }
    }
}
