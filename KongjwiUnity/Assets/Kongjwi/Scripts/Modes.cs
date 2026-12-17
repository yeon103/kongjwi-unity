using System;
using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // 놀이 방식. Story=둘이서 이야기, Solo=혼자서(역할 교대 없음 + 상체 보정), TimeAttack=시간 도전, Endless=끝없는 길.
    public enum PlayMode { Story, Solo, TimeAttack, Endless, Daily }

    // 지금 보여 줄 콘텐츠. false인 것은 코드를 지우지 않고 화면·보상에서만 뺀다(true로 바꾸면 다시 나온다).
    public static class Features
    {
        public static readonly bool ExtraModes = false;    // 시간 도전, 끝없는 길, 놀이 고르기 화면
        public static readonly bool Daily = false;         // 오늘의 배달
        public static readonly bool Village = false;       // 우리 마을(일손)
        public static readonly bool Attendance = false;    // 출석 선물
        public static readonly bool Records = false;       // 기록실(순위표·업적)
        public static readonly bool RiceCakeCarry = false; // 출발 전에 떡 챙기기
    }

    public static class ModeText
    {
        public static string Name(PlayMode mode) => mode switch
        {
            PlayMode.Solo => "혼자 배달",
            PlayMode.TimeAttack => "시간 도전",
            PlayMode.Endless => "끝없는 길",
            PlayMode.Daily => "오늘의 배달",
            _ => "둘이서 배달",
        };
        public static string Seconds(float seconds) => seconds < 0 ? "--" : seconds < 60 ? $"{seconds:0.00}초" : $"{(int)(seconds / 60)}분 {seconds % 60:00.0}초";
        public static string Meters(float meters) => $"{meters:0.0}m";
    }

    // 엽전: 스킨을 사는 돈. 스테이지를 끝내거나(이야기/혼자/시간) 끝없는 길이 끝날 때 모은 만큼 들어온다.
    public static class Wallet
    {
        const string Key = "Kongjwi.Wallet.coins";
        public static int Coins => PlayerPrefs.GetInt(Key, 0);
        public static void Add(int amount) { if (amount <= 0) return; PlayerPrefs.SetInt(Key, Coins + amount); PlayerPrefs.Save(); }
        public static bool Spend(int amount)
        {
            if (amount > Coins) return false;
            PlayerPrefs.SetInt(Key, Coins - amount); PlayerPrefs.Save(); return true;
        }
    }

    public static class PlayerName
    {
        const string Key = "Kongjwi.PlayerName";
        public static string Last { get => PlayerPrefs.GetString(Key, "콩쥐네"); set { PlayerPrefs.SetString(Key, value); PlayerPrefs.Save(); } }
    }

    // 이 컴퓨터 안의 랭킹판. 시간 도전은 스테이지마다(낮을수록 좋음), 끝없는 길은 하나(높을수록 좋음).
    public static class RecordBook
    {
        public const int Size = 8;
        [Serializable] public sealed class Entry { public string name; public float value; public string date; public string ghost; }
        [Serializable] sealed class Board { public List<Entry> entries = new List<Entry>(); }
        static string Key(string board) => "Kongjwi.Board." + board;
        public static List<Entry> Load(string board)
        {
            var json = PlayerPrefs.GetString(Key(board), "");
            if (string.IsNullOrEmpty(json)) return new List<Entry>();
            try { return JsonUtility.FromJson<Board>(json)?.entries ?? new List<Entry>(); } catch { return new List<Entry>(); }
        }
        static bool Better(float a, float b, bool lowerIsBetter) => lowerIsBetter ? a < b : a > b;
        public static bool Qualifies(string board, float value, bool lowerIsBetter)
        {
            if (!lowerIsBetter && value <= 0) return false;
            var list = Load(board);
            return list.Count < Size || Better(value, list[list.Count - 1].value, lowerIsBetter);
        }
        public static float Best(string board, float fallback = -1)
        {
            var list = Load(board);
            return list.Count > 0 ? list[0].value : fallback;
        }
        // 0부터 세는 등수. 순위 밖이면 -1.
        // ghostData가 있으면 그 판의 움직임도 같이 남겨서 나중에 대결 상대로 고를 수 있다.
        public static int Submit(string board, string name, float value, bool lowerIsBetter, string ghostData = null)
        {
            var list = Load(board);
            int rank = list.Count;
            for (int i = 0; i < list.Count; i++) if (Better(value, list[i].value, lowerIsBetter)) { rank = i; break; }
            if (rank >= Size) return -1;
            string ghost = null;
            if (!string.IsNullOrEmpty(ghostData)) { ghost = GhostStore.NewId(); GhostStore.Save(ghost, ghostData); }
            list.Insert(rank, new Entry { name = string.IsNullOrWhiteSpace(name) ? "콩쥐네" : name.Trim(), value = value, date = DateTime.Now.ToString("MM.dd"), ghost = ghost });
            if (list.Count > Size)
            {
                for (int i = Size; i < list.Count; i++) GhostStore.Delete(list[i].ghost);
                list.RemoveRange(Size, list.Count - Size);
            }
            PlayerPrefs.SetString(Key(board), JsonUtility.ToJson(new Board { entries = list }));
            PlayerPrefs.Save();
            return rank;
        }
    }

    public static class Stats
    {
        static string Key(string id) => "Kongjwi.Stats." + id;
        public static int Get(string id) => PlayerPrefs.GetInt(Key(id), 0);
        public static float GetFloat(string id) => PlayerPrefs.GetFloat(Key(id), 0);
        public static void Add(string id, int amount = 1) { PlayerPrefs.SetInt(Key(id), Get(id) + amount); }
        public static void Max(string id, float value) { if (value > GetFloat(id)) PlayerPrefs.SetFloat(Key(id), value); }
        public static void Flag(string id) { PlayerPrefs.SetInt(Key(id), 1); }
        public static void Save() { PlayerPrefs.Save(); }
    }

    public sealed class Achievement
    {
        public string id, title, description;
        public int reward;
        public Func<GameSession, bool> done;
        public bool Unlocked => PlayerPrefs.GetInt("Kongjwi.Achievement." + id, 0) != 0;
    }

    public static class Achievements
    {
        static int StagesCleared(GameSession s)
        {
            int count = 0;
            if (s && s.stages != null) foreach (var stage in s.stages) if (stage && Stats.Get("stage." + stage.stageId) > 0) count++;
            return count;
        }
        public static readonly Achievement[] All =
        {
            new Achievement { id = "first_clear", title = "첫 배달", description = "아무 길이나 한 번 끝까지 가기", reward = 5, done = s => Stats.Get("clears") >= 1 },
            new Achievement { id = "ten_clears", title = "배달의 달인", description = "배달 10번 성공", reward = 20, done = s => Stats.Get("clears") >= 10 },
            new Achievement { id = "three_star", title = "한 방울도 아깝게", description = "별 세 개로 도착", reward = 10, done = s => Stats.Get("threeStars") >= 1 },
            new Achievement { id = "solo_clear", title = "혼자서도 잘해요", description = "혼자 배달로 한 번 성공", reward = 10, done = s => Stats.Get("soloClears") >= 1 },
            new Achievement { id = "all_stages", title = "온 마을 배달", description = "모든 길을 한 번씩 끝내기", reward = 50, done = s => s && s.stages != null && StagesCleared(s) >= s.stages.Length },
            new Achievement { id = "ta_fast", title = "번개 배달", description = "시간 도전에서 20초 안에 도착", reward = 20, done = s => Stats.Get("taFast") > 0 },
            new Achievement { id = "endless_50", title = "오십 걸음 나그네", description = "끝없는 길 50m", reward = 10, done = s => Stats.GetFloat("endlessBest") >= 50 },
            new Achievement { id = "endless_150", title = "고개 너머 저 멀리", description = "끝없는 길 150m", reward = 30, done = s => Stats.GetFloat("endlessBest") >= 150 },
            new Achievement { id = "endless_300", title = "끝이 없는 콩쥐", description = "끝없는 길 300m", reward = 60, done = s => Stats.GetFloat("endlessBest") >= 300 },
            new Achievement { id = "coins_50", title = "엽전 꾸러미", description = "엽전 50개 모으기 (누적)", reward = 10, done = s => Stats.Get("coins") >= 50 },
            new Achievement { id = "coins_300", title = "부자 콩쥐", description = "엽전 300개 모으기 (누적)", reward = 40, done = s => Stats.Get("coins") >= 300 },
            new Achievement { id = "toads_10", title = "두꺼비랑 친해요", description = "두꺼비를 10번 밟기", reward = 10, done = s => Stats.Get("toads") >= 10 },
            new Achievement { id = "items_30", title = "먹보 콩쥐", description = "아이템 30개 먹기", reward = 15, done = s => Stats.Get("items") >= 30 },
            new Achievement { id = "falls_50", title = "넘어져도 괜찮아", description = "50번 꽈당 (누적)", reward = 10, done = s => Stats.Get("falls") >= 50 },
            new Achievement { id = "dresser", title = "멋쟁이", description = "꾸미기를 하나 사기", reward = 5, done = s => Stats.Get("skinsBought") >= 1 },
        };
        public static int UnlockedCount { get { int n = 0; foreach (var a in All) if (a.Unlocked) n++; return n; } }
        // 화면 아래에 잠깐 뜨는 업적 알림.
        public static string Banner { get; private set; }
        public static float BannerUntil { get; private set; }
        static readonly Queue<string> pending = new Queue<string>();
        public static void Check(GameSession session)
        {
            foreach (var a in All)
            {
                if (a.Unlocked || !a.done(session)) continue;
                PlayerPrefs.SetInt("Kongjwi.Achievement." + a.id, 1);
                Wallet.Add(a.reward);
                pending.Enqueue($"업적 달성!  {a.title}   +엽전 {a.reward}");
            }
            PlayerPrefs.Save();
        }
        // 업적 말고도 화면 아래에 잠깐 띄울 알림(마을에 새 건물 등).
        public static void Announce(string text) { pending.Enqueue(text); }
        public static void Tick()
        {
            if (Time.unscaledTime < BannerUntil || pending.Count == 0) return;
            Banner = pending.Dequeue(); BannerUntil = Time.unscaledTime + 3.2f;
        }
    }

    // 가방: 출석 선물로 받는 떡 같은 것. 떡은 출발 전에 챙기면 처음 8초 동안 몸이 단단해진다.
    public static class Inventory
    {
        public const string RiceCake = "ricecake";
        static string Key(string id) => "Kongjwi.Inventory." + id;
        public static int Count(string id) => PlayerPrefs.GetInt(Key(id), 0);
        public static void Add(string id, int amount) { PlayerPrefs.SetInt(Key(id), Mathf.Max(0, Count(id) + amount)); PlayerPrefs.Save(); }
        public static bool Take(string id) { if (Count(id) <= 0) return false; Add(id, -1); return true; }
    }

    // 매일 출석 선물. 하루에 한 번 받을 수 있고, 7일을 채우면 한 바퀴 돈다(7일째엔 출석 꽃신).
    public static class Attendance
    {
        public sealed class Reward { public string label, icon; public int coins, riceCakes; public string costume; }
        public static readonly Reward[] Week =
        {
            new Reward { label = "엽전 10", icon = "Coin", coins = 10 },
            new Reward { label = "떡 1개", icon = "RiceCake", riceCakes = 1 },
            new Reward { label = "엽전 20", icon = "Coin", coins = 20 },
            new Reward { label = "떡 1개 + 엽전 10", icon = "RiceCake", riceCakes = 1, coins = 10 },
            new Reward { label = "엽전 30", icon = "Coin", coins = 30 },
            new Reward { label = "떡 2개", icon = "RiceCake", riceCakes = 2 },
            new Reward { label = "출석 꽃신 + 엽전 50", icon = "Shoe", coins = 50, costume = "l.attend" },
        };
        const string ClaimedKey = "Kongjwi.Attend.claimed", DateKey = "Kongjwi.Attend.last";
        static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        public static int Claimed => PlayerPrefs.GetInt(ClaimedKey, 0);
        public static bool CanClaim => PlayerPrefs.GetString(DateKey, "") != Today;
        // 이번 주에 이미 받은 칸 수(0~7). 오늘 7일째를 받았다면 오늘 하루는 7칸이 모두 찬 채로 보인다.
        public static int CheckedThisWeek => CanClaim ? Claimed % 7 : (Claimed - 1) % 7 + 1;
        public static int NextDay => Claimed % 7;
        public static Reward Claim()
        {
            if (!CanClaim) return null;
            var reward = Week[NextDay];
            Wallet.Add(reward.coins);
            if (reward.riceCakes > 0) Inventory.Add(Inventory.RiceCake, reward.riceCakes);
            if (!string.IsNullOrEmpty(reward.costume))
            {
                CostumeCatalog.Grant(reward.costume);
                // 이미 받은 꽃신이면 엽전으로 대신 준다.
            }
            PlayerPrefs.SetInt(ClaimedKey, Claimed + 1);
            PlayerPrefs.SetString(DateKey, Today);
            Stats.Add("attendance"); PlayerPrefs.Save();
            return reward;
        }
    }
}
