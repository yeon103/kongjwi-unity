using UnityEngine;

namespace Kongjwi
{
    public sealed class CoopInput : MonoBehaviour
    {
        public KeyCode playerOneLeft = KeyCode.A;
        public KeyCode playerOneRight = KeyCode.D;
        public KeyCode playerTwoLeft = KeyCode.LeftArrow;
        public KeyCode playerTwoRight = KeyCode.RightArrow;
        public KeyCode pause = KeyCode.Escape;
        public KeyCode restart = KeyCode.R;
        public GameSession session;
        float upper;
        public float Upper
        {
            get
            {
#if UNITY_EDITOR
                if (automation) return Mathf.Clamp(automationUpper, -1, 1);
#endif
                return upper;
            }
        }
        public System.Action<int> StepPressed;
#if UNITY_EDITOR
        [System.NonSerialized] public bool automation;
        [System.NonSerialized] public float automationUpper;
#endif

        void Update()
        {
            if (!session) return;
            if (Input.GetKeyDown(pause)) session.TogglePause();
            if (Input.GetKeyDown(restart)) session.Retry();
            if (Input.GetKeyDown(KeyCode.Space) && session.State == SessionState.Ready) session.Begin();
            if (session.State != SessionState.Playing) { upper = 0; return; }
#if UNITY_EDITOR
            if (automation) return;
#endif
            bool swap = session.Swapped;
            var left = swap ? playerTwoLeft : playerOneLeft;
            var right = swap ? playerTwoRight : playerOneRight;
            // Screen-right lean is negative Z in Unity 2D.
            upper = (Input.GetKey(right) ? 1 : 0) - (Input.GetKey(left) ? 1 : 0);
            if (Input.GetKeyDown(swap ? playerOneLeft : playerTwoLeft)) StepPressed?.Invoke(0);
            if (Input.GetKeyDown(swap ? playerOneRight : playerTwoRight)) StepPressed?.Invoke(1);
        }
        void OnApplicationFocus(bool focused) { if (!focused && session) session.Pause(); }
    }
}
