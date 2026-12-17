using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // ---------------------------------------------------------------- 나르는 것
    // 걷는 법은 그대로, 윗몸이 신경 써야 할 것이 바뀐다. 남은 양(0~100%)과 별 기준은 모두 같다.
    public enum CargoKind { Water, Eggs, Soup, Baby, CrackedJar }

    public static class Cargo
    {
        public static string Name(CargoKind k) => k switch
        {
            CargoKind.Eggs => "달걀 바구니",
            CargoKind.Soup => "뜨끈한 국",
            CargoKind.Baby => "잠든 아기",
            CargoKind.CrackedJar => "깨진 독",
            _ => "물동이",
        };
        // 게이지와 결과에 쓰는 말: "남은 물 70%", "남은 달걀 70%" ...
        public static string Measure(CargoKind k) => k switch
        {
            CargoKind.Eggs => "달걀",
            CargoKind.Soup => "온기",
            CargoKind.Baby => "단잠",
            _ => "물",
        };
        public static string Icon(CargoKind k) => k switch
        {
            CargoKind.Eggs => "EggBasket",
            CargoKind.Soup => "SoupPot",
            CargoKind.Baby => "Baby",
            CargoKind.CrackedJar => "CrackedJar",
            _ => "JarIcon",
        };
        public static string Tip(CargoKind k) => k switch
        {
            CargoKind.Eggs => "기울여도 괜찮지만, 발을 쿵 디디면 달걀이 깨져요. 살살!",
            CargoKind.Soup => "멈춰 서 있으면 국이 식어요. 쉬지 말고 걸어요!",
            CargoKind.Baby => "몸이 휘청이면 아기가 깨요. 느긋하게, 부드럽게.",
            CargoKind.CrackedJar => "독에서 물이 새요! 두꺼비를 만나면 구멍을 막아 줘요.",
            _ => "기울이면 물이 넘쳐요.",
        };
        public static Color Color(CargoKind k) => k switch
        {
            CargoKind.Eggs => new Color(.98f, .86f, .55f),
            CargoKind.Soup => new Color(.96f, .58f, .32f),
            CargoKind.Baby => new Color(.98f, .72f, .82f),
            CargoKind.CrackedJar => new Color(.62f, .78f, .95f),
            _ => new Color(.42f, .76f, .95f),
        };
        // 기울어서 흘리는 양의 배율. 달걀/아기는 기울기보다 충격과 흔들림이 문제다.
        public static float SpillScale(CargoKind k) => k switch
        {
            CargoKind.Eggs => .3f,
            CargoKind.Soup => .6f,
            CargoKind.Baby => 0,
            _ => 1,
        };
        public static bool Liquid(CargoKind k) => k == CargoKind.Water || k == CargoKind.CrackedJar || k == CargoKind.Soup;
    }

    // ---------------------------------------------------------------- 땅 규칙 (챕터마다 하나씩, 섞이기도 한다)
    [Flags] public enum GroundRule { None = 0, Ice = 1, Sinking = 2, Sway = 4, Night = 8, Rain = 16 }

    public static class GroundRules
    {
        static readonly (GroundRule rule, string name, string tip)[] all =
        {
            (GroundRule.Ice, "얼음길", "발이 미끄러져요. 보폭을 작게!"),
            (GroundRule.Sinking, "가라앉는 징검돌", "밟고 있으면 돌이 가라앉아요. 오래 서 있지 마요."),
            (GroundRule.Sway, "흔들다리", "다리가 출렁여요. 출렁임에 맞춰 디뎌요."),
            (GroundRule.Night, "밤길", "등불 주변만 보여요. 앞을 잘 살펴요."),
            (GroundRule.Rain, "빗길", "비가 물을 채워 주지만 땅이 미끄러워요."),
        };
        public static string Names(GroundRule rules)
        {
            var parts = new List<string>();
            foreach (var r in all) if ((rules & r.rule) != 0) parts.Add(r.name);
            return parts.Count == 0 ? "평지" : string.Join(" · ", parts);
        }
        public static string Tips(GroundRule rules)
        {
            foreach (var r in all) if ((rules & r.rule) != 0) return r.tip;
            return "";
        }
    }

    // 나르는 것·땅 규칙 숫자. GameSession 인스펙터에서 바로 고칠 수 있다.
    [Serializable]
    public sealed class CargoTuning
    {
        [Header("달걀 / Eggs")]
        [Tooltip("발이 이 속도(m/s)보다 세게 땅에 닿으면 달걀이 깨진다.")]
        [Min(0)] public float eggBreakImpact = 2.4f;
        [Tooltip("한계를 1m/s 넘을 때마다 깨지는 달걀(%). 한 번 깨질 때 기본으로 4%가 더 깨진다.")]
        [Min(0)] public float eggLossPerImpact = 14;
        [Header("국 / Soup")]
        [Tooltip("최근 1초 평균 앞으로 가는 속도(m/s)가 이보다 느리면 국이 식는다.")]
        [Min(0)] public float soupMoveSpeed = .3f;
        [Tooltip("식을 때 초당 잃는 온기(%).")]
        [Min(0)] public float soupCoolRate = 4;
        [Header("아기 / Baby")]
        [Tooltip("몸이 이 각속도(도/초)보다 빨리 돌면 아기가 깨기 시작한다.")]
        [Min(1)] public float babyShake = 60;
        [Tooltip("흔들림이 한계의 두 배일 때 초당 잃는 단잠(%).")]
        [Min(0)] public float babyWakeRate = 12;
        [Tooltip("발이 이 속도보다 세게 닿으면 아기가 움찔한다.")]
        [Min(0)] public float babyLandImpact = 2.6f;
        [Min(0)] public float babyLandLoss = 6;
        [Header("깨진 독 / Cracked jar")]
        [Tooltip("구멍으로 초당 새는 물(%).")]
        [Min(0)] public float leakRate = 3;
        [Tooltip("두꺼비가 구멍을 막아 주는 시간(초).")]
        [Min(0)] public float toadPlugSeconds = 6;
        [Header("땅 / Ground")]
        [Tooltip("얼음 땅 마찰. 낮을수록 미끄럽다.")]
        [Range(0, 1)] public float iceFriction = .03f;
        [Tooltip("빗길 땅 마찰.")]
        [Range(0, 1)] public float rainFriction = .3f;
        [Tooltip("빗물이 초당 채워 주는 물(%). 물동이와 깨진 독만.")]
        [Min(0)] public float rainRefill = 1;
        [Tooltip("밤길에서 콩쥐 주변이 보이는 반지름(화면 높이 비율).")]
        [Range(.1f, 1)] public float nightRadius = .32f;
    }

    // ---------------------------------------------------------------- 움직이는 땅
    // 밟고 있으면 천천히 가라앉고, 발을 떼면 다시 떠오르는 징검돌.
    public sealed class SinkingStone : MonoBehaviour
    {
        public float sinkSpeed = .22f, riseSpeed = .4f, maxSink = .9f;
        Rigidbody2D body;
        Vector2 home;
        float loadedAt = -10;
        void Awake() { body = GetComponent<Rigidbody2D>(); home = body.position; }
        void OnCollisionStay2D(Collision2D c)
        {
            var other = c.rigidbody;
            if (other && (other.GetComponent<FootMotor>() || other.GetComponent<BalanceCharacter>())) loadedAt = Time.fixedTime;
        }
        void FixedUpdate()
        {
            bool loaded = Time.fixedTime - loadedAt < .12f;
            float y = Mathf.MoveTowards(body.position.y, loaded ? home.y - maxSink : home.y, (loaded ? sinkSpeed : riseSpeed) * Time.fixedDeltaTime);
            body.MovePosition(new Vector2(home.x, y));
        }
    }

    // 구멍 위에 걸친 출렁다리: 천천히 기울었다 돌아오고 위아래로 출렁인다.
    public sealed class SwayBridge : MonoBehaviour
    {
        public float tilt = 2.2f, bob = .05f, speed = 1.3f;
        Rigidbody2D body;
        Vector2 home;
        float phase;
        void Awake() { body = GetComponent<Rigidbody2D>(); home = body.position; phase = home.x * .7f; }
        void FixedUpdate()
        {
            float t = Time.time * speed + phase;
            body.MoveRotation(Mathf.Sin(t) * tilt);
            body.MovePosition(home + Vector2.up * (Mathf.Sin(t * 1.6f + 1) * bob - bob * .6f));
        }
    }

    // ---------------------------------------------------------------- 콩쥐 머리 위의 짐 그림
    // 물동이가 아닌 짐은 물동이 그림 위에 덮어 그린다. 깨진 독은 물방울이 떨어지고, 아기는 깨려 하면 들썩인다.
    public sealed class CargoProp : MonoBehaviour
    {
        public BalanceCharacter character;
        SpriteRenderer torso, view, plug;
        Vector3 rest;
        float dripTimer;
        readonly List<(Transform t, float age)> drops = new List<(Transform, float)>();
        CargoKind Kind => character && character.water ? character.water.cargo : CargoKind.Water;
        void Build()
        {
            if (!character || !character.visual) return;
            torso = character.visual.artworkTorso;
            if (!torso) { var node = character.transform.Find("Supplied Kongjwi upper body"); if (node) torso = node.GetComponent<SpriteRenderer>(); }
            if (!torso || !torso.sprite || !torso.enabled) { torso = null; return; }
            var go = new GameObject("Cargo prop"); go.transform.SetParent(torso.transform, false);
            view = go.AddComponent<SpriteRenderer>(); view.sprite = ProcArt.Get(Cargo.Icon(Kind)); view.sortingOrder = torso.sortingOrder + 2;
            rest = SkinDresser.OnTorso(torso, 152, 66);
            go.transform.localPosition = rest;
            float parentScale = Mathf.Max(.0001f, Mathf.Abs(torso.transform.lossyScale.x));
            go.transform.localScale = Vector3.one * .62f / Mathf.Max(.0001f, view.sprite.bounds.size.x) / parentScale;
            var toad = SuppliedArt.Sprite("ToadIdle");
            var p = new GameObject("Toad plug"); p.transform.SetParent(go.transform, false);
            plug = p.AddComponent<SpriteRenderer>(); plug.sprite = toad ? toad : ProcArt.Get("Circle"); plug.sortingOrder = view.sortingOrder + 1;
            p.transform.localPosition = new Vector3(-.28f, -.12f, 0) * view.sprite.bounds.size.x;
            p.transform.localScale = Vector3.one * .45f * view.sprite.bounds.size.x / Mathf.Max(.0001f, plug.sprite.bounds.size.x);
            plug.enabled = false;
        }
        void LateUpdate()
        {
            if (Kind == CargoKind.Water) { if (view) view.enabled = false; return; }
            if (!view) { Build(); if (!view) return; }
            var w = character.water;
            // 짐을 인 콩쥐 그림이 있으면 그 그림이 짐을 보여 준다. 새는 물·두꺼비 마개만 덧그린다.
            bool drawn = SuppliedArt.HasCargoCharacter(Kind);
            view.enabled = !drawn;
            Vector3 offset = Vector3.zero; Color tint = Color.white;
            switch (Kind)
            {
                case CargoKind.Baby:
                    if (w.Troubled) offset = new Vector3(Mathf.Sin(Time.time * 40) * .02f, Mathf.Abs(Mathf.Sin(Time.time * 18)) * .03f, 0);
                    break;
                case CargoKind.Soup:
                    tint = Color.Lerp(new Color(.75f, .85f, 1f), Color.white, w.Remaining / 100);
                    break;
                case CargoKind.CrackedJar:
                    plug.enabled = w.Plugged;
                    if (!w.Plugged && w.Remaining > 0 && character.Active && (dripTimer -= Time.deltaTime) <= 0) { dripTimer = .18f; Drip(); }
                    break;
            }
            view.transform.localPosition = rest + offset;
            view.color = tint;
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                if (!d.t) { drops.RemoveAt(i); continue; }
                d.age += Time.deltaTime; d.t.position += Vector3.down * (1.5f + d.age * 6) * Time.deltaTime;
                if (d.age > .7f) { Destroy(d.t.gameObject); drops.RemoveAt(i); continue; }
                drops[i] = d;
            }
        }
        void Drip()
        {
            var go = new GameObject("Leak drop");
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = ProcArt.Get("Water"); sr.sortingOrder = view.sortingOrder;
            go.transform.position = view.transform.TransformPoint(new Vector3(-.25f, -.3f, 0) * view.sprite.bounds.size.x);
            go.transform.localScale = Vector3.one * .1f / sr.sprite.bounds.size.x;
            drops.Add((go.transform, 0));
        }
        void OnDestroy() { foreach (var d in drops) if (d.t) Destroy(d.t.gameObject); }
    }

    // ---------------------------------------------------------------- 오늘의 배달
    // 날짜로 정해지는 길 하나. 모두 같은 날엔 같은 길이라 기록을 비교할 수 있다. 하루 첫 성공에 선물.
    public static class DailyDelivery
    {
        const string ClaimKey = "Kongjwi.Daily.claimed";
        public const int RewardCoins = 15, RewardVillage = 5;
        public static string Today => DateTime.Now.ToString("yyyyMMdd");
        public static bool ClaimedToday => PlayerPrefs.GetString(ClaimKey, "") == Today;
        public static bool Claim()
        {
            if (ClaimedToday) return false;
            PlayerPrefs.SetString(ClaimKey, Today);
            Wallet.Add(RewardCoins);
            int streak = PlayerPrefs.GetString("Kongjwi.Daily.last", "") == DateTime.Now.AddDays(-1).ToString("yyyyMMdd") ? Streak + 1 : 1;
            PlayerPrefs.SetInt("Kongjwi.Daily.streak", streak);
            PlayerPrefs.SetString("Kongjwi.Daily.last", Today);
            PlayerPrefs.Save();
            return true;
        }
        // 며칠 연속으로 오늘의 배달을 끝냈는지 (어제 안 했으면 끊긴다).
        public static int Streak
        {
            get
            {
                string last = PlayerPrefs.GetString("Kongjwi.Daily.last", "");
                if (last != Today && last != DateTime.Now.AddDays(-1).ToString("yyyyMMdd")) return 0;
                return PlayerPrefs.GetInt("Kongjwi.Daily.streak", 0);
            }
        }
        static StagePlan todayPlan; static string todayKey;
        // 로비 카드처럼 매 프레임 보는 곳은 이걸 쓴다(하루에 한 번만 만든다).
        public static StagePlan TodayPlan { get { if (todayKey != Today) { todayPlan = Plan(DateTime.Now); todayKey = Today; } return todayPlan; } }
        // 오늘 길의 계획표. 짐 하나 + 땅 규칙 하나(가끔 평지) + 장애물.
        public static StagePlan Plan(DateTime date)
        {
            int seed = date.Year * 10000 + date.Month * 100 + date.Day;
            var random = new System.Random(seed * 7919);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            var cargo = (CargoKind)random.Next(0, 5);
            GroundRule[] rules = { GroundRule.None, GroundRule.Ice, GroundRule.Sinking, GroundRule.Sway, GroundRule.Night, GroundRule.Rain };
            var rule = rules[random.Next(0, rules.Length)];
            var plan = new StagePlan
            {
                id = "daily-" + date.ToString("yyyyMMdd"),
                name = $"오늘의 배달 · {date.Month}월 {date.Day}일",
                cargo = cargo, rules = rule,
                finish = Mathf.Round(R(24, 31)),
                wind = random.NextDouble() < .25 ? .25f : 0,
                card = Cargo.Color(cargo),
                sky = (rule & GroundRule.Night) != 0 ? new Color(.2f, .22f, .38f) : (rule & GroundRule.Rain) != 0 ? new Color(.7f, .76f, .82f) : new Color(.9f, .93f, .86f),
            };
            plan.description = $"오늘은 {Cargo.Name(cargo)}{(rule == GroundRule.None ? "" : " + " + GroundRules.Names(rule))}!\n{Cargo.Tip(cargo)}";
            plan.note = Cargo.Name(cargo) + " · " + GroundRules.Names(rule);
            var gaps = new List<float>(); var toads = new List<float>(); var hoppers = new List<float>(); var stones = new List<float>();
            var bumps = new List<float>(); var sinkers = new List<float>(); var bridges = new List<float>();
            float x = 5;
            while (x < plan.finish - 4)
            {
                float roll = (float)random.NextDouble();
                if (rule == GroundRule.Sinking && roll < .3f) { sinkers.Add(x); x += StagePlan.SinkerWidth; }
                else if (rule == GroundRule.Sway && roll < .3f) { bridges.Add(x); x += StagePlan.BridgeWidth; }
                else if (roll < .5f) gaps.Add(x);
                else if (roll < .65f || cargo == CargoKind.CrackedJar && roll < .85f) toads.Add(x);
                else if (roll < .75f) hoppers.Add(x + 1);
                else if (roll < .88f) stones.Add(x);
                else bumps.Add(x + 1);
                x += R(3.2f, 4.6f);
            }
            plan.gaps = gaps.ToArray(); plan.toads = toads.ToArray(); plan.hoppers = hoppers.ToArray(); plan.stones = stones.ToArray();
            plan.bumps = bumps.ToArray(); plan.sinkers = sinkers.ToArray(); plan.bridges = bridges.ToArray();
            return plan;
        }
    }

    // ---------------------------------------------------------------- 우리 마을
    // 배달을 끝낼 때마다 별 수만큼 일손이 모이고, 일손이 쌓이면 마을에 하나씩 생긴다.
    public static class Village
    {
        const string Key = "Kongjwi.Village.points";
        public sealed class Building { public string name, icon, text; public int need, reward; }
        public static readonly Building[] All =
        {
            new Building { name = "우물", icon = "Water", need = 3, reward = 10, text = "마을 사람들이 물 길으러 와요." },
            new Building { name = "장독대", icon = "JarIcon", need = 10, reward = 15, text = "된장 고추장이 익어 가요." },
            new Building { name = "떡방앗간", icon = "RiceCake", need = 20, reward = 20, text = "쿵덕쿵덕 떡을 찧어요." },
            new Building { name = "꽃밭", icon = "Flower", need = 32, reward = 20, text = "나비가 날아들어요." },
            new Building { name = "등불 거리", icon = "Lantern", need = 46, reward = 25, text = "밤길도 환해졌어요." },
            new Building { name = "닭장", icon = "EggBasket", need = 62, reward = 25, text = "날마다 달걀이 나와요." },
            new Building { name = "장터", icon = "Coin", need = 80, reward = 30, text = "엽전이 짤랑짤랑 돌아요." },
            new Building { name = "두꺼비 연못", icon = "Toad", need = 100, reward = 40, text = "두꺼비들이 놀러 와요." },
            new Building { name = "원님 댁 큰 잔치", icon = "Flag", need = 130, reward = 60, text = "온 마을이 잔치를 열어요!" },
        };
        public static int Points => PlayerPrefs.GetInt(Key, 0);
        public static int Built { get { int n = 0; foreach (var b in All) if (Points >= b.need) n++; return n; } }
        public static Building Next { get { foreach (var b in All) if (Points < b.need) return b; return null; } }
        public static int PreviousNeed { get { int prev = 0; foreach (var b in All) { if (Points < b.need) return prev; prev = b.need; } return prev; } }
        // 일손을 더하고, 새로 생긴 것들은 엽전 선물과 함께 알림으로 띄운다.
        public static void Add(int points)
        {
            if (points <= 0) return;
            int before = Points;
            PlayerPrefs.SetInt(Key, before + points);
            foreach (var b in All)
                if (before < b.need && before + points >= b.need)
                {
                    Wallet.Add(b.reward);
                    Achievements.Announce($"마을에 {b.name}이(가) 생겼어요!   +엽전 {b.reward}");
                }
            PlayerPrefs.Save();
        }
    }
}
