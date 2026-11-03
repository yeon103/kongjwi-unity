using UnityEngine;

namespace Kongjwi
{
    [CreateAssetMenu(menuName = "Kongjwi/Stage")]
    public sealed class StageDefinition : ScriptableObject
    {
        public string stageId;
        public string displayName;
        [TextArea] public string description;
        public GameObject environmentPrefab;
        public Vector2 spawn = new Vector2(1, 2);
        public float finishX = 15;
        public bool swapOnFall;
        [Range(0, .8f)] public float wind;
        public Color sky = new Color(.91f, .94f, .86f);
    }
}
