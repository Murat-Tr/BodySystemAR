using System.Collections.Generic;
using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Keeps an animation's place when the same page comes back within a short time.
    /// A new page, or a page that stayed closed, starts from the beginning.
    /// </summary>
    public static class ArLoopClock
    {
        static bool resume;
        static readonly Dictionary<int, float> elapsed = new Dictionary<int, float>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            resume = false;
            elapsed.Clear();
        }

        public static void AllowResume(bool value)
        {
            resume = value;
        }

        public static float Open(MonoBehaviour flow)
        {
            if (flow == null)
                return Time.time;
            float saved;
            if (resume && elapsed.TryGetValue(flow.GetInstanceID(), out saved))
                return Time.time - saved;
            return Time.time;
        }

        public static void Close(MonoBehaviour flow, float shownAt)
        {
            if (flow == null)
                return;
            elapsed[flow.GetInstanceID()] = Mathf.Max(0f, Time.time - shownAt);
        }
    }
}
