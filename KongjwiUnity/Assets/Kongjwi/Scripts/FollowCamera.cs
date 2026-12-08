using UnityEngine;

namespace Kongjwi
{
    public sealed class FollowCamera : MonoBehaviour
    {
        public GameSession session;
        public float lead = 3;
        public float smoothing = 4;
        public float minimumX = 5.2f;
        public float viewY = 2.7f;
        // Set every frame by GameFeel; added on top of the smoothed follow position so it never drifts the view.
        [System.NonSerialized] public Vector2 shakeOffset;
        Vector3 smoothed;
        bool hasSmoothed;
        void LateUpdate()
        {
            if (!session || !session.Character) return;
            if (!hasSmoothed) { smoothed = transform.position; hasSmoothed = true; }
            float x = Mathf.Max(minimumX, session.Character.transform.position.x + lead);
            smoothed = Vector3.Lerp(smoothed, new Vector3(x, viewY, -10), 1 - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
            transform.position = smoothed + (Vector3)shakeOffset;
        }
        public void ResetView() { smoothed = transform.position = new Vector3(minimumX, viewY, -10); hasSmoothed = true; }
    }
}
