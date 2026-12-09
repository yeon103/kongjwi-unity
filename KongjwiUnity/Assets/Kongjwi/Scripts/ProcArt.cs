using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // 코드로 그리는 작은 그림들(엽전, 물방울, 떡, 모래시계, 새, 나비, 구름, 꽃잎…). 따로 이미지 파일이 없어도 돌아간다.
    // Resources/UserArt 에 같은 이름의 PNG(예: Coin.png)를 넣으면 그 그림을 대신 쓴다.
    public static class ProcArt
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static readonly Color Ink = new Color(.24f, .18f, .14f);

        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var sprite) && sprite) return sprite;
            var supplied = Resources.Load<Texture2D>("UserArt/" + name);
            if (supplied) sprite = Sprite.Create(supplied, new Rect(0, 0, supplied.width, supplied.height), new Vector2(.5f, .5f), supplied.width);
            else sprite = Make(name);
            cache[name] = sprite;
            return sprite;
        }
        public static Texture2D Texture(string name) { var s = Get(name); return s ? s.texture : null; }

        static Sprite Make(string name)
        {
            switch (name)
            {
                case "Square": return Draw(name, 64, 64, 64, (u, v) => Color.white);
                case "Circle": return Draw(name, 64, 64, 64, (u, v) => White(Fill(Disk(u, v, .5f, .5f, .48f))));
                case "Coin": return Draw(name, 96, 96, 96, Coin);
                case "Water": return Draw(name, 96, 96, 96, Drop);
                case "RiceCake": return Draw(name, 96, 96, 96, RiceCake);
                case "Hourglass": return Draw(name, 96, 96, 96, Hourglass);
                case "Bird0": return Draw(name, 96, 64, 96, (u, v) => Bird(u, v, true));
                case "Bird1": return Draw(name, 96, 64, 96, (u, v) => Bird(u, v, false));
                case "Butterfly0": return Draw(name, 64, 64, 64, (u, v) => Butterfly(u, v, 1));
                case "Butterfly1": return Draw(name, 64, 64, 64, (u, v) => Butterfly(u, v, .35f));
                case "Cloud": return Draw(name, 192, 96, 96, Cloud);
                case "Petal": return Draw(name, 32, 32, 32, (u, v) => Tint(new Color(1, .76f, .82f), Fill(Ellipse(u, v, .5f, .5f, .42f, .26f))));
                case "Leaf": return Draw(name, 32, 32, 32, (u, v) => Tint(new Color(.55f, .72f, .35f), Fill(Ellipse(u, v, .5f, .5f, .44f, .2f))));
                case "Sparkle": return Draw(name, 48, 48, 48, Sparkle);
                case "Flower": return Draw(name, 64, 64, 64, Flower);
                case "Glow": return Draw(name, 64, 64, 64, (u, v) => new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - Vector2.Distance(new Vector2(u, v), new Vector2(.5f, .5f)) * 2), 2)));
                case "Flag": return Draw(name, 64, 48, 64, (u, v) => Outlined(Box(u, v, .5f, .5f, .42f, .32f, .05f), new Color(.86f, .3f, .26f)));
                case "JarIcon": return Draw(name, 96, 96, 96, JarIcon);
                case "EggBasket": return Draw(name, 128, 128, 128, EggBasket);
                case "SoupPot": return Draw(name, 128, 128, 128, SoupPot);
                case "Baby": return Draw(name, 128, 128, 128, Baby);
                case "CrackedJar": return Draw(name, 128, 128, 128, CrackedJar);
                case "SkirtIcon": return Draw(name, 96, 96, 96, SkirtIcon);
                case "ShoeIcon": return Draw(name, 96, 64, 96, ShoeIcon);
                case "Shoe": return Draw(name, 96, 64, 96, (u, v) => { var c = ShoeIcon(u, v); return new Color(Mathf.Lerp(c.r, 1f, c.r), Mathf.Lerp(c.g, .55f, c.g), Mathf.Lerp(c.b, .7f, c.b), c.a); });
                case "Check": return Draw(name, 64, 64, 64, CheckMark);
                case "Lock": return Draw(name, 64, 64, 64, LockIcon);
                case "Gift": return Draw(name, 96, 96, 96, Gift);
                case "Lantern": return Draw(name, 64, 96, 64, Lantern);
                case "Tassel": return Draw(name, 48, 140, 48, Tassel);
                case "Tail": return Draw(name, 48, 48, 48, (u, v) => White(Fill(Mathf.Max(-v + .02f, Mathf.Abs(u - .5f) - (v) * .5f))));
                default: return Draw(name, 4, 4, 4, (u, v) => Color.white);
            }
        }

        static Sprite Draw(string name, int w, int h, float ppu, Func<float, float, Color> shade)
        {
            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name + " (generated)", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = shade((x + .5f) / w, (y + .5f) / h);
            texture.SetPixels(pixels); texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(.5f, .5f), ppu);
        }

        // ---- 거리 함수 (음수 = 안쪽)
        const float AA = .02f;
        static float Fill(float sd, float aa = AA) => Mathf.Clamp01(.5f - sd / aa);
        static float Disk(float u, float v, float cx, float cy, float r) => Vector2.Distance(new Vector2(u, v), new Vector2(cx, cy)) - r;
        static float Ellipse(float u, float v, float cx, float cy, float rx, float ry)
        {
            float x = (u - cx) / rx, y = (v - cy) / ry; return (Mathf.Sqrt(x * x + y * y) - 1) * Mathf.Min(rx, ry);
        }
        static float Box(float u, float v, float cx, float cy, float hx, float hy, float round = 0)
        {
            float dx = Mathf.Abs(u - cx) - hx + round, dy = Mathf.Abs(v - cy) - hy + round;
            return new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0) - round;
        }
        static float Segment(float u, float v, Vector2 a, Vector2 b, float r)
        {
            Vector2 p = new Vector2(u, v), ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector2.Distance(p, a + ab * t) - r;
        }
        static Color White(float a) => new Color(1, 1, 1, a);
        static Color Tint(Color c, float a) => new Color(c.r, c.g, c.b, c.a * a);
        // 바깥 먹선 + 안쪽 색. sd 하나로 테두리 있는 도형을 칠한다.
        static Color Outlined(float sd, Color fill, float line = .035f)
        {
            float outer = Fill(sd - line), inner = Fill(sd);
            return new Color(Mathf.Lerp(Ink.r, fill.r, inner), Mathf.Lerp(Ink.g, fill.g, inner), Mathf.Lerp(Ink.b, fill.b, inner), outer);
        }
        static Color Over(Color under, Color over) => new Color(
            Mathf.Lerp(under.r, over.r, over.a), Mathf.Lerp(under.g, over.g, over.a), Mathf.Lerp(under.b, over.b, over.a), Mathf.Max(under.a, over.a));

        static Color Coin(float u, float v)
        {
            float outer = Disk(u, v, .5f, .5f, .4f);
            float hole = Box(u, v, .5f, .5f, .1f, .1f);
            float shape = Mathf.Max(outer, -hole);
            Color gold = new Color(.98f, .78f, .28f);
            float shine = Mathf.Clamp01(1 - Disk(u, v, .38f, .64f, 0) * 3.2f) * .45f;
            gold = Color.Lerp(gold, Color.white, shine);
            var c = Outlined(shape, gold);
            float ring = Mathf.Abs(Disk(u, v, .5f, .5f, .3f)) - .012f;
            if (outer < -.03f) c = Over(c, Tint(new Color(.78f, .55f, .15f), Fill(ring) * .8f));
            return c;
        }
        static Color Drop(float u, float v)
        {
            float circle = Disk(u, v, .5f, .38f, .27f);
            float half = .27f * Mathf.Clamp01(1 - (v - .38f) / .52f);
            float cone = v > .38f ? Mathf.Abs(u - .5f) - half : 1;
            float shape = Mathf.Min(circle, Mathf.Max(cone, v - .9f));
            var c = Outlined(shape, new Color(.42f, .76f, .95f));
            float shine = Ellipse(u, v, .41f, .44f, .06f, .1f);
            return Over(c, White(Fill(shine) * .85f));
        }
        static Color RiceCake(float u, float v)
        {
            var c = Outlined(Box(u, v, .5f, .3f, .36f, .11f, .08f), new Color(.98f, .96f, .9f));
            c = Over(c, Outlined(Box(u, v, .5f, .48f, .33f, .1f, .08f), new Color(.98f, .7f, .78f)));
            c = Over(c, Outlined(Box(u, v, .5f, .66f, .3f, .1f, .08f), new Color(.6f, .8f, .5f)));
            return c;
        }
        static Color Hourglass(float u, float v)
        {
            float frameTop = Box(u, v, .5f, .87f, .3f, .05f, .02f), frameBottom = Box(u, v, .5f, .13f, .3f, .05f, .02f);
            float width = .04f + .2f * Mathf.Abs(v - .5f) / .32f;
            float glass = Mathf.Max(Mathf.Abs(u - .5f) - width, Mathf.Abs(v - .5f) - .33f);
            var c = Outlined(glass, new Color(.85f, .95f, 1f));
            float sandTop = Mathf.Max(glass + .03f, .58f - v), sandBottom = Mathf.Max(glass + .03f, v - .3f);
            c = Over(c, Tint(new Color(.95f, .76f, .4f), Fill(Mathf.Min(sandTop, sandBottom))));
            c = Over(c, Outlined(Mathf.Min(frameTop, frameBottom), new Color(.62f, .42f, .26f), .025f));
            return c;
        }
        static Color Bird(float u, float v, bool up)
        {
            Vector2 body = new Vector2(.5f, .42f);
            float wingY = up ? .8f : .18f, tipY = up ? .62f : .32f;
            float d = Ellipse(u, v, .5f, .42f, .13f, .07f);
            d = Mathf.Min(d, Segment(u, v, body, new Vector2(.28f, wingY), .035f));
            d = Mathf.Min(d, Segment(u, v, new Vector2(.28f, wingY), new Vector2(.06f, tipY), .025f));
            d = Mathf.Min(d, Segment(u, v, body, new Vector2(.72f, wingY), .035f));
            d = Mathf.Min(d, Segment(u, v, new Vector2(.72f, wingY), new Vector2(.94f, tipY), .025f));
            return Tint(new Color(.22f, .2f, .22f), Fill(d, .03f));
        }
        static Color Butterfly(float u, float v, float open)
        {
            float x = .5f + (u - .5f) / Mathf.Max(.2f, open);
            float wings = Mathf.Min(Ellipse(x, v, .3f, .62f, .2f, .2f), Ellipse(x, v, .7f, .62f, .2f, .2f));
            wings = Mathf.Min(wings, Mathf.Min(Ellipse(x, v, .35f, .32f, .14f, .13f), Ellipse(x, v, .65f, .32f, .14f, .13f)));
            var c = Outlined(wings, new Color(1f, .82f, .35f), .05f);
            c = Over(c, Tint(Ink, Fill(Ellipse(u, v, .5f, .48f, .04f, .26f))));
            return c;
        }
        static Color Cloud(float u, float v)
        {
            float y = v * .5f;
            float d = Ellipse(u, y, .5f, .17f, .42f, .1f);
            d = Mathf.Min(d, Disk(u, y, .36f, .24f, .13f));
            d = Mathf.Min(d, Disk(u, y, .56f, .28f, .17f));
            d = Mathf.Min(d, Disk(u, y, .72f, .22f, .11f));
            return White(Fill(d, .03f) * .88f);
        }
        static Color Sparkle(float u, float v)
        {
            float x = Mathf.Abs(u - .5f), y = Mathf.Abs(v - .5f);
            float star = Mathf.Sqrt(x) + Mathf.Sqrt(y) - .55f;
            return new Color(1, .96f, .7f, Fill(star, .05f));
        }
        // 꾸미기 아이콘: 흰 바탕 + 먹선. GUI.color로 칠하면 바탕만 물들고 먹선은 그대로 남는다.
        static readonly Color Paper = Color.white;
        static Color JarIcon(float u, float v)
        {
            float body = Ellipse(u, v, .5f, .44f, .36f, .3f);
            float neck = Box(u, v, .5f, .76f, .16f, .07f, .03f);
            float rim = Box(u, v, .5f, .84f, .22f, .045f, .03f);
            var c = Outlined(Mathf.Min(body, Mathf.Min(neck, rim)), Paper, .04f);
            return Over(c, Tint(Color.white, Fill(Ellipse(u, v, .38f, .52f, .07f, .1f)) * .8f));
        }
        static Color SkirtIcon(float u, float v)
        {
            float t = Mathf.Clamp01((.84f - v) / .7f);
            float half = Mathf.Lerp(.16f, .42f, t);
            float skirt = Mathf.Max(Mathf.Abs(u - .5f) - half, Mathf.Max(v - .84f, .14f - v));
            var c = Outlined(skirt, Paper, .04f);
            float band = Box(u, v, .5f, .82f, .19f, .05f, .02f);
            c = Over(c, Outlined(band, new Color(.98f, .95f, .85f), .03f));
            for (int i = -1; i <= 1; i++) c = Over(c, Tint(Ink, Fill(Segment(u, v, new Vector2(.5f + i * .06f, .74f), new Vector2(.5f + i * .2f, .2f), .008f)) * .35f));
            return c;
        }
        static Color ShoeIcon(float u, float v)
        {
            float sole = Ellipse(u, v, .48f, .36f, .4f, .2f);
            float cut = Ellipse(u, v, .44f, .62f, .26f, .16f);
            float toe = Disk(u, v, .9f, .5f, .08f);
            var c = Outlined(Mathf.Min(Mathf.Max(sole, -cut + .02f), toe), Paper, .045f);
            return c;
        }
        static Color CheckMark(float u, float v)
        {
            float d = Mathf.Min(Segment(u, v, new Vector2(.22f, .52f), new Vector2(.42f, .3f), .08f), Segment(u, v, new Vector2(.42f, .3f), new Vector2(.8f, .74f), .08f));
            var c = Outlined(Disk(u, v, .5f, .5f, .44f), new Color(.36f, .78f, .42f), .05f);
            return Over(c, White(Fill(d)));
        }
        static Color LockIcon(float u, float v)
        {
            float shackle = Mathf.Abs(Disk(u, v, .5f, .6f, .17f)) - .05f;
            shackle = Mathf.Max(shackle, .58f - v);
            var c = Outlined(shackle, new Color(.7f, .7f, .78f), .03f);
            c = Over(c, Outlined(Box(u, v, .5f, .38f, .26f, .2f, .05f), new Color(1f, .8f, .25f), .04f));
            return Over(c, Tint(Ink, Fill(Disk(u, v, .5f, .4f, .05f))));
        }
        static Color Gift(float u, float v)
        {
            var c = Outlined(Box(u, v, .5f, .36f, .34f, .26f, .04f), new Color(1f, .45f, .6f), .04f);
            c = Over(c, Outlined(Box(u, v, .5f, .66f, .38f, .08f, .03f), new Color(1f, .55f, .7f), .04f));
            c = Over(c, Tint(new Color(1f, .85f, .3f), Fill(Box(u, v, .5f, .45f, .06f, .35f))));
            c = Over(c, Outlined(Mathf.Min(Ellipse(u, v, .36f, .82f, .13f, .08f), Ellipse(u, v, .64f, .82f, .13f, .08f)), new Color(1f, .85f, .3f), .035f));
            return c;
        }
        // 청사초롱: 위아래 나무 뚜껑 + 노랗게 빛나는 몸통 + 먹선 살.
        static Color Lantern(float u, float v)
        {
            v = v * 1.5f; // 세로로 긴 그림을 정사각 좌표로
            float body = Box(u, v, .5f, .74f, .34f, .4f, .16f);
            var glow = Color.Lerp(new Color(1f, .97f, .72f), new Color(.98f, .72f, .28f), Mathf.Clamp01(Mathf.Abs(u - .5f) * 2.4f));
            var c = Outlined(body, glow, .045f);
            for (int i = -1; i <= 1; i += 2) c = Over(c, Tint(Ink, Fill(Mathf.Max(Mathf.Abs(u - .5f - i * .15f) - .012f, Mathf.Abs(v - .74f) - .38f)) * .6f));
            c = Over(c, Outlined(Box(u, v, .5f, 1.2f, .26f, .07f, .03f), new Color(.62f, .38f, .22f), .04f));
            c = Over(c, Outlined(Box(u, v, .5f, .28f, .24f, .06f, .03f), new Color(.62f, .38f, .22f), .04f));
            c = Over(c, Tint(Ink, Fill(Box(u, v, .5f, 1.38f, .025f, .1f))));
            c = Over(c, Outlined(Box(u, v, .5f, .14f, .1f, .08f, .04f), new Color(.86f, .36f, .3f), .03f));
            return c;
        }
        // 노리개: 매듭 + 다홍 술.
        static Color Tassel(float u, float v)
        {
            float y = v * (140f / 48f); // 0~2.9
            var coral = new Color(.93f, .52f, .48f);
            var c = Tint(Ink, Fill(Box(u, y, .5f, 2.6f, .03f, .3f)));
            float knot = 1;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI / 2 + Mathf.PI / 4;
                knot = Mathf.Min(knot, Disk(u, y, .5f + Mathf.Cos(a) * .17f, 2.15f + Mathf.Sin(a) * .17f, .15f));
            }
            c = Over(c, Outlined(knot, coral, .04f));
            c = Over(c, Outlined(Disk(u, y, .5f, 2.15f, .08f), new Color(1f, .82f, .4f), .03f));
            c = Over(c, Outlined(Box(u, y, .5f, 1.72f, .14f, .07f, .03f), new Color(1f, .82f, .4f), .035f));
            float half = Mathf.Lerp(.12f, .3f, Mathf.Clamp01((1.62f - y) / 1.4f));
            float strands = Mathf.Max(Mathf.Abs(u - .5f) - half, Mathf.Max(y - 1.64f, .12f - y));
            c = Over(c, Outlined(strands, coral, .04f));
            for (int i = -2; i <= 2; i++) c = Over(c, Tint(new Color(.7f, .3f, .28f), Fill(Mathf.Max(Mathf.Abs(u - .5f - i * half * .38f) - .01f, Mathf.Max(y - 1.5f, .2f - y))) * .6f));
            return c;
        }

        static Color Flower(float u, float v)
        {
            float d = 1;
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2 / 5 + Mathf.PI / 2;
                d = Mathf.Min(d, Disk(u, v, .5f + Mathf.Cos(a) * .2f, .5f + Mathf.Sin(a) * .2f, .16f));
            }
            var c = Outlined(d, new Color(.98f, .55f, .66f));
            return Over(c, Outlined(Disk(u, v, .5f, .5f, .09f), new Color(1f, .86f, .4f), .025f));
        }
        // ---- 나르는 것
        static Color EggBasket(float u, float v)
        {
            var c = new Color(0, 0, 0, 0);
            Vector3[] eggs = { new Vector3(.3f, .56f, 0), new Vector3(.7f, .56f, 0), new Vector3(.5f, .63f, 0) };
            foreach (var e in eggs) c = Over(c, Outlined(Ellipse(u, v, e.x, e.y, .14f, .18f), new Color(1f, .96f, .86f), .03f));
            float basket = Mathf.Max(Box(u, v, .5f, .32f, .4f, .17f, .06f), -(v - .1f));
            var weave = new Color(.78f, .55f, .3f);
            float stripe = Mathf.Abs(Mathf.Repeat(u * 7 + v * 3, 1) - .5f);
            if (stripe < .1f) weave = new Color(.66f, .44f, .22f);
            c = Over(c, Outlined(basket, weave, .035f));
            c = Over(c, Outlined(Box(u, v, .5f, .48f, .43f, .035f, .02f), new Color(.7f, .48f, .25f), .025f));
            return c;
        }
        static Color SoupPot(float u, float v)
        {
            var c = new Color(0, 0, 0, 0);
            for (int i = 0; i < 3; i++)
            {
                float x = .32f + i * .18f, wave = Mathf.Sin(v * 22 + i) * .035f;
                float steam = Mathf.Max(Mathf.Abs(u - x - wave) - .025f, Mathf.Max(.7f - v, v - .95f));
                c = Over(c, Tint(Color.white, Fill(steam) * .85f));
            }
            float handles = Mathf.Min(Disk(u, v, .1f, .42f, .07f), Disk(u, v, .9f, .42f, .07f));
            c = Over(c, Outlined(handles, new Color(.3f, .3f, .34f), .03f));
            c = Over(c, Outlined(Box(u, v, .5f, .36f, .36f, .22f, .1f), new Color(.38f, .36f, .4f), .035f));
            c = Over(c, Outlined(Ellipse(u, v, .5f, .58f, .38f, .07f), new Color(.96f, .6f, .3f), .03f));
            return c;
        }
        static Color Baby(float u, float v)
        {
            var c = Outlined(Ellipse(u, v, .5f, .4f, .4f, .3f), new Color(.98f, .78f, .86f), .035f);
            c = Over(c, Tint(new Color(.95f, .65f, .76f), Fill(Mathf.Abs(Ellipse(u, v, .5f, .4f, .3f, .2f)) - .012f) * .7f));
            c = Over(c, Outlined(Disk(u, v, .5f, .62f, .17f), new Color(1f, .87f, .74f), .03f));
            c = Over(c, Outlined(Mathf.Max(Ellipse(u, v, .5f, .7f, .2f, .13f), .68f - v), new Color(.7f, .85f, 1f), .03f));
            // 감은 눈과 볼
            c = Over(c, Tint(Ink, Fill(Segment(u, v, new Vector2(.42f, .61f), new Vector2(.47f, .6f), .008f))));
            c = Over(c, Tint(Ink, Fill(Segment(u, v, new Vector2(.53f, .6f), new Vector2(.58f, .61f), .008f))));
            c = Over(c, Tint(new Color(1f, .6f, .6f), Fill(Disk(u, v, .41f, .56f, .03f)) * .6f));
            c = Over(c, Tint(new Color(1f, .6f, .6f), Fill(Disk(u, v, .59f, .56f, .03f)) * .6f));
            return c;
        }
        static Color CrackedJar(float u, float v)
        {
            float body = Ellipse(u, v, .5f, .42f, .36f, .32f);
            float neck = Box(u, v, .5f, .76f, .16f, .07f, .03f);
            float rim = Box(u, v, .5f, .84f, .22f, .045f, .03f);
            var c = Outlined(Mathf.Min(body, Mathf.Min(neck, rim)), new Color(.78f, .5f, .32f), .04f);
            float crack = Mathf.Min(Segment(u, v, new Vector2(.36f, .62f), new Vector2(.42f, .48f), .012f),
                Mathf.Min(Segment(u, v, new Vector2(.42f, .48f), new Vector2(.33f, .36f), .012f), Segment(u, v, new Vector2(.33f, .36f), new Vector2(.38f, .22f), .012f)));
            c = Over(c, Tint(Ink, Fill(crack)));
            c = Over(c, Outlined(Disk(u, v, .3f, .12f, .05f), new Color(.42f, .76f, .95f), .02f));
            return c;
        }
    }
}
