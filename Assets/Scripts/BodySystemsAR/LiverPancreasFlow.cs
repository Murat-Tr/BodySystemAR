using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Page 145. Bile is made in the liver, stored in the gallbladder, and empties into the duodenum.
    /// Bile splits fat into smaller droplets. It is not an enzyme.
    /// Pancreatic juice reaches the duodenum, not the stomach, and its enzymes digest food chemically.
    /// The ducts are drawn in front of the organs so the route stays visible.
    /// </summary>
    public class LiverPancreasFlow : MonoBehaviour
    {
        const float LoopSeconds = 28f;

        [SerializeField] TextAsset layoutAsset;

        Transform anatomy;
        Transform emulsion;
        Transform gallbladder;
        Transform[] bileStore;
        Transform[] bileFlow;
        Transform[] juice;
        Transform[] carb;
        Transform[] protein;
        Transform[] lipase;
        Transform[] food;
        Transform[] largeFat;
        Transform[] smallFat;
        Transform[] bileHint;
        readonly Dictionary<string, List<Vector3>> paths = new Dictionary<string, List<Vector3>>();
        [System.NonSerialized] bool ready;

        static readonly Vector3[] Spread =
        {
            new Vector3(0.010f, 0.004f, 0.002f),
            new Vector3(-0.008f, 0.006f, 0.003f),
            new Vector3(0.004f, -0.009f, 0.002f),
            new Vector3(-0.006f, -0.005f, 0.004f)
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
            if (ready && paths.ContainsKey("store") && anatomy != null && emulsion != null && bileStore != null && bileStore.Length > 0 && bileStore[0] != null)
                return;
            Build();
        }

        void Build()
        {
            ready = false;
            paths.Clear();
            anatomy = transform.Find("Anatomy");
            emulsion = transform.Find("Emulsion");
            if (anatomy == null || emulsion == null || layoutAsset == null || !Read(layoutAsset.text))
                return;
            if (!paths.ContainsKey("store") || !paths.ContainsKey("release") || !paths.ContainsKey("juice") || !paths.ContainsKey("enzyme"))
                return;

            gallbladder = anatomy.Find("Gallbladder");
            bileStore = Spawn(anatomy, "BileTemplate", 5);
            bileFlow = Spawn(anatomy, "BileFlowTemplate", 5);
            juice = Spawn(anatomy, "JuiceTemplate", 5);
            carb = Spawn(anatomy, "EnzymeCarb", 4);
            protein = Spawn(anatomy, "EnzymeProtein", 4);
            lipase = Spawn(anatomy, "EnzymeLipase", 4);
            food = Spawn(anatomy, "FoodTemplate", 4);
            largeFat = new Transform[] { emulsion.Find("LargeA"), emulsion.Find("LargeB"), emulsion.Find("LargeC") };
            smallFat = Spawn(emulsion, "SmallTemplate", 12);
            bileHint = Spawn(emulsion, "BileHint", 3);
            ready = bileStore[0] != null && juice[0] != null && smallFat[0] != null && largeFat[0] != null;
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
            float store = Window(time, 4f, 5.0f, 8.2f, 9.2f);
            float release = Window(time, 9f, 10.0f, 13.2f, 14.2f);
            float fat = Window(time, 14f, 15.0f, 18.2f, 19.2f);
            float pancreatic = Window(time, 19f, 20.0f, 24.2f, 25.2f);
            float zoom = Mathf.Max(store, Mathf.Max(release, pancreatic));

            Vector3 liverPoint = new Vector3(-0.006f, 0.026f, 0.008f);
            Vector3 ductPoint = new Vector3(-0.007f, 0.018f, 0.012f);
            Vector3 pancreasPoint = new Vector3(0.001f, 0.015f, 0.008f);
            float weight = store + release + pancreatic;
            Vector3 aim = liverPoint;
            if (weight > 0.001f)
                aim = (liverPoint * store + ductPoint * release + pancreasPoint * pancreatic) / weight;

            const float restScale = 1.45f;
            float focusScale = Mathf.Lerp(restScale, 2.25f, zoom);
            Vector3 view = new Vector3(0f, 0.034f, 0.016f);
            Vector3 position = Vector3.Lerp(Vector3.zero, view - aim * focusScale, zoom);
            position.y = Mathf.Max(0.01f, position.y);
            float scale = Mathf.Lerp(focusScale, 0.001f, fat);
            position = Vector3.Lerp(position, new Vector3(0f, 0.01f, -0.04f), fat);
            anatomy.localPosition = position;
            anatomy.localScale = Vector3.one * scale;

            emulsion.localPosition = Vector3.Lerp(new Vector3(0f, 0.02f, -0.04f), new Vector3(0f, 0.026f, 0.02f), fat);
            emulsion.localScale = Vector3.one * Mathf.Lerp(0.001f, 1.9f, fat);

            if (gallbladder != null)
            {
                float fill = 1f + 0.1f * store - 0.14f * release;
                gallbladder.localScale = new Vector3(fill, 1f + 0.04f * store - 0.08f * release, fill);
            }

            PlaceAlong(bileStore, "store", time, 3.2f, store > 0.35f, 0.0034f, false, new Vector3(0f, 0f, 0.0004f));
            PlaceAlong(bileFlow, "release", time, 3.4f, release > 0.35f, 0.0034f, true, new Vector3(0f, 0f, 0.0004f));
            PlaceAlong(juice, "juice", time, 3.6f, pancreatic > 0.35f, 0.0032f, true, new Vector3(0f, 0f, 0.0005f));
            bool enzymes = pancreatic > 0.45f;
            PlaceAlong(carb, "enzyme", time, 3.2f, enzymes, 0.0034f, false, new Vector3(0.0016f, 0.0004f, 0.002f));
            PlaceAlong(protein, "enzyme", time + 0.4f, 3.4f, enzymes, 0.0034f, false, new Vector3(0f, 0.0014f, 0.0022f));
            PlaceAlong(lipase, "enzyme", time + 0.8f, 3.0f, enzymes, 0.0034f, false, new Vector3(-0.0016f, -0.0004f, 0.002f));
            PlaceFood(enzymes, pancreatic);

            ApplyFat(fat);
        }

        void PlaceFood(bool visible, float pancreatic)
        {
            if (food == null || !paths.ContainsKey("enzyme"))
                return;
            Vector3 end = paths["enzyme"][paths["enzyme"].Count - 1];
            float size = 0.0065f * (1f - 0.22f * pancreatic);
            for (int i = 0; i < food.Length; i++)
            {
                if (food[i] == null)
                    continue;
                food[i].gameObject.SetActive(visible);
                food[i].localPosition = end + Spread[i] * 0.32f + new Vector3(0f, 0f, 0.001f);
                food[i].localScale = Vector3.one * size;
            }
        }

        void ApplyFat(float fat)
        {
            bool show = fat > 0.2f;
            float split = Smooth(Mathf.Clamp01((fat - 0.15f) / 0.7f));
            Vector3[] homes =
            {
                new Vector3(-0.012f, 0f, 0f),
                Vector3.zero,
                new Vector3(0.012f, 0f, 0f)
            };
            for (int i = 0; i < largeFat.Length; i++)
            {
                if (largeFat[i] == null)
                    continue;
                largeFat[i].gameObject.SetActive(show);
                largeFat[i].localPosition = homes[i];
                largeFat[i].localScale = Vector3.one * Mathf.Lerp(0.016f, 0.0035f, split);
            }
            for (int i = 0; i < smallFat.Length; i++)
            {
                if (smallFat[i] == null)
                    continue;
                int home = i / 4;
                smallFat[i].gameObject.SetActive(show && split > 0.08f);
                smallFat[i].localPosition = homes[home] + Spread[i % 4] * (0.35f + split);
                smallFat[i].localScale = Vector3.one * (0.0055f * Mathf.Max(split, 0.15f));
            }
            for (int i = 0; i < bileHint.Length; i++)
            {
                if (bileHint[i] == null)
                    continue;
                bileHint[i].gameObject.SetActive(show);
                bileHint[i].localPosition = homes[i] + new Vector3(0.004f, 0.006f, 0.006f);
                bileHint[i].localScale = Vector3.one * 0.0065f;
            }
        }

        void PlaceAlong(Transform[] group, string path, float time, float duration, bool visible, float size, bool fadeOut, Vector3 extra)
        {
            List<Vector3> points;
            if (group == null || !paths.TryGetValue(path, out points) || points.Count < 2)
                return;
            for (int i = 0; i < group.Length; i++)
            {
                Transform item = group[i];
                if (item == null)
                    continue;
                float along = Mathf.Repeat((time + i * duration / group.Length) / duration, 1f);
                item.gameObject.SetActive(visible);
                item.localPosition = Sample(points, along) + extra + new Vector3(0f, 0.0007f * Mathf.Sin(time * 5.2f + i), 0f);
                float scale = size * (1f + 0.12f * Mathf.Sin(time * 6.4f + i));
                if (fadeOut && along > 0.88f)
                    scale *= 1f - Smooth((along - 0.88f) / 0.12f);
                item.localScale = Vector3.one * scale;
                item.localRotation = Quaternion.Euler(time * 40f + i * 18f, time * 28f, 0f);
            }
        }

        static Vector3 Sample(List<Vector3> points, float along)
        {
            float scaled = Mathf.Clamp01(along) * (points.Count - 1);
            int index = Mathf.Min(points.Count - 2, Mathf.FloorToInt(scaled));
            float fraction = scaled - index;
            return Vector3.Lerp(points[index], points[index + 1], fraction);
        }

        bool Read(string text)
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string[] part = lines[i].Trim().Split(' ');
                if (part.Length < 4 || part[0].StartsWith("#") || part[0] == "place")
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
