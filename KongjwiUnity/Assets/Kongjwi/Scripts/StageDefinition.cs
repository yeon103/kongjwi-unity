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
        [Header("짐과 땅 / Cargo and ground")]
        [Tooltip("이 길에서 나르는 것.")]
        public CargoKind cargo = CargoKind.Water;
        [Tooltip("이 길의 땅 규칙(여러 개 고를 수 있음). 얼음·빗길은 코드로 짓는 길에서 땅 마찰도 바뀝니다.")]
        public GroundRule rules = GroundRule.None;
        [Header("길 고르기 화면 / Stage picker")]
        [Tooltip("스테이지 카드 아래 작은 설명 (예: 평지 · 두꺼비).")]
        public string menuNote;
        [Tooltip("준비 화면의 스테이지 번호 칸 색.")]
        public Color cardColor = new Color(.69f, .86f, .76f);
        [Tooltip("길 고르기 카드에 들어가는 그림. 비워 두면 Resources/UIKit/thumb_번호 를 씁니다.")]
        public Texture2D thumbnail;
    }
}
