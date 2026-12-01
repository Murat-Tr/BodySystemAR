using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Twenty-second pulmonary and systemic circulation loop for the page 105 target.
    /// Blue particles are a schematic for oxygen-poor blood only. Blood is not blue.
    /// </summary>
    public class CirculationFlow : MonoBehaviour
    {
        const float CycleSeconds = 20f;
        const float PulmonarySeconds = 10f;
        const int PulmonaryCount = 72;
        const int SystemicCount = 96;

        static readonly Color OxygenPoor = new Color(0.29f, 0.47f, 0.74f, 0.92f);
        static readonly Color OxygenRich = new Color(0.78f, 0.18f, 0.2f, 0.92f);

        [SerializeField] Material oxygenRichMaterial;
        [SerializeField] Material oxygenPoorMaterial;

        Transform heart;
        ParticleSystem pulmonary;
        ParticleSystem systemic;
        ParticleSystem.Particle[] pulmonaryParticles;
        ParticleSystem.Particle[] systemicParticles;
        Vector3[] pulmonaryPath;
        Vector3[] systemicPath;
        Vector3 heartBaseScale;
        bool ready;

        void Awake()
        {
            heart = transform.Find("Heart");
            if (heart != null)
                heartBaseScale = heart.localScale;
            CreateFlow();
        }

        void OnEnable()
        {
            ready = false;
        }

        void Update()
        {
            if (!ready)
                BuildPaths();
            if (!ready)
                return;

            Beat(Time.time);
            Advance(pulmonary, pulmonaryParticles, pulmonaryPath, PulmonarySeconds, OxygenPoor, OxygenRich, 0.52f, Time.time);
            Advance(systemic, systemicParticles, systemicPath, CycleSeconds, OxygenRich, OxygenPoor, 0.48f, Time.time);
        }

        /// <summary>
        /// Editor-only pose of the loop. Does not add scene UI.
        /// </summary>
        public void Preview(float seconds)
        {
            if (heart == null)
                heart = transform.Find("Heart");
            if (heart != null)
                heartBaseScale = heart.localScale;
            if (pulmonary == null || systemic == null)
                CreateFlow();
            ready = false;
            BuildPaths();
            if (!ready)
                return;
            Beat(seconds);
            Advance(pulmonary, pulmonaryParticles, pulmonaryPath, PulmonarySeconds, OxygenPoor, OxygenRich, 0.52f, seconds);
            Advance(systemic, systemicParticles, systemicPath, CycleSeconds, OxygenRich, OxygenPoor, 0.48f, seconds);
        }

        void Beat(float seconds)
        {
            if (heart == null)
                return;

            float phase = Mathf.Repeat(seconds * 1.25f, 1f);
            float systole = Mathf.Sin(phase * Mathf.PI);
            float squeeze = Mathf.Lerp(1f, 0.94f, systole);
            float shorten = Mathf.Lerp(1f, 0.96f, systole);
            heart.localScale = new Vector3(
                heartBaseScale.x * squeeze,
                heartBaseScale.y * shorten,
                heartBaseScale.z * squeeze);
        }

        void BuildPaths()
        {
            Renderer ventricles = FindRenderer("Heart/HeartVentricles");
            Renderer atria = FindRenderer("Heart/HeartAtria");
            Renderer lungRight = FindRenderer("LungRight");
            Renderer lungLeft = FindRenderer("LungLeft");
            if (ventricles == null || atria == null || lungRight == null || lungLeft == null)
                return;

            Vector3 ventricle = LocalPoint(ventricles.bounds.center);
            Vector3 atrium = LocalPoint(atria.bounds.center);
            Vector3 rightLung = LocalPoint(lungRight.bounds.center);
            Vector3 leftLung = LocalPoint(lungLeft.bounds.center);
            Vector3 up = Vector3.up;
            Vector3 forward = Vector3.forward * 0.012f;

            pulmonaryPath = new[]
            {
                ventricle + Vector3.left * 0.012f,
                Vector3.Lerp(ventricle, rightLung, 0.45f) + up * 0.02f + forward,
                rightLung + forward,
                Vector3.Lerp(rightLung, leftLung, 0.5f) + up * 0.012f,
                leftLung + forward,
                Vector3.Lerp(leftLung, atrium, 0.55f) + up * 0.015f,
                atrium + Vector3.right * 0.008f,
                ventricle + Vector3.left * 0.012f
            };

            Vector3 origin = ventricle + up * 0.03f;
            systemicPath = new Vector3[25];
            systemicPath[0] = ventricle + Vector3.right * 0.01f;
            for (int i = 1; i < systemicPath.Length - 1; i++)
            {
                float u = i / (float)(systemicPath.Length - 2);
                float angle = u * Mathf.PI * 2f - Mathf.PI * 0.5f;
                systemicPath[i] = origin
                    + new Vector3(Mathf.Cos(angle) * 0.072f, Mathf.Sin(angle) * 0.058f, 0.01f);
            }
            systemicPath[systemicPath.Length - 1] = atrium + Vector3.left * 0.01f;

            pulmonaryParticles = new ParticleSystem.Particle[PulmonaryCount];
            systemicParticles = new ParticleSystem.Particle[SystemicCount];
            Seed(pulmonary, pulmonaryParticles, 0.0032f);
            Seed(systemic, systemicParticles, 0.0034f);
            ready = true;
        }

        Renderer FindRenderer(string path)
        {
            Transform child = transform.Find(path);
            return child != null ? child.GetComponentInChildren<Renderer>() : null;
        }

        Vector3 LocalPoint(Vector3 worldPoint)
        {
            return transform.InverseTransformPoint(worldPoint);
        }

        void CreateFlow()
        {
            pulmonary = CreateSystem("PulmonaryFlow", oxygenPoorMaterial);
            systemic = CreateSystem("SystemicFlow", oxygenRichMaterial);
        }

        ParticleSystem CreateSystem(string name, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(transform, false);
            ParticleSystem system = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 128;
            main.startLifetime = CycleSeconds;
            main.startSpeed = 0f;
            main.startSize = 0.0044f;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.enabled = false;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.enabled = false;
            ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.material = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return system;
        }

        void Seed(ParticleSystem system, ParticleSystem.Particle[] particles, float size)
        {
            system.Emit(particles.Length);
            int count = system.GetParticles(particles);
            for (int i = 0; i < count; i++)
            {
                particles[i].startSize = size;
                particles[i].remainingLifetime = CycleSeconds;
            }
            system.SetParticles(particles, count);
        }

        void Advance(
            ParticleSystem system,
            ParticleSystem.Particle[] particles,
            Vector3[] path,
            float duration,
            Color firstColor,
            Color secondColor,
            float colorSwitch,
            float now)
        {
            int count = system.GetParticles(particles);
            for (int i = 0; i < count; i++)
            {
                float u = Mathf.Repeat(now / duration + (i / (float)count), 1f);
                particles[i].position = Sample(path, u);
                particles[i].startColor = u < colorSwitch ? firstColor : secondColor;
                particles[i].remainingLifetime = duration;
            }
            system.SetParticles(particles, count);
        }

        static Vector3 Sample(Vector3[] path, float u)
        {
            if (path == null || path.Length == 0)
                return Vector3.zero;
            float scaled = Mathf.Clamp01(u) * (path.Length - 1);
            int index = Mathf.Min(Mathf.FloorToInt(scaled), path.Length - 2);
            float t = scaled - index;
            return Vector3.Lerp(path[index], path[index + 1], t);
        }
    }
}
