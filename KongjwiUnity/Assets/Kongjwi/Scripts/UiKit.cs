using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // Generated UI sprites in Resources/UIKit, drawn with IMGUI. Panels, cards and pills are nine-sliced so one
    // sprite fits any rectangle without stretching its rounded corners or outline.
    public static class UiKit
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        public static Texture2D Get(string name)
        {
            if (cache.TryGetValue(name, out var texture) && texture) return texture;
            texture = Resources.Load<Texture2D>("UIKit/" + name);
            cache[name] = texture;
            return texture;
        }

        // texBorder: corner size in texture pixels (fraction of the sprite's shorter side, 0..0.5).
        // screenBorder: how big that corner is drawn, clamped so opposite corners never overlap.
        public static void Sliced(Rect rect, Texture2D texture, float texBorder, float screenBorder, Color tint)
        {
            if (!texture || Event.current.type != EventType.Repaint) return;
            float tb = Mathf.Clamp(texBorder, 0, .5f) * Mathf.Min(texture.width, texture.height);
            float sb = Mathf.Min(screenBorder, rect.width * .5f, rect.height * .5f);
            float u = tb / texture.width, v = tb / texture.height;
            float[] xs = { rect.xMin, rect.xMin + sb, rect.xMax - sb, rect.xMax };
            float[] ys = { rect.yMin, rect.yMin + sb, rect.yMax - sb, rect.yMax };
            float[] us = { 0, u, 1 - u, 1 };
            // GUI y grows downward, texture v grows upward.
            float[] vs = { 1, 1 - v, v, 0 };
            var old = GUI.color; GUI.color = old * tint;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var part = Rect.MinMaxRect(xs[i], ys[j], xs[i + 1], ys[j + 1]);
                    if (part.width <= 0 || part.height <= 0) continue;
                    GUI.DrawTextureWithTexCoords(part, texture, Rect.MinMaxRect(us[i], vs[j + 1], us[i + 1], vs[j]));
                }
            GUI.color = old;
        }

        // 가로로만 늘리는 3조각: 양 끝(endFrac = 그림 너비 대비 끝 조각 비율)은 비율을 지키고 가운데만 늘린다.
        public static void ThreeSlice(Rect rect, Texture2D texture, float endFrac, Color tint)
        {
            if (!texture || Event.current.type != EventType.Repaint) return;
            float endPx = endFrac * texture.width;
            float end = Mathf.Min(rect.height * endPx / texture.height, rect.width * .5f);
            float[] xs = { rect.xMin, rect.xMin + end, rect.xMax - end, rect.xMax };
            float[] us = { 0, endFrac, 1 - endFrac, 1 };
            var old = GUI.color; GUI.color = old * tint;
            // 가운데를 먼저 양옆으로 조금 넓혀 그리고 양 끝을 덮는다: 조각 사이 틈(세로 실선)이 안 보이게.
            const float Overlap = 1.5f;
            foreach (int i in new[] { 1, 0, 2 })
            {
                var part = Rect.MinMaxRect(xs[i] - (i == 1 ? Overlap : 0), rect.yMin, xs[i + 1] + (i == 1 ? Overlap : 0), rect.yMax);
                if (xs[i + 1] - xs[i] <= 0) continue;
                GUI.DrawTextureWithTexCoords(part, texture, Rect.MinMaxRect(us[i], 0, us[i + 1], 1));
            }
            GUI.color = old;
        }

        // 네 변 두께가 다른 9조각. tex = 그림에서 왼/오른/위/아래 테두리 비율(0..0.5), screen = 화면에서 그 두께(px).
        public static void Sliced9(Rect rect, Texture2D texture, Vector4 tex, Vector4 screen, Color tint)
        {
            if (!texture || Event.current.type != EventType.Repaint) return;
            float[] xs = { rect.xMin, rect.xMin + screen.x, rect.xMax - screen.y, rect.xMax };
            float[] ys = { rect.yMin, rect.yMin + screen.z, rect.yMax - screen.w, rect.yMax };
            float[] us = { 0, tex.x, 1 - tex.y, 1 };
            float[] vs = { 1, 1 - tex.z, tex.w, 0 };
            var old = GUI.color; GUI.color = old * tint;
            for (int i = 0; i < 3; i++)
                for (int j = 0; j < 3; j++)
                {
                    var part = Rect.MinMaxRect(xs[i], ys[j], xs[i + 1], ys[j + 1]);
                    if (part.width <= 0 || part.height <= 0) continue;
                    GUI.DrawTextureWithTexCoords(part, texture, Rect.MinMaxRect(us[i], vs[j + 1], us[i + 1], vs[j]));
                }
            GUI.color = old;
        }

        // 가로로 이어 붙이기 (기와 띠 같은 것).
        public static void TileX(Rect rect, Texture2D texture, Color tint)
        {
            if (!texture || Event.current.type != EventType.Repaint) return;
            float w = rect.height * texture.width / texture.height;
            var old = GUI.color; GUI.color = old * tint;
            for (float x = rect.xMin; x < rect.xMax; x += w - 1)
            {
                float part = Mathf.Min(w, rect.xMax - x);
                GUI.DrawTextureWithTexCoords(new Rect(x, rect.y, part, rect.height), texture, new Rect(0, 0, part / w, 1));
            }
            GUI.color = old;
        }

        public static void Image(Rect rect, Texture2D texture, Color tint, ScaleMode mode = ScaleMode.ScaleToFit)
        {
            if (!texture) return;
            var old = GUI.color; GUI.color = old * tint;
            GUI.DrawTexture(rect, texture, mode);
            GUI.color = old;
        }
    }
}
