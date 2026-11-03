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
    public static class FootingTrialValidation
    {
        static FootingTrialValidation()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !UnityEditor.SessionState.GetBool("Kongjwi.FootingTrial", false)) return;
                UnityEditor.SessionState.SetBool("Kongjwi.FootingTrial", false);
                new GameObject("Footing trial validation").AddComponent<FootingTrialRunner>();
            };
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Kongjwi/Scenes/Main.unity");
            UnityEditor.SessionState.SetBool("Kongjwi.FootingTrial", true);
            EditorApplication.EnterPlaymode();
        }
    }
    public sealed class FootingTrialRunner : MonoBehaviour
    {
        readonly List<string> report = new List<string>();
        bool failed;
        void Check(bool pass, string name) { report.Add((pass ? "PASS " : "FAIL ") + name); failed |= !pass; Debug.Log(report[report.Count - 1]); }
        IEnumerator Reset(GameSession session)
        {
            session.LoadStage(0, true); yield return null; yield return null;
            session.input.automation = true; session.input.automationUpper = 0;
            session.Begin(); Time.timeScale = 8;
        }
        IEnumerator Start()
        {
            ProgressStore.ValidationMode = true; yield return null; yield return null;
            var session = FindAnyObjectByType<GameSession>();
            Check(session && session.Character && session.stages.Length == 5, "Existing scene, prefab and five stage references remain connected");
            yield return Reset(session);
            yield return new WaitForSeconds(1);
            Check(session.State == Kongjwi.SessionState.Playing, "Initial two-foot standing remains playable");
            session.input.automationUpper = 1; yield return new WaitForSeconds(.12f);
            float a0 = session.Character.body.rotation;
            session.input.automationUpper = 0; yield return new WaitForSeconds(.10f);
            Check(session.Character.body.rotation < a0 - .2f, $"Release retains angular momentum: {a0:0.0} -> {session.Character.body.rotation:0.0} deg");
            yield return Reset(session);
            session.Character.leftFoot.ResetFoot(new Vector2(1.8f, .12f));
            session.Character.rightFoot.ResetFoot(new Vector2(1, .12f));
            session.Character.RequestStep(1); yield return new WaitForFixedUpdate();
            Check(session.Character.WaitingForWeightTransfer && !session.Character.Walking, "Next foot waits while weight is behind the stance foot");
            session.Character.body.position = new Vector2(1.8f, 1.8f); session.Character.body.linearVelocity = Vector2.zero;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Check(session.Character.rightFoot.Swinging && session.Character.rightFoot.body.bodyType == RigidbodyType2D.Dynamic, "Transferred weight releases queued input; moving foot uses actual dynamic physics");
            session.Character.RequestStep(0); session.Character.RequestStep(1);
            Check(session.Character.PendingFoot == 1 && session.Character.rightFoot.Swinging, "Latest queued foot input replaces older reservation without interrupting the active step");
            yield return Reset(session);
            int nextSide = 0, completedSteps = 0; bool wasSwinging = false;
            float deadline = Time.time + 45, requestAfter = Time.time + .12f, controlAfter = 0;
            float startX = session.Character.body.position.x;
            while (session.State == Kongjwi.SessionState.Playing && Time.time < deadline && completedSteps < 8)
            {
                var actor = session.Character; var body = actor.body; var settings = actor.settings;
                var stance = nextSide == 0 ? actor.rightFoot : actor.leftFoot;
                float targetX = stance.body.position.x + .025f;
                if (actor.Walking) targetX = (actor.leftFoot.Grounded ? actor.leftFoot : actor.rightFoot).body.position.x + .025f;
                float desiredLean = -Mathf.Clamp((targetX - actor.CenterOfMass.x) * 1.2f - body.linearVelocity.x * .7f, -.15f, .18f);
                float angle = Mathf.DeltaAngle(0, body.rotation) * Mathf.Deg2Rad;
                float torque = (angle - desiredLean) * 120 + body.angularVelocity * Mathf.Deg2Rad * 25;
                if (Time.time >= controlAfter) { session.input.automationUpper = Mathf.Abs(torque) < 1.5f ? 0 : Mathf.Sign(torque); controlAfter = Time.time + .1f; }
                if (wasSwinging && !actor.Walking) { if (actor.leftFoot.Grounded && actor.rightFoot.Grounded) completedSteps++; requestAfter = Time.time + .12f; }
                wasSwinging = actor.Walking;
                if (!actor.Walking && Time.time >= requestAfter && Mathf.Abs(body.angularVelocity) < 60)
                {
                    if (actor.RequestStepForTest(nextSide, .35f)) { nextSide = 1 - nextSide; wasSwinging = true; }
                }
                yield return new WaitForFixedUpdate();
            }
            Check(session.State == Kongjwi.SessionState.Playing && completedSteps >= 6 && session.Character.body.position.x > startX + 1.5f,
                $"Coordinated flat-ground steps: steps={completedSteps}, x={session.Character.body.position.x:0.00}, y={session.Character.body.position.y:0.00}, angle={session.Character.body.rotation:0.0}, state={session.State}, L={session.Character.leftFoot.body.position}/{session.Character.leftFoot.Grounded}, R={session.Character.rightFoot.body.position}/{session.Character.rightFoot.Grounded}");
            Check(BalanceSettings.Stars(0) == 0 && BalanceSettings.Stars(40) == 2 && BalanceSettings.Stars(80) == 3, "Existing water-star rules unchanged");
            session.LoadStage(4, true); yield return null; session.Begin(); session.Fall("Validation"); yield return new WaitForSeconds(1.5f);
            Check(session.Swapped, "Final-stage role swap unchanged");
            session.LoadStage(0, true); yield return null; session.Begin(); session.Character.water.SetRemainingForValidation(0); session.Complete();
            Check(session.State == Kongjwi.SessionState.Cleared && session.ResultStars == 0, "Empty water still clears");
            Directory.CreateDirectory("Logs"); File.WriteAllLines("Logs/FootingTrial.txt", report);
            Debug.Log(failed ? "KONGJWI_FOOTING_TRIAL_FAILED" : "KONGJWI_FOOTING_TRIAL_OK");
            EditorApplication.Exit(failed ? 2 : 0);
        }
    }
}
