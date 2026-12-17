using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Kongjwi
{
    // 평소에는 꺼져 있다. 시연 영상용: 사람처럼 키를 눌러 길을 걷고, 원하면 화면과 소리를 녹화한다.
    //   Kongjwi.exe -kongjwi-play <폴더> -kongjwi-stages 2,10 [-kongjwi-record] [-kongjwi-size 1280x720]
    // 사람 흉내: 화면을 0.1초쯤 늦게 보고 반응하고, 키는 누르거나 떼기만 하며(0/1), 박자와 누르는 길이가 매번 조금씩 다르다.
    public sealed class HumanPlayDemo : MonoBehaviour
    {
        string folder; bool record; int width = 1280, height = 720; int[] stageList = { 2 };
        int seed = 5;
        System.Random rng;
        StreamWriter log;
        GameSession session; GameHud hud;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfRequested()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-kongjwi-play");
            if (index < 0 || index + 1 >= args.Length) return;
            var demo = new GameObject("Human play demo").AddComponent<HumanPlayDemo>();
            demo.folder = args[index + 1];
            demo.record = Array.IndexOf(args, "-kongjwi-record") >= 0;
            int s = Array.IndexOf(args, "-kongjwi-stages");
            if (s >= 0 && s + 1 < args.Length) demo.stageList = Array.ConvertAll(args[s + 1].Split(','), int.Parse);
            int sd = Array.IndexOf(args, "-kongjwi-seed");
            if (sd >= 0 && sd + 1 < args.Length) demo.seed = int.Parse(args[sd + 1]);
            int size = Array.IndexOf(args, "-kongjwi-size");
            if (size >= 0 && size + 1 < args.Length)
            {
                var parts = args[size + 1].Split('x');
                if (parts.Length == 2 && int.TryParse(parts[0], out int w) && int.TryParse(parts[1], out int h)) { demo.width = w; demo.height = h; }
            }
        }

        void Log(string line) { log?.WriteLine($"{Time.time:0.00} {line}"); log?.Flush(); }
        float Jitter(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        IEnumerator Wait(float seconds) { float end = Time.time + seconds; while (Time.time < end) yield return null; }

        IEnumerator Start()
        {
            rng = new System.Random(seed);
            Directory.CreateDirectory(folder);
            log = new StreamWriter(Path.Combine(folder, "PlayLog.txt"));
            ProgressStore.ValidationMode = true; // 진짜 진행 기록은 건드리지 않는다.
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            for (int i = 0; i < 20; i++) yield return null;
            session = FindAnyObjectByType<GameSession>(); hud = FindAnyObjectByType<GameHud>();
            session.freeStageSelectForTesting = true;
            if (record) StartRecording();
            yield return Wait(2.2f);                      // 첫 화면을 잠깐 구경
            hud.ShowingStagePicker = true; session.sound.Play(GameSound.Click);
            yield return Wait(1.6f);
            var results = new List<string>();
            foreach (int stage in stageList)
            {
                if (session.State != SessionState.Menu) { session.ShowMenu(); hud.ShowingStagePicker = true; yield return Wait(1.2f); }
                session.SelectStage(stage); session.sound.Play(GameSound.Click);
                yield return PlayStage(stage, results);
                yield return Wait(3.2f);                  // 결과 화면 감상
            }
            File.WriteAllLines(Path.Combine(folder, "PlayResult.txt"), results);
            if (record) yield return StopRecording();
            log.Close();
            Application.Quit(0);
        }

        IEnumerator PlayStage(int stage, List<string> results)
        {
            while (session.Loading) yield return null;
            yield return Wait(Jitter(.9f, 1.3f));
            session.MarkReady(1); yield return Wait(Jitter(.35f, .6f)); session.MarkReady(2);
            while (session.State == SessionState.Ready) yield return null;
            int attempts = 1;
            float limit = Time.time + 600;
            while (Time.time < limit)
            {
                yield return Walk();
                if (session.State == SessionState.Cleared) break;
                if (session.State == SessionState.Playing) session.Fall("힘들어서 주저앉음");
                // 넘어지면 다시 하기
                while (session.State == SessionState.Falling) yield return null;
                yield return Wait(Jitter(1.2f, 1.8f));
                attempts++; Log($"retry {attempts}");
                session.Retry();
                while (session.Loading) yield return null;
                yield return Wait(Jitter(.5f, .8f));
                session.ReadyAll();
                while (session.State == SessionState.Ready) yield return null;
            }
            string result = $"stage {stage + 1}: {session.State} attempts={attempts} stars={session.ResultStars} water={session.Character.water.Remaining:0}";
            Log(result); results.Add(result);
        }

        // ------------------------------------------------------------ 걷기
        struct Seen { public float time, angle, spin, comX, vx; }
        readonly Queue<Seen> seen = new Queue<Seen>();
        int upperKey;          // -1 왼쪽(A) 누름, 0 뗌, 1 오른쪽(D) 누름
        float upperKeyUntil;   // 손가락은 한 번 누르면 잠깐은 그대로
        float footReadyAt;
        int nextSide;

        IEnumerator Walk()
        {
            var ch = session.Character; var input = session.input;
            input.automation = true; input.automationUpper = 0; upperKey = 0;
            seen.Clear(); nextSide = 0; footReadyAt = Time.time + Jitter(.2f, .4f); stuckSince = Time.time; holdingSide = -1;
            float reaction = Jitter(.09f, .13f);
            float giveUp = Time.time + 400;
            while ((session.State == SessionState.Playing || session.State == SessionState.Paused) && Time.time < giveUp)
            {
                var body = ch.body;
                seen.Enqueue(new Seen { time = Time.time, angle = Mathf.DeltaAngle(0, body.rotation), spin = body.angularVelocity, comX = ch.CenterOfMass.x, vx = body.linearVelocity.x });
                // 사람의 눈: 조금 전 모습만 보인다.
                while (seen.Count > 1 && seen.Peek().time < Time.time - reaction) seen.Dequeue();
                var view = seen.Peek();
                Upper(ch, input, view);
                Legs(ch, input, view);
                yield return null;
            }
            input.AutomationRelease(0); input.AutomationRelease(1); input.automationUpper = 0;
        }

        // 1P: 몸이 발 위에 오도록 A/D를 누르거나 뗀다.
        void Upper(BalanceCharacter ch, CoopInput input, Seen view)
        {
            if (Time.time < upperKeyUntil) return;
            var support = ch.leftFoot.Grounded && ch.rightFoot.Grounded
                ? (ch.leftFoot.body.position.x + ch.rightFoot.body.position.x) * .5f
                : (ch.leftFoot.Grounded ? ch.leftFoot : ch.rightFoot).body.position.x;
            float desiredLean = Mathf.Clamp((support + .1f - view.comX) * 2 - view.vx * .6f, -.25f, .4f) * Mathf.Rad2Deg; // 앞(+)으로 기울이고 싶은 각
            float lean = -view.angle;                      // 화면 오른쪽(앞)으로 기운 각
            float error = desiredLean - lean + view.spin * .12f;
            int want = error > 4 ? 1 : error < -4 ? -1 : 0;
            if (want != upperKey && Mathf.Abs(error) < 7 && upperKey != 0) want = 0;
            if (want != upperKey)
            {
                upperKey = want; input.automationUpper = want;
                upperKeyUntil = Time.time + (want == 0 ? Jitter(.05f, .1f) : Jitter(.08f, .16f));
            }
        }

        // 2P: 왼발, 오른발 번갈아. 앞이 구멍이거나 두꺼비면 더 꾹(길게) 누른다.
        void Legs(BalanceCharacter ch, CoopInput input, Seen view)
        {
            if (holdingSide >= 0)
            {
                if (Time.time >= holdUntil) { input.AutomationRelease(holdingSide); holdingSide = -1; footReadyAt = Time.time + Jitter(.08f, .16f); }
                return;
            }
            if (Time.time < footReadyAt || ch.Walking) return;
            var stance = nextSide == 0 ? ch.rightFoot : ch.leftFoot;
            string why = !stance.Grounded ? "stance in air" : Mathf.Abs(view.spin) > 80 ? "spinning" : Mathf.Abs(view.angle) > 18 ? "tilted" : view.comX < stance.body.position.x - .25f ? "body behind" : null;
            float hold = why == null ? PickHold(ch, nextSide) : -1;
            // 한참 망설였으면 사람처럼 일단 한 발 크게 내딛는다.
            if (why == null && hold < 0 && Time.time > stuckSince + 2.5f) hold = Jitter(.3f, .4f);
            if (why == null && hold < 0) why = "no landing";
            if (why != null)
            {
                if (Time.time > nextWhyLog) { Log($"wait {why} angle={view.angle:0.0} spin={view.spin:0} com={view.comX:0.00} L={ch.leftFoot.body.position} R={ch.rightFoot.body.position}"); nextWhyLog = Time.time + 1; }
                // 오래 막히면 사람처럼 반대발로 바꿔 본다.
                if (Time.time > stuckSince + 1.2f && Time.time < stuckSince + 1.3f) nextSide = 1 - nextSide;
                return;
            }
            stuckSince = Time.time;
            input.AutomationPress(nextSide);
            holdingSide = nextSide; holdUntil = Time.time + hold;
            Log($"step {(nextSide == 0 ? "L" : "R")} hold={hold:0.00} x={ch.body.position.x:0.00} angle={view.angle:0.0}");
            nextSide = 1 - nextSide;
        }
        int holdingSide = -1; float holdUntil, nextWhyLog, stuckSince;

        float PickHold(BalanceCharacter ch, int side)
        {
            var s = ch.settings;
            var other = side == 0 ? ch.rightFoot : ch.leftFoot;
            var foot = side == 0 ? ch.leftFoot : ch.rightFoot;
            // 평소엔 짧게 톡톡, 필요하면 길게. 사람 손이라 매번 조금씩 다르다.
            float normal = Jitter(.1f, .2f);
            foreach (float baseHold in new[] { normal, .26f, .34f, .42f, .05f, 0f })
            {
                float hold = Mathf.Clamp(baseHold + Jitter(-.02f, .02f), 0, .45f);
                float stride = ch.HoldStride(Mathf.Min(hold, s.holdFullSeconds));
                if (!ch.LandingFor(side, stride, out var point)) continue;
                if (point.x < other.body.position.x - .05f) continue;
                if (!Solid(foot, point.x)) continue;
                if (ToadNear(point.x)) continue;
                // 발이 지나가는 길에 구멍이 있으면 그 너머까지 가야 한다(위에서 확인됨). 착지 뒤 다음 발도 디딜 곳이 있는지 살짝 본다.
                return hold;
            }
            return -1;
        }
        static bool Solid(FootMotor foot, float x)
        {
            for (float dx = -.14f; dx <= .14f; dx += .07f)
            {
                if (!foot.TestGround(new Vector2(x + dx, 1.5f), out var p) || p.y < -.2f) return false;
            }
            return true;
        }
        static bool ToadNear(float x)
        {
            // 두꺼비 실제 몸(충돌 상자) 양옆으로 발 반지름 + 여유만큼만 피한다.
            foreach (var toad in FindObjectsByType<ToadObstacle>())
            {
                if (toad.Launched) continue;
                var b = toad.hitbox ? toad.hitbox.bounds : new Bounds(toad.transform.position, new Vector3(.3f, .24f, 0));
                if (x > b.min.x - .2f && x < b.max.x + .2f) return true;
            }
            return false;
        }

        // ------------------------------------------------------------ 녹화
        // 매 프레임을 30fps로 그림 파일로 남기고, 소리는 AudioRenderer로 같은 시간만큼 받아 WAV로 쓴다.
        const int Fps = 30;
        int frame, tick;
        bool recording;
        readonly List<float> audio = new List<float>();
        void StartRecording()
        {
            Directory.CreateDirectory(Path.Combine(folder, "frames"));
            Time.captureFramerate = Fps;
            AudioRenderer.Start();
            recording = true;
            StartCoroutine(CaptureLoop());
        }
        IEnumerator CaptureLoop()
        {
            var end = new WaitForEndOfFrame();
            while (recording)
            {
                yield return end;
                tick++;
                if (tick > 0)
                {
                    var shot = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder, "frames", $"f{frame:00000}.jpg"), shot.EncodeToJPG(92));
                    Destroy(shot);
                    frame++;
                }
                int count = AudioRenderer.GetSampleCountForCaptureFrame();
                if (count > 0)
                {
                    int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
                    using (var buffer = new Unity.Collections.NativeArray<float>(count * channels, Unity.Collections.Allocator.Temp))
                    {
                        AudioRenderer.Render(buffer);
                        audio.AddRange(buffer);
                    }
                }
            }
        }
        IEnumerator StopRecording()
        {
            recording = false; yield return null; yield return null;
            AudioRenderer.Stop();
            Time.captureFramerate = 0;
            int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            WriteWav(Path.Combine(folder, "audio.wav"), audio, AudioSettings.outputSampleRate, channels);
            File.WriteAllText(Path.Combine(folder, "RecordInfo.txt"), $"frames={frame} fps={Fps} rate={AudioSettings.outputSampleRate} channels={channels} samples={audio.Count}");
        }
        static void WriteWav(string path, List<float> data, int rate, int channels)
        {
            using (var w = new BinaryWriter(File.Create(path)))
            {
                int bytes = data.Count * 2;
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + bytes); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16); w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
                w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (float v in data) w.Write((short)Mathf.Clamp(v * 32767, -32768, 32767));
            }
        }
    }
}
