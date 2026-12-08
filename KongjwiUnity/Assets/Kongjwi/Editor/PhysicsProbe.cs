using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kongjwi.Editor
{
    // Measurement run, not a pass/fail gate: a simple two-role bot walks every stage and the wind is
    // sampled at several strengths. Results go to Logs/PhysicsProbe.txt.
    //   Unity -batchmode -projectPath . -executeMethod Kongjwi.Editor.PhysicsProbe.Run
    [InitializeOnLoad]
    public static class PhysicsProbe
    {
        const string Flag = "Kongjwi.PhysicsProbe";
        static PhysicsProbe()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !UnityEditor.SessionState.GetBool(Flag, false)) return;
                UnityEditor.SessionState.SetBool(Flag, false);
                new GameObject("Physics probe").AddComponent<PhysicsProbeRunner>();
            };
        }
        [MenuItem("Tools/Kongjwi/Run Physics Probe")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Kongjwi/Scenes/Main.unity");
            UnityEditor.SessionState.SetBool(Flag, true);
            EditorApplication.EnterPlaymode();
        }
    }
    public sealed class PhysicsProbeRunner : MonoBehaviour
    {
        readonly List<string> report = new List<string>();
        void Note(string line) { report.Add(line); Debug.Log("PROBE " + line); }
        IEnumerator Open(GameSession session, int stage)
        {
            session.ShowMenu(); session.SelectStage(stage); yield return null; yield return null;
            session.input.automation = true; session.input.automationUpper = 0;
            session.Begin(); Time.timeScale = 8;
        }
        // A person sees the lean, decides, and presses about a quarter of a second later, in short holds.
        // Without that delay the bot cancels every disturbance before it shows, which says nothing about play.
        public static float latency = .25f;
        readonly Queue<KeyValuePair<float, float>> decisions = new Queue<KeyValuePair<float, float>>();
        float decideAt, held, tapFrom = -1, tapSide;
        public static bool tapper; public static float tapSeconds = .12f;
        float Steer(BalanceCharacter actor)
        {
            if (latency <= 0) return Instant(actor);
            if (tapper)
            {
                // Taps: notice a lean past a few degrees, press briefly after the reaction delay, then look again.
                float lean = Mathf.DeltaAngle(0, actor.body.rotation) + actor.body.angularVelocity * .25f;
                if (Time.time >= decideAt && Mathf.Abs(lean) > 5) { decideAt = Time.time + latency + tapSeconds + .2f; tapFrom = Time.time + latency; tapSide = Mathf.Sign(lean); }
                return Time.time >= tapFrom && Time.time < tapFrom + tapSeconds ? tapSide : 0;
            }
            if (Time.time >= decideAt) { decideAt = Time.time + .1f; decisions.Enqueue(new KeyValuePair<float, float>(Time.time + latency, Instant(actor))); }
            while (decisions.Count > 0 && decisions.Peek().Key <= Time.time) held = decisions.Dequeue().Value;
            return held;
        }
        // Upper body: bang-bang counter-steer like a player tapping the opposite key.
        public static float botGain = 1;
        static float Instant(BalanceCharacter actor)
        {
            float angle = Mathf.DeltaAngle(0, actor.body.rotation), want = (angle * .16f + actor.body.angularVelocity * .035f) * botGain;
            return Mathf.Abs(want) < .35f ? 0 : Mathf.Sign(want);
        }
        public static string only = "";
        IEnumerator Walk(GameSession session, int stage, float preferredInterval, bool avoidGaps, string label, float traceFrom = 999, int allowMissteps = 0)
        {
            int missteps = 0;
            float traceAt = 0;
            yield return Open(session, stage);
            decisions.Clear(); held = 0; decideAt = 0; tapFrom = -1;
            var actor = session.Character; var settings = actor.settings;
            float limit = Time.time + 150, nextStep = Time.time + .6f, peakTilt = 0; int steps = 0;
            float bestX = actor.body.position.x, bestAt = Time.time; bool stuck = false;
            while (session.State == Kongjwi.SessionState.Playing && Time.time < limit)
            {
                session.input.automationUpper = Steer(actor);
                float tilt = Mathf.Abs(Mathf.DeltaAngle(0, actor.body.rotation)); peakTilt = Mathf.Max(peakTilt, tilt);
                if (!actor.Walking && Time.time >= nextStep && tilt < 9 && Mathf.Abs(actor.body.angularVelocity) < 45)
                {
                    int side = actor.NextFoot; float interval = preferredInterval;
                    // A foot left hanging (in a hole, off an edge) is the one a player would press again.
                    if (!actor.leftFoot.Grounded && actor.rightFoot.Grounded) side = 0; else if (!actor.rightFoot.Grounded && actor.leftFoot.Grounded) side = 1;
                    missteps = actor.Missteps;
                    if (avoidGaps && missteps >= allowMissteps && !actor.LandingFor(side, settings.Stride(interval), out _))
                    {
                        // Like a player who waits for a bigger step in front of a hole, or shortens it.
                        float found = -1;
                        for (float candidate = interval; candidate <= 1.4f; candidate += .1f)
                            if (actor.LandingFor(side, settings.Stride(candidate), out _)) { found = candidate; break; }
                        if (found < 0) for (float candidate = interval; candidate >= 0; candidate -= .1f)
                            if (actor.LandingFor(side, settings.Stride(candidate), out _)) { found = candidate; break; }
                        if (found >= 0) interval = found;
                    }
                    bool began = actor.RequestStepForTest(side, interval);
                    if (actor.body.position.x > traceFrom) Note($"  t={Time.time:0.00} STEP side={side} interval={interval:0.00} began={began} target={(side == 0 ? actor.leftFoot : actor.rightFoot).Target}");
                    if (began) { steps++; nextStep = Time.time + Mathf.Max(.25f, interval); }
                }
                if (actor.body.position.x > traceFrom && Time.time >= traceAt) { traceAt = Time.time + .1f; Note($"  t={Time.time:0.00} hip={actor.Hip} tilt={actor.body.rotation:0.0}\n     L {actor.leftFoot.DebugState}\n     R {actor.rightFoot.DebugState}"); }
                if (actor.body.position.x > bestX + .05f) { bestX = actor.body.position.x; bestAt = Time.time; }
                if (Time.time - bestAt > (traceFrom < 900 ? 3 : 8)) { stuck = true; break; }
                yield return new WaitForFixedUpdate();
            }
            if (stuck) Note($"STUCK {label} stage={stage + 1} x={actor.body.position.x:0.00} y={actor.body.position.y:0.00} tilt={actor.body.rotation:0.0} supports={actor.SupportCount} pending={actor.PendingFoot} last={actor.LastFoot}\n   L {actor.leftFoot.DebugState}\n   R {actor.rightFoot.DebugState}");
            Note($"WALK {label} stage={stage + 1} result={session.State} reason='{(session.State == Kongjwi.SessionState.Playing ? "timeout" : session.Message)}' x={actor.body.position.x:0.0}/{session.CurrentStage.finishX:0} steps={steps} water={actor.water.Remaining:0} peakTilt={peakTilt:0} missteps={actor.Missteps} stars={BalanceSettings.Stars(actor.water.Remaining)}");
            Time.timeScale = 1;
            yield return new WaitForSeconds(1.6f);
        }
        IEnumerator Stand(GameSession session, float windForce, bool steer, int stage = 3)
        {
            float original = session.characterPrefab.settings.windForce;
            session.characterPrefab.settings.windForce = windForce;
            yield return Open(session, stage);
            var actor = session.Character;
            float began = Time.time, until = Time.time + 40, peakTilt = 0, peakWind = 0;
            while (session.State == Kongjwi.SessionState.Playing && Time.time < until)
            {
                session.input.automationUpper = steer ? Steer(actor) : 0;
                peakTilt = Mathf.Max(peakTilt, Mathf.Abs(Mathf.DeltaAngle(0, actor.body.rotation)));
                peakWind = Mathf.Max(peakWind, Mathf.Abs(session.WindNow));
                yield return new WaitForFixedUpdate();
            }
            Note($"WIND stage={stage + 1} force={windForce:0.0} steer={steer} seconds={Time.time - began:0.0} result={session.State} peakTilt={peakTilt:0.0} peakWindN={peakWind:0.00} water={actor.water.Remaining:0} drift={actor.body.position.x - session.CurrentStage.spawn.x:0.00}");
            session.characterPrefab.settings.windForce = original;
            Time.timeScale = 1;
            yield return new WaitForSeconds(1.6f);
        }
        IEnumerator Start()
        {
            ProgressStore.ValidationMode = true; yield return null; yield return null;
            var session = FindAnyObjectByType<GameSession>();
            var settings = session.characterPrefab.settings;
            Note($"settings windForce={settings.windForce} restStride={settings.restStrideSeconds} spillAngle={settings.spillAngle}");
            var tuned = session.characterPrefab.settings;
            float ramp = tuned.steerRampSeconds, human = latency;
            Note("--- 1. ideal bot (no reaction delay): can every stage be finished, and does anything get stuck?");
            latency = 0;
            for (int stage = 0; stage < session.stages.Length; stage++)
            {
                yield return Walk(session, stage, .5f, true, "careful");
                yield return Walk(session, stage, .9f, true, "long");
                yield return Walk(session, stage, .25f, true, "short");
            }
            Note("--- 1b. one deliberate step into the first hole, then step the hanging foot back out");
            foreach (int stage in new[] { 2, 3, 4 }) yield return Walk(session, stage, .5f, true, "misstep-recover", 999, 1);
            Note("--- 2. delayed bot: how far does a late, heavy-handed upper body get, with and without the steering ramp?");
            latency = human; botGain = .5f;
            foreach (float seconds in new[] { 0f, ramp })
            {
                tuned.steerRampSeconds = seconds;
                for (int stage = 0; stage < session.stages.Length; stage++) yield return Walk(session, stage, .5f, true, $"delayed ramp={seconds}");
            }
            tuned.steerRampSeconds = ramp; botGain = 1;
            Note("--- 3. wind on stage 4: hands off, then steering with a reaction delay");
            yield return Stand(session, tuned.windForce, false);
            yield return Stand(session, tuned.windForce, true);
            Directory.CreateDirectory("Logs"); File.WriteAllLines("Logs/PhysicsProbe.txt", report);
            Debug.Log("KONGJWI_PHYSICS_PROBE_DONE");
            EditorApplication.Exit(0);
        }
    }
}
