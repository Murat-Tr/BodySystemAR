using UnityEngine;

namespace BodySystemsAR
{
    /// <summary>
    /// Notices a screen-size change after the phone rotates and asks the AR camera
    /// to match the new aspect. Tracking is left running.
    /// </summary>
    public sealed class ArOrientationWatch : MonoBehaviour
    {
        int width;
        int height;

        void Awake()
        {
            width = Screen.width;
            height = Screen.height;
        }

        void Update()
        {
            if (Screen.width == width && Screen.height == height)
                return;
            width = Screen.width;
            height = Screen.height;
            ArCameraSetup.OnScreenSizeChanged();
        }
    }
}
