using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // 배경에 사는 것들: 하늘을 지나가는 새 떼, 길가 나비, 천천히 흐르는 구름, 바람에 날리는 꽃잎.
    // 카메라에 붙어서 화면 근처에만 만들고, 화면 밖으로 나가면 치운다. 게임 판정에는 아무 영향이 없다.
    public sealed class AmbientLife : MonoBehaviour
    {
        public GameSession session;
        [Header("새 / Birds")]
        public bool birds = true;
        [Tooltip("새 떼가 지나가는 간격(초) 범위.")]
        public Vector2 birdInterval = new Vector2(5, 12);
        [Header("나비 / Butterflies")]
        public bool butterflies = true;
        [Range(0, 6)] public int butterflyCount = 2;
        [Header("구름 / Clouds")]
        public bool clouds = true;
        [Range(0, 8)] public int cloudCount = 3;
        [Header("꽃잎 / Petals")]
        public bool petals = true;
        [Tooltip("초당 꽃잎 수. 바람이 부는 길에서는 두 배.")]
        public float petalsPerSecond = .8f;

        enum Kind { Bird, Butterfly, Cloud, Petal }
        sealed class Critter
        {
            public Kind kind; public Transform t; public SpriteRenderer sr; public Vector2 velocity;
            public float age, phase, speed, size; public Vector2 home;
        }
        readonly List<Critter> live = new List<Critter>();
        readonly Stack<Critter> spare = new Stack<Critter>();
        Camera view;
        float nextBird = 2, petalDebt;

        void Awake() { view = GetComponent<Camera>(); }

        Rect ViewRect()
        {
            float h = view.orthographicSize, w = h * view.aspect;
            var p = view.transform.position;
            return new Rect(p.x - w, p.y - h, w * 2, h * 2);
        }

        Critter Make(Kind kind, string sprite, Vector2 at, float size, int order)
        {
            var c = spare.Count > 0 ? spare.Pop() : new Critter();
            if (!c.t)
            {
                var go = new GameObject("Ambient"); go.transform.SetParent(null);
                c.t = go.transform; c.sr = go.AddComponent<SpriteRenderer>();
            }
            c.t.gameObject.SetActive(true);
            c.kind = kind; c.age = 0; c.phase = Random.value * 10; c.size = size; c.home = at;
            c.sr.sprite = ProcArt.Get(sprite); c.sr.sortingOrder = order; c.sr.color = Color.white; c.sr.flipX = false;
            c.t.position = new Vector3(at.x, at.y, 0); c.t.rotation = Quaternion.identity;
            c.t.localScale = Vector3.one * size / c.sr.sprite.bounds.size.x;
            live.Add(c);
            return c;
        }
        void Remove(int index)
        {
            var c = live[index]; live.RemoveAt(index);
            if (c.t) c.t.gameObject.SetActive(false);
            spare.Push(c);
        }

        void Update()
        {
            if (!view) return;
            float dt = Time.deltaTime;
            var r = ViewRect();
            bool playingField = session && session.State != SessionState.Menu;
            float wind = session && session.State == SessionState.Playing ? session.WindNow : 0;

            if (birds && playingField && (nextBird -= dt) <= 0)
            {
                nextBird = Random.Range(birdInterval.x, birdInterval.y);
                bool fromLeft = Random.value < .4f;
                int flock = Random.Range(1, 5);
                float y = Random.Range(r.y + r.height * .62f, r.yMax - .5f), speed = Random.Range(1.8f, 3.2f);
                bool far = Random.value < .5f;
                for (int i = 0; i < flock; i++)
                {
                    var at = new Vector2(fromLeft ? r.x - 1 - i * .7f : r.xMax + 1 + i * .7f, y + (i % 2 == 0 ? -1 : 1) * i * .18f);
                    var c = Make(Kind.Bird, "Bird0", at, far ? .32f : .5f, far ? -60 : -30);
                    c.velocity = new Vector2((fromLeft ? 1 : -1) * speed, Random.Range(-.1f, .15f));
                    c.sr.flipX = !fromLeft;
                    c.sr.color = far ? new Color(1, 1, 1, .65f) : Color.white;
                }
            }
            int wantButterflies = butterflies && playingField ? butterflyCount : 0, haveButterflies = 0, haveClouds = 0;
            foreach (var c in live) { if (c.kind == Kind.Butterfly) haveButterflies++; else if (c.kind == Kind.Cloud) haveClouds++; }
            for (; haveButterflies < wantButterflies; haveButterflies++)
            {
                var c = Make(Kind.Butterfly, "Butterfly0", new Vector2(Random.Range(r.center.x, r.xMax + 3), Random.Range(.7f, 1.9f)), .28f, 14);
                c.speed = Random.Range(.25f, .6f);
                c.sr.color = Color.HSVToRGB(Random.value, .35f, 1);
            }
            for (; clouds && playingField && haveClouds < cloudCount; haveClouds++)
            {
                float x = haveClouds == 0 && live.Count < 3 ? Random.Range(r.x, r.xMax) : r.xMax + Random.Range(1, 6);
                var c = Make(Kind.Cloud, "Cloud", new Vector2(x, Random.Range(r.y + r.height * .7f, r.yMax - .3f)), Random.Range(2.2f, 3.8f), -900);
                c.velocity = new Vector2(-Random.Range(.08f, .25f), 0);
                c.sr.color = new Color(1, 1, 1, Random.Range(.45f, .75f));
            }
            if (petals && playingField)
            {
                petalDebt += dt * petalsPerSecond * (Mathf.Abs(wind) > .01f ? 2 : 1);
                while (petalDebt >= 1)
                {
                    petalDebt -= 1;
                    var c = Make(Kind.Petal, Random.value < .7f ? "Petal" : "Leaf", new Vector2(Random.Range(r.x, r.xMax + 2), r.yMax + .3f), Random.Range(.1f, .16f), 16);
                    c.velocity = new Vector2(Random.Range(-.4f, .1f), -Random.Range(.35f, .6f));
                }
            }

            for (int i = live.Count - 1; i >= 0; i--)
            {
                var c = live[i];
                if (!c.t) { live.RemoveAt(i); continue; }
                c.age += dt;
                Vector3 p = c.t.position;
                switch (c.kind)
                {
                    case Kind.Bird:
                        p += (Vector3)(c.velocity * dt);
                        p.y += Mathf.Sin(c.age * 3 + c.phase) * .12f * dt;
                        c.sr.sprite = ProcArt.Get(Mathf.Repeat(c.age * 6 + c.phase, 2) < 1 ? "Bird0" : "Bird1");
                        if (p.x < r.x - 6 || p.x > r.xMax + 6) { Remove(i); continue; }
                        break;
                    case Kind.Butterfly:
                        // 꽃 사이를 오가듯 제자리 근처에서 8자로 살랑.
                        float t = c.age * c.speed + c.phase;
                        p.x = c.home.x + Mathf.Sin(t) * 1.4f + Mathf.Sin(t * 2.3f) * .3f + wind * .5f * c.age * .02f;
                        p.y = c.home.y + Mathf.Sin(t * 2) * .35f + Mathf.Sin(t * 5.1f) * .08f;
                        c.sr.sprite = ProcArt.Get(Mathf.Repeat(c.age * 9 + c.phase, 2) < 1 ? "Butterfly0" : "Butterfly1");
                        c.sr.flipX = Mathf.Cos(t) < 0;
                        if (p.x < r.x - 3) { Remove(i); continue; }
                        break;
                    case Kind.Cloud:
                        p += (Vector3)(c.velocity * dt);
                        if (p.x < r.x - 5 || p.x > r.xMax + 12) { Remove(i); continue; }
                        break;
                    case Kind.Petal:
                        p += (Vector3)((c.velocity + new Vector2(wind * .8f, 0)) * dt);
                        p.x += Mathf.Sin(c.age * 2.5f + c.phase) * .4f * dt;
                        c.t.rotation = Quaternion.Euler(0, 0, c.age * 140 + c.phase * 30);
                        if (p.y < -.3f || p.x < r.x - 2 || p.x > r.xMax + 4) { Remove(i); continue; }
                        break;
                }
                c.t.position = p;
            }
        }

        // 길을 다시 시작하면 카메라가 처음으로 돌아가니, 남은 것들을 정리한다.
        public void Clear() { for (int i = live.Count - 1; i >= 0; i--) Remove(i); nextBird = 2; }
        void OnDestroy() { foreach (var c in live) if (c.t) Destroy(c.t.gameObject); foreach (var c in spare) if (c.t) Destroy(c.t.gameObject); }
    }
}
