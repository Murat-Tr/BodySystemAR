using System.Collections.Generic;
using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Air moving through the page 121 airway.
    /// A 22 second loop holds four breaths. Inhale lowers and flattens the diaphragm while the lungs expand.
    /// </summary>
    public class RespirationFlow : MonoBehaviour
    {
        const float LoopSeconds = 22f;
        const float BreathSeconds = 5.5f;

        [SerializeField] TextAsset pathAsset;
        [SerializeField] Material airMaterial;

        readonly List<Vector3> right = new List<Vector3>();
        readonly List<Vector3> left = new List<Vector3>();
        Transform lungRight;
        Transform lungLeft;
        Transform diaphragm;
        Vector3 diaphragmRest;
        bool restStored;
        Transform motion;
        Mesh sphere;
        Transform[] air;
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
            right.Clear();
            left.Clear();
            restStored = false;
            if (pathAsset == null || !ReadPath(pathAsset.text))
                return;

            lungRight = transform.Find("LungRight");
            lungLeft = transform.Find("LungLeft");
            diaphragm = transform.Find("Diaphragm");
            if (airMaterial == null)
                airMaterial = Solid(new Color(0.55f, 0.9f, 1f), 0.42f);
            if (sphere == null)
                sphere = UvSphere(12, 16);

            Transform old = transform.Find("RespiratoryMotion");
            if (old != null)
            {
                if (Application.isPlaying)
                    Destroy(old.gameObject);
                else
                    DestroyImmediate(old.gameObject);
            }

            GameObject root = new GameObject("RespiratoryMotion");
            root.transform.SetParent(transform, false);
            root.hideFlags = HideFlags.DontSave;
            motion = root.transform;
            air = new Transform[8];
            for (int i = 0; i < air.Length; i++)
                air[i] = MakeSphere("Air" + i, 0.0072f, airMaterial);
            ready = true;
        }

        bool ReadPath(string text)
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
                if (part[0] != "right" && part[0] != "left")
                    continue;
                Vector3 point = new Vector3(Parse(part[1]), Parse(part[2]), Parse(part[3]));
                if (part[0] == "right")
                    right.Add(point);
                else
                    left.Add(point);
            }
            return right.Count > 4 && left.Count > 4;
        }

        static float Parse(string value)
        {
            return float.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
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
            float breath = Mathf.Repeat(seconds, BreathSeconds) / BreathSeconds;
            float travel = breath < 0.5f ? breath * 2f : (1f - breath) * 2f;
            float shaped = travel * travel * (3f - 2f * travel);
            Breathe(shaped);
            MoveAir(travel);
        }

        void Breathe(float shaped)
        {
            Vector3 lungScale = new Vector3(
                Mathf.Lerp(0.9f, 1.14f, shaped),
                Mathf.Lerp(0.94f, 1.1f, shaped),
                Mathf.Lerp(0.9f, 1.16f, shaped));
            if (lungRight != null)
                lungRight.localScale = lungScale;
            if (lungLeft != null)
                lungLeft.localScale = lungScale;
            if (diaphragm == null)
                return;
            if (!restStored)
            {
                diaphragmRest = diaphragm.localPosition;
                restStored = true;
            }
            diaphragm.localPosition = diaphragmRest + Vector3.down * (0.02f * shaped);
            diaphragm.localScale = new Vector3(
                Mathf.Lerp(0.96f, 1.1f, shaped),
                Mathf.Lerp(1.1f, 0.52f, shaped),
                Mathf.Lerp(0.96f, 1.1f, shaped));
        }

        void MoveAir(float travel)
        {
            Vector3 towardPhone = ArFacePhone.TowardPhone(transform);
            for (int i = 0; i < air.Length; i++)
            {
                bool useRight = i % 2 == 0;
                float along = travel - (i / 2) * 0.16f;
                if (along <= 0.02f || along >= 0.98f)
                {
                    air[i].localScale = Vector3.zero;
                    continue;
                }
                Vector3 position = Sample(useRight ? right : left, along) + towardPhone * 0.0055f;
                air[i].localPosition = position + towardPhone * (0.0011f * Mathf.Sin(travel * 14f + i));
                air[i].localRotation = Quaternion.Euler(travel * 80f + i * 20f, i * 35f, 0f);
                float fade = 1f;
                if (along < 0.12f)
                    fade = along / 0.12f;
                else if (along > 0.86f)
                    fade = (0.98f - along) / 0.12f;
                float pulse = 0.0074f + 0.0012f * Mathf.Sin(along * 18f + i);
                air[i].localScale = Vector3.one * (pulse * fade);
            }
        }

        static Vector3 Sample(List<Vector3> path, float amount)
        {
            float scaled = Mathf.Clamp01(amount) * (path.Count - 1);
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
            var mesh = new Mesh { name = "AirSphere" };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.hideFlags = HideFlags.DontSave;
            return mesh;
        }
    }
}
