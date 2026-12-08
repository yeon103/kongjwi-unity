using System;
using UnityEngine;

namespace Kongjwi
{
    // 콩쥐가 말풍선으로 알려 주는 튜토리얼과, 넘어질 것 같을 때 화면을 멈추고 눌러야 할 키를 알려 주는 도움말.
    // Tab = 건너뛰기, Space/Enter = 다음.
    public sealed class Tutor : MonoBehaviour
    {
        public static bool Frozen { get; private set; }
        public GameSession session;
        [Tooltip("이만큼(도) 기울고 더 넘어가는 중이면 화면을 멈추고 알려 준다.")]
        [Range(15, 80)] public float dangerAngle = 36;
        [Tooltip("한 번 알려 준 뒤 다시 알려 주기까지 기다리는 시간(초).")]
        [Min(0)] public float hintCooldown = 4;

        sealed class Step
        {
            public string text; public string[] keys; public bool pause; public Func<bool> done;
        }
        Step[] steps;
        int index = -1;
        float stepStarted, hintUntil;
        int dangerSign;

        // 화면에 그릴 것들 (GameHud가 읽는다)
        public bool Talking => Tutorial || Danger;
        public bool Tutorial => steps != null && index >= 0 && index < steps.Length && session && session.State == SessionState.Playing;
        public bool Danger { get; private set; }
        public string Line => Danger ? dangerText : Tutorial ? steps[index].text : "";
        public string[] Keys => Danger ? dangerKeys : Tutorial ? steps[index].keys : null;
        public bool WaitsForNext => Tutorial && !Danger && steps[index].pause;
        public int StepNumber => index + 1;
        public int StepCount => steps != null ? steps.Length : 0;
        public bool BlocksInput => Tutorial && !Danger && steps[index].pause;
        string dangerText; string[] dangerKeys;

        public static bool TutorialDone { get => PlayerPrefs.GetInt("Kongjwi.TutorialDone", 0) != 0; set { PlayerPrefs.SetInt("Kongjwi.TutorialDone", value ? 1 : 0); PlayerPrefs.Save(); } }
        public static bool HintsOn { get => PlayerPrefs.GetInt("Kongjwi.Opt.fallHints", 1) != 0; set { PlayerPrefs.SetInt("Kongjwi.Opt.fallHints", value ? 1 : 0); PlayerPrefs.Save(); } }
        bool forced;

        public void RequestTutorial() { forced = true; }

        // 출발하는 순간 GameSession이 부른다.
        public void OnBegin()
        {
            steps = null; index = -1; Danger = false; Unfreeze();
            bool firstStage = session.StageIndex == 0 && (session.Mode == PlayMode.Story || session.Mode == PlayMode.Solo);
            if (!firstStage || (!forced && TutorialDone)) { forced = false; return; }
            forced = false;
            steps = Build(session.Mode == PlayMode.Solo);
            Go(0);
        }

        Step[] Build(bool solo)
        {
            var c = session.Character;
            float startX = session.CurrentStage.spawn.x;
            string upper = solo ? "왼손" : "1P", lower = solo ? "오른손" : "2P";
            return new[]
            {
                new Step { pause = true, text = "안녕! 나는 콩쥐야.\n물동이를 이고 원님 댁까지 물을 날라야 해. 같이 가 줄래?" },
                new Step { pause = true, keys = new[] { "A", "D" }, text = $"{upper}은(는) 내 윗몸 담당이야.\nA를 누르면 왼쪽, D를 누르면 오른쪽으로 몸을 기울여." },
                new Step { pause = true, keys = new[] { "←", "→" }, text = $"{lower}은(는) 내 다리 담당!\n← 는 왼발, → 는 오른발. 꾹 누를수록 크게 걸어." },
                new Step { keys = new[] { "←" }, text = $"자, {lower}! ← 를 눌러서 왼발을 내밀어 봐!", done = () => c && c.LastFoot == 0 && !c.Walking },
                new Step { keys = new[] { "→" }, text = "좋아! 이번엔 → 로 오른발!", done = () => c && c.LastFoot == 1 && !c.Walking },
                new Step { keys = new[] { "←", "→", "A", "D" }, text = $"번갈아 걸어서 조금만 더 가 보자.\n몸이 기울면 {upper}이(가) 반대쪽 키로 잡아 줘!", done = () => c && c.transform.position.x > startX + 3.2f },
                new Step { pause = true, text = "잘했어! 길에 있는 엽전, 물방울, 떡은 먹으면 좋아.\n두꺼비는 밟지 말고 발을 크게 들어 넘어가!" },
                new Step { pause = true, text = "물이 많이 남을수록 별이 많아져.\n넘어질 것 같으면 내가 멈추고 알려 줄게. 깃발까지 가 보자!" },
            };
        }

