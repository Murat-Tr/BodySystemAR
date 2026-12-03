using UnityEngine;
using Vuforia;

namespace BodySystemsAR
{
    /// <summary>
    /// Shows ARContent only while the image is directly TRACKED.
    /// EXTENDED_TRACKED, LIMITED and NO_POSE hide it after a short loss grace.
    /// A new tracked page closes the previous page. Showing the content again
    /// restarts that page's animation because the content object is re-enabled.
    /// </summary>
    [RequireComponent(typeof(ObserverBehaviour))]
    public class ArTargetContent : MonoBehaviour
    {
        public const float LossGraceSeconds = 0.2f;

        static ArTargetContent shownOwner;

        [SerializeField] Transform content;
        ObserverBehaviour observer;
        float lostAt = -1f;
        bool shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            shownOwner = null;
        }

        void Awake()
        {
            observer = GetComponent<ObserverBehaviour>();
            if (content == null)
            {
                Transform child = transform.Find("ARContent");
                if (child != null)
                    content = child;
            }

            if (content != null)
            {
                if (content.GetComponent<ArContentFit>() == null)
                    content.gameObject.AddComponent<ArContentFit>();
                content.gameObject.SetActive(false);
            }
            shown = false;
        }

        void OnEnable()
        {
            if (observer != null)
                observer.OnTargetStatusChanged += OnTargetStatusChanged;
        }

        void OnDisable()
        {
            if (observer != null)
                observer.OnTargetStatusChanged -= OnTargetStatusChanged;
            Hide();
        }

        void LateUpdate()
        {
            if (observer != null)
                ApplyTracking(observer.TargetStatus.Status);
            Evaluate(Time.realtimeSinceStartup);
        }

        void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            ArSessionProbe.NoteStatus(behaviour.TargetName, status.Status, status.StatusInfo);
            ApplyTracking(status.Status);
            Evaluate(Time.realtimeSinceStartup);
        }

        /// <summary>
        /// Applies one tracking state. Editor checks call this without a camera.
        /// </summary>
        public void ApplyTracking(Status status)
        {
            if (status == Status.TRACKED)
            {
                lostAt = -1f;
                Show();
                return;
            }

            if (!shown)
                return;
            if (lostAt < 0f)
                lostAt = Time.realtimeSinceStartup;
        }

        /// <summary>
        /// Hides the content once the loss grace has elapsed.
        /// </summary>
        public void Evaluate(float now)
        {
            if (!shown || lostAt < 0f)
                return;
            if (now - lostAt < LossGraceSeconds)
                return;
            Hide();
        }

        void Show()
        {
            if (shownOwner != null && shownOwner != this)
                shownOwner.Hide();
            shownOwner = this;
            lostAt = -1f;
            if (shown)
                return;
            shown = true;
            if (content != null)
                content.gameObject.SetActive(true);
            ArSessionProbe.NoteContent(name, true);
        }

        void Hide()
        {
            if (shownOwner == this)
                shownOwner = null;
            lostAt = -1f;
            if (!shown && (content == null || !content.gameObject.activeSelf))
                return;
            shown = false;
            if (content != null && content.gameObject.activeSelf)
                content.gameObject.SetActive(false);
            ArSessionProbe.NoteContent(name, false);
        }
    }
}
