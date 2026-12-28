using UnityEngine;
using Vuforia;

namespace BodySystemsAR
{
    /// <summary>
    /// Shows ARContent while the page is in the camera view.
    /// TRACKED always shows. EXTENDED_TRACKED and LIMITED keep showing when the
    /// page is still in view, including a side or oblique angle. The content
    /// hides when the page leaves the camera, even if a pose is still estimated.
    /// A new tracked page closes the previous page. Showing the content again
    /// restarts that page's animation because the content object is re-enabled.
    /// </summary>
    [RequireComponent(typeof(ObserverBehaviour))]
    [DefaultExecutionOrder(10001)]
    public class ArTargetContent : MonoBehaviour
    {
        public const float LossGraceSeconds = 0.35f;
        const float ViewPadding = 0.2f;

        static ArTargetContent shownOwner;

        [SerializeField] Transform content;
        ObserverBehaviour observer;
        ImageTargetBehaviour imageTarget;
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
            imageTarget = GetComponent<ImageTargetBehaviour>();
            if (content == null)
            {
                Transform child = transform.Find("ARContent");
                if (child != null)
                    content = child;
            }

            if (content != null)
            {
                ArFacePhone.Apply(content);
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
            if (shown && content != null && content.gameObject.activeSelf)
                ArFacePhone.FaceCamera(content, ViewCamera());
        }

        void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            ArSessionProbe.NoteStatus(behaviour.TargetName, status.Status, status.StatusInfo);
            ApplyTracking(status.Status);
            Evaluate(Time.realtimeSinceStartup);
        }

        /// <summary>
        /// Applies one tracking state. Editor checks call the overload with a
        /// known in-view flag so they do not need a phone camera.
        /// </summary>
        public void ApplyTracking(Status status)
        {
            ApplyTracking(status, PageStillInView());
        }

        /// <summary>
        /// Applies one tracking state and whether the page is still inside the camera view.
        /// </summary>
        public void ApplyTracking(Status status, bool pageInView)
        {
            if (ShouldShow(status, pageInView))
            {
                lostAt = -1f;
                Show();
                return;
            }

            if (!shown)
                return;

            if (status != Status.NO_POSE && !pageInView)
            {
                Hide();
                return;
            }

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

        static bool ShouldShow(Status status, bool pageInView)
        {
            if (status == Status.TRACKED)
                return true;
            if (status == Status.EXTENDED_TRACKED || status == Status.LIMITED)
                return pageInView;
            return false;
        }

        bool PageStillInView()
        {
            Camera camera = ViewCamera();
            if (camera == null || imageTarget == null)
                return false;

            Vector2 size = imageTarget.GetSize();
            float halfWidth = size.x * 0.5f;
            float halfHeight = size.y * 0.5f;
            int visible = 0;
            visible += CornerInView(camera, new Vector3(-halfWidth, 0f, -halfHeight)) ? 1 : 0;
            visible += CornerInView(camera, new Vector3(halfWidth, 0f, -halfHeight)) ? 1 : 0;
            visible += CornerInView(camera, new Vector3(-halfWidth, 0f, halfHeight)) ? 1 : 0;
            visible += CornerInView(camera, new Vector3(halfWidth, 0f, halfHeight)) ? 1 : 0;
            return visible > 0;
        }

        bool CornerInView(Camera camera, Vector3 localCorner)
        {
            Vector3 view = camera.WorldToViewportPoint(transform.TransformPoint(localCorner));
            if (view.z <= 0.02f)
                return false;
            return view.x >= -ViewPadding && view.x <= 1f + ViewPadding
                && view.y >= -ViewPadding && view.y <= 1f + ViewPadding;
        }

        static Camera ViewCamera()
        {
            VuforiaBehaviour behaviour = VuforiaBehaviour.Instance;
            if (behaviour != null)
            {
                Camera ar = behaviour.GetComponent<Camera>();
                if (ar != null)
                    return ar;
            }

            return Camera.main;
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
