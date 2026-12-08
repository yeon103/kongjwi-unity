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
            Check(session && session.Character && session.stages.Length >= 5, "Existing scene, prefab and five stage references remain connected");
            Check(session.State == Kongjwi.SessionState.Menu && !session.Character.Active, "Game opens on a separate title menu");
            Check(session.stageLayouts.Length == 5 && session.stageLayouts[4] && !session.stageLayouts[4].activeSelf
                && session.GetComponent<GameHud>().editableUi.Find("Fall/Retry"), "Scene stores five editable stage layouts and a fall UI in the hierarchy");
            UserCharacterArt.SolveLeg(Vector2.zero, new Vector2(3,-4), .84f, out var knee, out var ankle);
            Check(Mathf.Abs(knee.magnitude - .84f) < .001f && Mathf.Abs(Vector2.Distance(knee,ankle) - .84f) < .001f,
                "Leg artwork caps both segments at their authored length even when a physics foot is far away");
            Vector2 closeFoot = new Vector2(.28f,-.42f);
            UserCharacterArt.SolveLeg(Vector2.zero, closeFoot, .84f, out knee, out ankle);
            Check(Vector2.Distance(ankle,closeFoot)<.001f && Vector2.Angle(knee,ankle-knee)<40,
                "A close lifted foot stays aligned without a right-angle knee fold");
            bool allStagesSelectable = true;
            for (int index = 0; index < session.stages.Length; index++)
            {
                session.ShowMenu();
                session.SelectStage(index);
                allStagesSelectable &= session.StageIndex == index && session.State == Kongjwi.SessionState.Ready;
                yield return null;
            }
            Check(allStagesSelectable, "All five stages can be entered directly from the test menu");
            session.Begin(); session.Pause(); session.ShowMenu();
            Check(Time.timeScale == 1 && !session.Character.Active, "Returning from pause to the menu stops the character and restores time scale");
            yield return Reset(session);
            yield return new WaitForSeconds(1);
            Check(session.State == Kongjwi.SessionState.Playing, "Initial two-foot standing remains playable");
            session.input.automationUpper = 1; yield return new WaitForSeconds(.12f);
            float a0 = session.Character.body.rotation;
            session.input.automationUpper = 0; yield return new WaitForSeconds(.10f);
            Check(session.Character.body.rotation < a0 - .2f, $"Release retains angular momentum: {a0:0.0} -> {session.Character.body.rotation:0.0} deg");
            float beforeCounter = session.Character.body.angularVelocity;
            session.input.automationUpper = -1; yield return new WaitForSeconds(.08f);
            Check(session.Character.body.angularVelocity > beforeCounter + 5, "Opposite upper-body input brakes the existing rotation");
            yield return Reset(session);
            session.Character.leftFoot.ResetFoot(new Vector2(1.8f, .12f));
            session.Character.rightFoot.ResetFoot(new Vector2(1, .12f));
            session.Character.RequestStep(1); yield return new WaitForFixedUpdate();
            Check(session.Character.rightFoot.Swinging, "Off-center weight does not silently block a requested step");
            Check(session.Character.leftFoot.body.bodyType == RigidbodyType2D.Dynamic && session.Character.rightFoot.body.bodyType == RigidbodyType2D.Dynamic, "Both planted and moving feet use dynamic contact physics");
            yield return Reset(session);
            session.Character.body.position = new Vector2(1, 5);
            session.Character.body.linearVelocity = Vector2.zero; session.Character.body.angularVelocity = 0;
            session.input.automationUpper = 1;
            yield return new WaitForSeconds(.2f);
            Check(session.Character.SupportCount == 0 && Mathf.Abs(session.Character.body.linearVelocity.x) < .03f && Mathf.Abs(session.Character.body.angularVelocity) < .1f && session.Character.body.linearVelocity.y < -1.5f,
                "Unsupported body free-falls; A/D cannot create aerial propulsion or balance torque");
            yield return Reset(session);
            session.Character.leftFoot.ResetFoot(new Vector2(1, .12f)); session.Character.rightFoot.ResetFoot(new Vector2(1.1f, .12f));
            session.Character.body.position = new Vector2(1.7f, 1.8f); session.Character.body.linearVelocity = Vector2.zero;
            yield return new WaitForSeconds(2.5f);
            Check(session.State != Kongjwi.SessionState.Playing, "Weight outside a narrow support base topples without automatic upright recovery");
            yield return Reset(session); yield return new WaitForSeconds(.2f);
            float plantedX = session.Character.leftFoot.body.position.x;
            session.Character.leftFoot.body.AddForce(Vector2.right * 2.5f, ForceMode2D.Impulse);
            yield return new WaitForSeconds(.12f);
            Check(session.Character.leftFoot.body.position.x > plantedX + .025f, $"Planted foot yields to a lateral impulse instead of snapping back to a fixed anchor: dx={session.Character.leftFoot.body.position.x-plantedX:0.000}");
            yield return Reset(session);
            var quickActor = session.Character;
            float quickStartX = quickActor.leftFoot.body.position.x;
            quickActor.RequestStep(0);
            quickActor.RequestStep(1);
            quickActor.RequestStep(0);
            Check(quickActor.PendingFoot == 1 && quickActor.PendingCount == 2 && quickActor.LastFoot == 0,
                "Alternating presses during a swing are buffered in order instead of dropped");
            quickActor.RequestStep(0);
            Check(quickActor.PendingCount == 2, "A bounce on the same key right away counts as one press");
            float quickDeadline = Time.time + 2;
            bool heldBothFeet = false;
            float contactTime = -1;
            while (quickActor.LastFoot == 0 && session.State == Kongjwi.SessionState.Playing && Time.time < quickDeadline)
            {
                heldBothFeet |= quickActor.leftFoot.Grounded && quickActor.rightFoot.Grounded && quickActor.PendingFoot == 1;
                if (heldBothFeet && contactTime < 0) contactTime = Time.fixedTime;
                yield return new WaitForFixedUpdate();
            }
            Check(heldBothFeet, "A queued step keeps both feet down briefly after landing");
            Check(contactTime >= 0 && quickActor.LastFoot == 1 && Time.fixedTime - contactTime < .075f,
                $"A clean landing releases the queued input before the former fixed delay: {Time.fixedTime - contactTime:0.000}s");
            Check(quickActor.LastFoot == 1 && quickActor.leftFoot.Grounded && quickActor.leftFoot.body.position.x > quickStartX
                && quickActor.PendingCount <= 1 && (quickActor.settings.strideFromLean || Mathf.Approximately(quickActor.LastStride, quickActor.settings.QueuedStride)),
                $"Rapid alternating presses take a short buffered step after contact: stride={quickActor.LastStride:0.00}");
            float[] wobbleScores = new float[2];
            float configuredAssist = session.Character.settings.balanceAssist;
            for (int assistMode = 0; assistMode < 2; assistMode++)
            {
                yield return Reset(session);
                var actor = session.Character;
                actor.settings.balanceAssist = assistMode;
                actor.leftFoot.ResetFoot(new Vector2(.65f, .12f));
                actor.rightFoot.ResetFoot(new Vector2(1.35f, .12f));
                actor.body.position = new Vector2(1, 1.78f);
                actor.body.rotation = 8;
                actor.body.linearVelocity = Vector2.zero;
                actor.body.angularVelocity = 25;
                float until = Time.time + 2;
                while (Time.time < until && session.State == Kongjwi.SessionState.Playing)
                {
                    wobbleScores[assistMode] += (Mathf.Abs(Mathf.DeltaAngle(0, actor.body.rotation)) + Mathf.Abs(actor.body.angularVelocity) * .2f) * Time.fixedDeltaTime;
                    yield return new WaitForFixedUpdate();
                }
                if (session.State != Kongjwi.SessionState.Playing) wobbleScores[assistMode] += 1000;
                if (assistMode == 1) Check(session.State == Kongjwi.SessionState.Playing, "Small grounded wobble remains standing while upper-body keys are released");
            }
            session.Character.settings.balanceAssist = configuredAssist;
            Check(wobbleScores[1] < wobbleScores[0] * .85f, $"Neutral-key wobble burden decreases with assist: off={wobbleScores[0]:0.0}, on={wobbleScores[1]:0.0}");
            foreach (int direction in new[] { 1, -1 })
            {
            foreach (int recoveryMode in new[] { 1, 0, -1 })
            {
                yield return Reset(session);
                var recoveryActor = session.Character; var recoveryBody = recoveryActor.body;
                recoveryActor.leftFoot.ResetFoot(new Vector2(.65f, .12f));
                recoveryActor.rightFoot.ResetFoot(new Vector2(1.35f, .12f));
                recoveryBody.position = new Vector2(1 + direction * .35f, 1.78f);
                recoveryBody.rotation = -30 * direction;
                recoveryBody.linearVelocity = new Vector2(.6f * direction, 0); recoveryBody.angularVelocity = -65 * direction;
                float recoveryDeadline = Time.time + 6, nextRecoveryControl = Time.time + .25f;
                float peakTilt = 30;
                while (session.State == Kongjwi.SessionState.Playing && Time.time < recoveryDeadline)
                {
                    peakTilt = Mathf.Max(peakTilt, Mathf.Abs(Mathf.DeltaAngle(0, recoveryBody.rotation)));
                    float midpoint = (recoveryActor.leftFoot.body.position.x + recoveryActor.rightFoot.body.position.x) * .5f;
                    float targetLean = -Mathf.Clamp((midpoint-recoveryActor.CenterOfMass.x)*1.3f-recoveryBody.linearVelocity.x*.7f,-.24f,.24f);
                    float recoveryTorque = (Mathf.DeltaAngle(0,recoveryBody.rotation)*Mathf.Deg2Rad-targetLean)*120 + recoveryBody.angularVelocity*Mathf.Deg2Rad*25;
                    if (Time.time >= nextRecoveryControl)
                    {
                        session.input.automationUpper = recoveryMode == 1 ? (Mathf.Abs(recoveryTorque)<8 ? 0 : Mathf.Sign(recoveryTorque)) : recoveryMode == 0 ? 0 : direction;
                        if (recoveryMode == 1 && Time.time >= recoveryDeadline - 1) session.input.automationUpper = 0;
                        nextRecoveryControl = Time.time + .1f;
                    }
                    yield return new WaitForFixedUpdate();
                }
                bool saved = session.State == Kongjwi.SessionState.Playing && Mathf.Abs(Mathf.DeltaAngle(0,recoveryBody.rotation)) < 12 && Mathf.Abs(recoveryBody.angularVelocity)<35 && Mathf.Abs(recoveryBody.linearVelocity.x)<.35f && recoveryActor.SupportCount > 0;
                Check(recoveryMode == 1 ? saved : session.State != Kongjwi.SessionState.Playing,
                    $"Edge recovery direction={direction} mode={recoveryMode} saved={saved} state={session.State} peakTilt={peakTilt:0.0} x={recoveryBody.position.x:0.00} angle={recoveryBody.rotation:0.0} angular={recoveryBody.angularVelocity:0.0}");
            }
            }
            foreach (float stepInterval in new[] { .15f, .35f, .75f })
            {
            yield return Reset(session);
            int nextSide = 0, completedSteps = 0; bool wasSwinging = false;
            float deadline = Time.time + 70, requestAfter = Time.time + .12f, controlAfter = 0;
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
                if (Time.time >= controlAfter) { session.input.automationUpper = Mathf.Abs(torque) < 2 ? 0 : Mathf.Sign(torque); controlAfter = Time.time + .1f; }
                if (wasSwinging && !actor.Walking) { if (actor.leftFoot.Grounded && actor.rightFoot.Grounded) completedSteps++; requestAfter = Time.time + .12f; }
                wasSwinging = actor.Walking;
                if (!actor.Walking && Time.time >= requestAfter && Mathf.Abs(body.angularVelocity) < 60 && actor.CenterOfMass.x >= stance.body.position.x - .1f)
                {
                    if (actor.RequestStepForTest(nextSide, stepInterval)) { nextSide = 1 - nextSide; wasSwinging = true; }
                }
                yield return new WaitForFixedUpdate();
            }
            Check(session.State == Kongjwi.SessionState.Playing && completedSteps >= 6 && session.Character.body.position.x > startX + 1.5f,
                $"Coordinated flat-ground steps interval={stepInterval:0.00}: steps={completedSteps}, x={session.Character.body.position.x:0.00}, y={session.Character.body.position.y:0.00}, angle={session.Character.body.rotation:0.0}, state={session.State}, L={session.Character.leftFoot.body.position}/{session.Character.leftFoot.Grounded}, R={session.Character.rightFoot.body.position}/{session.Character.rightFoot.Grounded}");
            }
            Check(BalanceSettings.Stars(0) == 0 && BalanceSettings.Stars(40) == 2 && BalanceSettings.Stars(80) == 3, "Existing water-star rules unchanged");
            session.LoadStage(4, true); yield return null; session.Begin(); session.Fall("Validation");
            Check(session.State == Kongjwi.SessionState.Falling && session.Character.body.simulated, "Fall animation plays before the result");
            session.Retry();
            Check(session.State == Kongjwi.SessionState.Falling, "Retry input cannot skip the impact animation");
            yield return new WaitForSeconds(1.5f);
            Check(session.Swapped, "Final-stage role swap unchanged");
            Check(session.State == Kongjwi.SessionState.Failed && !session.Character.leftFoot.body.simulated
                && !session.Character.rightFoot.body.simulated, "Fall result holds the completed pose");
            session.LoadStage(0, true); yield return null; session.Begin(); session.Character.water.SetRemainingForValidation(0); session.Complete();
            Check(session.State == Kongjwi.SessionState.Cleared && session.ResultStars == 0, "Empty water still clears");
            Directory.CreateDirectory("Logs"); File.WriteAllLines("Logs/FootingTrial.txt", report);
            Debug.Log(failed ? "KONGJWI_FOOTING_TRIAL_FAILED" : "KONGJWI_FOOTING_TRIAL_OK");
            EditorApplication.Exit(failed ? 2 : 0);
        }
    }
}
