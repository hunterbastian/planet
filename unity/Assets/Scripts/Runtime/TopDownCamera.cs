using UnityEngine;

namespace Untitled
{
    public sealed class TopDownCamera : MonoBehaviour
    {
        static readonly Vector3 Angle = new Vector3(0, 0.84f, 0.54f).normalized;
        static readonly Vector3 OverviewFocus = IslandSpace.World(0f, 2.2f, -0.7f);
        const float CloseDistance = 15f;
        Camera islandCamera;
        Transform explorer;
        Vector3 focus = OverviewFocus;
        float zoom, current, pinch;

        internal bool IsZoomed { get { return zoom > 0.25f; } }
        internal Camera Camera { get { return islandCamera; } }

        internal void Initialize(Camera camera)
        {
            islandCamera = camera;
            islandCamera.fieldOfView = 34f;
            Place();
        }

        internal void Follow(Transform target) { explorer = target; }
        internal void ToggleZoom() { zoom = IsZoomed ? 0f : 0.89f; }

        void Update()
        {
            if (Input.touchCount == 2)
            {
                Touch a = Input.GetTouch(0), b = Input.GetTouch(1);
                float next = Vector2.Distance(a.position, b.position);
                if (a.phase != TouchPhase.Began && b.phase != TouchPhase.Began && next > 6f && pinch > 6f)
                    zoom = Mathf.Clamp01(zoom + Mathf.Log(next / pinch) * 1.12f);
                pinch = next;
            }
            else
            {
                pinch = 0f;
                if (Input.touchCount == 0) zoom = Mathf.Clamp01(zoom + Input.mouseScrollDelta.y * 0.17f);
            }
        }

        void LateUpdate()
        {
            if (explorer == null) return;
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            current = Mathf.Lerp(current, zoom, 1f - Mathf.Exp(-7.5f * dt));
            float follow = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.01f, 0.94f, current));
            Vector3 desired = Vector3.Lerp(OverviewFocus, explorer.position + Vector3.up * 0.45f, follow);
            focus = Vector3.Lerp(focus, desired, 1f - Mathf.Exp(-5.5f * dt));
            Place();
        }

        void Place()
        {
            float overview = Mathf.Max(78f, 77f / Mathf.Max(0.1f, islandCamera.aspect));
            islandCamera.farClipPlane = Mathf.Max(260f, overview + 200f);
            transform.position = focus + Angle * Mathf.Lerp(overview, CloseDistance, current);
            transform.LookAt(focus, Vector3.up);
        }
    }
}
