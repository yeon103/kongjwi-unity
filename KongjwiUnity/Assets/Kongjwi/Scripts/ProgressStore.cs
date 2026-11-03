using UnityEngine;

namespace Kongjwi
{
    public static class ProgressStore
    {
        public static bool ValidationMode;
        static string Prefix => ValidationMode ? "Kongjwi.Validation.v1." : "Kongjwi.Unity.v1.";
        public static int Unlocked => PlayerPrefs.GetInt(Prefix + "unlocked", 0);
        public static int Best(string id) => PlayerPrefs.GetInt(Prefix + id, -1);
        public static void Save(StageDefinition stage, int index, int stars, int stageCount)
        {
            PlayerPrefs.SetInt(Prefix + stage.stageId, Mathf.Max(Best(stage.stageId), stars));
            PlayerPrefs.SetInt(Prefix + "unlocked", Mathf.Max(Unlocked, Mathf.Min(stageCount - 1, index + 1)));
            PlayerPrefs.Save();
        }
    }
}
