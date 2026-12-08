using UnityEngine;

namespace Kongjwi
{
    public sealed class CoopInput : MonoBehaviour
    {
        public KeyCode playerOneLeft = KeyCode.A;
        public KeyCode playerOneRight = KeyCode.D;
        public KeyCode playerTwoLeft = KeyCode.LeftArrow;
        public KeyCode playerTwoRight = KeyCode.RightArrow;
        public KeyCode playerTwoFirst = KeyCode.UpArrow;
        public KeyCode playerTwoSecond = KeyCode.DownArrow;
        public KeyCode pause = KeyCode.Escape;
        public KeyCode restart = KeyCode.R;
        [Tooltip("준비 화면에서 출발하는 키들.")]
        public KeyCode[] startKeys = { KeyCode.Space, KeyCode.Return, KeyCode.KeypadEnter };
        [Tooltip("걸음 키를 눌렀을 때 HUD에 눌림 표시가 남는 시간(초).")]
        [Min(0)] public float stepHighlightSeconds = .12f;
        public GameSession session;
        float upper, pendingUpperTap;
        public int LastStepInput { get; private set; } = -1;
        public float StepInputUntil { get; private set; }
        public float ConsumeUpper()
        {
            float value = pendingUpperTap != 0 ? pendingUpperTap : Upper;
            pendingUpperTap = 0;
            return value;
        }
        public void ClearTransient()
        {
            upper = pendingUpperTap = 0;
            stepDown[0] = stepDown[1] = false;
            LastStepInput = -1;
            StepInputUntil = 0;
        }
        // 발 키를 누르고 있는 시간: 꾹 누를수록 다리가 더 벌어진다.
        readonly float[] pressTime = { -1, -1 }, releaseTime = { -1, -1 };
        readonly bool[] stepDown = new bool[2];
        public bool StepHeld(int side) => stepDown[side];
        public float HeldSeconds(int side) => pressTime[side] < 0 ? 0 : (stepDown[side] ? Time.time : releaseTime[side]) - pressTime[side];
        void ReleaseStep(int side)
        {
            if (!stepDown[side]) return;
            stepDown[side] = false; releaseTime[side] = Time.time;
        }
#if UNITY_EDITOR
        public void AutomationPress(int side) => PressStep(side);
        public void AutomationRelease(int side) => ReleaseStep(side);
#endif
        void PressStep(int side)
        {
            stepDown[side] = true; pressTime[side] = Time.time;
            LastStepInput = side;
            StepInputUntil = Time.unscaledTime + stepHighlightSeconds;
            StepPressed?.Invoke(side);
        }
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
            // 순위 이름을 적는 동안에는 R/Esc/Space 같은 키를 게임이 가로채지 않는다.
            if (session.InputBlocked) { ClearTransient(); return; }
            if (Input.GetKeyDown(pause)) session.TogglePause();
            if (Input.GetKeyDown(restart)) session.Retry();
            bool start = false;
            if (startKeys != null) foreach (var key in startKeys) start |= Input.GetKeyDown(key);
            if (session.State == SessionState.Ready && session.ReadyFrame != Time.frameCount && !session.Loading)
            {
                // 각자 자기 키로 준비: 1P는 A/D, 2P는 방향키. Space/Enter는 둘 다 준비.
                if (start) session.ReadyAll();
                if (Input.GetKeyDown(playerOneLeft) || Input.GetKeyDown(playerOneRight)) session.MarkReady(1);
                if (Input.GetKeyDown(playerTwoLeft) || Input.GetKeyDown(playerTwoRight) || Input.GetKeyDown(playerTwoFirst) || Input.GetKeyDown(playerTwoSecond)) session.MarkReady(2);
            }
            if (session.State != SessionState.Playing) { ClearTransient(); return; }
#if UNITY_EDITOR
            if (automation) return;
#endif
            bool swap = session.Swapped;
            var left = swap ? playerTwoLeft : playerOneLeft;
            var right = swap ? playerTwoRight : playerOneRight;
            bool alternateLeft = swap && Input.GetKey(playerTwoFirst);
            bool alternateRight = swap && Input.GetKey(playerTwoSecond);
            bool pressedLeft = Input.GetKeyDown(left) || (swap && Input.GetKeyDown(playerTwoFirst));
            bool pressedRight = Input.GetKeyDown(right) || (swap && Input.GetKeyDown(playerTwoSecond));
            // Screen-right lean is negative Z in Unity 2D.
            upper = (Input.GetKey(right) || alternateRight ? 1 : 0) - (Input.GetKey(left) || alternateLeft ? 1 : 0);
            if (pressedLeft != pressedRight) pendingUpperTap = pressedLeft ? -1 : 1;
            if (swap ? Input.GetKeyDown(playerOneLeft) : Input.GetKeyDown(playerTwoFirst) || Input.GetKeyDown(playerTwoLeft)) PressStep(0);
            if (swap ? Input.GetKeyDown(playerOneRight) : Input.GetKeyDown(playerTwoSecond) || Input.GetKeyDown(playerTwoRight)) PressStep(1);
            if (!(swap ? Input.GetKey(playerOneLeft) : Input.GetKey(playerTwoFirst) || Input.GetKey(playerTwoLeft))) ReleaseStep(0);
            if (!(swap ? Input.GetKey(playerOneRight) : Input.GetKey(playerTwoSecond) || Input.GetKey(playerTwoRight))) ReleaseStep(1);
        }
        void OnApplicationFocus(bool focused) { if (!focused && session) session.Pause(); }
    }
}
