using UnityEngine;
using Vuforia;

namespace BodySystemsAR
{
    /// <summary>
    /// Shows the target's ARContent child while the image is tracked and hides it when tracking is lost.
    /// </summary>
    [RequireComponent(typeof(ObserverBehaviour))]
    public class ArTargetContent : MonoBehaviour
    {
        [SerializeField] Transform content;
        ObserverBehaviour observer;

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
                content.gameObject.SetActive(false);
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
        }

        void OnTargetStatusChanged(ObserverBehaviour behaviour, TargetStatus status)
        {
            bool visible = status.Status == Status.TRACKED || status.Status == Status.EXTENDED_TRACKED;
            Debug.Log("BodySystemsAR track " + behaviour.TargetName + " " + status.Status + " " + status.StatusInfo + " content=" + visible);
            if (content != null && content.gameObject.activeSelf != visible)
                content.gameObject.SetActive(visible);
        }
    }
}
