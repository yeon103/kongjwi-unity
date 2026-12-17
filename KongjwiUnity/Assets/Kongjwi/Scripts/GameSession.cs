using System.Collections;
using UnityEngine;

namespace Kongjwi
{
    public enum SessionState { Ready, Playing, Paused, Falling, Failed, Cleared, Menu }
    [System.Serializable]
    public sealed class GameMessages
    {
        public string ready = "호흡 맞출 준비됐어?";
        public string fellInHole = "구멍에 빠졌어요!";
        public string fellOver = "아이쿠, 콩쥐 꽈당!";
        public string steppedOnToad = "두꺼비 밟았다! 두꺼비는 퇴근!";
        public string misstep = "헛디뎠다! 그 발을 다시 눌러 빼내요.";
        public string trippedOnLedge = "돌턱에 걸렸다! 한 박자 쉬고 크게 넘어요.";
        public string phew = "휴~ 살았다!";
    }
    public sealed class GameSession : MonoBehaviour
    {
        public StageDefinition[] stages;
        public BalanceCharacter characterPrefab;
        public BalanceCharacter previewCharacter;
        public GameObject previewEnvironment;
        public GameObject[] stageLayouts;
        public CoopInput input;
        public GameSoundPlayer sound;
        public FollowCamera followCamera;
        [Min(0)] public int initialStage;
        [Tooltip("테스트용: 모든 스테이지를 선택할 수 있고 일반 진행 기록을 변경하지 않습니다.")]
        public bool freeStageSelectForTesting = true;
        [Header("문구 / Messages")]
        public GameMessages messages = new GameMessages();
        [Tooltip("화면 위 알림 문구가 떠 있는 시간(초).")]
        [Min(0)] public float toastSeconds = 2.5f;
        [Header("놀이 방식 / Modes")]
        [Tooltip("혼자 배달에서 상체 자동 보정을 얼마나 더할지 (BalanceSettings.balanceAssist에 더함).")]
        [Min(0)] public float soloAssistBonus = .8f;
        [Header("아이템 / Items")]
        [Tooltip("물방울을 먹으면 채워지는 물(%).")]
        [Min(0)] public float waterRefill = 25;
        [Tooltip("떡을 먹으면 몸이 단단해지는 시간(초)과 그동안 더해지는 상체 보정.")]
        [Min(0)] public float riceCakeSeconds = 6;
        [Min(0)] public float riceCakeAssist = 1.5f;
        [Tooltip("시간 도전에서 모래시계를 먹으면 줄어드는 시간(초).")]
        [Min(0)] public float hourglassSeconds = 3;
        [Header("넘어짐 연출 / Fall sequence")]
        [Tooltip("넘어짐 연출 전체 시간의 최솟값(초). 실제 길이는 BalanceSettings.fallAnimationSeconds.")]
        [Min(0)] public float minimumFallSeconds = .4f;
        [Tooltip("넘어짐 연출 중 몸이 굴러가는 구간의 비율. 나머지는 우는 연출입니다.")]
        [Range(0, 1)] public float fallSettleRatio = .32f;
        public SessionState State { get; private set; } = SessionState.Ready;
        public BalanceCharacter Character { get; private set; }
        public PlayMode Mode { get; private set; } = PlayMode.Story;
        public bool IsEndless => Mode == PlayMode.Endless;
        public bool IsDaily => Mode == PlayMode.Daily;
        // 시간을 재고 유령과 겨루는 놀이: 시간 도전과 오늘의 배달.
        public bool IsRace => Mode == PlayMode.TimeAttack || IsDaily;
        public bool IsRanked => IsRace || Mode == PlayMode.Endless;
        public StageDefinition CurrentStage => IsEndless && endlessStage ? endlessStage : IsDaily && dailyStage ? dailyStage : stages[StageIndex];
        [Header("짐과 땅 / Cargo and ground")]
        public CargoTuning cargoTuning = new CargoTuning();
        StageDefinition dailyStage;
        // 이번 판으로 모인 마을 일손과 오늘의 배달 선물 여부(결과 화면용).
        public int VillageGained { get; private set; }
        public bool DailyRewarded { get; private set; }
        // 이번 판 기록: 걸린 시간(시간 도전), 간 거리(끝없는 길), 주운 엽전.
        public float RunTime { get; private set; }
        // 실제로 걸은 시간(모래시계로 빠지지 않음). 유령은 이 시계에 맞춰 걷는다.
        public float RaceClock { get; private set; }
        public float Distance { get; private set; }
        public int RunCoins { get; private set; }
        public int RunItems { get; private set; }
        // 랭킹: 이번 판이 순위에 들 수 있는지, 이름을 적었는지, 몇 등인지(0부터).
        public bool RecordQualifies { get; private set; }
        public bool RecordSubmitted { get; private set; }
        public int LastRank { get; private set; } = -1;
        public float BestBefore { get; private set; } = -1;
        public bool NeedsName => IsRanked && RecordQualifies && !RecordSubmitted && (State == SessionState.Cleared || (IsEndless && State == SessionState.Failed));
        public string BoardKey => IsEndless ? "endless" : "ta." + CurrentStage.stageId;
        public bool LowerIsBetter => !IsEndless;
        public float RecordValue => IsEndless ? Distance : RunTime;
        // 이름 입력 중이거나 콩쥐가 설명하는 동안에는 게임 키를 막는다.
        public bool InputBlocked { get => NamingInput || (Tutor && Tutor.BlocksInput); set => NamingInput = value; }
        public bool NamingInput { get; set; }
        public Tutor Tutor { get; private set; }
        // ---- 시간 도전 대결: 지난 기록의 유령과 같이 달린다.
        public struct Rival { public string key, name, data; public float value; public int rank; }
        public GhostRunner Ghost { get; private set; }
        public Rival CurrentRival { get; private set; }
        public bool HasRival => Ghost;
        readonly GhostTape recording = new GhostTape();
        readonly System.Collections.Generic.Dictionary<string, string> lastRuns = new System.Collections.Generic.Dictionary<string, string>();
        float nextSample;
        string pendingGhost;
        string rivalKey; // null=자동(1위), ""=혼자, "last"=방금 내 판, 그 밖=순위표 유령 id
        // 고를 수 있는 상대: 유령이 남아 있는 순위표 기록들, 그리고 이번에 켠 뒤 방금 달린 내 판.
        public System.Collections.Generic.List<Rival> Rivals()
        {
            var list = new System.Collections.Generic.List<Rival>();
            if (!IsRace) return list;
            var board = RecordBook.Load(BoardKey);
            for (int i = 0; i < board.Count; i++)
                if (GhostStore.Has(board[i].ghost))
                    list.Add(new Rival { key = board[i].ghost, name = board[i].name, value = board[i].value, rank = i, data = GhostStore.Load(board[i].ghost) });
            if (lastRuns.TryGetValue(BoardKey, out var last))
                list.Add(new Rival { key = "last", name = "방금 내 판", value = lastRunTimes.TryGetValue(BoardKey, out var v) ? v : -1, rank = -1, data = last });
            return list;
        }
        readonly System.Collections.Generic.Dictionary<string, float> lastRunTimes = new System.Collections.Generic.Dictionary<string, float>();
        // 준비 화면에서 상대를 바꾼다(-1/+1). 맨 끝 다음은 "혼자 달리기".
        public void CycleRival(int delta)
        {
            if (State != SessionState.Ready || CountdownStarted >= 0 || !IsRace) return;
            var list = Rivals();
            int current = -1;
            if (Ghost) for (int i = 0; i < list.Count; i++) if (list[i].key == CurrentRival.key) current = i;
            int n = list.Count + 1, next = ((current + 1 + delta) % n + n) % n - 1;
            rivalKey = next < 0 ? "" : list[next].key;
            SpawnGhost();
        }
        // ---- 내 기록 유령: 둘이서/혼자 배달에서 길을 끝내면 가장 빠른 판을 남겨 두고, 결과 화면에서 그 유령과 다시 걸을 수 있다.
        public bool WithMyGhost { get; private set; }
        public bool NewMyBest { get; private set; }
        string MyGhostKey => "my." + (Mode == PlayMode.Solo ? "solo." : "duo.") + CurrentStage.stageId;
        public bool HasMyGhost => !IsRanked && GhostStore.Has(MyGhostKey);
        public float MyGhostTime => PlayerPrefs.GetFloat("Kongjwi.MyBest." + MyGhostKey, -1);
        public void RetryWithGhost(bool on)
        {
            if (State == SessionState.Falling || State == SessionState.Menu) return;
            WithMyGhost = on && HasMyGhost;
            LoadStage(StageIndex, true);
        }
        void SpawnGhost()
        {
            if (Ghost) { Destroy(Ghost.gameObject); Ghost = null; }
            CurrentRival = default;
            if (!IsRace)
            {
                if (!WithMyGhost || !HasMyGhost) return;
                var data = GhostStore.Load(MyGhostKey);
                var mine = GhostTape.Decode(data, CurrentStage.spawn);
                if (mine == null) return;
                var ghostObject = new GameObject("My best ghost");
                Ghost = ghostObject.AddComponent<GhostRunner>();
                Ghost.session = this; Ghost.tape = mine; Ghost.label = "내 최고 기록";
                CurrentRival = new Rival { key = "my", name = "내 최고 기록", value = MyGhostTime, rank = -1, data = data };
                return;
            }
            if (rivalKey == "") return;
            var list = Rivals();
            if (list.Count == 0) return;
            var pick = list[0];
            if (!string.IsNullOrEmpty(rivalKey)) foreach (var r in list) if (r.key == rivalKey) { pick = r; break; }
            var tape = GhostTape.Decode(pick.data, CurrentStage.spawn);
            if (tape == null) return;
            var go = new GameObject("Rival ghost (" + pick.name + ")");
            Ghost = go.AddComponent<GhostRunner>();
            Ghost.session = this; Ghost.tape = tape; Ghost.label = pick.name;
            CurrentRival = pick;
        }
        void RecordPose()
        {
            if (!Character) return;
            var t = Character.transform;
            recording.Add(new GhostTape.Pose
            {
                body = t.position, angle = t.eulerAngles.z,
                left = Character.leftFoot.transform.position, right = Character.rightFoot.transform.position,
            });
        }
        [Header("출발 준비 / Ready")]
        [Tooltip("길을 불러오는 화면을 보여 주는 시간(초).")]
        [Min(0)] public float loadingSeconds = 1.8f;
        [Tooltip("둘 다 준비되면 3, 2, 1 세는 시간(초).")]
        [Min(0)] public float countdownSeconds = 2.4f;
        [Tooltip("출석 선물 떡을 챙기고 출발하면 처음 몇 초 동안 몸이 단단한지.")]
        [Min(0)] public float carriedRiceCakeSeconds = 8;
        public bool ReadyP1 { get; private set; }
        public bool ReadyP2 { get; private set; }
        public float CountdownStarted { get; private set; } = -1;
        public float CountdownLeft => CountdownStarted < 0 ? -1 : Mathf.Max(0, countdownSeconds - (Time.unscaledTime - CountdownStarted));
        public float LoadingStarted { get; private set; } = -10;
        public bool Loading => Time.unscaledTime - LoadingStarted < loadingSeconds;
        public float LoadingProgress => Mathf.Clamp01((Time.unscaledTime - LoadingStarted) / Mathf.Max(.01f, loadingSeconds));
        // 출석 선물 떡을 이번 출발에 챙길지.
        public bool CarryRiceCake { get; set; }
        int lastCountBeep = -1;
        StageDefinition endlessStage;
        public int StageIndex { get; private set; }
        public bool Swapped { get; private set; }
        public int Falls { get; private set; }
        public string Message { get; private set; }
        public string Toast { get; private set; }
        public float ToastUntil { get; private set; }
        public float CryStartedAt { get; private set; } = -1;
        // Frame on which the Ready screen appeared; a key that opened it must not also start the run.
        public int ReadyFrame { get; private set; } = -1;
        public bool SwappedThisAttempt { get; private set; }
        public int PreviousBest { get; private set; } = -1;
        public bool IsLastStage => IsDaily || StageIndex >= stages.Length - 1;
        BalanceSettings Settings => Character ? Character.settings : null;
        float WindScale => Settings ? Settings.windForce : 1;
        public float WindPeak => CurrentStage.wind * WindScale;
        // Gusts rather than a metronome: a slow swell that changes side, with calm stretches in between.
        public float WindNow
        {
            get
            {
                if (CurrentStage.wind <= 0) return 0;
                float t = Time.time;
                float gustFrequency = Settings ? Settings.windGustFrequency : .9f, swellFrequency = Settings ? Settings.windSwellFrequency : .37f;
                float calm = Settings ? Settings.windCalmFloor : .6f;
                float gust = Mathf.Sin(t * gustFrequency) * (calm + (1 - calm) * Mathf.Sin(t * swellFrequency + 1.3f));
                return gust * WindPeak;
            }
        }
        public float Progress
        {
            get
            {
                if (!Character) return 0;
                float start = CurrentStage.spawn.x, length = Mathf.Max(.1f, CurrentStage.finishX - start);
                return Mathf.Clamp01((Character.transform.position.x - start) / length);
            }
        }
        GameObject environment;
        public int ResultStars => Character ? Character.settings.StarsFor(Character.water.Remaining) : 0;
        void Start()
        {
            if (stages == null || stages.Length == 0 || !characterPrefab) { Debug.LogError("Kongjwi: Missing stage or character reference."); enabled = false; return; }
            stages = StageCatalog.Extend(stages);
            StageIndex = Mathf.Clamp(initialStage, 0, stages.Length - 1);
            Tutor = GetComponent<Tutor>() ? GetComponent<Tutor>() : gameObject.AddComponent<Tutor>();
            Tutor.session = this;
            if (Camera.main && !Camera.main.GetComponent<AmbientLife>()) Camera.main.gameObject.AddComponent<AmbientLife>().session = this;
            // Keep authored scene previews as inactive templates, preserving scene edits on retry.
            if (previewCharacter) previewCharacter.gameObject.SetActive(false);
            if (previewEnvironment) previewEnvironment.SetActive(false);
            if (stageLayouts != null)
                foreach (var layout in stageLayouts) if (layout) layout.SetActive(false);
            LoadStage(StageIndex, true);
            ShowMenu();
        }
        public void ShowMenu()
        {
            Time.timeScale = 1;
            if (Character) Character.SetActive(false);
            if (Ghost) { Destroy(Ghost.gameObject); Ghost = null; }
            State = SessionState.Menu;
        }
        // 놀이 방식을 고른다. 끝없는 길은 바로 준비 화면으로, 나머지는 길 고르기로 간다.
        public void SetMode(PlayMode mode)
        {
            bool wasSpecial = IsEndless || IsDaily;
            Mode = mode; WithMyGhost = false;
            if (IsEndless || IsDaily) { LoadStage(0, true); ShowLoading(); }
            else
            {
                if (wasSpecial) LoadStage(StageIndex, true);
                ShowMenu();
            }
        }
        public bool CanSelectStage(int index) => index >= 0 && index < stages.Length
            && (freeStageSelectForTesting || index <= ProgressStore.Unlocked);
        public void SelectStage(int index)
        {
            if (State == SessionState.Menu && CanSelectStage(index)) { WithMyGhost = false; LoadStage(index, true); ShowLoading(); }
        }
        public void ShowLoading() { LoadingStarted = Time.unscaledTime; }
        // 처음 하는 사람용: 1번 길에서 콩쥐가 하나하나 알려 준다.
        public void StartTutorial()
        {
            if (Mode != PlayMode.Solo) Mode = PlayMode.Story;
            WithMyGhost = false;
            Tutor.RequestTutorial();
            LoadStage(0, true); ShowLoading();
        }
        // 각자 자기 키를 눌러 준비. 둘 다 준비되면(혼자면 바로) 3, 2, 1 하고 출발.
        public void MarkReady(int player)
        {
            if (State != SessionState.Ready || Loading || CountdownStarted >= 0 || ReadyFrame == Time.frameCount) return;
            bool changed = player == 1 ? !ReadyP1 : !ReadyP2;
            if (player == 1) ReadyP1 = true; else ReadyP2 = true;
            if (Mode == PlayMode.Solo) ReadyP1 = ReadyP2 = true;
            if (changed) sound.PlayPitched(GameSound.Click, .9f, player == 1 ? 1.2f : 1.4f);
            if (ReadyP1 && ReadyP2) { CountdownStarted = Time.unscaledTime; lastCountBeep = -1; }
        }
        public void ReadyAll() { MarkReady(1); MarkReady(2); }
        public void LoadStage(int index, bool resetRoles)
        {
            StopAllCoroutines(); Time.timeScale = 1;
            if (Character) { Character.SetActive(false); Destroy(Character.gameObject); }
            if (environment) { environment.SetActive(false); Destroy(environment); }
            StageIndex = Mathf.Clamp(index, 0, stages.Length - 1);
            if (resetRoles) { Swapped = false; Falls = 0; SwappedThisAttempt = false; }
            if (IsEndless)
            {
                if (!endlessStage) endlessStage = StageCatalog.EndlessStage();
                endlessStage.wind = 0;
                environment = new GameObject(endlessStage.displayName);
                environment.AddComponent<EndlessRoad>().Init(this, StageCatalog.GroundMaterial(this));
            }
            else if (IsDaily)
            {
                string today = "daily-" + DailyDelivery.Today;
                if (!dailyStage || dailyStage.stageId != today) dailyStage = StageCatalog.DailyStage(System.DateTime.Now);
                environment = StageCatalog.Build(dailyStage, this);
                StageCatalog.SeedItems(environment, dailyStage, Mode);
            }
            else
            {
                var layout = stageLayouts != null && StageIndex < stageLayouts.Length ? stageLayouts[StageIndex] : null;
                var source = layout ? layout : StageIndex == 0 && previewEnvironment ? previewEnvironment : CurrentStage.environmentPrefab;
                environment = source ? Instantiate(source) : StageCatalog.Build(CurrentStage, this);
                environment.name = CurrentStage.displayName; environment.SetActive(true);
                StageCatalog.SeedItems(environment, CurrentStage, Mode);
            }
            if (!IsEndless && !IsDaily && StageIndex == 0 && previewCharacter) Character = Instantiate(previewCharacter, previewCharacter.transform.position, previewCharacter.transform.rotation);
            else Character = Instantiate(characterPrefab, CurrentStage.spawn, Quaternion.identity);
            Character.name = "Kongjwi (Runtime)";
            Character.Configure(this, input);
            Character.gameObject.SetActive(true);
            SuppliedArt.Apply(Character, environment);
            SkinDresser.Dress(Character);
            StageCatalog.DressGround(environment, CurrentStage.rules);
            Character.water.cargo = IsEndless ? CargoKind.Water : CurrentStage.cargo;
            Character.gameObject.AddComponent<CargoProp>().character = Character;
            VillageGained = 0; DailyRewarded = false; NewMyBest = false;
            Character.AssistBonus = Mode == PlayMode.Solo ? soloAssistBonus : 0;
            Character.SteadyBonus = riceCakeAssist;
            RunTime = Distance = RaceClock = 0; RunCoins = RunItems = 0;
            recording.Clear(); nextSample = 0; pendingGhost = null;
            RecordQualifies = RecordSubmitted = false; LastRank = -1; InputBlocked = false;
            BestBefore = IsRanked ? RecordBook.Best(BoardKey) : -1;
            var ambient = Camera.main ? Camera.main.GetComponent<AmbientLife>() : null;
            if (ambient) ambient.Clear();
            ReadyP1 = ReadyP2 = false; CountdownStarted = -1;
            State = SessionState.Ready; Message = messages.ready; Toast = ""; ToastUntil = 0; CryStartedAt = -1;
            ReadyFrame = Time.frameCount;
            SpawnGhost();
            if (Camera.main) Camera.main.backgroundColor = CurrentStage.sky;
            followCamera.ResetView();
        }
        public void Begin()
        {
            if (State != SessionState.Ready) return;
            State = SessionState.Playing; Character.SetActive(true); sound.Play(GameSound.Click);
            CountdownStarted = -1;
            if (Features.RiceCakeCarry && CarryRiceCake && Inventory.Take(Inventory.RiceCake))
            {
                Character.SteadyUntil = Time.time + carriedRiceCakeSeconds;
                Notify($"챙겨 온 떡 냠! {carriedRiceCakeSeconds:0}초 동안 몸이 단단해요");
            }
            if (Inventory.Count(Inventory.RiceCake) <= 0) CarryRiceCake = false;
            // 새 짐이나 새 땅이면 출발할 때 한 줄로 알려 준다.
            if (!IsEndless && (CurrentStage.cargo != CargoKind.Water || CurrentStage.rules != GroundRule.None) && !Character.Steady)
                Notify(CurrentStage.cargo != CargoKind.Water ? Cargo.Tip(CurrentStage.cargo) : GroundRules.Tips(CurrentStage.rules));
            if (Tutor) Tutor.OnBegin();
        }
        public void Retry()
        {
            if (State == SessionState.Falling || State == SessionState.Menu) return;
            // A new run for a better star count starts clean; a retry after a fall keeps the fall count and roles.
            LoadStage(StageIndex, State == SessionState.Cleared);
        }
        public void Pause() { if (State == SessionState.Playing) { State = SessionState.Paused; Time.timeScale = 0; } }
        public void TogglePause()
        {
            if (State == SessionState.Paused) { State = SessionState.Playing; Time.timeScale = 1; } else Pause();
        }
        public void Fall(string reason)
        {
            if (State != SessionState.Playing) return;
            State = SessionState.Falling; Message = reason; Falls++;
            Stats.Add("falls");
            Character.Ragdoll(); Character.water.StopSpill();
            sound.Play(GameSound.Fall); StartCoroutine(FinishFall());
        }
        IEnumerator FinishFall()
        {
            float duration = Mathf.Max(minimumFallSeconds, Character.settings.fallAnimationSeconds);
            float settle = duration * fallSettleRatio;
            yield return new WaitForSeconds(settle);
            Character.SetActive(false);
            CryStartedAt = Time.unscaledTime;
            yield return new WaitForSeconds(duration - settle);
            CryStartedAt = -1;
            // 혼자 배달은 역할이 하나뿐이라 바꾸지 않는다.
            bool swap = CurrentStage.swapOnFall && Mode != PlayMode.Solo;
            SwappedThisAttempt = swap;
            if (swap) Swapped = !Swapped;
            if (IsEndless)
            {
                // 끝없는 길은 넘어지면 끝: 엽전을 챙기고 기록을 본다.
                Wallet.Add(RunCoins); Stats.Add("coins", RunCoins);
                Stats.Max("endlessBest", Distance); Stats.Add("endlessRuns");
                VillageGained = Features.Village ? Mathf.FloorToInt(Distance / 25) : 0; Village.Add(VillageGained);
                RecordQualifies = RecordBook.Qualifies(BoardKey, Distance, false);
                Achievements.Check(this);
            }
            Stats.Save();
            State = SessionState.Failed;
        }
        public void Complete()
        {
            if (State != SessionState.Playing) return;
            State = SessionState.Cleared; Character.SetActive(false); Character.water.StopSpill();
            PreviousBest = ProgressStore.Best(CurrentStage.stageId);
            if (!IsDaily && (!freeStageSelectForTesting || ProgressStore.ValidationMode))
                ProgressStore.Save(CurrentStage, StageIndex, ResultStars, stages.Length);
            Wallet.Add(RunCoins); Stats.Add("coins", RunCoins);
            Stats.Add("clears"); Stats.Flag("stage." + CurrentStage.stageId);
            if (Mode == PlayMode.Solo) Stats.Add("soloClears");
            if (ResultStars >= 3) Stats.Add("threeStars");
            // 마을 일손: 별 수만큼, 오늘의 배달 첫 성공은 선물까지.
            VillageGained = Features.Village ? ResultStars : 0;
            if (IsDaily && DailyDelivery.Claim()) { DailyRewarded = true; VillageGained += DailyDelivery.RewardVillage; }
            Village.Add(VillageGained);
            if (IsRace)
            {
                RecordPose();
                recording.upper = CostumeCatalog.SelectedUpper?.id; recording.lower = CostumeCatalog.SelectedLower?.id;
                pendingGhost = recording.Count > 1 ? recording.Encode(CurrentStage.spawn) : null;
                if (pendingGhost != null) { lastRuns[BoardKey] = pendingGhost; lastRunTimes[BoardKey] = RunTime; }
                if (RunTime < 20 && Mode == PlayMode.TimeAttack) Stats.Flag("taFast");
                RecordQualifies = RecordBook.Qualifies(BoardKey, RunTime, true);
            }
            else if (!IsDaily && !IsEndless)
            {
                // 둘이서/혼자 배달: 더 빨리 끝냈으면 이 판을 내 기록 유령으로 남긴다.
                RecordPose();
                recording.upper = CostumeCatalog.SelectedUpper?.id; recording.lower = CostumeCatalog.SelectedLower?.id;
                var tape = recording.Count > 1 ? recording.Encode(CurrentStage.spawn) : null;
                float best = MyGhostTime;
                if (tape != null && (best < 0 || RunTime < best))
                {
                    GhostStore.Save(MyGhostKey, tape);
                    PlayerPrefs.SetFloat("Kongjwi.MyBest." + MyGhostKey, RunTime);
                    PlayerPrefs.Save();
                    NewMyBest = true;
                }
            }
            Achievements.Check(this);
            Stats.Save();
            sound.Play(GameSound.Clear);
        }
        public void Next() { WithMyGhost = false; LoadStage((StageIndex + 1) % stages.Length, true); ShowLoading(); }
        public void SubmitRecord(string name)
        {
            if (!NeedsName) return;
            PlayerName.Last = string.IsNullOrWhiteSpace(name) ? "콩쥐네" : name.Trim();
            LastRank = RecordBook.Submit(BoardKey, PlayerName.Last, RecordValue, LowerIsBetter, IsRace ? pendingGhost : null);
            RecordSubmitted = true; InputBlocked = false;
        }
        // 아이템을 먹었다.
        public void Collect(PickupKind kind, Vector3 at)
        {
            if (State != SessionState.Playing || !Character) return;
            RunItems++; Stats.Add("items");
            switch (kind)
            {
                case PickupKind.Coin:
                    RunCoins++;
                    sound.PlayPitched(GameSound.Click, .8f, 1.7f + Random.Range(0, .25f));
                    break;
                case PickupKind.Water:
                    Character.water.Refill(waterRefill);
                    sound.PlayPitched(GameSound.Clear, .5f, 1.4f);
                    Notify($"시원한 물! 물동이가 {waterRefill:0}% 찼어요");
                    break;
                case PickupKind.RiceCake:
                    Character.SteadyUntil = Time.time + riceCakeSeconds;
                    sound.PlayPitched(GameSound.Clear, .5f, 1.15f);
                    Notify($"떡 먹고 힘이 불끈! {riceCakeSeconds:0}초 동안 몸이 단단해요");
                    break;
                case PickupKind.Hourglass:
                    RunTime = Mathf.Max(0, RunTime - hourglassSeconds);
                    sound.PlayPitched(GameSound.Clear, .5f, 1.6f);
                    Notify($"모래시계! 기록에서 {hourglassSeconds:0}초 빼 줄게요");
                    break;
            }
        }
        void Update()
        {
            if (State == SessionState.Ready && CountdownStarted >= 0)
            {
                int beep = Mathf.CeilToInt(CountdownLeft / Mathf.Max(.01f, countdownSeconds) * 3);
                if (beep != lastCountBeep && beep > 0) { lastCountBeep = beep; sound.PlayPitched(GameSound.Click, 1, 1 + (3 - beep) * .15f); }
                if (CountdownLeft <= 0) { sound.PlayPitched(GameSound.Clear, .7f, 1.3f); Begin(); }
            }
            if (State == SessionState.Playing && !Tutor.Frozen)
            {
                RunTime += Time.unscaledDeltaTime;
                RaceClock += Time.unscaledDeltaTime;
                if (!IsEndless)
                    while (RaceClock >= nextSample) { RecordPose(); nextSample += GhostTape.Interval; }
                if (IsEndless && Character) Distance = Mathf.Max(Distance, Character.transform.position.x - CurrentStage.spawn.x);
            }
            Achievements.Tick();
        }
        public void Notify(string text) { Toast = text; ToastUntil = Time.unscaledTime + toastSeconds; }
        void OnDestroy() { Time.timeScale = 1; }
    }
}
