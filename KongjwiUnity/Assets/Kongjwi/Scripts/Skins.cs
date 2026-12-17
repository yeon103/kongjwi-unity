using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    public enum SkinAccessory { None, Flower, ToadBuddy, Butterfly, Sparkles }
    public enum CostumePart { Upper, Lower }

    // 옷 한 벌(윗몸 또는 아랫몸). 원래 그림의 색만 바꿔 칠하니 그림체가 그대로 유지된다.
    // 색의 alpha가 0이면 그 부분은 원래 색 그대로.
    public sealed class Costume
    {
        public string id, name, note;
        public int cost;
        public CostumePart part;
        public bool attendanceOnly;
        public Color jar, ribbon;                 // 윗몸: 물동이, 머리 댕기
        public SkinAccessory accessory;
        public Color skirt, shoes;                // 아랫몸: 치마, 꽃신
        public string trail;                      // 발 디딜 때 남는 것 (ProcArt 이름)
        public Color trailColor = Color.white;
        public string layer;                      // 덧입는 옷 조각 그림 (UserArt/Costume_*). 모양이 바뀌는 옷.
        public Texture2D Layer => string.IsNullOrEmpty(layer) ? null : SuppliedArt.Texture("Costume_" + layer);
        public bool Recolors => jar.a > 0 || ribbon.a > 0 || skirt.a > 0 || shoes.a > 0 || Layer;
    }

    public static class CostumeCatalog
    {
        static Color C(float r, float g, float b) => new Color(r, g, b, 1);
        // 1P가 고르는 윗몸 (물동이 · 댕기 · 머리 장식)
        public static readonly Costume[] Upper =
        {
            new Costume { id = "u.basic", name = "기본 물동이", note = "늘 이고 다니는 옹기", part = CostumePart.Upper },
            new Costume { id = "u.flower", name = "꽃핀", note = "분홍 꽃핀과 댕기", cost = 15, part = CostumePart.Upper, ribbon = C(1f, .5f, .68f), accessory = SkinAccessory.Flower },
            new Costume { id = "u.celadon", name = "청자 물동이", note = "비취빛 물동이", cost = 20, part = CostumePart.Upper, jar = C(.48f, .78f, .7f), ribbon = C(.25f, .66f, .62f) },
            new Costume { id = "u.white", name = "백자 물동이", note = "하얗고 단정하게", cost = 30, part = CostumePart.Upper, jar = C(.95f, .94f, .9f), ribbon = C(.24f, .3f, .62f) },
            new Costume { id = "u.butterfly", name = "나비 친구", note = "나비가 졸졸 따라와요", cost = 45, part = CostumePart.Upper, ribbon = C(.98f, .78f, .25f), accessory = SkinAccessory.Butterfly },
            new Costume { id = "u.night", name = "밤하늘 물동이", note = "별 뜬 밤 같은 남빛", cost = 60, part = CostumePart.Upper, jar = C(.28f, .32f, .62f), ribbon = C(.62f, .5f, 1f), accessory = SkinAccessory.Sparkles },
            new Costume { id = "u.toad", name = "두꺼비 친구", note = "물동이 위에 두꺼비가 앉았어요", cost = 80, part = CostumePart.Upper, ribbon = C(.45f, .72f, .35f), accessory = SkinAccessory.ToadBuddy },
            new Costume { id = "u.saekdong", name = "색동 저고리", note = "무지개 소매가 알록달록", cost = 50, part = CostumePart.Upper, layer = "Saekdong" },
            new Costume { id = "u.baeja", name = "털 배자", note = "포근한 털 조끼", cost = 70, part = CostumePart.Upper, layer = "Baeja" },
            new Costume { id = "u.norigae", name = "노리개", note = "옥 나비 노리개와 꽃 댕기", cost = 90, part = CostumePart.Upper, layer = "Norigae" },
            new Costume { id = "u.gold", name = "금빛 물동이", note = "반짝반짝 귀한 물동이", cost = 120, part = CostumePart.Upper, jar = C(1f, .8f, .25f), ribbon = C(.9f, .3f, .3f), accessory = SkinAccessory.Sparkles },
        };
        // 2P가 고르는 아랫몸 (치마 · 꽃신 · 발자국)
        public static readonly Costume[] Lower =
        {
            new Costume { id = "l.basic", name = "분홍 치마", note = "늘 입던 다홍빛 치마", part = CostumePart.Lower },
            new Costume { id = "l.sky", name = "하늘 치마", note = "맑은 하늘빛", cost = 15, part = CostumePart.Lower, skirt = C(.5f, .74f, 1f) },
            new Costume { id = "l.leaf", name = "연두 치마", note = "발자국마다 잎사귀", cost = 25, part = CostumePart.Lower, skirt = C(.6f, .84f, .45f), trail = "Leaf" },
            new Costume { id = "l.violet", name = "보라 치마", note = "발밑에 반짝이", cost = 35, part = CostumePart.Lower, skirt = C(.7f, .56f, .96f), trail = "Sparkle", trailColor = new Color(.85f, .75f, 1f) },
            new Costume { id = "l.sunset", name = "노을 치마", note = "따뜻한 저녁 빛깔", cost = 40, part = CostumePart.Lower, skirt = C(1f, .6f, .32f), shoes = C(.62f, .26f, .2f) },
            new Costume { id = "l.flowershoes", name = "꽃신", note = "꽃잎이 흩날리는 꽃신", cost = 45, part = CostumePart.Lower, shoes = C(1f, .48f, .64f), trail = "Petal" },
            new Costume { id = "l.navy", name = "남색 치마", note = "하얀 버선코 꽃신", cost = 55, part = CostumePart.Lower, skirt = C(.26f, .3f, .56f), shoes = C(.94f, .94f, .92f) },
            new Costume { id = "l.flowerskirt", name = "금박 꽃치마", note = "매화 무늬와 금박 단", cost = 65, part = CostumePart.Lower, layer = "FlowerSkirt", trail = "Petal", trailColor = new Color(1, .95f, .85f) },
            new Costume { id = "l.apron", name = "부엌 앞치마", note = "하얀 무명 앞치마", cost = 30, part = CostumePart.Lower, layer = "Apron" },
            new Costume { id = "l.straw", name = "짚신과 버선", note = "사각사각 짚신", cost = 20, part = CostumePart.Lower, layer = "StrawShoes", trail = "Leaf", trailColor = new Color(.9f, .8f, .5f) },
            new Costume { id = "l.gold", name = "금빛 꽃신", note = "걸음마다 금가루", cost = 120, part = CostumePart.Lower, skirt = C(1f, .86f, .55f), shoes = C(1f, .78f, .2f), trail = "Sparkle", trailColor = new Color(1, .88f, .45f) },
            new Costume { id = "l.attend", name = "하얀 꽃신", note = "꽃잎이 흩날리는 하얀 꽃신", cost = 70, part = CostumePart.Lower, skirt = C(.93f, .36f, .42f), shoes = C(.96f, .96f, .96f), trail = "Petal", trailColor = new Color(1, .9f, .7f) },
        };
        public static Costume[] List(CostumePart part) => part == CostumePart.Upper ? Upper : Lower;
        public static Costume Get(string id)
        {
            foreach (var c in Upper) if (c.id == id) return c;
            foreach (var c in Lower) if (c.id == id) return c;
            return null;
        }
        static string OwnedKey(Costume c) => "Kongjwi.Costume.owned." + c.id;
        static string SelectedKey(CostumePart part) => "Kongjwi.Costume.selected." + part;
        public static bool Owned(Costume c) => c != null && ((c.cost == 0 && !c.attendanceOnly) || PlayerPrefs.GetInt(OwnedKey(c), 0) != 0);
        public static Costume Selected(CostumePart part)
        {
            var list = List(part);
            var chosen = Get(PlayerPrefs.GetString(SelectedKey(part), list[0].id));
            return chosen != null && chosen.part == part && Owned(chosen) ? chosen : list[0];
        }
        public static Costume SelectedUpper => Selected(CostumePart.Upper);
        public static Costume SelectedLower => Selected(CostumePart.Lower);
        public static void Select(Costume c) { if (!Owned(c)) return; PlayerPrefs.SetString(SelectedKey(c.part), c.id); PlayerPrefs.Save(); }
        public static void Grant(string id) { var c = Get(id); if (c == null) return; PlayerPrefs.SetInt(OwnedKey(c), 1); PlayerPrefs.Save(); }
        public static bool Buy(Costume c)
        {
            if (Owned(c)) return true;
            if (c.attendanceOnly || !Wallet.Spend(c.cost)) return false;
            PlayerPrefs.SetInt(OwnedKey(c), 1);
            Stats.Add("skinsBought"); PlayerPrefs.Save();
            return true;
        }
    }

    // 원래 콩쥐 그림에서 물동이·댕기·치마·꽃신 자리의 색만 바꿔 새 그림을 굽는다. 조합마다 한 번만 굽고 기억한다.
    public static class CostumeBaker
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();
        enum Region { None, Jar, Ribbon, Skirt, Shoes }

        public static Texture2D Current(Texture2D source) => Bake(source, CostumeCatalog.SelectedUpper, CostumeCatalog.SelectedLower);

        public static Texture2D Bake(Texture2D source, Costume upper, Costume lower)
        {
            if (!source) return null;
            bool any = (upper != null && upper.Recolors) || (lower != null && lower.Recolors);
            if (!any) return source;
            string key = source.GetHashCode() + "|" + upper?.id + "|" + lower?.id;
            if (cache.TryGetValue(key, out var baked) && baked) return baked;
            Color32[] pixels;
            try { pixels = source.GetPixels32(); } catch { return source; }
            int w = source.width, h = source.height;
            bool jarArt = source.name == "Character"; // 짐 그림(아기·달걀·국)은 물동이 색을 입히지 않는다
            var regions = new Region[pixels.Length];
            var hsv = new Vector3[pixels.Length];
            // 부분마다 평균 채도/밝기를 구해, 새 색을 그 음영에 맞춰 칠한다.
            var sumS = new float[5]; var sumV = new float[5]; var count = new int[5];
            for (int y = 0; y < h; y++)
            {
                float top = 1 - (y + .5f) / h;
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x;
                    var p = pixels[i];
                    if (p.a < 10) continue;
                    Color.RGBToHSV(p, out float hue, out float sat, out float val);
                    if (val < .33f) continue;
                    float xf = (x + .5f) / w;
                    bool ribbonZone = xf < .42f && top < .53f;
                    Region r = Region.None;
                    if (top < .215f && hue >= .02f && hue <= .12f && sat > .42f) { if (jarArt) r = Region.Jar; }
                    else if ((hue > .88f || hue < .03f) && sat > .2f && ribbonZone && top > .38f) r = Region.Ribbon;
                    else if ((hue > .85f || hue < .07f) && sat > .12f && top > .4f && top < .74f && !ribbonZone) r = Region.Skirt;
                    else if (top > .92f && hue >= .02f && hue <= .12f && sat > .4f) r = Region.Shoes;
                    if (r == Region.None) continue;
                    regions[i] = r; hsv[i] = new Vector3(hue, sat, val);
                    sumS[(int)r] += sat; sumV[(int)r] += val; count[(int)r]++;
                }
            }
            Color[] targets = new Color[5];
            targets[(int)Region.Jar] = upper != null ? upper.jar : default;
            targets[(int)Region.Ribbon] = upper != null ? upper.ribbon : default;
            targets[(int)Region.Skirt] = lower != null ? lower.skirt : default;
            targets[(int)Region.Shoes] = lower != null ? lower.shoes : default;
            var targetHsv = new Vector3[5];
            for (int r = 1; r < 5; r++)
            {
                Color.RGBToHSV(targets[r], out float th, out float ts, out float tv);
                targetHsv[r] = new Vector3(th, ts, tv);
            }
            var output = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                output[i] = pixels[i];
                int r = (int)regions[i];
                if (r == 0 || targets[r].a <= 0 || count[r] == 0) continue;
                float meanS = Mathf.Max(.05f, sumS[r] / count[r]), meanV = Mathf.Max(.05f, sumV[r] / count[r]);
                var t = targetHsv[r];
                float s = Mathf.Clamp01(t.y * hsv[i].y / meanS), v = Mathf.Clamp01(t.z * hsv[i].z / meanV);
                Color c = Color.HSVToRGB(t.x, s, v);
                output[i] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), pixels[i].a);
            }
            // 모양이 바뀌는 옷: 아랫몸 조각 → 윗몸 조각 순서로 덧입힌다 (노리개 술이 치마 위로).
            foreach (var layer in new[] { lower?.Layer, upper?.Layer })
            {
                if (!layer || layer.width != w || layer.height != h) continue;
                Color32[] top;
                try { top = layer.GetPixels32(); } catch { continue; }
                for (int i = 0; i < output.Length; i++)
                {
                    int a = top[i].a; if (a == 0) continue;
                    if (a == 1) { output[i].a = 0; continue; }   // 알파 1 = 원래 그림을 지우는 자리 (예: 짚신 밖으로 삐져나온 원래 신)
                    var o = output[i];
                    if (a == 255 || o.a == 0) { output[i] = new Color32(top[i].r, top[i].g, top[i].b, (byte)Mathf.Max(a, o.a)); continue; }
                    output[i] = new Color32((byte)((top[i].r * a + o.r * (255 - a)) / 255), (byte)((top[i].g * a + o.g * (255 - a)) / 255), (byte)((top[i].b * a + o.b * (255 - a)) / 255), (byte)Mathf.Max(a, o.a));
                }
            }
            baked = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "Kongjwi " + key, filterMode = source.filterMode, wrapMode = TextureWrapMode.Clamp };
            baked.SetPixels32(output); baked.Apply();
            cache[key] = baked;
            return baked;
        }
    }

    // 고른 옷을 입힌다: 굽힌 그림은 UserCharacterArt가 쓰고, 여기서는 장식(꽃핀/두꺼비/나비/반짝이)과 발자국 효과를 붙인다.
    public sealed class SkinDresser : MonoBehaviour
    {
        public BalanceCharacter character;
        public Costume upper, lower;
        SpriteRenderer torso;
        bool dressed;
        Transform accessory;
        SpriteRenderer accessoryView;
        readonly List<(Transform t, SpriteRenderer sr, float age, Vector2 velocity)> bits = new List<(Transform, SpriteRenderer, float, Vector2)>();
        float sparkleTimer;

        public static void Dress(BalanceCharacter character)
        {
            if (!character) return;
            var dresser = character.gameObject.AddComponent<SkinDresser>();
            dresser.character = character; dresser.upper = CostumeCatalog.SelectedUpper; dresser.lower = CostumeCatalog.SelectedLower;
            character.FootLanded += dresser.OnLanded;
        }
        void OnDestroy()
        {
            if (character) character.FootLanded -= OnLanded;
            foreach (var b in bits) if (b.t) Destroy(b.t.gameObject);
        }

        // 원본 그림을 300px 폭으로 줄였을 때의 좌표를 몸통 스프라이트 좌표로 바꾼다.
        Vector3 OnTorso(float px, float py) => OnTorso(torso, px, py);
        public static Vector3 OnTorso(SpriteRenderer torso, float px, float py)
        {
            var b = torso.sprite.bounds;
            return new Vector3(b.min.x + px / 300f * b.size.x, b.min.y + (1 - py / 458f) * b.size.y, 0);
        }

        void TryDress()
        {
            if (!character || !character.visual) return;
            torso = character.visual.artworkTorso;
            if (!torso) { var node = transform.Find("Supplied Kongjwi upper body"); if (node) torso = node.GetComponent<SpriteRenderer>(); }
            if (!torso || !torso.sprite || !torso.enabled) return;
            dressed = true;
            accessory = AddAccessory(torso, upper, out accessoryView);
        }
        // 윗몸 옷의 장식(꽃핀/두꺼비/나비/반짝이)을 몸통 그림 위에 붙인다. 유령도 이걸 쓴다.
        public static Transform AddAccessory(SpriteRenderer torso, Costume upper, out SpriteRenderer accessoryView)
        {
            accessoryView = null;
            if (!torso || !torso.sprite || upper == null || upper.accessory == SkinAccessory.None) return null;
            var go = new GameObject("Costume accessory"); go.transform.SetParent(torso.transform, false);
            var accessory = go.transform;
            accessoryView = go.AddComponent<SpriteRenderer>(); accessoryView.sortingOrder = torso.sortingOrder + 1;
            float width;
            switch (upper.accessory)
            {
                case SkinAccessory.Flower:
                    accessoryView.sprite = ProcArt.Get("Flower"); accessory.localPosition = OnTorso(torso, 118, 168); width = .2f; break;
                case SkinAccessory.ToadBuddy:
                    var toadArt = SuppliedArt.Sprite("ToadIdle");
                    accessoryView.sprite = toadArt ? toadArt : ProcArt.Get("Circle"); width = .38f;
                    accessory.localPosition = OnTorso(torso, 158, 26) + Vector3.up * .08f; break;
                case SkinAccessory.Butterfly:
                    accessoryView.sprite = ProcArt.Get("Butterfly0"); width = .26f; accessoryView.color = new Color(.75f, .85f, 1f);
                    float span = torso.sprite.bounds.size.x * .55f;
                    accessory.localPosition = OnTorso(torso, 165, 190) + new Vector3(span, span * .4f, 0); break;
                default:
                    accessoryView.sprite = ProcArt.Get("Sparkle"); width = .18f; accessory.localPosition = OnTorso(torso, 160, 80); break;
            }
            float parentScale = Mathf.Max(.0001f, Mathf.Abs(torso.transform.lossyScale.x));
            accessory.localScale = Vector3.one * width / Mathf.Max(.0001f, accessoryView.sprite.bounds.size.x) / parentScale;
            return accessory;
        }

        void LateUpdate()
        {
            if (!dressed) { TryDress(); if (!dressed) return; }
            if (accessory)
            {
                switch (upper.accessory)
                {
                    case SkinAccessory.Butterfly:
                        float t = Time.time * 1.6f;
                        var center = OnTorso(165, 190);
                        float span = torso.sprite.bounds.size.x * .55f;
                        accessory.localPosition = center + new Vector3(Mathf.Cos(t) * span, Mathf.Sin(t * 2) * span * .35f + span * .4f, 0);
                        accessoryView.sprite = ProcArt.Get(Mathf.Repeat(Time.time * 9, 2) < 1 ? "Butterfly0" : "Butterfly1");
                        accessoryView.flipX = Mathf.Sin(t) > 0;
                        break;
                    case SkinAccessory.Sparkles:
                        accessoryView.color = new Color(1, 1, 1, .6f + .4f * Mathf.Sin(Time.time * 5));
                        accessory.localRotation = Quaternion.Euler(0, 0, Time.time * 40);
                        if ((sparkleTimer -= Time.deltaTime) <= 0)
                        {
                            sparkleTimer = .25f;
                            Vector2 at = torso.transform.TransformPoint(OnTorso(Random.Range(110, 210), Random.Range(20, 120)));
                            Spawn("Sparkle", at, new Vector2(Random.Range(-.2f, .2f), .3f), new Color(1, .92f, .55f), .14f);
                        }
                        break;
                    case SkinAccessory.ToadBuddy:
                        accessory.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(Time.time * 3) * 4);
                        break;
                }
            }
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                var b = bits[i];
                if (!b.t) { bits.RemoveAt(i); continue; }
                b.age += Time.deltaTime;
                float k = b.age / .9f;
                b.t.position += (Vector3)(b.velocity * Time.deltaTime);
                b.t.Rotate(0, 0, 120 * Time.deltaTime);
                var c = b.sr.color; c.a = 1 - k; b.sr.color = c;
                if (k >= 1) { Destroy(b.t.gameObject); bits.RemoveAt(i); continue; }
                bits[i] = b;
            }
        }

        void Spawn(string sprite, Vector2 at, Vector2 velocity, Color color, float size)
        {
            var go = new GameObject("Costume trail");
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = ProcArt.Get(sprite); sr.color = color; sr.sortingOrder = 9;
            go.transform.position = at; go.transform.localScale = Vector3.one * size / sr.sprite.bounds.size.x;
            bits.Add((go.transform, sr, 0, velocity));
        }

        void OnLanded(FootMotor foot, float impact)
        {
            if (lower == null || string.IsNullOrEmpty(lower.trail) || !foot) return;
            for (int i = 0; i < 3; i++)
                Spawn(lower.trail, foot.body.position + new Vector2(Random.Range(-.15f, .15f), .05f),
                    new Vector2(Random.Range(-.5f, .5f), Random.Range(.3f, .8f)), lower.trailColor, Random.Range(.1f, .16f));
        }
    }
}
