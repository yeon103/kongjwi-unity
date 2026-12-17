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
            hud.ShowForCapture("settings"); yield return Shot("1b-Settings");
            hud.ShowForCapture("wardrobe"); yield return Shot("1c-Wardrobe");
            hud.ShowForCapture("lobby");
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
            // 짐마다 머리에 인 콩쥐 그림 (아기·달걀·국·깨진 독)
            foreach (var kind in new[] { CargoKind.Baby, CargoKind.Eggs, CargoKind.Soup, CargoKind.CrackedJar })
            {
                int index = System.Array.FindIndex(session.stages, s => s && s.cargo == kind);
                if (index < 0) continue;
                session.ShowMenu(); session.SelectStage(index); if (session.State != SessionState.Ready) continue;
                session.Begin(); yield return new WaitForSeconds(1.2f); yield return Shot("Cargo-" + kind);
            }
            // 모양이 바뀌는 옷 입혀 보기. 저장된 옷장 기록은 찍은 뒤 그대로 되돌린다.
            var outfits = new[] { ("u.saekdong", "l.apron", 0), ("u.norigae", "l.flowerskirt", 0), ("u.baeja", "l.straw", 0) };
            string[] keys = { "Kongjwi.Costume.selected.Upper", "Kongjwi.Costume.selected.Lower" };
            var saved = new System.Collections.Generic.Dictionary<string, string>();
            foreach (var k in keys) if (PlayerPrefs.HasKey(k)) saved[k] = PlayerPrefs.GetString(k);
            var grantedNow = new System.Collections.Generic.List<string>();
            int n = 0;
            foreach (var (u, l, stage) in outfits)
            {
                foreach (var id in new[] { u, l }) { var c = CostumeCatalog.Get(id); if (c != null && !CostumeCatalog.Owned(c)) { CostumeCatalog.Grant(id); grantedNow.Add(id); } CostumeCatalog.Select(c); }
                session.ShowMenu(); session.SelectStage(stage); session.Begin(); yield return new WaitForSeconds(1.2f); yield return Shot("Outfit-" + (++n));
            }
            foreach (var id in grantedNow) PlayerPrefs.DeleteKey("Kongjwi.Costume.owned." + id);
            foreach (var k in keys) { if (saved.TryGetValue(k, out var v)) PlayerPrefs.SetString(k, v); else PlayerPrefs.DeleteKey(k); }
            PlayerPrefs.Save();
            File.WriteAllText(Path.Combine(destination, "SmokeResult.txt"), (pass ? "PASS" : "FAIL") + ": Windows player starts, every screen renders, standing physics remains playable.");
            Debug.Log(pass ? "KONGJWI_PLAYER_SMOKE_OK" : "KONGJWI_PLAYER_SMOKE_FAILED"); Application.Quit(pass ? 0 : 2);
        }
    }
}
