using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Kongjwi
{
    // Inactive during normal play. Command-line QA for the exported Windows player:
    //   Kongjwi.exe -kongjwi-smoke <folder> [-kongjwi-size 1920x1080]
    // Walks every screen, saves a capture of each and writes SmokeResult.txt.
    public sealed class BuildSmokeCheck : MonoBehaviour
    {
        string destination;
        int width = 1440, height = 900;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfRequested()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-kongjwi-smoke");
            if (index < 0 || index + 1 >= args.Length) return;
            var instance = new GameObject("Build smoke check").AddComponent<BuildSmokeCheck>(); instance.destination = args[index + 1];
            int size = Array.IndexOf(args, "-kongjwi-size");
            if (size >= 0 && size + 1 < args.Length)
            {
                var parts = args[size + 1].Split('x');
                if (parts.Length == 2 && int.TryParse(parts[0], out int w) && int.TryParse(parts[1], out int h)) { instance.width = w; instance.height = h; }
            }
        }
        IEnumerator Shot(string name)
        {
            yield return null; yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(destination, name + ".png"));
            yield return null; yield return null;
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(destination); Screen.SetResolution(width, height, FullScreenMode.Windowed);
            for (int i = 0; i < 30; i++) yield return null;
            var session = FindAnyObjectByType<GameSession>(); var hud = FindAnyObjectByType<GameHud>();
            if (!session || !session.Character || !hud) { File.WriteAllText(Path.Combine(destination, "SmokeResult.txt"), "FAIL: session initialization"); Application.Quit(2); yield break; }
            bool pass = session.State == SessionState.Menu;
            yield return Shot("1-Title");
            hud.ShowingStagePicker = true; yield return Shot("2-Stages");
            session.SelectStage(0); pass &= session.State == SessionState.Ready; yield return Shot("3-Ready");
            session.Begin(); yield return new WaitForSeconds(1.5f);
            pass &= session.State == SessionState.Playing && session.Character.body.position.y > .8f;
            yield return Shot("4-Play-Standing");
            session.Character.RequestStep(0); yield return new WaitForSeconds(.22f); session.Character.RequestStep(1);
            yield return Shot("5-Play-Stepping");
            session.Notify("발목 잡혔다! 두꺼비는 퇴근!!!");
            yield return new WaitForSeconds(.5f); yield return Shot("6-Play-Toast");
            session.Pause(); yield return Shot("7-Pause"); session.TogglePause();
            session.ShowMenu(); session.SelectStage(3); session.Begin(); yield return new WaitForSeconds(2.4f);
            yield return Shot("8-Play-Wind");
            session.Fall("아이쿠, 콩쥐 꽈당!"); yield return new WaitForSeconds(.7f); yield return Shot("9-Cry");
            yield return new WaitForSeconds(1.2f); pass &= session.State == SessionState.Failed; yield return Shot("10-Fail");
            session.ShowMenu(); session.SelectStage(4); session.Begin(); yield return new WaitForSeconds(.4f);
            session.Fall("구멍에 빠졌어요!"); yield return new WaitForSeconds(2f); pass &= session.Swapped; yield return Shot("11-Fail-Swap");
            session.Retry(); yield return Shot("12-Ready-Swapped");
            session.Begin(); yield return new WaitForSeconds(.6f); yield return Shot("13-Play-Swapped");
            session.ShowMenu(); session.SelectStage(1); session.Begin(); yield return new WaitForSeconds(.3f);
            session.Character.water.SetRemainingForValidation(72); session.Complete();
            pass &= session.State == SessionState.Cleared && session.ResultStars == 3; yield return Shot("14-Clear");
            foreach(float remaining in new[]{0f,20f,40f})
            {
                session.ShowMenu();session.SelectStage(1);session.Begin();
                session.Character.water.SetRemainingForValidation(remaining);session.Complete();
                pass &= session.ResultStars == session.Character.settings.StarsFor(remaining);
                yield return Shot("Clear-"+session.ResultStars+"Stars");
            }
            File.WriteAllText(Path.Combine(destination, "SmokeResult.txt"), (pass ? "PASS" : "FAIL") + ": Windows player starts, every screen renders, standing physics remains playable.");
            Debug.Log(pass ? "KONGJWI_PLAYER_SMOKE_OK" : "KONGJWI_PLAYER_SMOKE_FAILED"); Application.Quit(pass ? 0 : 2);
        }
    }
}
