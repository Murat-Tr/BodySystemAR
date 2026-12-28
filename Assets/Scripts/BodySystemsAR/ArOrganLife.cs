using System.Collections.Generic;
using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Adds a living pulse and a small sway on top of the page animation.
    /// Generated particles and hard parts such as teeth stay still.
    /// If the page animation does not rewrite an organ, the added motion is removed again.
    /// </summary>
    [DefaultExecutionOrder(9999)]
    public sealed class ArOrganLife : MonoBehaviour
    {
        readonly List<Transform> organs = new List<Transform>(32);
        readonly List<Vector3> drivenScale = new List<Vector3>(32);
        readonly List<Vector3> appliedScale = new List<Vector3>(32);
        readonly List<Vector3> drivenPosition = new List<Vector3>(32);
        readonly List<Vector3> appliedPosition = new List<Vector3>(32);
        readonly List<float> phase = new List<float>(32);
        readonly List<float> pulse = new List<float>(32);
        readonly List<float> sway = new List<float>(32);
        bool collected;

        void OnEnable()
        {
            collected = false;
        }

        void LateUpdate()
        {
            if (!collected)
                Collect();

            float time = Time.time;
            for (int i = 0; i < organs.Count; i++)
            {
                Transform organ = organs[i];
                if (organ == null)
                    continue;

                Vector3 nowScale = organ.localScale;
                if ((nowScale - appliedScale[i]).sqrMagnitude > 0.0000001f)
                    drivenScale[i] = nowScale;

                Vector3 nowPosition = organ.localPosition;
                if ((nowPosition - appliedPosition[i]).sqrMagnitude > 0.0000001f)
                    drivenPosition[i] = nowPosition;

                float wave = Mathf.Sin(time * 2.15f + phase[i]);
                Vector3 nextScale = drivenScale[i] * (1f + pulse[i] * wave);
                Vector3 nextPosition = drivenPosition[i] + Vector3.up * (sway[i] * Mathf.Sin(time * 1.55f + phase[i]));
                organ.localScale = nextScale;
                organ.localPosition = nextPosition;
                appliedScale[i] = nextScale;
                appliedPosition[i] = nextPosition;
            }
        }

        void OnDisable()
        {
            for (int i = 0; i < organs.Count; i++)
            {
                if (organs[i] == null)
                    continue;
                organs[i].localScale = drivenScale[i];
                organs[i].localPosition = drivenPosition[i];
            }
        }

        void Collect()
        {
            organs.Clear();
            drivenScale.Clear();
            appliedScale.Clear();
            drivenPosition.Clear();
            appliedPosition.Clear();
            phase.Clear();
            pulse.Clear();
            sway.Clear();

            MeshRenderer[] renderers = GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Transform organ = renderers[i].transform;
                if (organ == transform)
                    continue;
                if ((organ.gameObject.hideFlags & HideFlags.DontSave) != 0)
                    continue;
                if (IsHardPart(organ.name))
                    continue;

                Vector3 scale = organ.localScale;
                float size = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z));
                if (size < 0.02f)
                    continue;

                bool soft = IsSoftOrgan(organ.name);
                organs.Add(organ);
                drivenScale.Add(scale);
                appliedScale.Add(scale);
                drivenPosition.Add(organ.localPosition);
                appliedPosition.Add(organ.localPosition);
                phase.Add(i * 0.73f);
                pulse.Add(soft ? 0.046f : 0.018f);
                sway.Add(soft ? 0.0016f : 0f);
            }

            collected = true;
        }

        static bool IsSoftOrgan(string name)
        {
            return Contains(name, "Stomach")
                || Contains(name, "Liver")
                || Contains(name, "Lung")
                || Contains(name, "Kidney")
                || Contains(name, "Bladder")
                || Contains(name, "Gallbladder")
                || Contains(name, "Pancreas")
                || Contains(name, "Atrium")
                || Contains(name, "Ventricle")
                || Contains(name, "Colon")
                || Contains(name, "Ileum")
                || Contains(name, "Jejunum")
                || Contains(name, "Duodenum")
                || Contains(name, "Caecum")
                || Contains(name, "Rectum")
                || Contains(name, "Diaphragm")
                || Contains(name, "Alveol");
        }

        static bool IsHardPart(string name)
        {
            return Contains(name, "Teeth")
                || Contains(name, "Jaw")
                || Contains(name, "Hyoid")
                || Contains(name, "Bone")
                || Contains(name, "Glass")
                || Contains(name, "Tube")
                || Contains(name, "Vessel")
                || Contains(name, "Artery")
                || Contains(name, "Vein")
                || Contains(name, "Duct")
                || Contains(name, "Pore")
                || Contains(name, "Hair");
        }

        static bool Contains(string name, string token)
        {
            return name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0;
        }
    }
}
