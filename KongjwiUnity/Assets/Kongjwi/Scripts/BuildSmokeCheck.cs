using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Kongjwi
{
    // Inactive during normal play. Command-line QA for the exported Windows player.
    public sealed class BuildSmokeCheck : MonoBehaviour
    {
        string destination;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartIfRequested()
        {
            var args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, "-kongjwi-smoke");
            if (index < 0 || index + 1 >= args.Length) return;
            var instance = new GameObject("Build smoke check").AddComponent<BuildSmokeCheck>(); instance.destination = args[index + 1];
        }
        IEnumerator Start()
        {
            Directory.CreateDirectory(destination); Screen.SetResolution(1440, 900, FullScreenMode.Windowed);
            for (int i = 0; i < 30; i++) yield return null;
            var session = FindAnyObjectByType<GameSession>();
            if (!session || !session.Character) { File.WriteAllText(Path.Combine(destination, "SmokeResult.txt"), "FAIL: session initialization"); Application.Quit(2); yield break; }
            ScreenCapture.CaptureScreenshot(Path.Combine(destination, "Menu.png"));
            for (int i = 0; i < 10; i++) yield return null;
            session.Begin(); yield return new WaitForSeconds(1.5f);
            bool pass = session.State == SessionState.Playing && session.Character.body.position.y > .8f;
            ScreenCapture.CaptureScreenshot(Path.Combine(destination, "Gameplay.png"));
            for (int i = 0; i < 20; i++) yield return null;
            File.WriteAllText(Path.Combine(destination, "SmokeResult.txt"), (pass ? "PASS" : "FAIL") + ": Windows player starts, HUD/menu renders, standing physics remains playable.");
            Debug.Log(pass ? "KONGJWI_PLAYER_SMOKE_OK" : "KONGJWI_PLAYER_SMOKE_FAILED"); Application.Quit(pass ? 0 : 2);
        }
    }
}

