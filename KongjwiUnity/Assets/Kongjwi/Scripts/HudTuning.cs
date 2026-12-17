using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // 화면 UI 조절값. Resources/HudTuning 파일을 Project 창에서 고르고 인스펙터에서 숫자를 바꾸면 게임 화면에 바로 반영된다.
    // Play 모드 중에 바꿔도 저장된다 (ScriptableObject).
    // 요소 목록은 게임에서 그 화면을 한 번 열면 저절로 채워진다. "이름 보이기"를 켜면 화면에 각 요소 이름이 뜬다.
    [CreateAssetMenu(menuName = "Kongjwi/HUD Layout", fileName = "HudTuning")]
    public sealed class HudTuning : ScriptableObject
    {
        [System.Serializable]
        public sealed class Item
        {
            [Tooltip("화면/요소 이름. 바꾸지 마세요.")] public string id;
            [Tooltip("옮기기 (px, 1440x900 기준). x는 오른쪽, y는 아래쪽이 +")] public Vector2 move;
            [Tooltip("크기 배율 (가로, 세로). 가운데를 기준으로 커지고 작아진다.")] public Vector2 size = Vector2.one;
            [Tooltip("글씨 크기 배율")] [Range(.5f, 2f)] public float text = 1;
        }

        [Tooltip("켜면 게임 화면에 요소 이름(조절값 목록의 id)이 작게 뜬다.")]
        public bool showNames;

        [Header("공통")]
        [Range(.5f, 2f)] public float allText = 1;
        [Tooltip("버튼 안 그림(아이콘) 크기 배율")] [Range(.5f, 2f)] public float buttonIcon = 1;
        [Tooltip("판 테두리(나무틀) 두께, px")] [Range(10, 60)] public float panelBorder = 30;
        [Tooltip("큰 창 지붕 높이, px")] [Range(80, 260)] public float gateRoof = 150;
        [Tooltip("청사초롱 크기 배율 (0이면 안 보임)")] [Range(0, 2f)] public float lantern = 1;
        [Tooltip("별 크기 배율")] [Range(.5f, 2f)] public float stars = 1;

        [Header("요소별 (화면을 열면 저절로 추가됨)")]
        public List<Item> items = new List<Item>();

        readonly Dictionary<string, Item> lookup = new Dictionary<string, Item>();

        void OnValidate() => lookup.Clear();

        public Item Get(string id)
        {
            if (lookup.Count != items.Count) { lookup.Clear(); foreach (var i in items) if (i != null && !string.IsNullOrEmpty(i.id)) lookup[i.id] = i; }
            if (lookup.TryGetValue(id, out var item)) return item;
            item = new Item { id = id };
            items.Add(item);
            lookup[id] = item;
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
            return item;
        }

        public Rect Apply(string id, Rect r)
        {
            var it = Get(id);
            var c = r.center + it.move;
            var s = new Vector2(r.width * it.size.x, r.height * it.size.y);
            return new Rect(c.x - s.x * .5f, c.y - s.y * .5f, s.x, s.y);
        }
        public int Text(string id, int size) => Mathf.RoundToInt(size * Get(id).text);

        static HudTuning loaded;
        public static HudTuning Current
        {
            get
            {
                if (loaded) return loaded;
                loaded = Resources.Load<HudTuning>("HudTuning");
                if (!loaded) loaded = CreateInstance<HudTuning>();
                return loaded;
            }
        }
    }
}
