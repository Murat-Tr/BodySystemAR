using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Page 99. Fiber stays in the intestine and helps it move. It is not shown entering the blood.
    /// Water keeps the contents soft. Low fiber and low water are a simplified comparison, not a disease diagram.
    /// </summary>
    public class NutritionFlow : MonoBehaviour
    {
        const float LoopSeconds = 30f;

        [SerializeField] TextAsset layoutAsset;

        Transform foods;
        Transform tract;
        Transform section;
        Transform dry;
        Transform mouth;
        Transform jejunum;
        Transform[] tubes;
        Transform[] dryTubes;
        Transform[] bites;
        Transform[] fiber;
        Transform[] soft;
        Transform[] drops;
        Transform[] hard;
        readonly Dictionary<string, List<Vector3>> paths = new Dictionary<string, List<Vector3>>();
        [System.NonSerialized] bool ready;

        static readonly Vector3[] FoodHomes =
        {
            new Vector3(-0.034f, 0.020f, 0.006f),
            new Vector3(-0.010f, 0.017f, 0.006f),
            new Vector3(-0.034f, 0.046f, 0.006f),
            new Vector3(-0.034f, 0.033f, 0.006f)
        };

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
            if (ready && paths.ContainsKey("gut") && foods != null && section != null && bites != null && bites.Length > 0 && bites[0] != null)
                return;
            Build();
        }

        void Build()
        {
            ready = false;
            paths.Clear();
            foods = transform.Find("Foods");
            tract = transform.Find("Tract");
            section = transform.Find("Section");
            dry = transform.Find("Dry");
            if (foods == null || tract == null || section == null || dry == null || layoutAsset == null || !Read(layoutAsset.text))
                return;
            if (!paths.ContainsKey("gut"))
                return;
            mouth = tract.Find("MouthJaws");
            jejunum = tract.Find("Jejunum");
            tubes = new Transform[] { section.Find("TubeA"), section.Find("TubeB"), section.Find("TubeC"), section.Find("TubeD") };
            dryTubes = new Transform[] { dry.Find("TubeA"), dry.Find("TubeB"), dry.Find("TubeC"), dry.Find("TubeD") };
            bites = Spawn(transform, "BiteTemplate", 6);
            fiber = Spawn(section, "FiberTemplate", 5);
            soft = Spawn(section, "SoftTemplate", 4);
            drops = Spawn(section, "DropTemplate", 5);
            hard = Spawn(dry, "HardTemplate", 4);
            ready = bites[0] != null && fiber[0] != null && soft[0] != null && hard[0] != null;
        }

        static Transform[] Spawn(Transform parent, string templateName, int count)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (child.name.StartsWith(templateName) && child.name != templateName)
                {
                    if (Application.isPlaying)
                        Destroy(child.gameObject);
                    else
                        DestroyImmediate(child.gameObject);
                }
            }
            Transform template = null;
            for (int i = 0; i < parent.childCount; i++)
            {
                if (parent.GetChild(i).name == templateName)
                {
                    template = parent.GetChild(i);
                    break;
                }
            }
            var group = new Transform[count];
            if (template == null)
                return group;
            template.gameObject.SetActive(false);
            for (int i = 0; i < count; i++)
            {
                GameObject copy = Instantiate(template.gameObject, parent);
                copy.name = templateName + i;
                copy.SetActive(true);
                copy.hideFlags = HideFlags.DontSave;
                group[i] = copy.transform;
            }
            return group;
        }

        void Apply(float seconds)
        {
            float time = Mathf.Repeat(seconds, LoopSeconds);
            float chew = Window(time, 5f, 6.1f, 9.0f, 10.0f);
            float fiberPhase = Window(time, 10f, 11.2f, 16.0f, 17.0f);
            float water = Window(time, 17f, 18.1f, 22.0f, 23.0f);
            float compare = Window(time, 23f, 24.0f, 26.2f, 27.0f);
            float detail = Mathf.Max(fiberPhase, Mathf.Max(water, compare));

            foods.localPosition = Vector3.Lerp(Vector3.zero, new Vector3(0f, 0f, -0.04f), detail);
            foods.localScale = Vector3.one * Mathf.Lerp(1f, 0.001f, detail);
            tract.localPosition = Vector3.Lerp(Vector3.zero, new Vector3(0f, 0f, -0.04f), detail);
            tract.localScale = Vector3.one * Mathf.Lerp(1f, 0.001f, detail);

            float alone = Mathf.Max(fiberPhase, water);
            float shown = Mathf.Max(alone, compare);
            float sectionScale = Mathf.Lerp(1.72f, 1.18f, compare);
            float sectionX = Mathf.Lerp(0f, -0.048f, compare);
            section.localPosition = Vector3.Lerp(new Vector3(0f, 0.02f, -0.04f), new Vector3(sectionX, 0.032f, 0.016f), shown);
            section.localScale = Vector3.one * Mathf.Lerp(0.001f, sectionScale, shown);
            dry.localPosition = Vector3.Lerp(new Vector3(0.05f, 0.02f, -0.04f), new Vector3(0.05f, 0.032f, 0.016f), compare);
            dry.localScale = Vector3.one * Mathf.Lerp(0.001f, 1.12f, compare);

            if (mouth != null && chew > 0.2f)
            {
                float bite = 1f - 0.1f * Mathf.Max(0f, Mathf.Sin(time * 7.4f));
                mouth.localScale = new Vector3(0.62f, 0.62f * bite, 0.62f * (1f + 0.03f * Mathf.Sin(time * 7.4f)));
            }
            else if (mouth != null)
                mouth.localScale = Vector3.one * 0.62f;

            if (jejunum != null)
            {
                float wave = 1f + 0.04f * Mathf.Sin(time * 3.2f);
                jejunum.localScale = Vector3.one * (0.62f * wave);
            }

            Pulse(tubes, 0.52f, time, fiberPhase + water + compare > 0.2f);
            Pulse(dryTubes, 0.05f, time * 0.35f, compare > 0.2f);

            PlaceBites(time, chew > 0.3f);
            bool gutVisible = fiberPhase + water > 0.3f || compare > 0.3f;
            PlaceAlong(section, fiber, "gut", time, 3.2f, gutVisible, 1f, true);
            PlaceAlong(section, soft, "gut", time + 0.5f, 3.8f, gutVisible, 0.0072f * (1f + 0.28f * water), true);
            PlaceAlong(section, drops, "gut", time + 0.15f, 2.6f, water > 0.35f || compare > 0.45f, 0.0056f, true);
            PlaceAlong(dry, hard, "gut", time, 11f, compare > 0.35f, 0.015f, false);
        }

        void PlaceBites(float time, bool visible)
        {
            Vector3 mouthPoint = new Vector3(0.022f, 0.060f, 0.008f);
            Vector3 stomachPoint = new Vector3(0.026f, 0.042f, 0.006f);
            for (int i = 0; i < bites.Length; i++)
            {
                if (bites[i] == null)
                    continue;
                float along = Mathf.Repeat((time * 0.32f) + i / (float)bites.Length, 1f);
                Vector3 start = FoodHomes[i % FoodHomes.Length];
                Vector3 position = along < 0.45f
                    ? Vector3.Lerp(start, mouthPoint, along / 0.45f)
                    : Vector3.Lerp(mouthPoint, stomachPoint, (along - 0.45f) / 0.55f);
                bites[i].gameObject.SetActive(visible);
                bites[i].localPosition = position + new Vector3(0f, 0.0011f * Mathf.Sin(time * 5f + i), 0f);
                bites[i].localScale = Vector3.one * (0.0074f * (1f + 0.08f * Mathf.Sin(time * 6f + i)));
                bites[i].localRotation = Quaternion.Euler(time * 50f + i * 20f, time * 30f, 0f);
            }
        }

        static void Pulse(Transform[] segments, float amount, float time, bool active)
        {
            if (segments == null)
                return;
            for (int i = 0; i < segments.Length; i++)
            {
                if (segments[i] == null)
                    continue;
                float squeeze = active ? Mathf.Max(0f, Mathf.Sin(time * 4.2f - i * 0.9f)) : 0f;
                float radius = 1f - amount * squeeze;
                segments[i].localScale = new Vector3(1f, radius, radius);
            }
        }

        void PlaceAlong(Transform space, Transform[] group, string path, float time, float duration, bool visible, float size, bool fadeOut)
        {
            List<Vector3> points;
            if (space == null || group == null || !paths.TryGetValue(path, out points) || points.Count < 2)
                return;
            for (int i = 0; i < group.Length; i++)
            {
                Transform item = group[i];
                if (item == null)
                    continue;
                float along = Mathf.Repeat((time + i * duration / group.Length) / duration, 1f);
                item.gameObject.SetActive(visible);
                item.localPosition = Sample(points, along) + new Vector3(0f, 0.0008f * Mathf.Sin(time * 4.4f + i), 0f);
                float scale = size * (1f + 0.1f * Mathf.Sin(time * 5.1f + i));
                if (fadeOut && along > 0.86f)
                    scale *= 1f - Smooth((along - 0.86f) / 0.14f);
                item.localScale = Vector3.one * scale;
                item.localRotation = Quaternion.Euler(0f, time * 40f + i * 15f, 8f * Mathf.Sin(time * 3f + i));
            }
        }

        static Vector3 Sample(List<Vector3> points, float along)
        {
            float scaled = Mathf.Clamp01(along) * (points.Count - 1);
            int index = Mathf.Min(points.Count - 2, Mathf.FloorToInt(scaled));
            return Vector3.Lerp(points[index], points[index + 1], scaled - index);
        }

        bool Read(string text)
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string[] part = lines[i].Trim().Split(' ');
                if (part.Length < 4 || part[0].StartsWith("#"))
                    continue;
                float x, y, z;
                if (!float.TryParse(part[1], NumberStyles.Float, CultureInfo.InvariantCulture, out x))
                    continue;
                if (!float.TryParse(part[2], NumberStyles.Float, CultureInfo.InvariantCulture, out y))
                    continue;
                if (!float.TryParse(part[3], NumberStyles.Float, CultureInfo.InvariantCulture, out z))
                    continue;
                List<Vector3> path;
                if (!paths.TryGetValue(part[0], out path))
                {
                    path = new List<Vector3>();
                    paths[part[0]] = path;
                }
                path.Add(new Vector3(x, y, z));
            }
            return paths.Count > 0;
        }

        static float Window(float time, float start, float fadeIn, float holdEnd, float end)
        {
            if (time < start || time >= end)
                return 0f;
            if (time < fadeIn)
                return Smooth(Mathf.InverseLerp(start, fadeIn, time));
            if (time < holdEnd)
                return 1f;
            return Smooth(1f - Mathf.InverseLerp(holdEnd, end, time));
        }

        static float Smooth(float value)
        {
            return value * value * (3f - 2f * value);
        }
    }
}
