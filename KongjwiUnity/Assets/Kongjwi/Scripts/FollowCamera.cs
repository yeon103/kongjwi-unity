using UnityEngine;

namespace Kongjwi
{
    public sealed class FollowCamera : MonoBehaviour
    {
        public GameSession session;
        public float lead = 3;
        public float smoothing = 4;
        public float minimumX = 7.5f;
        public float viewY = 2.7f;
        void LateUpdate()
        {
            if (!session || !session.Character) return;
            float x = Mathf.Max(minimumX, session.Character.transform.position.x + lead);
            transform.position = Vector3.Lerp(transform.position, new Vector3(x, viewY, -10), 1 - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
        }
        public void ResetView() { transform.position = new Vector3(minimumX, viewY, -10); }
    }
}
