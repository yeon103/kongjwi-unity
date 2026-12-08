using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // Hand-drawn IMGUI shapes generated at runtime: hanji paper, wobbly ink outlines, stars.
    // Shapes are cached per size, so callers must not animate width or height every frame.
    public static class Ink
    {
        const float Sampling = 1.25f;
        const float Margin = 3;
        struct Shape { public Texture2D fill, line; }
        static readonly Dictionary<long, Shape> shapes = new Dictionary<long, Shape>();
        static Texture2D paper;
        static bool releaseHooked;
        // Generated textures are not assets; drop them when play ends so the Editor does not keep every session's set.
        static void Release()
        {
            foreach (var shape in shapes.Values) { if (shape.fill) Object.Destroy(shape.fill); if (shape.line) Object.Destroy(shape.line); }
            shapes.Clear();
            if (paper) Object.Destroy(paper);
            paper = null;
        }
        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }
        static int Wrap(int value, int period) => period <= 0 ? value : ((value % period) + period) % period;
        static float Noise(float x, float y, int seed, int period = 0)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(Wrap(xi, period), Wrap(yi, period), seed), b = Hash(Wrap(xi + 1, period), Wrap(yi, period), seed);
            float c = Hash(Wrap(xi, period), Wrap(yi + 1, period), seed), d = Hash(Wrap(xi + 1, period), Wrap(yi + 1, period), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }
        static float RoundBox(Vector2 p, Vector2 half, float radius)
        {
            radius = Mathf.Min(radius, Mathf.Min(half.x, half.y));
            Vector2 q = new Vector2(Mathf.Abs(p.x) - half.x + radius, Mathf.Abs(p.y) - half.y + radius);
            return new Vector2(Mathf.Max(q.x, 0), Mathf.Max(q.y, 0)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0) - radius;
        }
        static float StarShape(Vector2 p, float outer)
        {
            const float Sector = Mathf.PI * 2 / 5;
            float inner = outer * .5f;
            float angle = Mathf.Atan2(p.x, p.y);
            float local = Mathf.Abs(Mathf.Repeat(angle + Sector * .5f, Sector) - Sector * .5f);
            Vector2 tip = new Vector2(outer, 0), valley = new Vector2(inner * Mathf.Cos(Sector * .5f), inner * Mathf.Sin(Sector * .5f));
            Vector2 edge = valley - tip, direction = new Vector2(Mathf.Cos(local), Mathf.Sin(local));
            float boundary = (tip.x * edge.y - tip.y * edge.x) / (direction.x * edge.y - direction.y * edge.x);
            return (p.magnitude - boundary) * .72f;
        }
        static Shape Get(int kind, int width, int height, int radius, int seed, int lineWidth)
        {
            long key = kind | ((long)width << 2) | ((long)height << 15) | ((long)radius << 28) | ((long)seed << 38) | ((long)lineWidth << 48);
            if (shapes.TryGetValue(key, out var shape) && shape.fill) return shape;
            int tw = Mathf.CeilToInt(width * Sampling), th = Mathf.CeilToInt(height * Sampling);
            var fill = new Color32[tw * th]; var line = new Color32[tw * th];
            Vector2 center = new Vector2(width, height) * .5f, half = center - Vector2.one * Margin;
            float wobble = Mathf.Min(1.7f, Mathf.Min(width, height) * .06f);
            for (int y = 0; y < th; y++)
                for (int x = 0; x < tw; x++)
                {
                    Vector2 p = new Vector2((x + .5f) / Sampling, (y + .5f) / Sampling);
                    float d = kind == 1 ? StarShape(p - center, Mathf.Min(half.x, half.y)) : RoundBox(p - center, half, radius);
                    d += (Noise(p.x / 34, p.y / 34, seed) - .5f) * 2 * wobble + (Noise(p.x / 8, p.y / 8, seed + 3) - .5f) * .7f;
                    float stroke = lineWidth * (.72f + .56f * Noise(p.x / 52, p.y / 52, seed + 11));
                    byte fa = (byte)(Mathf.Clamp01(.5f - d * Sampling) * 255);
                    byte la = (byte)(Mathf.Clamp01(.5f - (Mathf.Abs(d + stroke * .5f) - stroke * .5f) * Sampling) * 255);
                    fill[y * tw + x] = new Color32(255, 255, 255, fa);
                    line[y * tw + x] = new Color32(255, 255, 255, la);
                }
            shape = new Shape { fill = Make(tw, th, fill, TextureWrapMode.Clamp), line = Make(tw, th, line, TextureWrapMode.Clamp) };
            shapes[key] = shape;
            return shape;
        }
        static Texture2D Make(int width, int height, Color32[] pixels, TextureWrapMode wrap)
        {
            if (!releaseHooked) { releaseHooked = true; Application.quitting += Release; }
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = wrap, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixels32(pixels); texture.Apply(false, true);
            return texture;
        }
        static void Draw(Rect rect, Texture2D texture, Color color)
        {
            if (color.a <= 0 || !texture) return;
            var old = GUI.color; GUI.color = color; GUI.DrawTexture(rect, texture); GUI.color = old;
        }
        public static void Fill(Rect rect, Color color) => Draw(rect, Texture2D.whiteTexture, color);
        // Rounded sticker with an uneven pen outline. Pass a clear fill for an outline only.
        public static void Panel(Rect rect, Color fill, Color line, float radius = 16, int seed = 1, float lineWidth = 3)
        {
            int w = Mathf.Max(8, Mathf.RoundToInt(rect.width)), h = Mathf.Max(8, Mathf.RoundToInt(rect.height));
            var shape = Get(0, w, h, Mathf.RoundToInt(radius), seed, Mathf.RoundToInt(lineWidth));
            Draw(rect, shape.fill, fill); Draw(rect, shape.line, line);
        }
        public static void Star(Rect rect, Color fill, Color line, int seed = 1)
        {
            int size = Mathf.Max(12, Mathf.RoundToInt(rect.width));
            var shape = Get(1, size, size, 0, seed, Mathf.Max(2, size / 16));
            Draw(rect, shape.fill, fill); Draw(rect, shape.line, line);
        }
        public static void Line(Vector2 from, Vector2 to, Color color, float width = 3)
        {
            Vector2 delta = to - from; float length = delta.magnitude;
            if (length < .01f) return;
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(from, Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg), Vector3.one);
            Fill(new Rect(0, -width * .5f, length, width), color);
            GUI.matrix = matrix;
        }
        public static Matrix4x4 Tilt(Vector2 pivot, float degrees)
        {
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0, 0, degrees), Vector3.one) * Matrix4x4.Translate(-pivot);
            return matrix;
        }
        // Tiled hanji sheet: soft mottling plus a few long fibres.
        public static void Paper(Rect rect, Color tint)
        {
            const int Size = 256;
            if (!paper)
            {
                var pixels = new Color32[Size * Size];
                var shade = new float[Size * Size];
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                        shade[y * Size + x] = .955f + .03f * Noise(x / 32f, y / 32f, 5, 8) + .015f * Noise(x / 6.4f, y / 6.4f, 9, 40);
                var random = new System.Random(41);
                for (int i = 0; i < 90; i++)
                {
                    float x = random.Next(Size), y = random.Next(Size), angle = (float)random.NextDouble() * Mathf.PI * 2;
                    float tone = random.NextDouble() < .6 ? -.035f : .03f; int length = 10 + random.Next(26);
                    for (int step = 0; step < length; step++)
                    {
                        angle += ((float)random.NextDouble() - .5f) * .35f;
                        x += Mathf.Cos(angle); y += Mathf.Sin(angle);
                        shade[Wrap((int)y, Size) * Size + Wrap((int)x, Size)] += tone;
                    }
                }
                for (int i = 0; i < pixels.Length; i++) { byte v = (byte)(Mathf.Clamp01(shade[i]) * 255); pixels[i] = new Color32(v, v, v, 255); }
                paper = Make(Size, Size, pixels, TextureWrapMode.Repeat);
            }
            var old = GUI.color; GUI.color = tint;
            GUI.DrawTextureWithTexCoords(rect, paper, new Rect(rect.x / Size, rect.y / Size, rect.width / Size, rect.height / Size));
            GUI.color = old;
        }
    }
}
