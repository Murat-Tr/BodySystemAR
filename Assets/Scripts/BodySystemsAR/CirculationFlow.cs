using System.Collections.Generic;
using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Pulmonary and systemic circulation for the page 105 target.
    /// One heart beat is 0.8 seconds (75 beats per minute). A full systemic lap takes 22 seconds.
    /// Blue is only a schematic for oxygen-poor blood. The vessel meshes themselves stay tissue-colored.
    /// </summary>
    public class CirculationFlow : MonoBehaviour
    {
        const float BeatSeconds = 0.8f;
        const float PulmonarySeconds = 8f;
        const float SystemicSeconds = 22f;
        const float SvcSeconds = 14f;

        static readonly Color OxygenPoor = new Color(0.29f, 0.47f, 0.74f, 0.95f);
        static readonly Color OxygenRich = new Color(0.78f, 0.18f, 0.2f, 0.95f);

        [SerializeField] Material oxygenRichMaterial;
        [SerializeField] Material oxygenPoorMaterial;
        [SerializeField] Material vesselRichMaterial;
        [SerializeField] Material vesselPoorMaterial;

        readonly List<Chamber> chambers = new List<Chamber>();
        readonly List<Stream> streams = new List<Stream>();
        Transform lungRight;
        Transform lungLeft;
        Vector3 lungRightScale = Vector3.one;
        Vector3 lungLeftScale = Vector3.one;
        [System.NonSerialized] bool ready;

        struct Chamber
        {
            public Transform Transform;
            public Vector3 BaseScale;
            public bool Atrium;
        }

        sealed class Stream
        {
            public Mesh Mesh;
            public Vector3[] Vertices;
            public Color[] Colors;
            public int Count;
            public Vector3[] Path;
            public float Duration;
            public float ColorSwitch;
            public Color First;
            public Color Second;
            public float Size;
        }

        Material bloodMaterial;

        static readonly Vector3[] Octa =
        {
            new Vector3(1f, 0f, 0f), new Vector3(-1f, 0f, 0f),
            new Vector3(0f, 1f, 0f), new Vector3(0f, -1f, 0f),
            new Vector3(0f, 0f, 1f), new Vector3(0f, 0f, -1f)
        };

        static readonly int[] OctaTris =
        {
            0, 2, 4, 2, 1, 4, 1, 3, 4, 3, 0, 4,
            0, 5, 2, 2, 5, 1, 1, 5, 3, 3, 5, 0
        };

        void Awake()
        {
            Build();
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
            if (!ready || chambers.Count < 4 || streams.Count < 4)
                Build();
            if (!ready)
                return;
            Apply(Time.time - shownAt);
        }

        /// <summary>
        /// Poses the loop at an absolute time. Used by the editor preview and by play mode.
        /// </summary>
        public void Preview(float seconds)
        {
            if (!ready || chambers.Count < 4 || streams.Count < 4)
                Build();
            if (!ready)
                return;
            Apply(seconds);
        }

        void Build()
        {
            ready = false;
            ClearGenerated();
            chambers.Clear();
            streams.Clear();
            AddChamber("Heart/RightAtrium", true);
            AddChamber("Heart/LeftAtrium", true);
            AddChamber("Heart/RightVentricle", false);
            AddChamber("Heart/LeftVentricle", false);
            if (chambers.Count < 4)
                return;

            if (!TryRoute("PulmonaryRight", PulmonaryRight(), PulmonarySeconds, 0.58f, OxygenPoor, OxygenRich, 0.0054f))
                return;
            if (!TryRoute("PulmonaryLeft", PulmonaryLeft(), PulmonarySeconds, 0.58f, OxygenPoor, OxygenRich, 0.0054f))
                return;
            if (!TryRoute("SystemicBody", SystemicBody(), SystemicSeconds, 0.68f, OxygenRich, OxygenPoor, 0.0062f))
                return;
            if (!TryRoute("SystemicSvc", SystemicSvc(), SvcSeconds, 0.42f, OxygenRich, OxygenPoor, 0.005f))
                return;
            lungRight = transform.Find("LungRight");
            lungLeft = transform.Find("LungLeft");
            if (lungRight != null)
                lungRightScale = lungRight.localScale;
            if (lungLeft != null)
                lungLeftScale = lungLeft.localScale;
            ready = true;
        }

        void Apply(float seconds)
        {
            float beat = Mathf.Repeat(seconds / BeatSeconds, 1f);
            float atrial = Pulse(beat, 0.02f, 0.18f);
            float ventricular = Pulse(beat, 0.16f, 0.42f);
            for (int i = 0; i < chambers.Count; i++)
            {
                Chamber chamber = chambers[i];
                float amount = chamber.Atrium ? atrial : ventricular;
                float squeeze = chamber.Atrium ? 0.84f : 0.68f;
                float shorten = chamber.Atrium ? 0.9f : 0.76f;
                float lateral = Mathf.Lerp(1f, squeeze, amount);
                float vertical = Mathf.Lerp(1f, shorten, amount);
                chamber.Transform.localScale = new Vector3(
                    chamber.BaseScale.x * lateral,
                    chamber.BaseScale.y * vertical,
                    chamber.BaseScale.z * lateral);
            }

            float breath = 0.5f + 0.5f * Mathf.Sin(seconds * 1.15f);
            float swell = Mathf.Lerp(0.975f, 1.04f, breath);
            if (lungRight != null)
                lungRight.localScale = lungRightScale * swell;
            if (lungLeft != null)
                lungLeft.localScale = lungLeftScale * swell;

            float travel = seconds + EjectBoost(seconds);
            for (int i = 0; i < streams.Count; i++)
                Advance(streams[i], travel);
        }

        static float Pulse(float beat, float start, float end)
        {
            if (beat < start || beat > end)
                return 0f;
            float u = (beat - start) / (end - start);
            return Mathf.Sin(u * Mathf.PI);
        }

        static float EjectBoost(float seconds)
        {
            const float extra = 0.28f;
            int beats = Mathf.FloorToInt(seconds / BeatSeconds);
            float into = seconds - beats * BeatSeconds;
            float start = 0.16f * BeatSeconds;
            float end = 0.42f * BeatSeconds;
            float partial = 0f;
            if (into > start)
            {
                float u = Mathf.Clamp01((Mathf.Min(into, end) - start) / (end - start));
                partial = extra * 0.5f * (1f - Mathf.Cos(u * Mathf.PI));
            }
            return beats * extra + partial;
        }

        void AddChamber(string path, bool atrium)
        {
            Transform child = transform.Find(path);
            if (child == null)
                return;
            child.localScale = Vector3.one;
            chambers.Add(new Chamber { Transform = child, BaseScale = Vector3.one, Atrium = atrium });
        }

        bool TryRoute(string name, Vector3[] points, float duration, float colorSwitch, Color first, Color second, float radius)
        {
            if (points == null)
                return false;
            Vector3[] line = Resample(points, 0.0035f);
            int split = Mathf.Clamp(Mathf.RoundToInt(colorSwitch * (line.Length - 1)), 1, line.Length - 2);
            AddTube(name + "Out", Slice(line, 0, split + 1), radius, first == OxygenRich ? vesselRichMaterial : vesselPoorMaterial, first);
            AddTube(name + "Back", Slice(line, split, line.Length), radius, second == OxygenRich ? vesselRichMaterial : vesselPoorMaterial, second);

            int count = Mathf.Clamp(Mathf.RoundToInt(Length(line) / 0.008f), 28, 64);
            var stream = new Stream
            {
                Path = points,
                Duration = duration,
                ColorSwitch = colorSwitch,
                First = first,
                Second = second,
                Count = count,
                Size = radius * 0.92f,
                Vertices = new Vector3[count * 6],
                Colors = new Color[count * 6]
            };
            CreateBlood(name + "Blood", stream);
            streams.Add(stream);
            return true;
        }

        Vector3[] PulmonaryRight()
        {
            return new[]
            {
                At("Heart/RightVentricle", new Vector3(0.1f, 0.72f, 0.25f)),
                At("Heart/PulmonaryTrunk", new Vector3(0f, -0.15f, 0.15f)),
                At("Heart/PulmonaryTrunk", new Vector3(0f, 0.75f, 0f)),
                At("Heart/RightPulmonaryArtery", new Vector3(0.2f, 0.1f, 0.1f)),
                At("Heart/RightPulmonaryArtery", new Vector3(-0.95f, 0f, 0f)),
                At("LungRight", new Vector3(-1.05f, 0.4f, 1.2f)),
                At("LungRight", new Vector3(-0.9f, -0.35f, 1.25f)),
                At("LungRight", new Vector3(-0.15f, -0.05f, 1.15f)),
                At("Heart/RightPulmonaryVeins", new Vector3(-0.55f, 0.15f, 0.25f)),
                At("Heart/RightPulmonaryVeins", new Vector3(0.7f, 0.1f, 0.35f)),
                At("Heart/LeftAtrium", new Vector3(-0.25f, 0.15f, 0.45f))
            };
        }

        Vector3[] PulmonaryLeft()
        {
            return new[]
            {
                At("Heart/RightVentricle", new Vector3(-0.05f, 0.7f, 0.3f)),
                At("Heart/PulmonaryTrunk", new Vector3(0.05f, 0.2f, 0.1f)),
                At("Heart/PulmonaryTrunk", new Vector3(0.15f, 0.85f, 0f)),
                At("Heart/LeftPulmonaryArtery", new Vector3(-0.1f, 0.15f, 0.05f)),
                At("Heart/LeftPulmonaryArtery", new Vector3(0.95f, 0.05f, 0f)),
                At("LungLeft", new Vector3(1.05f, 0.4f, 1.2f)),
                At("LungLeft", new Vector3(0.9f, -0.35f, 1.25f)),
                At("LungLeft", new Vector3(0.15f, -0.05f, 1.15f)),
                At("Heart/LeftPulmonaryVeins", new Vector3(0.6f, 0.1f, 0.25f)),
                At("Heart/LeftPulmonaryVeins", new Vector3(-0.65f, 0.05f, 0.35f)),
                At("Heart/LeftAtrium", new Vector3(0.2f, 0.05f, 0.5f))
            };
        }

        Vector3[] SystemicBody()
        {
            Bounds bounds = ModelBounds();
            Vector3 center = transform.InverseTransformPoint(bounds.center);
            Vector3 extent = bounds.extents;
            return new[]
            {
                At("Heart/LeftVentricle", new Vector3(0.15f, 0.62f, 0.3f)),
                At("Heart/AscendingAorta", new Vector3(0f, -0.35f, 0.25f)),
                At("Heart/AscendingAorta", new Vector3(0.1f, 0.85f, 0.05f)),
                At("Heart/AorticArch", new Vector3(-0.2f, 0.35f, 0.05f)),
                At("Heart/AorticArch", new Vector3(0.75f, -0.05f, 0f)),
                center + new Vector3(extent.x + 0.04f, extent.y * 0.45f, 0.012f),
                center + new Vector3(extent.x + 0.038f, -extent.y * 0.15f, 0.01f),
                center + new Vector3(extent.x * 0.45f, -extent.y - 0.03f, 0.01f),
                center + new Vector3(-extent.x * 0.15f, -extent.y - 0.028f, 0.012f),
                At("Heart/InferiorVenaCava", new Vector3(0f, -0.85f, 0.15f)),
                At("Heart/InferiorVenaCava", new Vector3(0f, 0.75f, 0.2f)),
                At("Heart/RightAtrium", new Vector3(0.25f, -0.35f, 0.45f))
            };
        }

        Vector3[] SystemicSvc()
        {
            return new[]
            {
                At("Heart/AorticArch", new Vector3(0.15f, 0.65f, 0.1f)),
                At("Heart/AorticArch", new Vector3(-0.35f, 0.9f, 0.05f)),
                At("Heart/SuperiorVenaCava", new Vector3(0f, 0.9f, 0.1f)),
                At("Heart/SuperiorVenaCava", new Vector3(0f, -0.75f, 0.25f)),
                At("Heart/RightAtrium", new Vector3(0.1f, 0.55f, 0.4f))
            };
        }

        Vector3 At(string path, Vector3 bias)
        {
            Transform child = transform.Find(path);
            Renderer renderer = child != null ? child.GetComponentInChildren<Renderer>() : null;
            if (renderer == null)
                return transform.position;
            Vector3 world = renderer.bounds.center + Vector3.Scale(renderer.bounds.extents, bias);
            return transform.InverseTransformPoint(world);
        }

        Bounds ModelBounds()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            Bounds bounds = new Bounds(transform.position, Vector3.one * 0.01f);
            bool started = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null || IsGenerated(renderers[i].transform))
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

        Transform GeneratedRoot()
        {
            return transform.Find("GeneratedCirculation");
        }

        bool IsGenerated(Transform child)
        {
            Transform root = GeneratedRoot();
            return root != null && (child == root || child.IsChildOf(root));
        }

        void AddTube(string name, Vector3[] line, float radius, Material material, Color tint)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(Root(), false);
            go.hideFlags = HideFlags.DontSave;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = Tube(line, radius, 7);
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = FlowMaterial(new Color(tint.r, tint.g, tint.b, 0.42f));
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        static Mesh Tube(Vector3[] line, float radius, int sides)
        {
            int rings = line.Length;
            var vertices = new Vector3[rings * sides];
            var normals = new Vector3[rings * sides];
            var triangles = new int[(rings - 1) * sides * 6];
            for (int ring = 0; ring < rings; ring++)
            {
                Vector3 tangent = Tangent(line, ring);
                Vector3 side = Vector3.Cross(tangent, Mathf.Abs(tangent.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 up = Vector3.Cross(side, tangent).normalized;
                for (int s = 0; s < sides; s++)
                {
                    float angle = s / (float)sides * Mathf.PI * 2f;
                    Vector3 normal = side * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    int index = ring * sides + s;
                    normals[index] = normal;
                    vertices[index] = line[ring] + normal * radius;
                }
            }
            int cursor = 0;
            for (int ring = 0; ring < rings - 1; ring++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int next = (s + 1) % sides;
                    int a = ring * sides + s;
                    int b = ring * sides + next;
                    int c = (ring + 1) * sides + s;
                    int d = (ring + 1) * sides + next;
                    triangles[cursor++] = a;
                    triangles[cursor++] = c;
                    triangles[cursor++] = b;
                    triangles[cursor++] = b;
                    triangles[cursor++] = c;
                    triangles[cursor++] = d;
                }
            }
            var colors = new Color[vertices.Length];
            for (int i = 0; i < colors.Length; i++)
                colors[i] = Color.white;
            var mesh = new Mesh { name = "VesselPath" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            mesh.hideFlags = HideFlags.DontSave;
            return mesh;
        }

        static Vector3 Tangent(Vector3[] line, int index)
        {
            Vector3 previous = line[Mathf.Max(index - 1, 0)];
            Vector3 next = line[Mathf.Min(index + 1, line.Length - 1)];
            Vector3 tangent = next - previous;
            if (tangent.sqrMagnitude < 0.0000001f)
                tangent = Vector3.up;
            return tangent.normalized;
        }

        void CreateBlood(string name, Stream stream)
        {
            if (bloodMaterial == null)
                bloodMaterial = FlowMaterial(Color.white);

            GameObject go = new GameObject(name);
            go.transform.SetParent(Root(), false);
            go.hideFlags = HideFlags.DontSave;
            var mesh = new Mesh { name = name };
            mesh.hideFlags = HideFlags.DontSave;
            mesh.MarkDynamic();
            var triangles = new int[stream.Count * OctaTris.Length];
            for (int i = 0; i < stream.Count; i++)
            {
                int vertex = i * 6;
                int offset = i * OctaTris.Length;
                for (int t = 0; t < OctaTris.Length; t++)
                    triangles[offset + t] = vertex + OctaTris[t];
            }
            mesh.SetVertices(stream.Vertices);
            mesh.SetColors(stream.Colors);
            mesh.SetTriangles(triangles, 0);
            stream.Mesh = mesh;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = bloodMaterial;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        Material FlowMaterial(Color color)
        {
            Shader shader = Shader.Find("BodySystemsAR/FlowUnlit");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            if (shader == null)
                shader = Shader.Find("Standard");
            var material = new Material(shader);
            material.color = color;
            material.hideFlags = HideFlags.DontSave;
            return material;
        }

        static void Advance(Stream stream, float travel)
        {
            var vertices = new Vector3[stream.Vertices.Length];
            var colors = new Color[stream.Colors.Length];
            for (int i = 0; i < stream.Count; i++)
            {
                float u = Mathf.Repeat(travel / stream.Duration + i / (float)stream.Count, 1f);
                Vector3 position = Catmull(stream.Path, u);
                Color color = u < stream.ColorSwitch ? stream.First : stream.Second;
                float beat = 1f + 0.18f * Mathf.Sin(travel * (Mathf.PI * 2f / BeatSeconds) + i * 0.35f);
                float size = stream.Size * beat;
                int vertex = i * 6;
                for (int v = 0; v < 6; v++)
                {
                    vertices[vertex + v] = position + Octa[v] * size;
                    colors[vertex + v] = color;
                }
            }
            stream.Vertices = vertices;
            stream.Colors = colors;
            stream.Mesh.SetVertices(vertices);
            stream.Mesh.SetColors(colors);
            stream.Mesh.RecalculateBounds();
        }

        Transform Root()
        {
            Transform root = transform.Find("GeneratedCirculation");
            if (root != null)
                return root;
            var go = new GameObject("GeneratedCirculation");
            go.transform.SetParent(transform, false);
            go.hideFlags = HideFlags.DontSave;
            return go.transform;
        }

        void ClearGenerated()
        {
            Transform root = transform.Find("GeneratedCirculation");
            if (root == null)
                return;
            if (Application.isPlaying)
                Destroy(root.gameObject);
            else
                DestroyImmediate(root.gameObject);
        }

        Material FallbackVessel(Color color)
        {
            Shader shader = Shader.Find("Standard");
            var material = new Material(shader);
            material.color = new Color(color.r, color.g, color.b, 0.42f);
            material.SetFloat("_Mode", 3f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.DisableKeyword("_ALPHATEST_ON");
            material.EnableKeyword("_ALPHABLEND_ON");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = 3000;
            material.hideFlags = HideFlags.DontSave;
            return material;
        }

        static Vector3[] Slice(Vector3[] line, int start, int end)
        {
            int count = end - start;
            var slice = new Vector3[count];
            for (int i = 0; i < count; i++)
                slice[i] = line[start + i];
            return slice;
        }

        static float Length(Vector3[] line)
        {
            float length = 0f;
            for (int i = 1; i < line.Length; i++)
                length += Vector3.Distance(line[i - 1], line[i]);
            return length;
        }

        static Vector3[] Resample(Vector3[] points, float spacing)
        {
            float length = 0f;
            for (int i = 1; i < points.Length; i++)
                length += Vector3.Distance(points[i - 1], points[i]);
            int count = Mathf.Max(8, Mathf.CeilToInt(length / spacing));
            var line = new Vector3[count];
            for (int i = 0; i < count; i++)
                line[i] = Catmull(points, i / (float)(count - 1));
            return line;
        }

        static Vector3 Catmull(Vector3[] path, float u)
        {
            if (path == null || path.Length == 0)
                return Vector3.zero;
            if (path.Length == 1)
                return path[0];
            float scaled = Mathf.Clamp01(u) * (path.Length - 1);
            int index = Mathf.Min(Mathf.FloorToInt(scaled), path.Length - 2);
            float t = scaled - index;
            Vector3 p0 = path[Mathf.Max(index - 1, 0)];
            Vector3 p1 = path[index];
            Vector3 p2 = path[index + 1];
            Vector3 p3 = path[Mathf.Min(index + 2, path.Length - 1)];
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (
                2f * p1 +
                (-p0 + p2) * t +
                (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 +
                (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
        }
    }
}
