using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Kongjwi.Editor
{
    // Claude(MCP) 자동 플레이테스트: 에디터를 끄지 않고 5개 스테이지를 봇으로 플레이해 결과를 Logs/McpPlaytest.txt에 남긴다.
    public static class McpPlaytest
    {
        [MenuItem("Tools/Kongjwi/MCP Playtest (play mode)")]
        public static void Run()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("MCP Playtest: 플레이 모드에서 실행하세요."); return; }
            new GameObject("MCP Playtest runner").AddComponent<McpPlaytestRunner>();
        }
        [MenuItem("Tools/Kongjwi/MCP Ease Probe (play mode)")]
        public static void Ease()
        {
            if (!EditorApplication.isPlaying) return;
            new GameObject("MCP Ease probe").AddComponent<McpEaseProbe>();
        }
        [MenuItem("Tools/Kongjwi/MCP Trace (play mode)")]
        public static void Trace()
        {
            if (!EditorApplication.isPlaying) return;
            new GameObject("MCP Trace").AddComponent<McpTrace>();
        }
        [MenuItem("Tools/Kongjwi/MCP Human Monte Carlo (play mode)")]
        public static void Human()
        {
            if (!EditorApplication.isPlaying) return;
            new GameObject("MCP Human MC").AddComponent<McpHumanMonteCarlo>();
        }
        [MenuItem("Tools/Kongjwi/MCP Toad Probe (play mode)")]
        public static void Toad()
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("MCP Toad Probe: 플레이 모드에서 실행하세요."); return; }
            new GameObject("MCP Toad probe").AddComponent<McpToadProbe>();
        }
    }

    // 두꺼비 넘기 실험: 서 있는 상태에서 두꺼비를 앞발 앞 여러 거리에 두고, 뒷발을 가장 긴 보폭으로 내디뎌 본다.
    public sealed class McpToadProbe : MonoBehaviour
    {
        readonly List<string> lines = new List<string>();
        void Write(string line) { lines.Add(line); File.WriteAllLines("Logs/McpToadProbe.txt", lines); }
        IEnumerator Start()
        {
            Application.runInBackground = true;
            Write("RUNNING");
            var session = FindAnyObjectByType<GameSession>();
            float[] intervals = { .65f, 1.15f, 1.6f };
            float[] offsets = { .28f, .32f, .36f, .40f, .44f };
            foreach (float interval in intervals)
            foreach (float offset in offsets)
            {
                session.LoadStage(0, true); yield return null; yield return null;
                foreach (var t in FindObjectsByType<ToadObstacle>()) t.gameObject.SetActive(false);
                session.input.automation = true; session.input.automationUpper = 0; session.Begin(); Time.timeScale = 4;
                yield return new WaitForSeconds(.6f);
                var c = session.Character; var s = c.settings;
                bool leftBehind = c.leftFoot.body.position.x < c.rightFoot.body.position.x;
                int side = leftBehind ? 0 : 1;
                var mover = side == 0 ? c.leftFoot : c.rightFoot; var stance = side == 0 ? c.rightFoot : c.leftFoot;
                var toad = Instantiate(FindAnyObjectByType<ToadObstacle>(FindObjectsInactive.Include).gameObject).GetComponent<ToadObstacle>();
                toad.gameObject.SetActive(true);
                toad.transform.position = new Vector3(stance.body.position.x + offset, toad.transform.position.y, 0);
                Physics2D.SyncTransforms();
                float startX = mover.body.position.x, maxY = mover.body.position.y, startStance = stance.body.position.x;
                bool accepted = c.RequestStepForTest(side, interval);
                float until = Time.time + 2.5f, began = Time.time;
                string hit = "-";
                while (Time.time < until && session.State == SessionState.Playing)
                {
                    maxY = Mathf.Max(maxY, mover.body.position.y);
                    if (hit == "-" && toad.Launched)
                        hit = $"{Time.time - began:0.00}s에 맞음: 움직이는발=({mover.body.position.x - toad.transform.position.x:+0.00;-0.00}, 높이 {mover.body.position.y - .12f:0.00}) 디딘발=({stance.body.position.x - toad.transform.position.x:+0.00;-0.00}, 높이 {stance.body.position.y - .12f:0.00}) 몸기울기={c.body.rotation:0}";
                    float center = (c.leftFoot.body.position.x + c.rightFoot.body.position.x) * .5f;
                    float lean = -Mathf.Clamp((center - c.CenterOfMass.x) * 2 - c.body.linearVelocity.x * .65f, -.25f, .4f);
                    session.input.automationUpper = Mathf.Clamp(-lean * Mathf.Rad2Deg / s.maximumControlLean, -1, 1);
                    yield return new WaitForFixedUpdate();
                }
                Write($"간격={interval:0.00} 보폭설정={s.Stride(interval):0.00} 두꺼비=앞발+{offset:0.0} 수락={accepted} 이동={mover.body.position.x - startX:0.00} 최고발높이={maxY - .12f:0.00} 착지={mover.body.position.x - startStance:+0.00;-0.00}(디딘발 기준) 결과={session.State} | {hit}");
                if (toad) Destroy(toad.gameObject);
                Time.timeScale = 1;
            }
            session.input.automation = false; session.LoadStage(0, true); session.ShowMenu();
            Write("DONE");
            Destroy(gameObject);
        }
    }

    // 쉬움 실험: 상체 조작 없이 발만 일정 박자로 누르는 '초보' 플레이로 얼마나 버티는지 잰다.
    public sealed class McpEaseProbe : MonoBehaviour
    {
        public static System.Action<BalanceSettings> Tune;
        public static string Label = "현재값";
        public static float HoldSeconds = .15f;
        readonly List<string> lines = new List<string>();
        void Write(string line) { lines.Add(line); File.WriteAllLines("Logs/McpEase_" + Label + ".txt", lines); }
        IEnumerator Start()
        {
            Application.runInBackground = true;
            Write("RUNNING " + Label);
            var session = FindAnyObjectByType<GameSession>();
            var s = session.Character.settings; string backup = JsonUtility.ToJson(s);
            Tune?.Invoke(s);
            float[] rhythms = { .7f, .6f, .5f, .45f, .4f, .35f, .3f };
            for (int stage = 0; stage < 2; stage++)
            foreach (float rhythm in rhythms)
            {
                session.LoadStage(stage, true); yield return null; yield return null;
                session.input.automation = true; session.input.automationUpper = 0; session.Begin(); Time.timeScale = 4;
                var c = session.Character; float began = Time.time, end = began + (rhythm == 0 ? 8 : 30), next = began + .5f, maxTilt = 0, releaseAt = -1; int side = 0, presses = 0, heldSide = -1;
                float startX = c.body.position.x;
                while (session.State == SessionState.Playing && Time.time < end)
                {
                    maxTilt = Mathf.Max(maxTilt, Mathf.Abs(Mathf.DeltaAngle(0, c.body.rotation)));
                    if (heldSide >= 0 && Time.time >= releaseAt) { session.input.AutomationRelease(heldSide); heldSide = -1; }
                    if (rhythm > 0 && Time.time >= next) { if (heldSide >= 0) session.input.AutomationRelease(heldSide); heldSide = c.NextFoot; session.input.AutomationPress(heldSide); releaseAt = Time.time + HoldSeconds; presses++; next = Time.time + rhythm; }
                    yield return new WaitForFixedUpdate();
                }
                Write($"스테이지{stage + 1} {(rhythm == 0 ? "가만히 서기" : $"발만 {rhythm:0.00}초 박자")}: 결과={session.State}, 버틴시간={Time.time - began:0.0}s, 전진={c.body.position.x - startX:0.0}m, 진행={session.Progress:P0}, 최대기울기={maxTilt:0}도, 물={c.water.Remaining:0}");
                Time.timeScale = 1;
            }
            JsonUtility.FromJsonOverwrite(backup, s);
            session.input.automation = false; session.LoadStage(0, true); session.ShowMenu();
            Write("DONE");
            Destroy(gameObject);
        }
        void Update() { var g = FindAnyObjectByType<GameSession>(); if (g && g.State == SessionState.Paused) { g.TogglePause(); Time.timeScale = 4; } }
    }

    // 발만 0.5초 박자로 누를 때 0.05초마다 몸 상태를 기록한다.
    public sealed class McpTrace : MonoBehaviour
    {
        readonly List<string> lines = new List<string>();
        IEnumerator Start()
        {
            Application.runInBackground = true;
            var session = FindAnyObjectByType<GameSession>();
            session.LoadStage(0, true); yield return null; yield return null;
            session.input.automation = true; session.input.automationUpper = 0; session.Begin(); Time.timeScale = 1;
            var c = session.Character; float began = Time.time, next = began + .5f, log = began; int side = 0;
            string lastToast = "";
            while (session.State == SessionState.Playing && Time.time < began + 4)
            {
                if (Time.time >= next) { session.input.StepPressed?.Invoke(side); lines.Add($"{Time.time - began:0.00} PRESS {(side == 0 ? "왼" : "오른")}"); side = 1 - side; next = Time.time + .5f; }
                if (session.Toast != lastToast) { lastToast = session.Toast; lines.Add($"{Time.time - began:0.00} TOAST {lastToast}"); }
                if (Time.time >= log)
                {
                    log += .05f;
                    lines.Add($"{Time.time - began:0.00} 몸x={c.body.position.x:0.00} y={c.body.position.y:0.00} 각={c.body.rotation:0} 각속={c.body.angularVelocity:0} vx={c.body.linearVelocity.x:0.00} COMx={c.CenterOfMass.x:0.00} 왼발=({c.leftFoot.body.position.x:0.00},{c.leftFoot.body.position.y:0.00},{(c.leftFoot.Grounded ? "G" : c.leftFoot.Swinging ? "S" : "-")}) 오른발=({c.rightFoot.body.position.x:0.00},{c.rightFoot.body.position.y:0.00},{(c.rightFoot.Grounded ? "G" : c.rightFoot.Swinging ? "S" : "-")}) 지지={c.SupportCount} 구조={c.Rescuing}");
                }
                yield return new WaitForFixedUpdate();
            }
            lines.Add($"END state={session.State} msg={session.Message}");
            File.WriteAllLines("Logs/McpTrace.txt", lines);
            session.input.automation = false; session.LoadStage(0, true); session.ShowMenu();
            Destroy(gameObject);
        }
    }

    // 사람 흉내 반복 테스트: 박자·반응·실수를 매번 무작위로 바꿔 스테이지마다 여러 번 플레이한다.
    // 2P는 화면의 착지 예고를 보고 구멍/두꺼비가 아닐 때 발을 누르고, 1P는 기울면 반대로 버티고 구멍 앞에선 앞으로 숙여 보폭을 늘린다.
    public sealed class McpHumanMonteCarlo : MonoBehaviour
    {
        public static int RunsPerStage = 10;
        public static int Seed = 1234;
        public static System.Action<BalanceSettings> Tune;
        public static string Label = "현재값";
        public static int OnlyStage = -1;
        readonly List<string> lines = new List<string>();
        void Write(string line) { lines.Add(line); File.WriteAllLines("Logs/McpHumanMC_" + Label + ".txt", lines); }
        // 창 포커스가 바뀌면 게임이 스스로 일시정지된다. 시간이 멈추면 코루틴도 멈추므로 Update에서 풀어 준다.
        void Update() { var g = FindAnyObjectByType<GameSession>(); if (g && g.State == SessionState.Paused) { g.TogglePause(); Time.timeScale = 6; } }
        static bool NearToad(float x) { foreach (var o in FindObjectsByType<ToadObstacle>()) if (o && !o.Launched && Mathf.Abs(o.transform.position.x - x) < .3f) return true; return false; }
        IEnumerator Start()
        {
            Application.runInBackground = true;
            var rng = new System.Random(Seed);
            float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            var session = FindAnyObjectByType<GameSession>();
            var settings = session.Character.settings; string backup = JsonUtility.ToJson(settings);
            Tune?.Invoke(settings);
            Write($"RUNNING [{Label}] 스테이지당 {RunsPerStage}회, seed={Seed}");
            int total = 0, cleared = 0;
            for (int stage = 0; stage < session.stages.Length; stage++)
            {
                if (OnlyStage >= 0 && stage != OnlyStage) continue;
                int ok = 0; float stars = 0; var fails = new List<string>();
                for (int run = 0; run < RunsPerStage; run++)
                {
                    session.LoadStage(stage, true); yield return null; yield return null;
                    session.input.automation = true; session.input.automationUpper = 0; session.Begin(); Time.timeScale = 6;
                    var c = session.Character;
                    float rhythm = R(.35f, .7f), reaction = R(.1f, .25f), patience = R(.8f, 2f), noiseRate = R(0, .5f), tiltCare = R(6, 14);
                    float began = Time.time, nextPress = began + R(.3f, .8f), waitStart = -1, noiseUntil = -1, noiseDir = 0, correctAt = -1, correctDir = 0;
                    float pressAt = -1, wantHold = 0, releaseAt = -1, habitHold = R(0, .2f);
                    int side = rng.Next(2), heldSide = -1;
                    while ((session.State == SessionState.Playing || session.State == SessionState.Paused) && Time.time < began + 90)
                    {
                        if (session.State == SessionState.Paused) { session.TogglePause(); Time.timeScale = 6; }
                        float now = Time.time, tilt = Mathf.DeltaAngle(0, c.body.rotation);
                        // 1P: 기울면 (반응 시간 뒤) 반대로 버팀
                        bool hasGround = c.PreviewLanding(out var landing, out _);
                        bool bad = !hasGround || NearToad(landing.x);
                        if (Mathf.Abs(tilt) > tiltCare) { if (correctAt < 0) { correctAt = now + reaction; correctDir = tilt > 0 ? 1 : -1; } }
                        else correctAt = -1;
                        float upper = 0;
                        if (correctAt >= 0 && now >= correctAt) upper = correctDir;
                        if (noiseUntil < now && rng.NextDouble() < noiseRate * Time.fixedDeltaTime) { noiseUntil = now + R(.08f, .3f); noiseDir = rng.Next(2) == 0 ? -1 : 1; }
                        if (now < noiseUntil) upper = noiseDir;
                        session.input.automationUpper = upper;
                        // 2P: 박자대로 누르되, 예고가 나쁘면 기다렸다가 참을성이 다하면 그냥 누름
                        // 2P 꾹 누르기: 평소엔 습관대로 짧게, 예고가 구멍/두꺼비면 괜찮은 자리로 늘어날 때까지 누르고 있다가 반응 시간 뒤에 뗀다.
                        if (heldSide >= 0)
                        {
                            bool stillGrowing = c.Holding || c.PendingCount > 0;
                            if (releaseAt < 0 && now - pressAt >= wantHold && (!bad || !stillGrowing)) releaseAt = now + reaction * .5f;
                            if (!stillGrowing || (releaseAt >= 0 && now >= releaseAt)) { session.input.AutomationRelease(heldSide); heldSide = -1; }
                        }
                        else if (now >= nextPress)
                        {
                            int next = c.NextFoot;
                            bool anyGood = false;
                            for (float st = settings.holdMinStride; st <= settings.holdMaxStride + .001f; st += .05f)
                                if (c.LandingFor(next, st, out var p) && !NearToad(p.x)) { anyGood = true; break; }
                            if (!anyGood && waitStart < 0) waitStart = now;
                            if (anyGood || now - waitStart > patience)
                            {
                                heldSide = next; session.input.AutomationPress(next);
                                pressAt = now; releaseAt = -1; wantHold = habitHold * R(.6f, 1.4f);
                                waitStart = -1; nextPress = now + rhythm * R(.75f, 1.25f);
                            }
                        }
                        yield return new WaitForFixedUpdate();
                    }
                    total++;
                    if (session.State == SessionState.Cleared) { ok++; cleared++; stars += session.ResultStars; }
                    else
                    {
                        bool g = c.PreviewLanding(out var pl, out int ps);
                        fails.Add($"#{run + 1} {session.State} x={c.body.position.x:0.0} {session.Message} (박자{rhythm:0.00} 실수{noiseRate:0.0}) | 기울기={c.body.rotation:0} 예고=({pl.x:0.00},{(g ? "땅" : "없음")},발{ps}) 보폭={c.LastStride:0.00} 왼발={c.leftFoot.body.position.x:0.00}{(c.leftFoot.Grounded ? "G" : "-")} 오른발={c.rightFoot.body.position.x:0.00}{(c.rightFoot.Grounded ? "G" : "-")} 엉덩이={c.Hip.x:0.00} 걷는중={c.Walking} 체중대기={c.WaitingForWeightTransfer}");
                    }
                    Time.timeScale = 1;
                    yield return null;
                }
                Write($"스테이지 {stage + 1} ({session.CurrentStage.displayName}): {ok}/{RunsPerStage} 통과, 평균 별 {(ok > 0 ? stars / ok : 0):0.0}");
                foreach (var f in fails) Write("    " + f);
            }
            session.input.automation = false; session.LoadStage(0, true); session.ShowMenu();
            JsonUtility.FromJsonOverwrite(backup, settings);
            Write($"합계 {cleared}/{total}");
            Write("DONE");
            Destroy(gameObject);
        }
    }

    public sealed class McpPlaytestRunner : MonoBehaviour
    {
        readonly List<string> lines = new List<string>();
        readonly List<string> logged = new List<string>();
        void OnEnable() { Application.logMessageReceived += Log; }
        void OnDisable() { Application.logMessageReceived -= Log; }
        void Log(string condition, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) logged.Add(type + ": " + condition);
        }
        static void Capture(string path)
        {
            var cam = Camera.main; var rt = new RenderTexture(1280, 720, 24); cam.targetTexture = rt; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); image.Apply();
            File.WriteAllBytes(path, image.EncodeToPNG());
            RenderTexture.active = old; cam.targetTexture = null; Destroy(image); Destroy(rt);
        }
        static bool ClearArc(FootMotor foot, Vector2 target, BalanceSettings settings, float interval)
        {
            Vector2 start = foot.body.position, last = start;
            float lift = Mathf.Lerp(settings.minFootLift, settings.maxFootLift, Mathf.InverseLerp(settings.minStride, settings.maxStride, settings.Stride(interval)));
            for (int i = 1; i <= 16; i++)
            {
                float t = i / 16f; Vector2 point = Vector2.Lerp(start, target, t * t * (3 - 2 * t)); point.y += Mathf.Sin(t * Mathf.PI) * lift;
                Vector2 move = point - last;
                var hit = Physics2D.CircleCast(last, foot.footRadius * .94f, move.normalized, move.magnitude, foot.groundMask);
                if (hit && Mathf.Abs(hit.normal.x) > .7f && Vector2.Dot(move, hit.normal) < 0) return false;
                last = point;
            }
            return true;
        }
        void Write(string line) { lines.Add(line); File.WriteAllLines("Logs/McpPlaytest.txt", lines); }

        IEnumerator Start()
        {
            Write("RUNNING");
            Application.runInBackground = true;
            ProgressStore.ValidationMode = true;
            yield return null; yield return null;
            var session = FindAnyObjectByType<GameSession>();
            if (!session) { Write("FAIL no GameSession"); yield break; }
            var s = session.Character.settings;
            for (int stage = 0; stage < session.stages.Length; stage++)
            {
                session.LoadStage(stage, true); yield return null; yield return null;
                session.input.automation = true; session.Begin(); Time.timeScale = 8;
                int side = 0, steps = 0; float next = Time.time, began = Time.time, limit = Time.time + 65;
                var toads = FindObjectsByType<ToadObstacle>(); var seen = new HashSet<ToadObstacle>(); string toadLog = "";
                while (session.State == SessionState.Playing && Time.time < limit)
                {
                    var c = session.Character; var body = c.body;
                    foreach (var o in toads) if (o && o.Launched && seen.Add(o))
                        toadLog += $" [두꺼비x={o.transform.position.x:0.0} {Time.time - began:0.0}s 몸각도={body.rotation:0} 왼발={c.leftFoot.body.position.x - o.transform.position.x:+0.00;-0.00}/{c.leftFoot.body.position.y:0.00} 오른발={c.rightFoot.body.position.x - o.transform.position.x:+0.00;-0.00}/{c.rightFoot.body.position.y:0.00}]";
                    var stance = side == 0 ? c.rightFoot : c.leftFoot;
                    float desiredX = stance.body.position.x + .04f;
                    if (c.Walking) desiredX = (c.leftFoot.Grounded ? c.leftFoot : c.rightFoot).body.position.x + .03f;
                    float desiredLean = -Mathf.Clamp((desiredX - c.CenterOfMass.x) * 2 - body.linearVelocity.x * .65f, -.25f, .4f) * Mathf.Rad2Deg;
                    session.input.automationUpper = Mathf.Clamp(-desiredLean / s.maximumControlLean, -1, 1);
                    if (!c.Walking && Time.time >= next && c.CenterOfMass.x > stance.body.position.x - .12f && Mathf.Abs(body.angularVelocity) < 70)
                    {
                        var foot = side == 0 ? c.leftFoot : c.rightFoot;
                        var other = side == 0 ? c.rightFoot : c.leftFoot;
                        float interval = -1;
                        foreach (float candidate in new[] { .65f, .9f, 1.15f, 1.3f, .5f, .2f, .05f })
                        {
                            float targetX = Mathf.Clamp(other.body.position.x + s.Stride(candidate) + Mathf.Max(0, body.linearVelocity.x) * s.landingPrediction, c.Hip.x + .05f, c.Hip.x + s.maxFootReach);
                            bool toad = false;
                            foreach (var o in FindObjectsByType<ToadObstacle>()) if (!o.Launched && Mathf.Abs(o.transform.position.x - targetX) < .30f) toad = true;
                            if (!toad && foot.TestGround(new Vector2(targetX, c.Hip.y - s.legLength), out var point) && ClearArc(foot, point, s, candidate)) { interval = candidate; break; }
                        }
                        if (interval >= 0 && c.RequestStepForTest(side, interval)) { side = 1 - side; steps++; next = Time.time + .55f; }
                        else next = Time.time + .1f;
                    }
                    yield return new WaitForFixedUpdate();
                }
                var ch = session.Character;
                Capture($"Logs/McpStage{stage + 1}.png");
                string result = session.State == SessionState.Cleared ? "PASS" : "FAIL";
                Write($"{result} 스테이지 {stage + 1} ({session.CurrentStage.displayName}): 상태={session.State}, 걸음={steps}, 게임시간={Time.time - began:0.0}s, 진행={session.Progress:P0}, 물={ch.water.Remaining:0}, 별={session.ResultStars}, 메시지={session.Message}, x={ch.body.position.x:0.00}, 각도={ch.body.rotation:0.0}, 넘어진시각={Time.time - began:0.0}s 두꺼비맞음:{(toadLog == "" ? " 없음" : toadLog)}");
                Time.timeScale = 1;
                yield return new WaitForSecondsRealtime(.3f);
            }
            session.input.automation = false; Time.timeScale = 1;
            session.LoadStage(0, true); session.ShowMenu();
            ProgressStore.ValidationMode = false;
            Write("ERRORS " + logged.Count);
            foreach (var e in logged) Write("  " + e);
            Write("DONE");
            Destroy(gameObject);
        }
    }
}
