using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Kongjwi.Editor
{
    [InitializeOnLoad]
    public static class KongjwiValidation
    {
        static KongjwiValidation() { EditorApplication.playModeStateChanged += Changed; }
        public static void Run()
        {
            KongjwiProjectBuilder.ApplyPhysicsFix();
            EditorSceneManager.OpenScene("Assets/Kongjwi/Scenes/Main.unity");
            UnityEditor.SessionState.SetBool("Kongjwi.Validate", true);
            EditorApplication.EnterPlaymode();
        }
        static void Changed(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && UnityEditor.SessionState.GetBool("Kongjwi.Validate", false))
            {
                UnityEditor.SessionState.SetBool("Kongjwi.Validate", false);
                new GameObject("Validation runner").AddComponent<KongjwiValidationRunner>();
            }
        }
    }
    public sealed class KongjwiValidationRunner : MonoBehaviour
    {
        readonly List<string> checks = new List<string>();
        bool errors;
        void OnEnable() { Application.logMessageReceived += Log; }
        void OnDisable() { Application.logMessageReceived -= Log; }
        void Log(string condition, string trace, LogType type)
        {
            if (trace.Contains("UnityEditor.Search.SearchDatabase")) { checks.Add("EDITOR NOTE Unity editor search indexing exception (outside game code)"); return; }
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert) errors = true;
        }
        void Check(bool pass, string detail) { checks.Add((pass ? "PASS " : "FAIL ") + detail); if (!pass) errors = true; Debug.Log(checks[checks.Count - 1]); }
        IEnumerator Start()
        {
            ProgressStore.ValidationMode = true;
            yield return null; yield return null;
            var session = FindAnyObjectByType<GameSession>();
            Check(session && session.Character && session.stages.Length >= 5, "Scene references and five stages");
            Check(BalanceSettings.Stars(0) == 0 && BalanceSettings.Stars(20) == 1 && BalanceSettings.Stars(50) == 2 && BalanceSettings.Stars(90) == 3, "Star thresholds including empty water");
            var s = session.Character.settings; Check(s.Stride(.2f) < s.Stride(1), "Continuous input interval changes stride");
            session.input.automation = true; session.Begin();
            Time.timeScale = 12;
            float end = Time.time + 3;
            while (Time.time < end && session.State == Kongjwi.SessionState.Playing) yield return new WaitForFixedUpdate();
            Check(session.State == Kongjwi.SessionState.Playing && session.Character.transform.position.y > .8f, "Standing remains playable for 3 seconds");
            var toad = FindAnyObjectByType<ToadObstacle>();
            toad.transform.position = new Vector3(session.Character.leftFoot.body.position.x, .16f, 0);
            Physics2D.SyncTransforms(); yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Check(toad.Launched && toad.body.linearVelocity.y > 0, "Physical foot/toad collision launches toad and applies trip impulse");
            float recoveryEnd = Time.time + 3;
            while (Time.time < recoveryEnd && session.State == Kongjwi.SessionState.Playing)
            {
                float center = (session.Character.leftFoot.body.position.x + session.Character.rightFoot.body.position.x) * .5f;
                float lean = -Mathf.Clamp((center - session.Character.CenterOfMass.x) * 2 - session.Character.body.linearVelocity.x * .65f, -.25f, .4f);
                session.input.automationUpper = -lean * Mathf.Rad2Deg / s.maximumControlLean;
                yield return new WaitForFixedUpdate();
            }
            Check(session.State == Kongjwi.SessionState.Playing, "Two-foot balance can recover after a toad impact");
            session.LoadStage(0, true); yield return null; yield return null; session.Begin(); Time.timeScale = 12;
            session.Character.leftFoot.Swing(new Vector2(session.Character.leftFoot.body.position.x, .8f), .1f, .15f);
            yield return new WaitForSeconds(.15f);
            Check(!session.Character.leftFoot.Grounded && session.Character.SupportCount <= 1, "An airborne foot provides no ghost support");
            session.LoadStage(0, true); yield return null; yield return null; session.Begin(); Time.timeScale = 12;
            session.Character.leftFoot.ResetFoot(new Vector2(-10, -5)); session.Character.rightFoot.ResetFoot(new Vector2(-11, -5));
            session.Character.body.position = new Vector2(2, .35f);
            float fallLimit = Time.time + 6;
            while (session.State == Kongjwi.SessionState.Playing && Time.time < fallLimit) yield return new WaitForFixedUpdate();
            Check(session.State != Kongjwi.SessionState.Playing, "Actual body-ground collision causes a fall");
            for (int stage = 0; stage < 5; stage++)
            {
                session.LoadStage(stage, true); yield return null; yield return null;
                session.input.automation = true; session.Begin(); Time.timeScale = 12;
                int side = 0; float next = Time.time; float limit = Time.time + 65; float start = session.Character.transform.position.x;
                while (session.State == Kongjwi.SessionState.Playing && Time.time < limit)
                {
                    var body = session.Character.body;
                    var stance = side == 0 ? session.Character.rightFoot : session.Character.leftFoot;
                    float desiredX = stance.body.position.x + .04f;
                    if (session.Character.Walking) desiredX = (session.Character.leftFoot.Grounded ? session.Character.leftFoot : session.Character.rightFoot).body.position.x + .03f;
                    float desiredLean = -Mathf.Clamp((desiredX - session.Character.CenterOfMass.x) * 2 - body.linearVelocity.x * .65f, -.25f, .4f) * Mathf.Rad2Deg;
                    session.input.automationUpper = Mathf.Clamp(-desiredLean / s.maximumControlLean, -1, 1);
                    if (!session.Character.Walking && Time.time >= next && session.Character.CenterOfMass.x > stance.body.position.x - .12f && Mathf.Abs(body.angularVelocity) < 70)
                    {
                        var foot = side == 0 ? session.Character.leftFoot : session.Character.rightFoot;
                        var other = side == 0 ? session.Character.rightFoot : session.Character.leftFoot;
                        float interval = -1;
                        foreach (float candidate in new[] { .65f, .9f, 1.15f, 1.3f, .5f, .2f, .05f })
                        {
                            float targetX = Mathf.Clamp(other.body.position.x + s.Stride(candidate) + Mathf.Max(0, body.linearVelocity.x) * s.landingPrediction, session.Character.Hip.x + .05f, session.Character.Hip.x + s.maxFootReach);
                            bool toadLanding = false;
                            foreach (var obstacle in FindObjectsByType<ToadObstacle>()) if (!obstacle.Launched && Mathf.Abs(obstacle.transform.position.x - targetX) < .44f) toadLanding = true;
                            if (!toadLanding && foot.TestGround(new Vector2(targetX, session.Character.Hip.y - s.legLength), out var point) && ClearArc(foot, point, s, candidate)) { interval = candidate; break; }
                        }
                        if (interval >= 0 && session.Character.RequestStepForTest(side, interval)) { side = 1 - side; next = Time.time + .55f; }
                        else next = Time.time + .1f;
                    }
                    yield return new WaitForFixedUpdate();
                }
                Check(session.State == Kongjwi.SessionState.Cleared, $"Stage {stage + 1} completion: state={session.State}, x={session.Character.body.position.x:0.00}, y={session.Character.body.position.y:0.00}, angle={session.Character.body.rotation:0.0}, left={session.Character.leftFoot.body.position}/{session.Character.leftFoot.Grounded}, right={session.Character.rightFoot.body.position}/{session.Character.rightFoot.Grounded}");
            }
            session.LoadStage(4, true); yield return null; yield return null; session.Begin(); session.Fall("Validation");
            yield return new WaitForSeconds(1.5f);
            Check(session.Swapped && session.State == Kongjwi.SessionState.Failed, "Final-stage first fall swaps roles");
            session.Retry(); yield return null; session.Begin(); session.Fall("Validation"); yield return new WaitForSeconds(1.5f);
            Check(!session.Swapped && session.Falls == 2, "Final-stage second fall restores roles");
            session.LoadStage(0, true); yield return null; session.Begin(); session.Character.water.SetRemainingForValidation(0); session.Complete();
            Check(session.State == Kongjwi.SessionState.Cleared && session.ResultStars == 0, "Empty water clears with zero stars");
            session.LoadStage(0, true); yield return null; session.Begin(); session.Pause(); Check(Time.timeScale == 0 && session.State == Kongjwi.SessionState.Paused, "Pause"); session.TogglePause(); Check(Time.timeScale == 1, "Resume");
            Time.timeScale = 1; session.LoadStage(0, true); yield return null; yield return null;
            Capture("Logs/ScenePreview.png");
            File.WriteAllLines("Logs/Validation.txt", checks);
            Debug.Log(errors ? "KONGJWI_VALIDATION_FAILED" : "KONGJWI_VALIDATION_OK");
            EditorApplication.Exit(errors ? 2 : 0);
        }
        void Capture(string path)
        {
            var cam = Camera.main; var rt = new RenderTexture(1440, 900, 24); cam.targetTexture = rt; cam.Render();
            var old = RenderTexture.active; RenderTexture.active = rt; var image = new Texture2D(1440, 900, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1440, 900), 0, 0); image.Apply(); File.WriteAllBytes(path, image.EncodeToPNG()); RenderTexture.active = old; cam.targetTexture = null; Destroy(image); Destroy(rt);
        }
        bool ClearArc(FootMotor foot, Vector2 target, BalanceSettings settings, float interval)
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
    }
}



