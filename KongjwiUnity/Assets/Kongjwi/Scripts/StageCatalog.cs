using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // 코드로 짓는 길. 6~10번 스테이지와 끝없는 길은 프리팹 없이 여기서 바로 만든다.
    public sealed class StagePlan
    {
        public string id, name, description, note;
        public float finish = 26, wind, gapWidth = .48f;
        public bool swapOnFall;
        public Color sky = new Color(.91f, .94f, .86f), card = new Color(.69f, .86f, .76f);
        public float[] gaps = new float[0], toads = new float[0], hoppers = new float[0], stones = new float[0], bumps = new float[0];
    }

    public static class StageCatalog
    {
        const int GroundLayer = 6, ToadLayer = 9;
        static readonly Dictionary<StageDefinition, StagePlan> plans = new Dictionary<StageDefinition, StagePlan>();
        static PhysicsMaterial2D groundMaterial;

        public static readonly StagePlan[] Extra =
        {
            new StagePlan { id = "stage-6", name = "징검다리 개울가", note = "구멍 다섯", finish = 26,
                description = "작은 구멍이 줄줄이. 한 발 한 발 박자를 맞춰 건너요.",
                gaps = new[] { 6f, 9.5f, 13f, 16.5f, 20f }, gapWidth = .45f, toads = new[] { 11.2f },
                sky = new Color(.86f, .93f, .95f), card = new Color(.72f, .85f, .95f) },
            new StagePlan { id = "stage-7", name = "폴짝폴짝 두꺼비", note = "움직이는 두꺼비", finish = 26,
                description = "두꺼비가 이리저리 뛰어다녀요. 뛰는 박자를 보고 지나가요.",
                gaps = new[] { 12f }, hoppers = new[] { 6f, 15.5f, 21f }, stones = new[] { 9f },
                sky = new Color(.93f, .95f, .84f), card = new Color(.80f, .90f, .62f) },
            new StagePlan { id = "stage-8", name = "바람 부는 장터 언덕", note = "바람 · 언덕", finish = 30, wind = .4f,
                description = "언덕을 넘는데 바람까지! 바람이 미는 쪽 반대로 몸을 실어요.",
                bumps = new[] { 5f, 14f }, gaps = new[] { 10f, 19f, 24f }, toads = new[] { 17f }, stones = new[] { 8f },
                sky = new Color(.95f, .9f, .82f), card = new Color(.98f, .82f, .62f) },
            new StagePlan { id = "stage-9", name = "두꺼비 연못", note = "두꺼비 떼", finish = 32,
                description = "연못가에 두꺼비가 잔뜩. 서 있는 두꺼비, 뛰는 두꺼비 다 조심!",
                gaps = new[] { 8f, 16f, 24f }, hoppers = new[] { 5f, 12f, 20f, 28f }, toads = new[] { 14.4f, 22f },
                sky = new Color(.84f, .92f, .88f), card = new Color(.62f, .82f, .72f) },
            new StagePlan { id = "stage-10", name = "원님 댁 큰 잔치", note = "전부 + 역할 교대", finish = 38, wind = .3f, swapOnFall = true,
                description = "마지막 배달! 구멍, 바람, 두꺼비 전부. 넘어지면 역할이 바뀌어요.",
                bumps = new[] { 4f }, gaps = new[] { 7f, 13f, 19f, 27f, 33f }, hoppers = new[] { 10f, 23f, 30f }, toads = new[] { 16.5f }, stones = new[] { 15f },
                sky = new Color(.96f, .88f, .86f), card = new Color(.97f, .68f, .72f) },
        };

        // 씬에 있는 다섯 길 뒤에 코드로 만든 길을 붙인다. 이미 붙어 있으면 그대로 둔다.
        public static StageDefinition[] Extend(StageDefinition[] authored)
        {
            var list = new List<StageDefinition>(authored);
            foreach (var plan in Extra)
            {
                if (list.Exists(s => s && s.stageId == plan.id)) continue;
                list.Add(Define(plan));
            }
            return list.ToArray();
        }
        static StageDefinition Define(StagePlan plan)
        {
            var stage = ScriptableObject.CreateInstance<StageDefinition>();
            stage.name = plan.name; stage.stageId = plan.id; stage.displayName = plan.name; stage.description = plan.description;
            stage.menuNote = plan.note; stage.finishX = plan.finish; stage.spawn = new Vector2(1, 1.9f);
            stage.swapOnFall = plan.swapOnFall; stage.wind = plan.wind; stage.sky = plan.sky; stage.cardColor = plan.card;
            plans[stage] = plan;
            return stage;
        }
        public static StageDefinition EndlessStage()
        {
            var stage = ScriptableObject.CreateInstance<StageDefinition>();
            stage.name = stage.displayName = "끝없는 길"; stage.stageId = "endless";
            stage.description = "넘어지기 전까지 얼마나 멀리 갈 수 있을까? 갈수록 구멍과 두꺼비가 많아지고, 나중엔 바람도 불어요.";
            stage.menuNote = "기록 도전"; stage.finishX = 100000; stage.spawn = new Vector2(1, 1.9f);
            stage.sky = new Color(.9f, .92f, .88f); stage.cardColor = new Color(.98f, .80f, .42f);
            return stage;
        }

        public static PhysicsMaterial2D GroundMaterial(GameSession session)
        {
            if (groundMaterial) return groundMaterial;
            var sources = new List<GameObject>();
            if (session.stageLayouts != null) sources.AddRange(session.stageLayouts);
            if (session.previewEnvironment) sources.Add(session.previewEnvironment);
            foreach (var stage in session.stages) if (stage && stage.environmentPrefab) sources.Add(stage.environmentPrefab);
            foreach (var source in sources)
            {
                if (!source) continue;
                foreach (var c in source.GetComponentsInChildren<Collider2D>(true))
                    if (c.gameObject.layer == GroundLayer && c.sharedMaterial) return groundMaterial = c.sharedMaterial;
            }
            return groundMaterial = new PhysicsMaterial2D("Ground (runtime)") { friction = .75f, bounciness = .03f };
        }

        // ------------------------------------------------------------ building pieces
        public static GameObject Shape(string name, Transform parent, Vector2 at, Vector2 size, Color color, bool round = false, int order = 0)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            go.transform.localPosition = at; go.transform.localScale = new Vector3(size.x, size.y, 1);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = ProcArt.Get(round ? "Circle" : "Square"); sr.color = color; sr.sortingOrder = order;
            return go;
        }
        public static void Ground(Transform parent, float start, float end, float height, PhysicsMaterial2D material)
        {
            if (end - start < .05f) return;
            var go = new GameObject($"Ground {start:0.0} to {end:0.0}"); go.layer = GroundLayer; go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((start + end) / 2, height - .6f, 0);
            var collider = go.AddComponent<BoxCollider2D>(); collider.size = new Vector2(end - start, 1.2f); collider.sharedMaterial = material;
            Shape("Earth", go.transform, Vector2.zero, collider.size, new Color(.71f, .61f, .44f), false, 0);
            Shape("Grass", go.transform, new Vector2(0, .57f), new Vector2(end - start, .09f), new Color(.49f, .63f, .36f), false, 1);
        }
        public static ToadObstacle Toad(Transform parent, float x, bool hopper, float range = 1f)
        {
            var go = new GameObject(hopper ? "Hopping toad" : "Toad"); go.layer = ToadLayer; go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(x, .16f, 0);
            var body = go.AddComponent<Rigidbody2D>(); body.bodyType = RigidbodyType2D.Kinematic; body.useFullKinematicContacts = true;
            var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(.30f, .24f); box.isTrigger = true;
            var toad = go.AddComponent<ToadObstacle>(); toad.body = body; toad.hitbox = box;
            Shape("Body", go.transform, Vector2.zero, new Vector2(.52f, .3f), new Color(.45f, .59f, .32f), true, 4);
            if (hopper) { var hop = go.AddComponent<ToadHopper>(); hop.range = range; }
            return toad;
        }
        public static void Stone(Transform parent, float x, PhysicsMaterial2D material)
        {
            var stone = Shape("Stone (editable)", parent, new Vector2(x, .1f), new Vector2(.28f, .2f), new Color(.56f, .57f, .49f), true, 2);
            stone.layer = GroundLayer;
            var box = stone.AddComponent<BoxCollider2D>(); box.size = Vector2.one; box.sharedMaterial = material;
        }
        public static void Bump(Transform parent, float x, PhysicsMaterial2D material)
        {
            var slope = Shape("Gentle slope", parent, new Vector2(x, .1f), new Vector2(3.3f, .25f), new Color(.5f, .62f, .36f), false, 1);
            slope.layer = GroundLayer; slope.transform.rotation = Quaternion.Euler(0, 0, 7);
            var box = slope.AddComponent<BoxCollider2D>(); box.size = Vector2.one; box.sharedMaterial = material;
        }
        public static void Finish(Transform parent, float x)
        {
            var gate = new GameObject("FinishGate"); gate.transform.SetParent(parent, false); gate.transform.position = new Vector3(x, 1.5f, 0);
            gate.AddComponent<FinishGate>();
            var trigger = gate.AddComponent<BoxCollider2D>(); trigger.isTrigger = true; trigger.size = new Vector2(.5f, 4);
            Shape("Post", gate.transform, new Vector2(0, -.3f), new Vector2(.07f, 2.4f), new Color(.56f, .42f, .29f), false, 2);
            Shape("Finish flag", gate.transform, new Vector2(.45f, .7f), new Vector2(.9f, .5f), new Color(.82f, .45f, .27f), false, 2);
        }

        // 계획표대로 길 하나를 통째로 짓는다.
        public static GameObject Build(StageDefinition stage, GameSession session)
        {
            if (!plans.TryGetValue(stage, out var plan)) plan = new StagePlan { finish = stage.finishX };
            var material = GroundMaterial(session);
            var root = new GameObject(stage.displayName);
            float cursor = -3;
            foreach (float gap in plan.gaps) { Ground(root.transform, cursor, gap, 0, material); cursor = gap + plan.gapWidth; }
            Ground(root.transform, cursor, plan.finish + 5, 0, material);
            foreach (float x in plan.toads) Toad(root.transform, x, false);
            foreach (float x in plan.hoppers) Toad(root.transform, x, true);
            foreach (float x in plan.stones) Stone(root.transform, x, material);
            foreach (float x in plan.bumps) Bump(root.transform, x, material);
            Finish(root.transform, plan.finish);
            return root;
        }

        // ------------------------------------------------------------ items
        static bool GroundAt(float x, out float top)
        {
            var hit = Physics2D.Raycast(new Vector2(x, 6), Vector2.down, 12, 1 << GroundLayer);
            top = hit.collider ? hit.point.y : 0;
            return hit.collider && !hit.collider.isTrigger && hit.point.y < 1.2f;
        }
        public static bool SolidAround(float x, out float top)
        {
            return GroundAt(x, out top) && GroundAt(x - .35f, out _) && GroundAt(x + .35f, out _);
        }
        // 길 위에 엽전과 아이템을 늘어놓는다. 같은 길은 매번 같은 자리에 놓인다.
        public static void SeedItems(GameObject environment, StageDefinition stage, PlayMode mode)
        {
            Physics2D.SyncTransforms();
            var random = new System.Random(stage.stageId.GetHashCode());
            float from = stage.spawn.x + 2.2f, to = stage.finishX - 1.2f;
            int slot = 0;
            for (float x = from; x < to; x += 1.5f + (float)random.NextDouble() * .6f, slot++)
            {
                if (!SolidAround(x, out float top)) continue;
                var kind = PickupKind.Coin;
                if (slot % 6 == 5)
                {
                    if (mode == PlayMode.TimeAttack) kind = PickupKind.Hourglass;
                    else kind = slot % 12 == 11 ? PickupKind.RiceCake : PickupKind.Water;
                }
                float height = kind == PickupKind.Coin ? 1.55f + (float)random.NextDouble() * .6f : 1.8f;
                Pickup.Spawn(kind, new Vector2(x, top + height), environment.transform);
            }
        }
    }

    // 끝없는 길: 콩쥐 앞쪽으로 계속 길을 이어 붙이고, 지나간 길은 치운다. 멀리 갈수록 어려워진다.
    public sealed class EndlessRoad : MonoBehaviour
    {
        GameSession session;
        PhysicsMaterial2D material;
        System.Random random;
        float cursor;
        int chunkCount;
        readonly List<(GameObject root, float end)> chunks = new List<(GameObject, float)>();
        Font font;
        float bestMarker = -1;
        public float Difficulty => Mathf.Clamp01((cursor - 12) / 260f);

        public void Init(GameSession owner, PhysicsMaterial2D groundMaterial)
        {
            session = owner; material = groundMaterial;
            random = new System.Random(System.Environment.TickCount);
            var hud = FindAnyObjectByType<GameHud>(); font = hud ? hud.font : null;
            cursor = -3;
            var start = NewChunk("Start");
            StageCatalog.Ground(start.transform, -3, 9, 0, material);
            cursor = 9; chunks.Add((start, 9));
            bestMarker = RecordBook.Best("endless", 0);
            while (cursor < 40) AddChunk();
        }

        GameObject NewChunk(string name)
        {
            var root = new GameObject(name); root.transform.SetParent(transform, false); return root;
        }
        float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
        bool Chance(float p) => random.NextDouble() < p;

        void AddChunk()
        {
            float d = Difficulty;
            var root = NewChunk("Chunk " + (++chunkCount));
            float start = cursor, length = R(Mathf.Lerp(7, 5, d), Mathf.Lerp(10, 7.5f, d));
            if (Chance(Mathf.Lerp(.3f, .75f, d))) start += R(.42f, Mathf.Lerp(.5f, .64f, d));
            float end = start + length;
            StageCatalog.Ground(root.transform, start, end, 0, material);
            // 구멍 가장자리 근처는 비워 두고, 그 사이에 장애물 한두 개.
            float a = start + 1.1f, b = end - 1.1f;
            int obstacles = Chance(.35f + .5f * d) ? 2 : 1;
            float lane = (b - a) / obstacles;
            for (int i = 0; i < obstacles; i++)
            {
                float x = a + lane * (i + R(.3f, .7f));
                float roll = (float)random.NextDouble();
                if (roll < .15f + .1f * (1 - d)) continue;
                if (roll < .45f) StageCatalog.Toad(root.transform, x, false);
                else if (roll < .45f + .35f * d && lane > 2.4f) StageCatalog.Toad(root.transform, x, true, Mathf.Min(1f, lane * .5f - .3f));
                else if (roll < .8f) StageCatalog.Stone(root.transform, x, material);
                else if (length > 5) StageCatalog.Bump(root.transform, (start + end) * .5f, material);
            }
            // 엽전 줄과 가끔 아이템.
            int coins = random.Next(2, 4);
            for (int i = 0; i < coins; i++) Pickup.Spawn(PickupKind.Coin, new Vector2(a + (b - a) * (i + .5f) / coins, R(1.55f, 2.15f)), root.transform);
            if (Chance(.16f)) Pickup.Spawn(PickupKind.Water, new Vector2(R(a, b), 1.8f), root.transform);
            else if (Chance(.1f)) Pickup.Spawn(PickupKind.RiceCake, new Vector2(R(a, b), 1.8f), root.transform);
            // 10m마다 거리 말뚝, 최고 기록 자리엔 깃발.
            for (float m = Mathf.Ceil((start - 1) / 10) * 10; m < end - 1; m += 10)
                if (m > 0) Marker(root.transform, m + 1, $"{m:0}m", false);
            if (bestMarker > 0 && bestMarker + 1 >= start && bestMarker + 1 < end) Marker(root.transform, bestMarker + 1, "최고 기록", true);
            SuppliedArt.ApplyScenery(root);
            cursor = end;
            chunks.Add((root, end));
        }

        void Marker(Transform parent, float x, string label, bool best)
        {
            var post = StageCatalog.Shape(best ? "Best record post" : "Distance post", parent, new Vector2(x, .45f), new Vector2(.06f, .9f), new Color(.5f, .38f, .26f), false, -2);
            if (best)
            {
                var flag = new GameObject("Best flag"); flag.transform.SetParent(parent, false); flag.transform.position = new Vector3(x + .22f, .82f, 0);
                var sr = flag.AddComponent<SpriteRenderer>(); sr.sprite = ProcArt.Get("Flag"); sr.sortingOrder = -2;
                flag.transform.localScale = Vector3.one * .42f / sr.sprite.bounds.size.x;
            }
            if (!font) return;
            var text = new GameObject("Label"); text.transform.SetParent(parent, false); text.transform.position = new Vector3(x, best ? 1.25f : 1.05f, 0);
            var mesh = text.AddComponent<TextMesh>(); mesh.font = font; mesh.text = label; mesh.fontSize = 48; mesh.characterSize = .05f;
            mesh.anchor = TextAnchor.MiddleCenter; mesh.color = best ? new Color(.8f, .22f, .18f) : new Color(.3f, .24f, .18f);
            var renderer = text.GetComponent<MeshRenderer>(); renderer.sharedMaterial = font.material; renderer.sortingOrder = -1;
        }

        void Update()
        {
            if (!session || !session.Character) return;
            float x = session.Character.transform.position.x;
            while (cursor < x + 32) AddChunk();
            while (chunks.Count > 1 && chunks[0].end < x - 22) { Destroy(chunks[0].root); chunks.RemoveAt(0); }
            // 120m를 넘으면 바람이 일기 시작한다.
            var stage = session.CurrentStage;
            if (stage) stage.wind = x < 120 ? 0 : Mathf.Lerp(.15f, .45f, Mathf.InverseLerp(120, 320, x));
        }
    }
}
