using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
namespace Kongjwi.Editor
{
    public static class ReadableUiSetup
    {
        [MenuItem("Kongjwi/Apply Readable UI Layout")]
        public static void Run()
        {
            var scene=EditorSceneManager.OpenScene("Assets/Kongjwi/Scenes/Main.unity");
            var hud=Object.FindAnyObjectByType<GameHud>();
            hud.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Kongjwi/Art/Fonts/GowunDodum-Regular.ttf");
            hud.headingFont=AssetDatabase.LoadAssetAtPath<Font>("Assets/Kongjwi/Art/Fonts/Jua-Regular.ttf");
            if(!hud.font || !hud.headingFont)throw new System.InvalidOperationException("UI fonts not imported");
            void Move(string path,Rect rect)
            {
                var target=hud.editableUi.Find(path);
                if(!target)throw new System.InvalidOperationException("Missing editable UI: "+path);
                target.GetComponent<HudLayout>().bounds=rect;
            }
            Move("Title/Title text",new Rect(712,213,540,150));
            Move("Title/Character art",new Rect(104,104,427,685));
            Move("Title/Stage select",new Rect(710,480,550,80));
            Move("Title/Sound",new Rect(714,589,260,60));
            Move("Title/Quit",new Rect(995,589,260,60));
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
            Debug.Log("READABLE_UI_READY");
        }
    }
}