        void Go(int i)
        {
            index = i; stepStarted = Time.unscaledTime;
            if (steps == null || index >= steps.Length) { Finish(); return; }
            if (steps[index].pause) Freeze(); else Unfreeze();
        }
        void Finish()
        {
            if (steps != null) TutorialDone = true;
            steps = null; index = -1; Unfreeze();
        }
        public void Next()
        {
            if (Danger) { ClearDanger(); return; }
            if (WaitsForNext && Time.unscaledTime - stepStarted > .25f) { session.sound.Play(GameSound.Click); Go(index + 1); }
        }
        public void Skip()
        {
            if (Danger) { ClearDanger(); return; }
            if (steps == null) return;
            session.sound.Play(GameSound.Click);
            Finish();
        }

        void Freeze() { Frozen = true; Time.timeScale = 0; }
        void Unfreeze() { if (!Frozen) return; Frozen = false; if (session && session.State != SessionState.Paused) Time.timeScale = 1; }
        void ClearDanger() { Danger = false; hintUntil = Time.unscaledTime + hintCooldown; if (!Tutorial || !steps[index].pause) Unfreeze(); }

        void Update()
        {
            if (!session) return;
            if (session.State != SessionState.Playing)
            {
                if (Danger) Danger = false;
                if (Frozen && session.State != SessionState.Paused) Unfreeze();
                // 판이 끝나면(넘어짐/도착/메뉴) 튜토리얼도 접는다. 다 못 봤으면 다음에 1번 길을 출발할 때 다시 나온다.
                if (session.State != SessionState.Paused && session.State != SessionState.Falling) steps = null;
                return;
            }
            if (Frozen) Time.timeScale = 0;
            if (Input.GetKeyDown(KeyCode.Tab)) { Skip(); return; }
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Next();

            if (Danger)
            {
                // 알려 준 키를 누르면 바로 풀린다.
                float upper = session.input ? session.input.Upper : 0;
                if (upper != 0 && Mathf.Sign(upper) == dangerSign) ClearDanger();
                return;
            }
            if (Tutorial && !steps[index].pause && steps[index].done != null && steps[index].done()) { Go(index + 1); return; }
            if (HintsAllowed) WatchForFall();
        }

        bool HintsAllowed => (Tutorial || HintsOn) && session.Mode != PlayMode.TimeAttack && session.Mode != PlayMode.Endless
            && !BlocksInput && Time.unscaledTime >= hintUntil;

        void WatchForFall()
        {
            var c = session.Character;
            if (!c || !c.Active) return;
            float tilt = Mathf.DeltaAngle(0, c.body.rotation), spin = c.body.angularVelocity;
            if (Mathf.Abs(tilt) < dangerAngle || Mathf.Sign(spin) != Mathf.Sign(tilt) || Mathf.Abs(spin) < 8) return;
            // 왼쪽으로 기울면(+) 오른쪽 키, 오른쪽으로 기울면(-) 왼쪽 키.
            dangerSign = tilt > 0 ? 1 : -1;
            bool solo = session.Mode == PlayMode.Solo;
            bool swapped = session.Swapped;
            string who = solo ? "" : swapped ? "2P, " : "1P, ";
            string key = swapped ? (dangerSign > 0 ? "→" : "←") : (dangerSign > 0 ? "D" : "A");
            string side = dangerSign > 0 ? "오른쪽" : "왼쪽";
            dangerKeys = new[] { key };
            dangerText = $"어어, 넘어질 것 같아!\n{who}{key} 를 꾹 눌러서 몸을 {side}으로 세워 줘!";
            Danger = true; Stats.Add("fallHints");
            Freeze();
            session.sound.PlayPitched(GameSound.Toad, .5f, 1.4f);
        }

        void OnDisable() { if (Frozen) { Frozen = false; Time.timeScale = 1; } }
    }
}
