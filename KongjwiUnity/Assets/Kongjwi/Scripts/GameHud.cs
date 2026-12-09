using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // IMGUI 화면 전체. 1440x900 기준 화면을 고르게 키우고 줄인다.
    // 생김새: 한옥 마을 동화책. 한지색 판 + 갈색 먹선 + 나무 기둥·기와지붕·청사초롱 + 두루마리 리본 제목.
    public sealed partial class GameHud : MonoBehaviour
    {
        public GameSession session;
        public Font font;
        public Font headingFont;
        public Vector2 referenceResolution = new Vector2(1440, 900);
        [Tooltip("예전 편집용 UI 자리(검증 도구가 참조). 새 화면은 쓰지 않는다.")]
        public Transform editableUi;
        [Tooltip("플레이 중 화면 왼쪽 아래에 걸음 입력 기록을 보여줍니다. F3으로도 켜고 끕니다.")]
        public bool showInputDebug;

        // 색. (씬에 예전 값이 저장되어 있어도 덮어쓰지 않도록 저장하지 않는다.)
        // 이름은 예전 그대로 두고 뜻만 바꿨다: Navy=먹선 갈색, Pink=다홍, Teal=옥색, Purple=쪽빛, Lavender=진한 한지.
        [System.NonSerialized] public Color Navy = new Color(.33f, .22f, .15f);
        [System.NonSerialized] public Color Pink = new Color(.93f, .5f, .47f);
        [System.NonSerialized] public Color Yellow = new Color(.98f, .78f, .3f);
        [System.NonSerialized] public Color Teal = new Color(.45f, .66f, .55f);
        [System.NonSerialized] public Color Sky = new Color(.47f, .64f, .8f);
        [System.NonSerialized] public Color Purple = new Color(.5f, .5f, .68f);
        [System.NonSerialized] public Color Green = new Color(.56f, .71f, .4f);
        [System.NonSerialized] public Color Lavender = new Color(.95f, .89f, .76f);
        [System.NonSerialized] public Color Water = new Color(.42f, .72f, .9f);
        [System.NonSerialized] public Color Alarm = new Color(.86f, .34f, .28f);
        [System.NonSerialized] public Color Mute = new Color(.74f, .66f, .56f);
        static readonly Color Paper = new Color(.99f, .95f, .86f);
        static readonly Color Scroll = new Color(.96f, .88f, .72f);
        static readonly Color Wood = new Color(.78f, .53f, .3f);
        static readonly Color RoofTile = new Color(.4f, .38f, .44f);
        static readonly Color TileEnd = new Color(.96f, .92f, .84f);
        static readonly Color Stone = new Color(.8f, .77f, .72f);

        // GPT로 뽑은 UI 그림 (Resources/UIKit). 없으면 코드로 그린 모양으로 대신한다.
        // 아래 비율은 잘라 낸 그림에서 잰 값: 늘리면 안 되는 테두리/끝 조각의 크기.
        static Texture2D Art(string name) => UiKit.Get(name);
        static Texture2D Or(Texture2D a, Texture2D b) => a ? a : b;
        const float PanelBorder = .1f;                 // panel_hanji: 모서리 (짧은 변 대비)
        const float RibbonEnd = .2f;                   // ribbon_scroll: 꼬리 포함 양 끝 (너비 대비)
        static readonly Vector4 RibbonPad = new Vector4(1.3f, 1.3f, .1f, .2f); // 리본 그림이 글씨 칸보다 삐져나오는 양 (높이 대비 좌/우/위/아래)
        static readonly Vector4 GateTex = new Vector4(.178f, .182f, .361f, .132f);   // frame_gate: 좌/우/위/아래 테두리 (그림 대비)
        const float GateTopScreen = 170;                // 지붕 부분을 화면에서 이 높이로

        // 예전 편집 UI 목록. 에디터 도구(InteractionSceneSetup 등)가 아직 읽는다.
        public struct Default { public Rect bounds; public Color color; public string caption; }
        public static readonly Dictionary<string, Default> Defaults = new Dictionary<string, Default>
        {
            { "Title/Title text", D(84, 176, 800, 240, "콩쥐 마 니\n똑디 걸어라") },
            { "Title/Stage select", D(88, 506, 330, 76, "배달 나서기") },
            { "Title/Sound", D(88, 600, 158, 50) },
            { "Title/Quit", D(260, 600, 158, 50, "끝내기") },
            { "Title/Character art", D(930, 36, 400, 770) },
            { "Stages/Back", D(60, 790, 230, 54, "← 처음으로") },
            { "HUD/Retry", D(1172, 22, 108, 46, "다시") },
            { "HUD/Pause", D(1290, 22, 128, 46, "쉬기") },
            { "Ready/Primary", D(540, 622, 360, 66, "출발") },
            { "Ready/Stage select", D(300, 630, 200, 50, "← 길 고르기") },
            { "Pause/Primary", D(540, 388, 360, 66, "계속하기") },
            { "Pause/Retry", D(540, 470, 360, 54, "처음부터 다시") },
            { "Pause/Stage select", D(540, 536, 360, 54, "길 고르기") },
            { "Clear/Primary", D(540, 548, 360, 66) },
            { "Clear/Retry", D(540, 626, 172, 50, "다시 도전") },
            { "Clear/Stage select", D(728, 626, 172, 50, "길 고르기") },
            { "Fall/Cry caption", D(-92, -95, 184, 49, "엉엉…") },
            { "Fall/Result card", D(420, 226, 600, 450) },
            { "Fall/Retry", D(450, 584, 262, 66, "다시 하기") },
            { "Fall/Stage select", D(728, 584, 262, 66, "길 고르기") },
        };
        static Default D(float x, float y, float w, float h, string caption = "") => new Default { bounds = new Rect(x, y, w, h), color = Color.white, caption = caption };

        enum Page { Lobby, Modes, Stages, Wardrobe, Records, Attendance, Village }
        Page page;
        public bool ShowingStagePicker { get => page == Page.Stages; set => page = value ? Page.Stages : Page.Lobby; }

        readonly Dictionary<int, GUIStyle> styles = new Dictionary<int, GUIStyle>();
        float W, H, ox, oy;
        float windPhase, spillShownUntil, goFlashUntil, resultShownAt;
        string spillText = "물이 넘쳐요!";
        Texture2D nightHole;
        SessionState lastState;
        Vector2 lastPointer;

        // ================================================================ drawing kit
        static Texture2D roundTex, ringTex, circleTex;
        static readonly Dictionary<long, Texture2D> gradients = new Dictionary<long, Texture2D>();
        const int RoundSize = 128, RoundRadius = 48;

        static Texture2D RoundTex
        {
            get
            {
                if (roundTex) return roundTex;
                roundTex = new Texture2D(RoundSize, RoundSize, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
                var px = new Color[RoundSize * RoundSize];
                for (int y = 0; y < RoundSize; y++)
                    for (int x = 0; x < RoundSize; x++)
                    {
                        float dx = Mathf.Max(0, Mathf.Abs(x + .5f - RoundSize * .5f) - (RoundSize * .5f - RoundRadius));
                        float dy = Mathf.Max(0, Mathf.Abs(y + .5f - RoundSize * .5f) - (RoundSize * .5f - RoundRadius));
                        float d = Mathf.Sqrt(dx * dx + dy * dy) - RoundRadius;
                        px[y * RoundSize + x] = new Color(1, 1, 1, Mathf.Clamp01(.5f - d));
                    }
                roundTex.SetPixels(px); roundTex.Apply();
                return roundTex;
            }
        }
        static Texture2D CircleTex
        {
            get
            {
                if (circleTex) return circleTex;
                const int N = 128;
                circleTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                    px[y * N + x] = new Color(1, 1, 1, Mathf.Clamp01(.5f - (Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(N / 2f, N / 2f)) - N / 2f + 1)));
                circleTex.SetPixels(px); circleTex.Apply();
                return circleTex;
            }
        }
        static Texture2D RingTex
        {
            get
            {
                if (ringTex) return ringTex;
                const int N = 512;
                ringTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
                var px = new Color[N * N];
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    float band = Mathf.Repeat(d * 5.5f, 1);
                    float a = d > 1 ? 0 : (band < .5f ? 1 : 0) * Mathf.SmoothStep(1, 0, d);
                    px[y * N + x] = new Color(1, 1, 1, a);
                }
                ringTex.SetPixels(px); ringTex.Apply();
                return ringTex;
            }
        }
        static Texture2D Gradient(Color top, Color bottom)
        {
            long key = ((long)Color32Key(top) << 32) | (uint)Color32Key(bottom);
            if (gradients.TryGetValue(key, out var t) && t) return t;
            t = new Texture2D(2, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < 64; y++) { var c = Color.Lerp(bottom, top, y / 63f); t.SetPixel(0, y, c); t.SetPixel(1, y, c); }
            t.Apply(); gradients[key] = t; return t;
        }
        static int Color32Key(Color c) { Color32 k = c; return (k.r << 24) | (k.g << 16) | (k.b << 8) | k.a; }

        static bool Repaint => Event.current.type == EventType.Repaint;
        void Round(Rect r, Color c, float radius)
        {
            if (!Repaint || r.width <= 0 || r.height <= 0) return;
            // 모서리는 최대 12px: 너무 동글동글하지 않게. (가는 막대는 높이의 절반까지 둥글게 그대로)
            radius = Mathf.Min(radius, Mathf.Max(12, Mathf.Min(r.width, r.height) * .5f > 12 ? 12 : radius));
            UiKit.Sliced(r, RoundTex, (float)RoundRadius / RoundSize, radius, c);
        }
        void Circle(Rect r, Color c) { if (!Repaint) return; var old = GUI.color; GUI.color = old * c; GUI.DrawTexture(r, CircleTex); GUI.color = old; }
        // 판: 각진 모서리(8px), 가는 테두리, 옅은 그림자. 눈에 띄지 않고 내용만 받쳐 준다.
        void Card(Rect r, Color fill, float radius = 26, float line = 4, bool shadow = true)
        {
            if (fill == Color.white) fill = Paper;
            const float rad = 8;
            if (shadow) Round(new Rect(r.x, r.y + 4, r.width, r.height), new Color(Navy.r, Navy.g, Navy.b, .12f), rad);
            Round(r, new Color(Navy.r, Navy.g, Navy.b, .3f), rad);
            Round(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), new Color(fill.r, fill.g, fill.b, .97f), rad - 2);
        }
        // 판 제목: 위쪽 색 줄 하나 + 제목 + 가는 구분선. 리본은 결과 창에만 쓴다.
        void Band(Rect card, Color color, float height, string title, int size = 30)
        {
            Round(new Rect(card.x + 2, card.y + 2, card.width - 4, 6), color, 3);
            if (!string.IsNullOrEmpty(title)) Text(new Rect(card.x + 16, card.y + 8, card.width - 32, height), title, Mathf.RoundToInt(size * .82f), TextAnchor.MiddleCenter, true, Navy);
            Round(new Rect(card.x + 20, card.y + 8 + height, card.width - 40, 2), new Color(Navy.r, Navy.g, Navy.b, .12f), 1);
        }
        void Ribbon(Rect r, Color tail, string title, int size)
        {
            var art = Art("ribbon_scroll");
            if (art)
            {
                var rr = new Rect(r.x - r.height * RibbonPad.x, r.y - r.height * RibbonPad.z, r.width + r.height * (RibbonPad.x + RibbonPad.y), r.height * (1 + RibbonPad.z + RibbonPad.w));
                UiKit.ThreeSlice(rr, art, RibbonEnd, Color.white);
                if (!string.IsNullOrEmpty(title)) Text(new Rect(r.x + 10, r.y, r.width - 20, r.height), title, size, TextAnchor.MiddleCenter, true, Navy);
                return;
            }
            float tw = Mathf.Clamp(r.width * .14f, 26, 60), th = r.height * .64f;
            var dark = Color.Lerp(tail, Navy, .2f);
            for (int side = 0; side < 2; side++)
            {
                var t = side == 0 ? new Rect(r.x - tw * .5f, r.y + r.height * .42f, tw, th) : new Rect(r.xMax - tw * .5f, r.y + r.height * .42f, tw, th);
                Round(t, Navy, 8);
                Round(new Rect(t.x + 3, t.y + 3, t.width - 6, t.height - 6), dark, 6);
                Round(new Rect(t.x + 6, t.y + 5, t.width - 12, 5), new Color(1, 1, 1, .25f), 2);
            }
            float rad = Mathf.Min(r.height * .42f, 22);
            Round(new Rect(r.x + 2, r.y + 6, r.width, r.height), new Color(Navy.r, Navy.g, Navy.b, .25f), rad);
            Round(r, Navy, rad);
            Round(new Rect(r.x + 4, r.y + 4, r.width - 8, r.height - 8), Scroll, rad - 3);
            Round(new Rect(r.x + 16, r.y + 8, r.width - 32, r.height * .26f), new Color(1, 1, 1, .35f), rad * .5f);
            Round(new Rect(r.x + 28, r.yMax - 14, r.width - 56, 4), new Color(tail.r, tail.g, tail.b, .8f), 2);
            if (!string.IsNullOrEmpty(title)) Text(new Rect(r.x + 10, r.y, r.width - 20, r.height - 4), title, size, TextAnchor.MiddleCenter, true, Navy);
        }
        // 배경색이 진하면 한지색 글씨, 밝으면 먹선색 글씨.
        Color TextOn(Color fill)
        {
            float lum = fill.a < .5f ? 0 : fill.r * .3f + fill.g * .59f + fill.b * .11f;
            return lum < .45f ? Paper : Navy;
        }
        void Chip(Rect r, string text, Color fill, Color? textColor = null, int size = 18, Texture2D icon = null)
        {
            if (fill == Color.white) fill = Paper;
            Round(r, fill, Mathf.Min(6, r.height * .5f));
            if (icon) { GUI.DrawTexture(new Rect(r.x + 8, r.y + 4, r.height - 8, r.height - 8), icon, ScaleMode.ScaleToFit); r.xMin += r.height - 4; }
            var c = textColor ?? TextOn(fill);
            if (c == Color.white && fill.a >= .5f) c = TextOn(fill);
            Text(r, text, size, TextAnchor.MiddleCenter, true, c);
        }
        // 글씨는 한 가지 둥근 고딕(Jua)만 쓰고, 15보다 작게 쓰지 않는다.
        const int MinFont = 15;
        void Text(Rect rect, string value, int size, TextAnchor anchor = TextAnchor.UpperLeft, bool bold = false, Color? color = null)
        {
            size = Mathf.Max(MinFont, size);
            int key = size | ((int)anchor << 10);
            if (!styles.TryGetValue(key, out var style))
                styles[key] = style = new GUIStyle(GUI.skin.label) { fontSize = size, alignment = anchor, wordWrap = true, richText = false, padding = new RectOffset(), clipping = TextClipping.Overflow };
            style.font = headingFont ? headingFont : font;
            style.fontStyle = headingFont ? FontStyle.Normal : FontStyle.Bold;
            style.normal.textColor = color ?? Navy;
            style.hover.textColor = style.normal.textColor;
            GUI.Label(rect, value, style);
        }
        // 테두리 있는 굵은 글씨 (제목, 버튼 글씨).
        void OText(Rect r, string value, int size, TextAnchor anchor, Color fill, Color? outline = null, float thickness = -1)
        {
            if (Repaint)
            {
                float t = thickness < 0 ? Mathf.Clamp(size * .09f, 2, 6) : thickness;
                var o = outline ?? Navy;
                Text(new Rect(r.x, r.y + t * 1.1f, r.width, r.height), value, size, anchor, true, o);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4;
                    Text(new Rect(r.x + Mathf.Cos(a) * t, r.y + Mathf.Sin(a) * t, r.width, r.height), value, size, anchor, true, o);
                }
            }
            Text(r, value, size, anchor, true, fill);
        }
        // 버튼: 주 버튼(다홍)만 진하게 칠하고, 나머지는 한지색 + 가는 테두리로 조용하게.
        // 마우스를 올려도 아무것도 바뀌지 않는다(깜빡임 없음). 누르는 동안만 살짝 눌린다.
        bool Button(Rect r, string label, Color face, int size = 26, string key = null, bool enabled = true, Texture2D icon = null)
        {
            bool held = enabled && r.Contains(Event.current.mousePosition) && Input.GetMouseButton(0);
            bool primary = enabled && (face == Pink || face == Alarm);
            float rad = Mathf.Min(10, r.height * .25f), lip = primary ? 5 : 3;
            var body = new Rect(r.x, r.y + (held ? lip - 1 : 0), r.width, r.height - lip);
            if (enabled)
            {
                Round(new Rect(r.x, r.y + lip, r.width, r.height - lip), primary ? Color.Lerp(Pink, Navy, .45f) : new Color(Navy.r, Navy.g, Navy.b, .25f), rad);
                Round(body, primary ? Navy : new Color(Navy.r, Navy.g, Navy.b, .45f), rad);
                Round(new Rect(body.x + 2, body.y + 2, body.width - 4, body.height - 4), primary ? Pink : Paper, rad - 2);
            }
            else Round(body, new Color(Paper.r, Paper.g, Paper.b, .55f), rad);
            Color ink = enabled ? Navy : new Color(Navy.r, Navy.g, Navy.b, .4f);
            Rect content = body;
            if (primary && !string.IsNullOrEmpty(key))
            {
                float kw = Mathf.Max(30, key.Length * 10 + 14);
                var kr = new Rect(body.xMax - kw - 8, body.y, kw, body.height);
                Text(kr, key, 15, TextAnchor.MiddleCenter, false, new Color(ink.r, ink.g, ink.b, ink.a * .55f));
                content.xMax = kr.x;
            }
            if (icon)
            {
                float s = Mathf.Min(body.height - 16, 44);
                GUI.DrawTexture(new Rect(content.x + 14, body.center.y - s * .5f, s, s), icon, ScaleMode.ScaleToFit);
                content.xMin += s + 14;
            }
            Text(content, label, size, TextAnchor.MiddleCenter, true, ink);
            return enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
        }
        void KeyCap(Rect r, string label, bool lit, int size = 26)
        {
            Round(new Rect(r.x, r.y + 4, r.width, r.height), new Color(Navy.r, Navy.g, Navy.b, .35f), 6);
            Round(new Rect(r.x, r.y + (lit ? 3 : 0), r.width, r.height), Navy, 6);
            Round(new Rect(r.x + 2, r.y + 2 + (lit ? 3 : 0), r.width - 4, r.height - 4), lit ? Yellow : Paper, 5);
            Text(new Rect(r.x, r.y + (lit ? 4 : 0), r.width, r.height), label, size, TextAnchor.MiddleCenter, true, Navy);
        }

        // 배경: 파란 하늘, 흘러가는 구름, 먼 산, 기와 얹은 돌담, 흙 마당. (예전 색 인자는 무시하고 어느 화면이나 같은 마을)
        void Background(Color top, Color bottom, Vector2 ringCenter)
        {
            if (!Repaint) return;
            float t = Time.unscaledTime;
            var village = Art("bg_village");
            if (village)
            {
                GUI.DrawTexture(new Rect(0, 0, W, H), village, ScaleMode.ScaleAndCrop);
                // 배경은 한 걸음 뒤로: 한지색을 얇게 덮어 대비를 줄인다.
                GUI.color = new Color(Paper.r, Paper.g, Paper.b, .4f);
                GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
                GUI.color = Color.white;
                return;
            }
            GUI.DrawTexture(new Rect(0, 0, W, H), Gradient(new Color(.56f, .74f, .92f), new Color(.86f, .91f, .93f)), ScaleMode.StretchToFill);
            var cloud = ProcArt.Texture("Cloud");
            for (int i = 0; i < 5; i++)
            {
                float cw = 260 + i * 37 % 120, x = Mathf.Repeat(i * 397 + t * (8 + i * 2), W + 600) - 300, y = 30 + (i * 53 % 4) * 46;
                Icon(new Rect(x, y, cw, cw * .5f), cloud);
            }
            float wallTop = H * .6f;
            // 먼 산과 가까운 산
            Hill(W * .12f, wallTop - 230, 760, new Color(.6f, .7f, .8f));
            Hill(W * .55f, wallTop - 270, 900, new Color(.6f, .7f, .8f));
            Hill(W * .92f, wallTop - 210, 720, new Color(.6f, .7f, .8f));
            Hill(W * .3f, wallTop - 150, 700, new Color(.5f, .64f, .66f));
            Hill(W * .78f, wallTop - 140, 760, new Color(.5f, .64f, .66f));
            // 흙 마당
            float groundTop = H * .78f;
            GUI.DrawTexture(new Rect(0, groundTop, W, H - groundTop), Gradient(new Color(.93f, .82f, .62f), new Color(.86f, .72f, .5f)), ScaleMode.StretchToFill);
            // 돌담
            Round(new Rect(-20, wallTop, W + 40, groundTop - wallTop + 6), Navy, 4);
            Round(new Rect(-20, wallTop + 3, W + 40, groundTop - wallTop), new Color(.9f, .85f, .75f), 4);
            float rowH = (groundTop - wallTop) / 3;
            for (int row = 0; row < 3; row++)
                for (float x = -60 + (row % 2) * 48; x < W + 60; x += 96)
                {
                    var stone = new Rect(x, wallTop + 8 + row * rowH, 88, rowH - 8);
                    Round(stone, new Color(Navy.r, Navy.g, Navy.b, .16f), 14);
                    Round(new Rect(stone.x + 2, stone.y + 2, stone.width - 4, stone.height - 4), new Color(.95f, .91f, .83f), 12);
                }
            // 담장 기와
            Round(new Rect(-20, wallTop - 34, W + 40, 40), Navy, 14);
            Round(new Rect(-20, wallTop - 31, W + 40, 34), RoofTile, 12);
            for (float x = 10; x < W; x += 44)
            {
                Circle(new Rect(x - 13, wallTop - 10, 26, 26), Navy);
                Circle(new Rect(x - 10, wallTop - 7, 20, 20), TileEnd);
            }
            // 은은하게 한지 한 겹
            GUI.color = new Color(Paper.r, Paper.g, Paper.b, .12f);
            GUI.DrawTexture(new Rect(0, 0, W, H), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        void Hill(float cx, float top, float width, Color c)
        {
            var r = new Rect(cx - width * .5f, top, width, width * .62f);
            Circle(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(Navy.r, Navy.g, Navy.b, .4f));
            Circle(r, c);
        }

        // 한옥 대문 틀: 기와지붕 + 나무 기둥 + 주춧돌 + 청사초롱 + 노리개 + 두루마리 제목. 결과/쉬기 같은 큰 창에 쓴다.
        void HanokFrame(Rect r, string title, Color accent, int titleSize = 40)
        {
            float t = Time.unscaledTime;
            var gate = Art("frame_gate");
            if (gate)
            {
                float s = GateTopScreen / (GateTex.z * gate.height);
                var px = new Vector4(GateTex.x * gate.width * s, GateTex.y * gate.width * s, GateTopScreen, GateTex.w * gate.height * s);
                var outer = new Rect(r.x - px.x, r.y - px.z, r.width + px.x + px.y, r.height + px.z + px.w);
                UiKit.Sliced9(outer, gate, GateTex, px, Color.white);
                GateDecor(r, title, accent, titleSize, t);
                return;
            }
            // 기둥과 주춧돌
            for (int side = 0; side < 2; side++)
            {
                float px = side == 0 ? r.x - 22 : r.xMax - 18;
                var post = new Rect(px, r.y - 40, 40, r.height + 64);
                Round(post, Navy, 8);
                Round(new Rect(post.x + 3, post.y + 3, post.width - 6, post.height - 6), Wood, 6);
                Round(new Rect(post.x + 8, post.y + 6, 7, post.height - 12), new Color(1, 1, 1, .18f), 3);
                var stone = new Rect(post.center.x - 38, r.yMax + 14, 76, 46);
                Round(stone, Navy, 10);
                Round(new Rect(stone.x + 3, stone.y + 3, stone.width - 6, stone.height - 6), Stone, 8);
                Round(new Rect(stone.x + 8, stone.y + 6, stone.width - 16, 9), new Color(1, 1, 1, .3f), 4);
            }
            // 아래 문지방
            var sill = new Rect(r.x - 6, r.yMax - 4, r.width + 12, 26);
            Round(sill, Navy, 6);
            Round(new Rect(sill.x + 3, sill.y + 3, sill.width - 6, sill.height - 6), Wood, 4);
            // 판
            Card(r, Paper, 14, 4);
            // 들보
            var beam = new Rect(r.x - 34, r.y - 44, r.width + 68, 36);
            Round(beam, Navy, 8);
            Round(new Rect(beam.x + 3, beam.y + 3, beam.width - 6, beam.height - 6), Wood, 6);
            // 지붕
            var roof = new Rect(r.x - 100, r.y - 150, r.width + 200, 110);
            Round(new Rect(roof.x + 6, roof.y + 10, roof.width, roof.height), new Color(Navy.r, Navy.g, Navy.b, .3f), 40);
            Round(roof, Navy, 40);
            Round(new Rect(roof.x + 4, roof.y + 4, roof.width - 8, roof.height - 8), RoofTile, 36);
            for (float x = roof.x + 60; x < roof.xMax - 50; x += 62)
                Round(new Rect(x, roof.y + 22, 30, roof.height - 40), new Color(1, 1, 1, .1f), 14);
            var ridge = new Rect(r.x - 40, roof.y - 18, r.width + 80, 34);
            Round(ridge, Navy, 16);
            Round(new Rect(ridge.x + 3, ridge.y + 3, ridge.width - 6, ridge.height - 6), Color.Lerp(RoofTile, Navy, .3f), 13);
            // 처마 끝 막새와 들린 귀퉁이
            for (float x = roof.x + 40; x < roof.xMax - 20; x += 66)
            {
                Circle(new Rect(x - 18, roof.yMax - 26, 36, 36), Navy);
                Circle(new Rect(x - 14, roof.yMax - 22, 28, 28), TileEnd);
            }
            foreach (float cx in new[] { roof.x + 4, roof.xMax - 4 })
            {
                Circle(new Rect(cx - 30, roof.y + 16, 60, 60), Navy);
                Circle(new Rect(cx - 26, roof.y + 20, 52, 52), TileEnd);
            }
            GateDecor(r, title, accent, titleSize, t);
        }
        void GateDecor(Rect r, string title, Color accent, int titleSize, float t)
        {
            // 두루마리 제목
            if (!string.IsNullOrEmpty(title))
            {
                float w = Art("ribbon_scroll") ? Mathf.Min(r.width - 300, Mathf.Max(240, title.Length * titleSize * .9f + 40)) : Mathf.Min(r.width - 130, Mathf.Max(360, title.Length * titleSize * .95f + 80));
                Ribbon(new Rect(r.center.x - w * .5f, r.y - 50, w, 92), accent, title, titleSize);
            }
        }
        void Veil(float alpha) { if (Repaint) Round(new Rect(-20, -20, W + 40, H + 40), new Color(Navy.r, Navy.g, Navy.b, alpha), 1); }
        void Star(Rect rect, bool earned)
        {
            var art = Or(Art(earned ? "star_on" : "star_off"), SuppliedArt.Texture(earned ? "StarOn" : "StarOff"));
            if (art) GUI.DrawTexture(rect, art, ScaleMode.ScaleToFit);
            else Ink.Star(rect, earned ? Yellow : Color.white, Navy);
        }
        void Stars(float x, float y, float size, int earned, float gap = 4) { for (int i = 0; i < 3; i++) Star(new Rect(x + i * (size + gap), y, size, size), i < earned); }
        void Icon(Rect r, Texture2D t, Color? tint = null)
        {
            if (!t || !Repaint) return;
            var old = GUI.color; GUI.color = old * (tint ?? Color.white); GUI.DrawTexture(r, t, ScaleMode.ScaleToFit); GUI.color = old;
        }
        // 콩쥐 얼굴만 잘라서 그린다.
        void Face(Rect r)
        {
            var t = SuppliedArt.Texture("Character");
            if (!t || !Repaint) return;
            GUI.DrawTextureWithTexCoords(r, t, new Rect(.40f, .58f, .38f, .22f));
        }
        Rect At(float x, float y, float w, float h) => new Rect(ox + x, oy + y, w, h);
        Texture2D Jar(float water) => SuppliedArt.Texture(new[] { "JarEmpty", "JarLow", "JarMedium", "JarFull" }[StarsFor(water)]);
        int StarsFor(float water) => session.Character ? session.Character.settings.StarsFor(water) : BalanceSettings.Stars(water);
        Vector2 ToGui(Vector3 world)
        {
            Vector3 view = Camera.main.WorldToViewportPoint(world);
            return new Vector2(view.x * W, (1 - view.y) * H);
        }
        bool UpperIs(int player) => (player == 1) != session.Swapped;
        void ToggleSound() { session.sound.SetMuted(!session.sound.muted); session.sound.Play(GameSound.Click); }
        void Click() { session.sound.Play(GameSound.Click); }
        void OpenStagePicker()
        {
            page = session.IsEndless || session.IsDaily ? Page.Lobby : Page.Stages; focusStage = session.StageIndex;
            if (session.State != SessionState.Menu) session.ShowMenu();
        }
        void OpenLobby() { page = Page.Lobby; if (session.State != SessionState.Menu) session.ShowMenu(); }

        // ================================================================ input
        void Update()
        {
            if (!session || session.stages == null || session.stages.Length == 0) return;
            windPhase += session.State == SessionState.Playing ? session.WindNow * Time.deltaTime : 0;
            if (session.State != lastState)
            {
                if (session.State == SessionState.Playing && lastState == SessionState.Ready) goFlashUntil = Time.unscaledTime + .7f;
                if (session.State == SessionState.Cleared || session.State == SessionState.Failed) resultShownAt = Time.unscaledTime;
                lastState = session.State;
            }
            if (NamingBlocksKeys()) return;
            if (Input.GetKeyDown(KeyCode.M)) ToggleSound();
            if (Input.GetKeyDown(KeyCode.F3)) showInputDebug = !showInputDebug;
            if (Input.GetKeyDown(KeyCode.F11)) Screen.fullScreenMode = Screen.fullScreen ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            bool confirm = Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            bool back = Input.GetKeyDown(KeyCode.Escape);
            switch (session.State)
            {
                case SessionState.Menu: MenuKeys(confirm, back); break;
                case SessionState.Ready:
                    if (session.Loading) break;
                    if (back) OpenStagePicker();
                    if (Input.GetKeyDown(KeyCode.Tab) && Inventory.Count(Inventory.RiceCake) > 0) { session.CarryRiceCake = !session.CarryRiceCake; Click(); }
                    if (Input.GetKeyDown(KeyCode.Q)) { session.CycleRival(-1); Click(); }
                    if (Input.GetKeyDown(KeyCode.E)) { session.CycleRival(1); Click(); }
                    break;
                case SessionState.Failed:
                    if (confirm) session.Retry(); else if (back) OpenStagePicker();
                    break;
                case SessionState.Cleared:
                    if (confirm) ClearPrimary(); else if (back) OpenStagePicker();
                    break;
                case SessionState.Playing:
                    if (session.Character && session.Character.water.Troubled) { spillShownUntil = Time.unscaledTime + .35f; spillText = session.Character.water.Warning; }
                    break;
            }
        }
        void ClearPrimary() { if (session.IsLastStage) OpenStagePicker(); else session.Next(); }

        // ================================================================ frame
        void OnGUI()
        {
            if (!session || session.stages == null || session.stages.Length == 0) return;
            float scale = Mathf.Min(Screen.width / referenceResolution.x, Screen.height / referenceResolution.y);
            W = Screen.width / scale; H = Screen.height / scale; ox = (W - 1440) * .5f; oy = (H - 900) * .5f;
            var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            switch (session.State)
            {
                case SessionState.Menu: MenuGui(); break;
                case SessionState.Ready: if (session.Loading) LoadingScreen(); else { PlayHud(false); ReadyScreen(); } break;
                case SessionState.Falling: PlayHud(false); Crying(); break;
                case SessionState.Failed: PlayHud(false); FallCard(); break;
                case SessionState.Paused: PlayHud(false); PauseCard(); break;
                case SessionState.Cleared: ClearCard(); break;
                default: PlayHud(true); TutorBubble(); break;
            }
            if (showInputDebug && session.Character) InputDebug(session.Character);
            AchievementBanner();
            GUI.matrix = matrix;
        }

        // ================================================================ play HUD
        string StageNumber => session.IsEndless ? "∞" : session.IsDaily ? "오늘" : $"{session.StageIndex + 1}";
        CargoKind CurrentCargo => session.Character ? session.Character.water.cargo : session.CurrentStage.cargo;
        string Measure => Cargo.Measure(CurrentCargo);
        // 밤길: 콩쥐 둘레만 밝고 나머지는 어둡다. 빗길: 빗줄기.
        void Weather(bool live)
        {
            var rules = session.CurrentStage.rules;
            if (!Repaint) return;
            if ((rules & GroundRule.Rain) != 0)
            {
                var rain = new Color(.85f, .9f, 1f, .45f);
                for (int i = 0; i < 70; i++)
                {
                    float speed = 900 + (i * 53 % 7) * 60;
                    float x = Mathf.Repeat(i * 97.3f + (live ? Time.time : 0) * 40, W + 40) - 20;
                    float y = Mathf.Repeat(i * 61.7f + (live ? Time.time : 0) * speed, H + 60) - 60;
                    Ink.Fill(new Rect(x, y, 2, 26), rain);
                }
            }
            if ((rules & GroundRule.Night) != 0 && session.Character && Camera.main)
            {
                if (!nightHole)
                {
                    const int size = 128;
                    nightHole = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                    var px = new Color[size * size];
                    for (int y = 0; y < size; y++) for (int x = 0; x < size; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(size * .5f, size * .5f)) / (size * .5f);
                        px[y * size + x] = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1f, d)));
                    }
                    nightHole.SetPixels(px); nightHole.Apply();
                }
                var p = ToGui(session.Character.transform.position + Vector3.up * .3f);
                float r = H * session.cargoTuning.nightRadius;
                var dark = new Color(.04f, .05f, .14f, .86f);
                var hole = new Rect(p.x - r, p.y - r, r * 2, r * 2);
                Ink.Fill(new Rect(-10, -10, W + 20, hole.y + 10), dark);
                Ink.Fill(new Rect(-10, hole.yMax, W + 20, H - hole.yMax + 10), dark);
                Ink.Fill(new Rect(-10, hole.y, hole.x + 10, hole.height), dark);
                Ink.Fill(new Rect(hole.xMax, hole.y, W - hole.xMax + 10, hole.height), dark);
                var old = GUI.color; GUI.color = dark; GUI.DrawTexture(hole, nightHole); GUI.color = old;
            }
        }
        void PlayHud(bool live)
        {
            var actor = session.Character;
            var stage = session.CurrentStage;
            float remaining = actor ? actor.water.Remaining : 100;
            float cx = W * .5f;
            Weather(live);

            // 왼쪽 위: 몇 번 길
            Chip(new Rect(18, 18, 340, 50), $"{StageNumber}. {stage.displayName}", new Color(Paper.r, Paper.g, Paper.b, .9f), Navy, 22);
            if (stage.wind > 0) Wind(new Rect(18, 76, 220, 40), live);

            // 가운데 위: 물 게이지 (별 기준선이 그어져 있어서 지금 별 몇 개인지 숫자 없이 보인다)
            WaterGauge(new Rect(cx - 270, 14, 540, 64), remaining, actor);

            // 오른쪽 위: 다시 / 쉬기 (작게)
            if (Button(new Rect(W - 236, 16, 104, 52), "다시", Sky, 20, null, live)) session.Retry();
            if (Button(new Rect(W - 124, 16, 106, 52), "쉬기", Purple, 20, null, live)) session.TogglePause();
            ModeHud();

            // 아래 모서리: 1P(왼쪽) / 2P(오른쪽). 가운데는 비워 둔다.
            if (!(session.Tutor && session.Tutor.Talking)) PlayerCorners();

            if (session.Ghost) GhostTag();

            // 알림은 콩쥐 머리 위에 짧게
            if (live && Time.unscaledTime < spillShownUntil) HeadBubble(spillText, Alarm);
            else if (live && Time.unscaledTime < session.ToastUntil && !(session.Tutor && session.Tutor.Talking)) HeadBubble(session.Toast, Paper);
            if (Time.unscaledTime < goFlashUntil)
            {
                float k = 1 - (goFlashUntil - Time.unscaledTime) / .7f;
                int size = (int)Mathf.Lerp(150, 110, k);
                var c = Color.white; c.a = 1 - k * k;
                OText(new Rect(0, H * .3f, W, 200), "출발!", size, TextAnchor.MiddleCenter, new Color(Yellow.r, Yellow.g, Yellow.b, c.a), new Color(Navy.r, Navy.g, Navy.b, c.a), 8);
            }
        }
        void Wind(Rect chip, bool live)
        {
            float wind = live ? session.WindNow : 0, peak = Mathf.Max(.001f, session.WindPeak), strength = Mathf.Abs(wind) / peak;
            string arrows = strength > .66f ? "→→→" : strength > .33f ? "→→" : strength > .12f ? "→" : "";
            if (wind < 0) arrows = arrows.Replace('→', '←');
            Chip(chip, arrows.Length == 0 ? "바람 잠잠" : wind < 0 ? arrows + " 바람" : "바람 " + arrows, Sky, null, 19);
            if (strength < .1f || !Repaint) return;
            for (int i = 0; i < 3; i++)
            {
                float y = 200 + i * 74 + (i * 37 % 23), length = 70 + i * 29 % 60;
                float x = Mathf.Repeat(i * 311 + windPhase * 900, W + 300) - 150;
                Round(new Rect(x, y, length, 4), new Color(1, 1, 1, .4f * strength), 2);
            }
        }
        void ModeHud()
        {
            float x = W - 268, y = 88;
            var coin = ProcArt.Texture("Coin");
            Chip(new Rect(x, y, 250, 44), $"엽전 {session.RunCoins}", new Color(Navy.r, Navy.g, Navy.b, .8f), null, 22, coin);
            y += 52;
            if (session.IsRace || session.IsEndless)
            {
                var box = new Rect(x, y, 250, 74);
                Card(box, Color.white, 22, 4);
                Text(new Rect(x, y, 250, 74), session.IsEndless ? ModeText.Meters(session.Distance) : $"{session.RunTime:0.00}초", 32, TextAnchor.MiddleCenter, true);
                y += 82;
                float best = session.BestBefore;
                bool beating = best > 0 && (session.IsEndless ? session.Distance > best : session.RunTime < best);
                string sub = best < 0 ? "첫 기록 도전!" : session.IsEndless && beating ? "신기록 갱신 중!" : $"최고 {Value(best, session.LowerIsBetter)}";
                Chip(new Rect(x, y, 250, 34), sub, session.IsEndless && beating ? Alarm : Teal, null, 17);
                y += 42;
                if (session.Ghost && session.Character)
                {
                    // 유령보다 앞인지 뒤인지: 몸 위치로 바로 비교한다.
                    float gap = session.Character.transform.position.x - session.Ghost.X;
                    bool ahead = gap >= 0;
                    string vs = session.Ghost.Finished && !ahead ? "상대가 먼저 도착!" : ahead ? $"앞서는 중 +{gap:0.0}m" : $"따라잡아요 {gap:0.0}m";
                    Chip(new Rect(x, y, 250, 34), vs, ahead ? Green : Alarm, null, 17);
                    y += 42;
                }
            }
            var actor = session.Character;
            if (actor && actor.Steady)
                Chip(new Rect(x, y, 250, 44), $"떡 힘! {actor.SteadyUntil - Time.time:0.0}초", Pink, null, 20, ProcArt.Texture("RiceCake"));
        }
        // 유령 머리 위 이름표
        void GhostTag()
        {
            if (!Camera.main) return;
            var view = Camera.main.WorldToViewportPoint(session.Ghost.HeadPoint);
            if (view.z < 0 || view.x < -.05f || view.x > 1.05f) return;
            var p = new Vector2(view.x * W, (1 - view.y) * H);
            string text = RivalName(session.CurrentRival);
            float w = Mathf.Min(320, text.Length * 17 + 36);
            var r = new Rect(Mathf.Clamp(p.x - w * .5f, 10, W - w - 10), Mathf.Clamp(p.y - 56, 90, H - 60), w, 34);
            Chip(r, text, new Color(GhostRunner.Tint.r * .55f, GhostRunner.Tint.g * .6f, GhostRunner.Tint.b * .8f, .85f), Color.white, 16);
        }
        static string RivalName(GameSession.Rival r) => r.rank >= 0 ? $"{r.rank + 1}위 {r.name}" : r.name;
        static string Value(float value, bool lowerIsBetter) => lowerIsBetter ? ModeText.Seconds(value) : ModeText.Meters(value);

        void WaterGauge(Rect r, float remaining, BalanceCharacter actor)
        {
            int stars = StarsFor(remaining);
            var cargo = CurrentCargo;
            Color level = stars < 2 ? Alarm : cargo == CargoKind.Water ? Water : Cargo.Color(cargo);
            Round(r, new Color(Paper.r, Paper.g, Paper.b, .92f), 8);
            var jar = cargo == CargoKind.Water ? Jar(remaining) : ProcArt.Texture(Cargo.Icon(cargo));
            if (jar) GUI.DrawTexture(new Rect(r.x + 8, r.y + 4, 56, 56), jar, ScaleMode.ScaleToFit);
            var bar = new Rect(r.x + 74, r.y + 24, r.width - 74 - 104, 18);
            Round(bar, new Color(Navy.r, Navy.g, Navy.b, .15f), 4);
            Round(new Rect(bar.x, bar.y, Mathf.Max(8, bar.width * Mathf.Clamp01(remaining / 100)), bar.height), level, 4);
            float two = actor ? actor.settings.twoStarWater : 100f / 3f, three = actor ? actor.settings.threeStarWater : 200f / 3f;
            foreach (float mark in new[] { two, three })
                Round(new Rect(bar.x + bar.width * mark / 100 - 1, bar.y - 6, 3, bar.height + 12), Navy, 1);
            Text(new Rect(bar.xMax + 6, r.y, r.xMax - bar.xMax - 10, r.height), $"{remaining:0}%", 30, TextAnchor.MiddleCenter, true, stars < 2 ? Alarm : Navy);
            Stars(r.center.x - 46, r.yMax + 6, 28, stars, 4);
        }
        void PlayerCorners()
        {
            if (session.Mode == PlayMode.Solo) { PlayerCorner(new Rect(18, H - 96, 380, 78), 0); return; }
            PlayerCorner(new Rect(18, H - 96, 290, 78), 1);
            PlayerCorner(new Rect(W - 308, H - 96, 290, 78), 2);
        }
        void PlayerCorner(Rect r, int player)
        {
            Color color = player == 2 ? Pink : player == 1 ? Teal : Sky;
            Round(r, new Color(Paper.r, Paper.g, Paper.b, .9f), 8);
            Round(new Rect(r.x, r.y, 8, r.height), color, 4);
            bool upper = player == 0 || UpperIs(player);
            Text(new Rect(r.x + 20, r.y + 6, 110, 34), player == 0 ? "혼자" : $"{player}P", 24, TextAnchor.MiddleLeft, true, Navy);
            Text(new Rect(r.x + 20, r.y + 40, 110, 30), player == 0 ? "윗몸+다리" : upper ? "윗몸" : "다리", 18, TextAnchor.MiddleLeft, true, Mute);
            string[] keys = player == 1 ? new[] { "A", "D" } : player == 2 ? new[] { "←", "→" } : new[] { "A", "D", "←", "→" };
            float cap = 52, gap = 8, kx = r.xMax - 12 - keys.Length * cap - (keys.Length - 1) * gap;
            for (int i = 0; i < keys.Length; i++) KeyCap(new Rect(kx + i * (cap + gap), r.y + 10, cap, cap), keys[i], KeyHeld(keys[i]), 24);
        }
        // 콩쥐 머리 위에 잠깐 뜨는 짧은 말 (물 넘침, 아이템, 두꺼비 같은 알림)
        void HeadBubble(string text, Color fill)
        {
            if (string.IsNullOrEmpty(text)) return;
            var actor = session.Character;
            Vector2 p = new Vector2(W * .5f, H * .35f);
            if (actor && Camera.main) p = ToGui(actor.visual.cryOrigin ? actor.visual.cryOrigin.position : actor.transform.TransformPoint(.15f, .45f, 0));
            float w = Mathf.Min(600, text.Length * 22 + 56);
            float x = Mathf.Clamp(p.x - w * .5f, 20, W - w - 20), y = Mathf.Clamp(p.y - 150, 120, H - 200);
            Round(new Rect(x, y + 3, w, 52), new Color(Navy.r, Navy.g, Navy.b, .2f), 8);
            Round(new Rect(x, y, w, 52), Navy, 8);
            Round(new Rect(x + 2, y + 2, w - 4, 48), fill, 7);
            Text(new Rect(x, y, w, 52), text, 22, TextAnchor.MiddleCenter, true, TextOn(fill));
        }

        // 콩쥐 튜토리얼 / 넘어짐 도움말 말풍선
        void TutorBubble()
        {
            var tutor = session.Tutor;
            if (!tutor || !tutor.Talking) return;
            bool danger = tutor.Danger;
            if (Tutor.Frozen) Veil(danger ? .28f : .35f);
            float shake = danger ? Mathf.Sin(Time.unscaledTime * 40) * 3 : 0;
            var r = new Rect(W * .5f - 330 + shake, H - 300, 760, 230);
            if (danger) Round(new Rect(r.x - 8, r.y - 8, r.width + 16, r.height + 16), new Color(Alarm.r, Alarm.g, Alarm.b, .5f + .3f * Mathf.Sin(Time.unscaledTime * 10)), 38);
            Card(r, Color.white, 32, 5);
            // 꼬리
            Round(new Rect(r.x - 26, r.y + 120, 52, 40), Navy, 14);
            Round(new Rect(r.x - 18, r.y + 125, 44, 30), Color.white, 12);
            // 얼굴
            var face = new Rect(r.x - 210, r.y + 20, 190, 190);
            Circle(new Rect(face.x - 6, face.y - 6, face.width + 12, face.height + 12), Navy);
            Circle(face, danger ? Pink : Yellow);
            Face(new Rect(face.x + 22, face.y + 10, 146, 178));
            if (danger) Chip(new Rect(r.x + 24, r.y - 18, 160, 36), "멈춰!", Alarm, null, 20);
            var keys = tutor.Keys;
            float textRight = r.xMax - 24;
            if (keys != null && keys.Length > 0)
            {
                float cap = danger ? 86 : 58, gap = 12, total = keys.Length * cap + (keys.Length - 1) * gap;
                float kx = r.xMax - 28 - total;
                bool pulse = Mathf.Repeat(Time.unscaledTime * 2.5f, 1) < .5f;
                for (int i = 0; i < keys.Length; i++)
                    KeyCap(new Rect(kx + i * (cap + gap), r.y + (danger ? 40 : 62), cap, cap), keys[i], danger ? pulse : KeyHeld(keys[i]), danger ? 40 : 26);
                textRight = kx - 16;
            }
            Text(new Rect(r.x + 36, r.y + 26, textRight - r.x - 36, 140), tutor.Line, 25, TextAnchor.MiddleLeft, true);
            float by = r.yMax - 64;
            if (danger)
            {
                if (Button(new Rect(r.xMax - 200, by - 4, 176, 54), "계속", Teal, 21, "Space")) tutor.Next();
                return;
            }
            if (tutor.WaitsForNext && Button(new Rect(r.xMax - 210, by - 4, 186, 54), "다음", Pink, 22, "Space")) tutor.Next();
            if (Button(new Rect(r.xMax - (tutor.WaitsForNext ? 420 : 210), by - 4, 196, 54), "건너뛰기", Mute, 20, "Tab")) tutor.Skip();
        }
        bool KeyHeld(string label)
        {
            switch (label)
            {
                case "A": return Input.GetKey(KeyCode.A);
                case "D": return Input.GetKey(KeyCode.D);
                case "←": return Input.GetKey(KeyCode.LeftArrow);
                case "→": return Input.GetKey(KeyCode.RightArrow);
                default: return false;
            }
        }

        // ================================================================ overlays
        void PauseCard()
        {
            Veil(.45f);
            var card = At(450, 200, 540, 560);
            HanokFrame(card, "잠깐 쉬어가자", Purple, 36);
            float x = card.x + 110, w = card.width - 220, y = card.y + 70;
            if (Button(new Rect(x, y, w, 74), "계속하기", Pink, 28, "Esc")) session.TogglePause();
            y += 88;
            if (Button(new Rect(x, y, w, 64), "처음부터 다시", Sky, 24, "R")) { session.TogglePause(); session.Retry(); }
            y += 76;
            if (Button(new Rect(x, y, w, 64), session.IsEndless ? "처음 화면으로" : "길 고르기", Teal, 24)) OpenStagePicker();
            y += 76;
            if (Button(new Rect(x, y, w * .48f, 58), session.sound.muted ? "소리 끔" : "소리 켬", Mute, 20, "M")) ToggleSound();
            if (Button(new Rect(x + w * .52f, y, w * .48f, 58), Tutor.HintsOn ? "도움말 켬" : "도움말 끔", Tutor.HintsOn ? Green : Mute, 20)) { Tutor.HintsOn = !Tutor.HintsOn; Click(); }
        }
        void Crying()
        {
            if (session.CryStartedAt < 0 || !Camera.main || !session.Character) return;
            float t = Time.unscaledTime - session.CryStartedAt;
            var actor = session.Character;
            Vector3 source = actor.visual.cryOrigin ? actor.visual.cryOrigin.position : actor.transform.TransformPoint(.15f, .45f, 0);
            Vector2 p = ToGui(source);
            float x = Mathf.Clamp(p.x, 105, W - 105), y = Mathf.Clamp(p.y, 125, H - 170);
            for (int i = 0; i < 6; i++)
            {
                float age = Mathf.Repeat(t * 2.2f + i / 6f, 1), spread = i % 2 == 0 ? -1 : 1;
                Circle(new Rect(x + spread * age * 64 - 7, y - 13 * age + 68 * age * age, 14, 18), new Color(.44f, .8f, 1f, 1 - age));
            }
            var stamp = new Rect(x - 92, y - 100 - Mathf.Abs(Mathf.Sin(t * 17)) * 5, 184, 54);
            Chip(stamp, "엉엉…", Pink, null, 26);
        }
        void FallCard()
        {
            if (session.IsEndless) { EndlessResult(); return; }
            Veil(.4f);
            var card = At(380, 190, 680, 590);
            HanokFrame(card, session.Message, Pink, 34);
            bool hole = session.Message.Contains("구멍");
            Text(new Rect(card.x + 120, card.y + 70, card.width - 240, 60), hole ? "구멍 앞에서는 한 박자 쉬었다가 발을 꾹 눌러 크게!" : "발을 디딘 다음, 몸을 앞발 쪽으로 실어 줘요.", 21, TextAnchor.MiddleCenter, true);
            float water = session.Character ? session.Character.water.Remaining : 0;
            var info = new Rect(card.x + 120, card.y + 146, card.width - 240, 110);
            Round(info, Lavender, 18);
            var jar = CurrentCargo == CargoKind.Water ? Jar(water) : ProcArt.Texture(Cargo.Icon(CurrentCargo));
            if (jar) GUI.DrawTexture(new Rect(info.x + 16, info.y + 10, 90, 90), jar, ScaleMode.ScaleToFit);
            Text(new Rect(info.x + 120, info.y, 320, info.height), $"남은 {Measure} {water:0}%", 30, TextAnchor.MiddleLeft, true);
            if (session.SwappedThisAttempt)
                Chip(new Rect(card.x + 110, card.y + 276, card.width - 220, 54), $"역할 교대!  1P는 {(UpperIs(1) ? "윗몸" : "다리")}, 2P는 {(UpperIs(2) ? "윗몸" : "다리")}", Yellow, Navy, 22);
            if (Button(new Rect(card.x + 100, card.yMax - 128, 300, 96), "다시 하기", Pink, 32, "Space")) { session.Retry(); return; }
            if (Button(new Rect(card.xMax - 280, card.yMax - 116, 180, 72), session.IsDaily ? "로비" : "길 고르기", Teal, 22)) OpenStagePicker();
        }
        void ClearCard()
        {
            Background(Yellow, Pink, new Vector2(W * .5f, H * .45f));
            float t = Time.unscaledTime - resultShownAt;
            int stars = session.ResultStars;
            float water = session.Character ? session.Character.water.Remaining : 0;
            var card = At(300, 190, 840, 630);
            HanokFrame(card, "배달 성공!", Pink, 46);
            for (int i = 0; i < 3; i++)
            {
                float k = Mathf.Clamp01((t - .25f - i * .25f) * 4);
                float size = 130 * (k < 1 ? Mathf.Sin(k * Mathf.PI * .5f) * 1.15f : 1);
                var c = new Rect(card.center.x + (i - 1) * 160 - size * .5f, card.y + 170 + (i == 1 ? -14 : 0) - size * .5f, size, size);
                if (size > 1) Star(c, i < stars);
            }
            var info = new Rect(card.x + 100, card.y + 260, card.width - 200, 200);
            bool timed = session.IsRace;
            if (session.VillageGained > 0 || session.DailyRewarded)
                Chip(new Rect(card.center.x - 230, card.yMax - 166, 460, 36),
                    (session.DailyRewarded ? $"오늘의 선물 엽전 +{DailyDelivery.RewardCoins}   ·   " : "") + $"마을 일손 +{session.VillageGained}", Green, null, 18);
            if (timed)
            {
                if (session.Ghost && session.CurrentRival.value > 0)
                {
                    bool won = session.RunTime < session.CurrentRival.value;
                    Chip(new Rect(info.center.x - 190, info.y - 30, 380, 34), won ? $"{RivalName(session.CurrentRival)} 이겼다!" : $"{RivalName(session.CurrentRival)}에게 졌어요", won ? Pink : Mute, null, 18);
                }
                Text(new Rect(info.x, info.y + 8, info.width, 40), $"기록 {ModeText.Seconds(session.RunTime)}" + (session.BestBefore >= 0 ? $"   ·   전 최고 {ModeText.Seconds(session.BestBefore)}" : ""), 24, TextAnchor.MiddleCenter, true, session.BestBefore < 0 || session.RunTime < session.BestBefore ? Alarm : Navy);
                RankSection(new Rect(info.x + 30, info.y + 54, info.width - 60, 140), 4, 18);
                if (session.NeedsName) return;
            }
            else
            {
                Text(new Rect(info.x, info.y + 30, info.width, 50), $"남은 {Measure} {water:0}%   ·   엽전 +{session.RunCoins}", 28, TextAnchor.MiddleCenter, true);
                if (!session.freeStageSelectForTesting && stars > session.PreviousBest && session.PreviousBest >= 0)
                    Text(new Rect(info.x, info.y + 90, info.width, 34), "별 최고 기록 갱신!", 20, TextAnchor.MiddleCenter, true, Alarm);
                if (session.Mode != PlayMode.Solo)
                {
                    // 둘이 서로 웃고 탓할 거리: 윗몸은 흘린 물, 다리는 꽈당
                    int upperP = UpperIs(1) ? 1 : 2, lowerP = 3 - upperP;
                    Chip(new Rect(info.x + 10, info.y + 134, info.width * .5f - 20, 52), $"{upperP}P 윗몸 · 잃은 {Measure} {Mathf.Max(0, 100 - water):0}%", upperP == 1 ? Teal : Pink, null, 20);
                    Chip(new Rect(info.center.x + 10, info.y + 134, info.width * .5f - 20, 52), $"{lowerP}P 다리 · 꽈당 {session.Falls}번", lowerP == 1 ? Teal : Pink, null, 20);
                }
            }
            float by = card.yMax - 124, bw = 196, gap = 20, bx = card.center.x - (bw * 3 + gap * 2) * .5f;
            if (Button(new Rect(bx, by, bw, 84), "길 고르기", Lavender, 22, "Esc")) { OpenStagePicker(); return; }
            if (Button(new Rect(bx + bw + gap, by, bw, 84), "다시", Lavender, 24, "R")) { session.Retry(); return; }
            if (Button(new Rect(bx + (bw + gap) * 2, by, bw, 84), session.IsDaily ? "로비" : session.IsLastStage ? "다른 길" : "다음 길", Pink, 26, "Space")) ClearPrimary();
        }
        void InputDebug(BalanceCharacter actor)
        {
            var log = actor.InputLog;
            Rect box = new Rect(16, H - 30 - log.Count * 24 - 34, 560, log.Count * 24 + 44);
            Ink.Fill(box, new Color(0, 0, 0, .62f));
            Text(new Rect(box.x + 12, box.y + 6, box.width - 24, 26), $"걸음 입력 기록 (F3)   예약 {actor.PendingCount}개", 17, TextAnchor.MiddleLeft, true, Color.white);
            for (int i = 0; i < log.Count; i++)
                Text(new Rect(box.x + 12, box.y + 36 + i * 24, box.width - 24, 24), log[i], 16, TextAnchor.MiddleLeft, false,
                    log[i].Contains("무시") || log[i].Contains("삭제") || log[i].Contains("만료") ? new Color(1, .6f, .55f) : Color.white);
        }
        void AchievementBanner()
        {
            if (Time.unscaledTime >= Achievements.BannerUntil || string.IsNullOrEmpty(Achievements.Banner)) return;
            float left = Achievements.BannerUntil - Time.unscaledTime, rise = Mathf.Clamp01((3.2f - left) * 6) * Mathf.Clamp01(left * 4);
            var r = new Rect(W * .5f - 330, H - 60 - 90 * rise, 660, 66);
            Card(r, Yellow, 33, 4);
            Star(new Rect(r.x + 14, r.y + 8, 50, 50), true);
            Text(new Rect(r.x + 70, r.y, r.width - 86, r.height), Achievements.Banner, 22, TextAnchor.MiddleCenter, true);
        }
    }
}
