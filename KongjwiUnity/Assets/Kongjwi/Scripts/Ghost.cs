using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // 시간 도전 한 판의 움직임: 몸 위치·기울기, 두 발 위치를 일정 간격으로 적어 둔다.
    public sealed class GhostTape
    {
        public const float Interval = .05f;
        const float Step = .005f; // 위치 눈금(m)
        public struct Pose { public Vector2 body, left, right; public float angle; }
        readonly List<Pose> frames = new List<Pose>();
        // 그 판에 입었던 옷(윗몸/아랫몸 id). 옛 기록은 비어 있다.
        public string upper, lower;
        public int Count => frames.Count;
        public float Length => Mathf.Max(0, (frames.Count - 1) * Interval);
        public void Clear() => frames.Clear();
        public void Add(Pose pose) => frames.Add(pose);

        // 시간 t의 자세. 끝난 뒤에는 마지막 자세로 멈춘다.
        public Pose Sample(float t)
        {
            if (frames.Count == 0) return default;
            float f = Mathf.Clamp(t / Interval, 0, frames.Count - 1);
            int i = Mathf.Min((int)f, frames.Count - 1), j = Mathf.Min(i + 1, frames.Count - 1);
            float k = f - i;
            Pose a = frames[i], b = frames[j];
            return new Pose
            {
                body = Vector2.Lerp(a.body, b.body, k),
                left = Vector2.Lerp(a.left, b.left, k),
                right = Vector2.Lerp(a.right, b.right, k),
                angle = Mathf.LerpAngle(a.angle, b.angle, k),
            };
        }

        // 기준점(출발 자리)에서의 거리를 짧은 정수로 바꿔 글자로 저장한다. 1분에 20KB쯤.
        public string Encode(Vector2 origin)
        {
            var bytes = new byte[2 + frames.Count * 14];
            bytes[0] = 1; bytes[1] = 0; // 형식 번호
            int n = 2;
            void Put(float v) { short s = (short)Mathf.Clamp(Mathf.RoundToInt(v), short.MinValue, short.MaxValue); bytes[n++] = (byte)(s & 0xff); bytes[n++] = (byte)((s >> 8) & 0xff); }
            foreach (var p in frames)
            {
                Put((p.body.x - origin.x) / Step); Put((p.body.y - origin.y) / Step);
                Put(Mathf.DeltaAngle(0, p.angle) * 100);
                Put((p.left.x - origin.x) / Step); Put((p.left.y - origin.y) / Step);
                Put((p.right.x - origin.x) / Step); Put((p.right.y - origin.y) / Step);
            }
            // 앞에 옷 id를 붙인다: "c:윗몸|아랫몸|" + 움직임
            return "c:" + upper + "|" + lower + "|" + Convert.ToBase64String(bytes);
        }
        public static GhostTape Decode(string data, Vector2 origin)
        {
            if (string.IsNullOrEmpty(data)) return null;
            string upper = null, lower = null;
            if (data.StartsWith("c:"))
            {
                var parts = data.Substring(2).Split(new[] { '|' }, 3);
                if (parts.Length < 3) return null;
                upper = parts[0]; lower = parts[1]; data = parts[2];
            }
            byte[] bytes;
            try { bytes = Convert.FromBase64String(data); } catch { return null; }
            if (bytes.Length < 16 || bytes[0] != 1) return null;
            var tape = new GhostTape { upper = upper, lower = lower };
            int n = 2;
            float Get() { short s = (short)(bytes[n] | (bytes[n + 1] << 8)); n += 2; return s; }
            while (n + 14 <= bytes.Length)
            {
                var p = new Pose();
                p.body = origin + new Vector2(Get(), Get()) * Step;
                p.angle = Get() / 100f;
                p.left = origin + new Vector2(Get(), Get()) * Step;
                p.right = origin + new Vector2(Get(), Get()) * Step;
                tape.Add(p);
            }
            return tape.Count > 1 ? tape : null;
        }
    }

    // 순위표 기록마다 따로 저장하는 유령 움직임.
    public static class GhostStore
    {
        static string Key(string id) => "Kongjwi.Ghost." + id;
        public static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 12);
        public static bool Has(string id) => !string.IsNullOrEmpty(id) && PlayerPrefs.HasKey(Key(id));
        public static string Load(string id) => string.IsNullOrEmpty(id) ? null : PlayerPrefs.GetString(Key(id), null);
        public static void Save(string id, string data) { if (!string.IsNullOrEmpty(id) && !string.IsNullOrEmpty(data)) PlayerPrefs.SetString(Key(id), data); }
        public static void Delete(string id) { if (!string.IsNullOrEmpty(id)) PlayerPrefs.DeleteKey(Key(id)); }
    }

    // 대결 상대: 콩쥐 뒤에 반투명하게 지난 기록을 그대로 따라 걷는다. 부딪히지 않고 그림만 있다.
    public sealed class GhostRunner : MonoBehaviour
    {
        public static readonly Color Tint = new Color(.72f, .84f, 1f, .5f);
        public GameSession session;
        public GhostTape tape;
        public string label;
        SpriteRenderer torso;
        LineRenderer[] legs;
        Material material;
        Sprite ownSprite;
        float hipOffset = .3f, legSegment = .84f;
        bool built;

        public Vector2 HeadPoint => (Vector2)transform.TransformPoint(.1f, 1.25f, 0);
        public bool Finished => session && tape != null && session.RaceClock >= tape.Length;
        public float X => tape != null && session ? tape.Sample(session.RaceClock).body.x : transform.position.x;

        void Build()
        {
            var actor = session ? session.Character : null;
            if (!actor || !actor.settings) return;
            hipOffset = actor.settings.hipOffset;
            if (actor.visual) legSegment = actor.visual.artworkLegSegmentLength;
            // 콩쥐 몸통 그림을 그대로 빌린다(콩쥐가 사라질 때 유령도 같이 사라진다).
            var source = actor.visual ? actor.visual.artworkTorso : null;
            if (!source) { var node = actor.transform.Find("Supplied Kongjwi upper body"); if (node) source = node.GetComponent<SpriteRenderer>(); }
            if (source && !source.sprite) return; // 그림이 아직 준비 안 됨: 다음 프레임에 다시
            material = new Material(Shader.Find("Sprites/Default"));
            if (source)
            {
                var go = new GameObject("Ghost torso");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = actor.transform.InverseTransformPoint(source.transform.position);
                go.transform.localRotation = Quaternion.Inverse(actor.transform.rotation) * source.transform.rotation;
                var ls = source.transform.lossyScale; var rs = actor.transform.lossyScale;
                go.transform.localScale = new Vector3(ls.x / Mathf.Max(.0001f, rs.x), ls.y / Mathf.Max(.0001f, rs.y), 1);
                torso = go.AddComponent<SpriteRenderer>();
                torso.sprite = CostumeSprite(source.sprite); torso.flipX = source.flipX;
                torso.color = Tint; torso.sortingOrder = 7;
                // 그 판의 윗몸 장식(꽃핀/두꺼비/나비/반짝이)도 같이
                if (SkinDresser.AddAccessory(torso, Upper, out var extra) && extra) { extra.color = Tint; extra.sortingOrder = 8; }
            }
            legs = new LineRenderer[source ? 2 : 3];
            for (int i = 0; i < legs.Length; i++)
            {
                var go = new GameObject(i == 2 ? "Ghost body" : "Ghost leg");
                go.transform.SetParent(transform, false);
                var line = go.AddComponent<LineRenderer>();
                line.useWorldSpace = true; line.sharedMaterial = material;
                line.startWidth = line.endWidth = i == 2 ? .5f : .14f;
                line.numCapVertices = 4; line.numCornerVertices = 2;
                line.startColor = line.endColor = Tint; line.sortingOrder = 6;
                legs[i] = line;
            }
            built = true;
        }

        // 녹화할 때 입은 옷. 옛 기록(옷 정보 없음)은 지금 옷을 빌린다.
        Costume Upper => tape != null && tape.upper != null ? CostumeCatalog.Get(tape.upper) : CostumeCatalog.SelectedUpper;
        Costume Lower => tape != null && tape.lower != null ? CostumeCatalog.Get(tape.lower) : CostumeCatalog.SelectedLower;
        Color shoes = Tint;
        // 콩쥐 몸통과 같은 자리를 잘라, 그 판의 옷 색으로 칠한 그림을 만든다.
        Sprite CostumeSprite(Sprite fallback)
        {
            var source = SuppliedArt.Texture("Character");
            var lower = Lower;
            if (lower != null && lower.shoes.a > 0) { shoes = lower.shoes; shoes.a = Tint.a; }
            if (tape == null || tape.upper == null || !source) return fallback;
            var t = CostumeBaker.Bake(source, Upper, lower);
            if (!t) return fallback;
            float torsoHeight = t.height * (1140f / 1599);
            ownSprite = Sprite.Create(t, new Rect(0, t.height - torsoHeight, t.width, torsoHeight), new Vector2(.5f, 0), 500 * t.width / 747f);
            return ownSprite;
        }

        void LateUpdate()
        {
            if (tape == null || !session) return;
            if (!built) { Build(); if (!built) return; }
            var pose = tape.Sample(session.RaceClock);
            float z = session.Character ? session.Character.transform.position.z + .05f : 0;
            transform.SetPositionAndRotation(new Vector3(pose.body.x, pose.body.y, z), Quaternion.Euler(0, 0, pose.angle));
            Vector2 hip = pose.body + (Vector2)(Quaternion.Euler(0, 0, pose.angle) * new Vector3(0, hipOffset, 0));
            Vector2 side = (Vector2)transform.right * .12f;
            DrawLeg(legs[0], hip - side, pose.left, z);
            DrawLeg(legs[1], hip + side, pose.right, z);
            if (legs.Length > 2) { legs[2].positionCount = 2; legs[2].SetPosition(0, new Vector3(hip.x, hip.y, z)); var top = hip + (Vector2)transform.up * .7f; legs[2].SetPosition(1, new Vector3(top.x, top.y, z)); }
            // 다 걸은 유령은 결승선에서 천천히 옅어진다.
            float fade = Finished ? Mathf.Clamp01(1 - (session.RaceClock - tape.Length) / 1.5f) * .6f + .4f : 1;
            var c = Tint; c.a *= fade;
            if (torso) torso.color = c;
            var s = shoes; s.a = c.a;
            for (int i = 0; i < legs.Length; i++) { legs[i].startColor = c; legs[i].endColor = i < 2 ? s : c; }
        }
        void DrawLeg(LineRenderer line, Vector2 hip, Vector2 foot, float z)
        {
            UserCharacterArt.SolveLeg(hip, foot, legSegment, out var knee, out var ankle);
            line.positionCount = 3;
            line.SetPosition(0, new Vector3(hip.x, hip.y, z));
            line.SetPosition(1, new Vector3(knee.x, knee.y, z));
            line.SetPosition(2, new Vector3(ankle.x, ankle.y, z));
        }
        void OnDestroy() { if (material) Destroy(material); if (ownSprite) Destroy(ownSprite); }
    }
}
