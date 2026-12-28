using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Page 133 auxiliary organs. Sweat and exhaled carbon dioxide are metabolic wastes.
    /// The lumps in the large intestine are undigested food, not metabolic waste.
    /// </summary>
    public class AuxiliaryFlow : MonoBehaviour
    {
        const float LoopSeconds = 30f;

        [SerializeField] TextAsset layoutAsset;

        Transform skin;
        Transform lungs;
        Transform colon;
        Transform[] drops;
        Transform[] salt;
        Transform[] exhale;
        Transform[] vapor;
        Transform[] food;
        readonly Dictionary<string, List<Vector3>> paths = new Dictionary<string, List<Vector3>>();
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
            if (ready && paths.ContainsKey("sweat") && skin != null && lungs != null && colon != null && drops != null && drops.Length > 0 && drops[0] != null)
                return;
            Build();
        }

        void Build()
        {
            ready = false;
            paths.Clear();
            skin = transform.Find("Skin");
            lungs = transform.Find("Lungs");
            colon = transform.Find("Colon");
            if (skin == null || lungs == null || colon == null || layoutAsset == null || !Read(layoutAsset.text))
                return;
            if (!paths.ContainsKey("sweat") || !paths.ContainsKey("colon") || !paths.ContainsKey("exhale"))
                return;

            drops = Spawn(skin, "DropTemplate", 6);
            salt = Spawn(skin, "SaltTemplate", 4);
            exhale = Spawn(lungs, "GasTemplate", 5);
            vapor = Spawn(lungs, "VaporTemplate", 4);
            food = Spawn(colon, "FoodTemplate", 5);
            ready = drops.Length > 0 && drops[0] != null && food.Length > 0 && food[0] != null;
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
            float skinZoom = Window(time, 4f, 5.2f, 11.0f, 12.0f);
            float lungZoom = Window(time, 12f, 13.2f, 19.0f, 20.0f);
            float colonZoom = Window(time, 20f, 21.2f, 26.2f, 27.2f);
            float hero = Mathf.Max(skinZoom, Mathf.Max(lungZoom, colonZoom));

            Pose(skin, new Vector3(-0.055f, 0f, 0f), 0.82f, new Vector3(0f, 0f, 0.012f), 1.45f, skinZoom, hero);
            Pose(lungs, new Vector3(0f, 0f, 0f), 0.46f, new Vector3(0f, 0f, 0.01f), 0.92f, lungZoom, hero);
            Pose(colon, new Vector3(0.058f, 0f, 0f), 0.95f, new Vector3(0f, 0f, 0.012f), 1.65f, colonZoom, hero);

            if (lungZoom > 0.2f)
            {
                float breath = 1f - 0.04f * Mathf.Max(0f, Mathf.Sin(time * 2.4f));
                lungs.localScale *= breath;
            }

            bool showSkin = skinZoom > 0.35f;
            PlaceAlong(drops, "sweat", time, 3.6f, showSkin, 0.0105f, true, 0.004f);
            PlaceAlong(salt, "salt", time + 0.35f, 3.8f, showSkin, 0.0052f, true, 0.005f);
            bool showLung = lungZoom > 0.35f;
            PlaceAlong(exhale, "exhale", time, 2.8f, showLung, 0.014f, true, 0.022f);
            PlaceAlong(vapor, "vapor", time + 0.4f, 3.0f, showLung, 0.012f, true, 0.020f);
            bool showColon = colonZoom > 0.35f;
            if (colonZoom > 0.2f)
                colon.localScale *= 1f + 0.035f * Mathf.Sin(time * 5.5f);
            PlaceAlong(food, "colon", time, 6.5f, showColon, 0.0052f, true, 0.004f);
        }

        void PlaceAlong(Transform[] group, string path, float time, float duration, bool visible, float size, bool fadeOut, float forward)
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
                item.localPosition = Sample(path, along) + ArFacePhone.TowardPhone(item.parent) * forward
                    + Vector3.up * (0.0012f * Mathf.Sin(time * 4.6f + i));
                float scale = size * (1f + 0.1f * Mathf.Sin(time * 5.5f + i));
                if (fadeOut && along > 0.92f)
                    scale *= 1f - Smooth((along - 0.92f) / 0.08f);
                item.localScale = Vector3.one * scale;
                item.localRotation = Quaternion.Euler(0f, time * 35f + i * 16f, 10f * Mathf.Sin(time * 2.8f + i));
            }
        }

        Vector3 Sample(string path, float along)
        {
            List<Vector3> points = paths[path];
            float scaled = Mathf.Clamp01(along) * (points.Count - 1);
            int index = Mathf.Min(points.Count - 2, Mathf.FloorToInt(scaled));
            float fraction = scaled - index;
            return Vector3.Lerp(points[index], points[index + 1], fraction);
        }

        static void Pose(Transform organ, Vector3 rest, float restScale, Vector3 focus, float focusScale, float zoom, float hero)
        {
            if (organ == null)
                return;
            float tuck = Mathf.Clamp01(hero - zoom);
            Vector3 position = Vector3.Lerp(rest, focus, zoom);
            position = Vector3.Lerp(position, rest + new Vector3(0f, 0f, -0.04f), tuck);
            float scale = Mathf.Lerp(restScale, focusScale, zoom);
            scale = Mathf.Lerp(scale, 0.001f, tuck);
            organ.localPosition = position;
            organ.localScale = Vector3.one * scale;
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
