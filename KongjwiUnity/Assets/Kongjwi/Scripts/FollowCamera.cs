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
        [Range(0, .1f)] public float landingKick = .025f;
        float pulse, pulseAge;
        Vector3 followPosition;
        public void LandingPulse(float strength) { pulse = Mathf.Clamp01(strength); pulseAge = 0; }
        void LateUpdate()
        {
            if (!session || !session.Character) return;
            float x = Mathf.Max(minimumX, session.Character.transform.position.x + lead);
            followPosition = Vector3.Lerp(followPosition, new Vector3(x, viewY, -10), 1 - Mathf.Exp(-smoothing * Time.unscaledDeltaTime));
            pulseAge += Time.deltaTime;
            float offset = pulse * landingKick * Mathf.Sin(pulseAge * 32) * Mathf.Exp(-pulseAge * 18);
            transform.position = followPosition + Vector3.down * offset;
        }
        public void ResetView() { pulse = 0; pulseAge = 0; followPosition = new Vector3(minimumX, viewY, -10); transform.position = followPosition; }
    }
}
