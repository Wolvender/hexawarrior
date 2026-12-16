using UnityEngine;
using UnityEngine.InputSystem;

namespace HexaWarrior.Player
{
    /// <summary>Orthographic follow camera at a fixed Project Zomboid style angle. Scroll to zoom.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class IsometricCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float pitch = 30f;
        [SerializeField] private float yaw = 45f;
        [SerializeField, Min(1f)] private float distance = 60f;

        [Header("Zoom (half of the screen height in metres)")]
        [SerializeField, Min(1f)] private float minSize = 5f;
        [SerializeField, Min(1f)] private float maxSize = 16f;
        [SerializeField, Min(0f)] private float zoomStep = 1f;

        private Camera cam;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
        }

        private void LateUpdate()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (scroll != 0f)
                {
                    cam.orthographicSize = Mathf.Clamp(cam.orthographicSize - Mathf.Sign(scroll) * zoomStep, minSize, maxSize);
                }
            }

            Follow(Time.deltaTime);
        }

        private float height;
        private bool hasHeight;

        /// <summary>Follows at once on the ground plane; height is smoothed so steps do not jolt the view.</summary>
        public void Follow(float deltaTime = 0f)
        {
            if (target == null) return;
            Vector3 focus = target.position;
            height = hasHeight && deltaTime > 0f ? Mathf.Lerp(height, focus.y, 1f - Mathf.Exp(-8f * deltaTime)) : focus.y;
            hasHeight = Application.isPlaying;
            focus.y = height;

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(focus - rotation * Vector3.forward * distance, rotation);
        }
    }
}
