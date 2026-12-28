using System.Collections.Generic;
using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Page 107 blood components. The cells are enlarged schematic teaching models.
    /// Each part of the loop shows one job: oxygen, defense, clotting, or transport.
    /// </summary>
    public class BloodComponentsFlow : MonoBehaviour
    {
        const float LoopSeconds = 30f;

        Transform tube;
        Transform oxygen;
        Transform defense;
        Transform repair;
        Transform transport;
        Transform whiteCell;
        Transform microbe;
        Transform plug;
        Transform[] redCells;
        Transform[] oxygenDots;
        Transform[] platelets;
        Transform[] nutrients;
        Transform[] wastes;
        bool ready;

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
            if (ready && tube != null && oxygen != null)
                return;
            Build();
        }

        void Build()
        {
            ready = false;
            tube = transform.Find("Tube");
            oxygen = transform.Find("Oxygen");
            defense = transform.Find("Defense");
            repair = transform.Find("Repair");
            transport = transform.Find("Transport");
            if (tube == null || oxygen == null || defense == null || repair == null || transport == null)
                return;

            whiteCell = defense.Find("WhiteCell");
            microbe = defense.Find("Microbe");
            plug = repair.Find("Plug");
            redCells = Spawn("CellTemplate", oxygen, 7);
            oxygenDots = Spawn("DotTemplate", oxygen, 4);
            platelets = Spawn("PlateletTemplate", repair, 10);
            nutrients = Spawn("NutrientTemplate", transport, 6);
            wastes = Spawn("WasteTemplate", transport, 5);
            ready = redCells.Length > 0 && whiteCell != null && microbe != null && plug != null;
        }

        static Transform[] Spawn(string templateName, Transform parent, int count)
        {
            Transform template = parent.Find(templateName);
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
            float oxygenZoom = Window(time, 5f, 6.1f, 10.2f, 11.2f);
            float defenseZoom = Window(time, 11.2f, 12.3f, 16.2f, 17.2f);
            float repairZoom = Window(time, 17.2f, 18.3f, 22.2f, 23.2f);
            float transportZoom = Window(time, 23.2f, 24.2f, 26.6f, 27.4f);
            float overview = 1f - Mathf.Max(oxygenZoom, Mathf.Max(defenseZoom, Mathf.Max(repairZoom, transportZoom)));

            Pose(tube, Vector3.zero, overview);
            Pose(oxygen, new Vector3(0f, 0.046f, 0.012f), oxygenZoom);
            Pose(defense, new Vector3(0f, 0.05f, 0.016f), defenseZoom);
            Pose(repair, new Vector3(0f, 0.046f, 0.012f), repairZoom);
            Pose(transport, new Vector3(0f, 0.046f, 0.012f), transportZoom);

            bool showOxygen = oxygenZoom > 0.35f;
            for (int i = 0; i < redCells.Length; i++)
            {
                Transform cell = redCells[i];
                if (cell == null)
                    continue;
                float along = Mathf.Repeat(time / LoopSeconds * 2f + i / (float)redCells.Length, 1f);
                cell.gameObject.SetActive(showOxygen);
                float bob = 0.0016f * Mathf.Sin(time * 2.4f + i);
                cell.localPosition = new Vector3(Mathf.Lerp(-0.046f, 0.046f, Smooth(along)), (i % 2 == 0 ? 0.002f : -0.004f) + bob, 0.008f);
                cell.localRotation = Quaternion.Euler(90f, 18f * Mathf.Sin(time * 1.4f + i), 14f * i + 16f * Mathf.Sin(time * 1.1f + i));
                cell.localScale = Vector3.one * (0.021f * (1f + 0.04f * Mathf.Sin(time * 3f + i)));
            }
            for (int i = 0; i < oxygenDots.Length; i++)
            {
                Transform dot = oxygenDots[i];
                if (dot == null)
                    continue;
                float life = Mathf.Repeat(time * 0.4f + i * 0.22f, 1f);
                int host = i % redCells.Length;
                Vector3 origin = redCells[host] != null ? redCells[host].localPosition : Vector3.zero;
                dot.gameObject.SetActive(showOxygen && life < 0.85f);
                dot.localPosition = origin + new Vector3(0f, Mathf.Lerp(0.004f, 0.028f, life), 0.004f);
                dot.localScale = Vector3.one * (0.008f * (1f - life * 0.35f));
            }

            float defenseTime = Mathf.Clamp01((time - 11.4f) / 5.2f);
            if (whiteCell != null)
            {
                whiteCell.localPosition = Vector3.zero;
                whiteCell.localRotation = Quaternion.Euler(8f, 18f, 0f);
                whiteCell.localScale = Vector3.one * (0.056f * (1f + 0.04f * Mathf.Sin(defenseTime * 10f)));
            }
            if (microbe != null)
            {
                float approach = Smooth(Mathf.Clamp01(defenseTime / 0.4f));
                float swallow = Smooth(Mathf.Clamp01((defenseTime - 0.38f) / 0.36f));
                Vector3 outside = new Vector3(0.058f, 0.004f, 0.012f);
                Vector3 contact = new Vector3(0.02f, 0.002f, 0.006f);
                Vector3 inside = new Vector3(0.006f, 0.0f, 0.0f);
                microbe.localPosition = Vector3.Lerp(Vector3.Lerp(outside, contact, approach), inside, swallow);
                float size = Mathf.Lerp(1f, 0.22f, swallow);
                if (defenseTime > 0.8f)
                    size *= 1f - Smooth((defenseTime - 0.8f) / 0.2f);
                microbe.localScale = Vector3.one * 0.028f * size;
                microbe.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(18f, -10f, approach));
            }

            float repairTime = Mathf.Clamp01((time - 17.4f) / 5.0f);
            bool showRepair = repairZoom > 0.35f;
            for (int i = 0; i < platelets.Length; i++)
            {
                Transform platelet = platelets[i];
                if (platelet == null)
                    continue;
                float arrive = Smooth(Mathf.Clamp01((repairTime - i * 0.035f) / 0.62f));
                Vector3 start = new Vector3(-0.04f + (i % 5) * 0.014f, -0.008f + (i / 5) * 0.008f, 0.01f);
                Vector3 end = new Vector3((i - 4.5f) * 0.0032f, 0.02f + (i % 3) * 0.0035f, 0.002f + (i % 2) * 0.003f);
                platelet.gameObject.SetActive(showRepair);
                platelet.localPosition = Vector3.Lerp(start, end, arrive);
                platelet.localRotation = Quaternion.Euler(16f * (i % 3), 28f * i, 12f * (i % 4));
                platelet.localScale = Vector3.one * 0.012f;
            }
            if (plug != null)
            {
                float seal = Smooth(Mathf.Clamp01((repairTime - 0.22f) / 0.4f));
                plug.localPosition = new Vector3(0f, 0.022f, 0f);
                plug.localScale = new Vector3(0.05f, 0.026f, 0.034f) * seal;
            }

            bool showTransport = transportZoom > 0.35f;
            PlaceDrift(nutrients, time, 0.045f, 1f, showTransport, 0.009f);
            PlaceDrift(wastes, time, 0.04f, -1f, showTransport, 0.008f);
        }

        static void PlaceDrift(Transform[] group, float time, float speed, float direction, bool visible, float size)
        {
            for (int i = 0; i < group.Length; i++)
            {
                Transform item = group[i];
                if (item == null)
                    continue;
                float span = 0.09f;
                float travel = direction < 0f ? -time * speed : time * speed;
                float x = Mathf.Repeat(travel + i * (span / group.Length), span) - span * 0.5f;
                item.gameObject.SetActive(visible);
                item.localPosition = new Vector3(x, -0.004f + (i % 3) * 0.0045f + 0.0014f * Mathf.Sin(time * 3.6f + i), 0.01f);
                item.localScale = Vector3.one * (size * (1f + 0.08f * Mathf.Sin(time * 4.2f + i)));
                item.localRotation = Quaternion.Euler(time * 30f + i * 12f, 20f * i, 0f);
            }
        }

        static void Pose(Transform section, Vector3 focus, float zoom)
        {
            if (section == null)
                return;
            section.localPosition = focus;
            section.localScale = Vector3.one * Mathf.Max(zoom, 0.0001f);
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
