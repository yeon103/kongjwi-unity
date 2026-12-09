using UnityEngine;

namespace Kongjwi
{
    // 메뉴 화면들: 로비, 놀이 고르기, 길 고르기, 꾸미기(1P 윗몸/2P 아랫몸), 기록실, 출석 선물, 로딩, 각자 준비, 랭킹.
    public sealed partial class GameHud
    {
        int focusStage, focusMode, recordsTab;
        int[] wardrobeFocus = new int[2];
        float[] wardrobeDeniedUntil = new float[2];
        string nameDraft, claimMessage;
        float claimShownUntil;
        bool nameFocused, wasNaming;
        GUIStyle fieldStyle;
        PlayMode chosenMode = PlayMode.Story;

        struct ModeInfo { public PlayMode mode; public bool tutorial; public string name, players, text; public Color color; public string icon; }
        ModeInfo[] Modes => new[]
        {
            new ModeInfo { mode = PlayMode.Story, name = "둘이서 배달", players = "2인", color = Pink, icon = "Character", text = "한 명은 윗몸, 한 명은 다리!\n호흡을 맞춰 물을 날라요." },
            new ModeInfo { mode = PlayMode.Solo, name = "혼자 배달", players = "1인", color = Sky, icon = "Character", text = "두 손으로 윗몸과 다리를 함께.\n자동 보정이 조금 더 도와줘요." },
            new ModeInfo { mode = PlayMode.TimeAttack, name = "시간 도전", players = "1~2인", color = Yellow, icon = "Hourglass", text = "누가 제일 빨리 도착할까?\n이름을 남기는 순위표!" },
            new ModeInfo { mode = PlayMode.Endless, name = "끝없는 길", players = "1~2인", color = Purple, icon = "Flag", text = "넘어질 때까지 멀리멀리.\n갈수록 길이 험해져요." },
            new ModeInfo { mode = PlayMode.Story, tutorial = true, name = "배우기", players = "1~2인", color = Green, icon = "Face", text = "콩쥐가 하나하나 알려 줘요.\n처음이라면 여기부터!" },
        };
        ModeInfo InfoFor(PlayMode mode)
        {
            if (mode == PlayMode.Daily) return new ModeInfo { mode = PlayMode.Daily, name = "오늘의 배달", players = "1~2인", color = Green, icon = "Gift", text = "날마다 바뀌는 한 판!" };
            foreach (var m in Modes) if (!m.tutorial && m.mode == mode) return m; return Modes[0];
        }

        // ================================================================ input on menus
        bool NamingBlocksKeys()
        {
            bool naming = session.NeedsName;
            session.NamingInput = naming;
            if (naming && !wasNaming) { nameDraft = PlayerName.Last; nameFocused = false; }
            if (!naming && wasNaming) Input.imeCompositionMode = IMECompositionMode.Auto;
            wasNaming = naming;
            return naming;
        }

        void Go(Page next) { page = next; Click(); }
        void Play()
        {
            Click();
            if (chosenMode == PlayMode.Endless) { session.SetMode(PlayMode.Endless); return; }
            session.SetMode(chosenMode);
            page = Page.Stages; focusStage = session.StageIndex;
        }
        // 로비의 주 버튼: 둘이서/혼자 배달은 아직 안 끝낸 다음 길로 바로, 나머지는 원래 흐름.
        void LobbyPrimary()
        {
            if (chosenMode != PlayMode.Story && chosenMode != PlayMode.Solo) { Play(); return; }
            Click();
            session.SetMode(chosenMode);
            focusStage = NextStage();
            session.SelectStage(focusStage);
        }
        // 열린 길 가운데 아직 끝내지 않은 첫 길. 다 끝냈으면 마지막 열린 길.
        int NextStage()
        {
            int last = 0;
            for (int i = 0; i < session.stages.Length; i++)
            {
                if (!session.CanSelectStage(i)) break;
                last = i;
                if (ProgressStore.Best(session.stages[i].stageId) < 0) return i;
            }
            return last;
        }
        void PickMode(int index)
        {
            var info = Modes[index];
            focusMode = index;
            if (info.tutorial) { Click(); session.SetMode(PlayMode.Story); chosenMode = PlayMode.Story; session.StartTutorial(); return; }
            chosenMode = info.mode;
            Play();
        }

        void MenuKeys(bool confirm, bool back)
        {
            // Q/E로 위쪽 탭 이동
            int tab = TabOf(page);
            if (Input.GetKeyDown(KeyCode.Q)) { Go(TabPage((tab + 3) % 4)); return; }
            if (Input.GetKeyDown(KeyCode.E)) { Go(TabPage((tab + 1) % 4)); return; }
            bool left = Input.GetKeyDown(KeyCode.LeftArrow), right = Input.GetKeyDown(KeyCode.RightArrow);
            switch (page)
            {
                case Page.Lobby:
                    if (confirm) LobbyPrimary();
                    else if (Input.GetKeyDown(KeyCode.Tab)) Go(Page.Modes);
                    break;
                case Page.Modes:
                    if (left || Input.GetKeyDown(KeyCode.A)) focusMode = (focusMode + Modes.Length - 1) % Modes.Length;
                    if (right || Input.GetKeyDown(KeyCode.D)) focusMode = (focusMode + 1) % Modes.Length;
                    for (int i = 0; i < Modes.Length; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { PickMode(i); return; }
                    if (confirm) PickMode(focusMode); else if (back) Go(Page.Lobby);
                    break;
                case Page.Stages:
                    int count = session.stages.Length;
                    if (left || Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.UpArrow)) focusStage = (focusStage + count - 1) % count;
                    if (right || Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.DownArrow)) focusStage = (focusStage + 1) % count;
                    for (int i = 0; i < count && i < 9; i++)
                        if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) { focusStage = i; confirm = true; }
                    if (count >= 10 && (Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0))) { focusStage = 9; confirm = true; }
                    if (confirm && session.CanSelectStage(focusStage)) { Click(); session.SelectStage(focusStage); }
                    else if (back) Go(Page.Lobby);
                    break;
                case Page.Wardrobe:
                    // 1P(윗몸): A/D 고르기, W 입기·사기 / 2P(아랫몸): ←/→ 고르기, ↑ 입기·사기
                    MoveWardrobe(0, Input.GetKeyDown(KeyCode.A) ? -1 : Input.GetKeyDown(KeyCode.D) ? 1 : 0);
                    MoveWardrobe(1, left ? -1 : right ? 1 : 0);
                    if (Input.GetKeyDown(KeyCode.W)) TryCostume(0, wardrobeFocus[0]);
                    if (Input.GetKeyDown(KeyCode.UpArrow)) TryCostume(1, wardrobeFocus[1]);
                    if (back) Go(Page.Lobby);
                    break;
                case Page.Records:
                    if (left) recordsTab = (recordsTab + 2) % 3;
                    if (right) recordsTab = (recordsTab + 1) % 3;
                    if (back) Go(Page.Lobby);
                    break;
                case Page.Attendance:
                    if (confirm) ClaimAttendance(); else if (back) Go(Page.Lobby);
                    break;
                case Page.Village:
                    if (back || confirm) Go(Page.Lobby);
                    break;
            }
        }
        static int TabOf(Page p) => p == Page.Wardrobe ? 1 : p == Page.Records ? 2 : p == Page.Attendance ? 3 : 0;
        static Page TabPage(int tab) => tab == 1 ? Page.Wardrobe : tab == 2 ? Page.Records : tab == 3 ? Page.Attendance : Page.Lobby;

        void MenuGui()
        {
            switch (page)
            {
                case Page.Modes: ModesScreen(); break;
                case Page.Stages: StagesScreen(); break;
                case Page.Wardrobe: WardrobeScreen(); break;
                case Page.Records: RecordsScreen(); break;
                case Page.Attendance: AttendanceScreen(); break;
                case Page.Village: VillageScreen(); break;
                default: LobbyScreen(); break;
            }
        }

        // ================================================================ top bar
        void TopBar(string title)
        {
            // 처마처럼 생긴 위쪽 띠: 기와 + 막새 줄
            var eave = Art("roof_eave");
            if (eave) UiKit.TileX(new Rect(-10, -8, W + 20, 104), eave, Color.white);
            else
            {
                Round(new Rect(-20, -20, W + 40, 104), Navy, 20);
                Round(new Rect(-20, -20, W + 40, 100), RoofTile, 18);
                for (float x = 4; x < W; x += 38)
                {
                    Circle(new Rect(x - 12, 70, 24, 24), Navy);
                    Circle(new Rect(x - 9, 73, 18, 18), TileEnd);
                }
            }
            Text(new Rect(30, 4, 420, 66), title, 34, TextAnchor.MiddleLeft, true, Paper);
            string[] tabs = { "놀기", "꾸미기", "기록실", "출석" };
            float tw = 148, gap = 10, total = tabs.Length * tw + (tabs.Length - 1) * gap, x0 = W * .5f - total * .5f;
            int active = TabOf(page);
            for (int i = 0; i < tabs.Length; i++)
            {
                var r = new Rect(x0 + i * (tw + gap), 13, tw, 50);
                bool on = i == active;
                if (on) { Round(r, Navy, 25); Round(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), Scroll, 22); }
                else Round(r, new Color(1, 1, 1, .1f), 8);
                Text(r, tabs[i], 21, TextAnchor.MiddleCenter, true, on ? Navy : Paper);
                if (i == 3 && Attendance.CanClaim) Circle(new Rect(r.xMax - 18, r.y - 4, 18, 18), Alarm);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && !on) Go(TabPage(i));
            }
            Chip(new Rect(W - 200, 16, 180, 44), $"{Wallet.Coins}", new Color(1, 1, 1, .16f), null, 22, ProcArt.Texture("Coin"));
        }

        // ================================================================ lobby
        void LobbyScreen()
        {
            Background(new Color(.62f, .5f, 1f), new Color(.36f, .72f, 1f), new Vector2(W * .5f, H * .58f));
            TopBar("로비");
            // 왼쪽: 제목과 별
            OText(At(60, 110, 520, 80), "콩쥐 마 니", 70, TextAnchor.MiddleLeft, Yellow, Navy, 6);
            OText(At(60, 188, 520, 80), "똑디 걸어라", 70, TextAnchor.MiddleLeft, Pink, Navy, 6);
            var progress = At(60, 300, 420, 140);
            Card(progress, Color.white, 26, 4);
            Text(new Rect(progress.x + 24, progress.y + 16, 300, 30), "모은 별", 22, TextAnchor.MiddleLeft, true);
            int earned = 0; foreach (var s in session.stages) earned += Mathf.Max(0, ProgressStore.Best(s.stageId));
            int max = session.stages.Length * 3;
            Star(new Rect(progress.x + 22, progress.y + 56, 44, 44), true);
            Text(new Rect(progress.x + 74, progress.y + 56, 200, 44), $"{earned} / {max}", 28, TextAnchor.MiddleLeft, true);
            var bar = new Rect(progress.x + 24, progress.y + 108, progress.width - 48, 16);
            Round(bar, new Color(Navy.r, Navy.g, Navy.b, .12f), 8);
            Round(new Rect(bar.x, bar.y, Mathf.Max(16, bar.width * earned / Mathf.Max(1, max)), bar.height), Yellow, 8);
            DailyCard(At(60, 456, 420, 136));
            VillageCard(At(60, 606, 420, 120));
            if (Button(At(60, 742, 205, 58), session.sound.muted ? "소리 끔" : "소리 켬", Mute, 20)) ToggleSound();
            if (Button(At(275, 742, 205, 58), "끝내기", Mute, 20)) Application.Quit();

            // 가운데: 둘이서 한 몸. 1P는 윗몸, 2P는 다리 (키를 누르면 칸이 켜져서 미리 손을 맞춰 볼 수 있다)
            CharacterOnPedestal(At(540, 110, 360, 700), CostumeCatalog.SelectedUpper, CostumeCatalog.SelectedLower);
            if (chosenMode == PlayMode.Solo) PlayerCorner(At(530, 818, 380, 72), 0);
            else { PlayerCorner(At(450, 818, 262, 72), 1); PlayerCorner(At(728, 818, 262, 72), 2); }

            // 오른쪽: 놀이와 출발
            var info = InfoFor(chosenMode);
            var modeCard = At(990, 110, 400, 210);
            Card(modeCard, Color.white, 30, 5);
            Band(modeCard, info.color, 56, info.name, 30);
            ModeArt(new Rect(modeCard.x + 20, modeCard.y + 78, 100, 116), info);
            Text(new Rect(modeCard.x + 136, modeCard.y + 74, 250, 124), info.text, 18, TextAnchor.MiddleLeft, true);
            if (Button(At(990, 336, 400, 60), "놀이 바꾸기", Teal, 22)) Go(Page.Modes);
            bool stages = chosenMode == PlayMode.Story || chosenMode == PlayMode.Solo;
            string primary = stages ? "이어서 하기" : chosenMode == PlayMode.Endless ? "출발!" : "길 고르기";
            if (Button(At(990, 420, 400, 130), primary, Pink, 46, "Space")) { LobbyPrimary(); return; }
            if (stages)
            {
                int next = NextStage();
                Text(At(990, 556, 400, 40), $"{next + 1}. {session.stages[next].displayName}", 22, TextAnchor.MiddleCenter, true, Navy);
                if (Button(At(990, 606, 400, 70), "길 지도", Lavender, 24)) Play();
            }
            if (!Tutor.TutorialDone && Button(At(990, 692, 400, 64), "처음이면 배우기", Green, 22)) PickMode(4);
        }
        // 로비 왼쪽: 오늘의 배달 (날마다 바뀌는 짐 + 땅, 하루 첫 성공에 선물)
        void DailyCard(Rect r)
        {
            var plan = DailyDelivery.TodayPlan;
            Card(r, Color.white, 26, 4);
            Round(new Rect(r.x, r.y, 10, r.height), Green, 5);
            Icon(new Rect(r.x + 22, r.y + 20, 72, 72), ProcArt.Texture(Cargo.Icon(plan.cargo)));
            Text(new Rect(r.x + 108, r.y + 10, 200, 34), "오늘의 배달", 22, TextAnchor.MiddleLeft, true);
            Text(new Rect(r.x + 108, r.y + 44, r.width - 120, 30), plan.note, 18, TextAnchor.MiddleLeft, true, Mute);
            int streak = DailyDelivery.Streak;
            string status = DailyDelivery.ClaimedToday ? $"오늘 선물 받음{(streak > 1 ? $" · {streak}일 연속" : "")}" : $"첫 성공 선물: 엽전 {DailyDelivery.RewardCoins} · 일손 {DailyDelivery.RewardVillage}";
            Text(new Rect(r.x + 108, r.y + 74, r.width - 120, 28), status, 16, TextAnchor.MiddleLeft, true, DailyDelivery.ClaimedToday ? Green : Pink);
            if (Button(new Rect(r.xMax - 150, r.y + 10, 136, 50), "배달 가기", DailyDelivery.ClaimedToday ? Lavender : Pink, 20)) { Click(); session.SetMode(PlayMode.Daily); }
            if (!DailyDelivery.ClaimedToday && Repaint) Circle(new Rect(r.xMax - 24, r.y - 6, 20, 20), Alarm);
        }
        // 로비 왼쪽: 우리 마을 진행
        void VillageCard(Rect r)
        {
            Card(r, Color.white, 26, 4);
            Round(new Rect(r.x, r.y, 10, r.height), Yellow, 5);
            var next = Village.Next;
            Text(new Rect(r.x + 24, r.y + 10, 240, 34), $"우리 마을  {Village.Built} / {Village.All.Length}", 22, TextAnchor.MiddleLeft, true);
            Text(new Rect(r.x + 24, r.y + 44, r.width - 190, 28), next == null ? "마을이 다 지어졌어요!" : $"다음: {next.name}", 17, TextAnchor.MiddleLeft, true, Mute);
            var bar = new Rect(r.x + 24, r.y + 84, r.width - 190, 14);
            Round(bar, new Color(Navy.r, Navy.g, Navy.b, .12f), 7);
            float k = next == null ? 1 : Mathf.InverseLerp(Village.PreviousNeed, next.need, Village.Points);
            Round(new Rect(bar.x, bar.y, Mathf.Max(14, bar.width * k), bar.height), Yellow, 7);
            if (Button(new Rect(r.xMax - 150, r.y + 34, 136, 52), "마을 보기", Lavender, 20)) Go(Page.Village);
        }
        // 마을 화면: 배달로 모은 일손만큼 마을에 하나씩 생긴다.
        void VillageScreen()
        {
            Background(new Color(.6f, .82f, .62f), new Color(.45f, .7f, 1f), new Vector2(W * .5f, H * .6f));
            TopBar("우리 마을");
            var scene = At(50, 110, 1340, 560);
            Card(scene, new Color(.86f, .94f, 1f), 30, 5);
            var ground = new Rect(scene.x + 14, scene.y + scene.height * .62f, scene.width - 28, scene.height * .38f - 14);
            Round(ground, new Color(.62f, .78f, .45f), 10);
            var all = Village.All;
            int points = Village.Points;
            for (int i = 0; i < all.Length; i++)
            {
                var b = all[i];
                bool built = points >= b.need;
                int row = i % 2;
                float x = scene.x + 90 + i * (scene.width - 180) / (all.Length - 1);
                float y = scene.y + (row == 0 ? 150 : 260);
                var spot = new Rect(x - 62, y - 62, 124, 124);
                Circle(new Rect(spot.x + 10, spot.yMax - 14, spot.width - 20, 24), new Color(Navy.r, Navy.g, Navy.b, .18f));
                Texture2D tex = b.icon == "Toad" ? SuppliedArt.Texture("ToadIdle") : ProcArt.Texture(b.icon);
                if (built) Icon(spot, tex);
                else { Circle(new Rect(x - 44, y - 44, 88, 88), new Color(1, 1, 1, .55f)); Icon(new Rect(x - 24, y - 24, 48, 48), ProcArt.Texture("Lock")); }
                Text(new Rect(x - 100, spot.yMax + 4, 200, 30), built ? b.name : $"일손 {b.need}", 18, TextAnchor.MiddleCenter, true, built ? Navy : Mute);
            }
            var next = Village.Next;
            var info = At(50, 690, 1340, 70);
            Card(info, Color.white, 22, 4);
            string line = next == null ? $"모은 일손 {points}  ·  온 마을이 다 지어졌어요! 잔치다!"
                : $"모은 일손 {points}  ·  다음은 {next.name} (일손 {next.need}) — {next.text}";
            Text(info, line, 22, TextAnchor.MiddleCenter, true);
            Text(At(50, 762, 1340, 30), "배달을 끝내면 받은 별 수만큼 일손이 모여요. 오늘의 배달 첫 성공은 +5, 끝없는 길은 25m마다 +1.", 17, TextAnchor.MiddleCenter, true, Paper);
            if (Button(At(620, 800, 200, 60), "로비", Mute, 22, "Esc")) Go(Page.Lobby);
        }
        void ModeArt(Rect r, ModeInfo info)
        {
            Round(r, Lavender, 20);
            var inner = new Rect(r.x + 8, r.y + 8, r.width - 16, r.height - 16);
            if (info.icon == "Character") Icon(inner, CostumeBaker.Current(SuppliedArt.Texture("Character")));
            else if (info.icon == "Face") { Circle(new Rect(inner.center.x - 55, inner.center.y - 55, 110, 110), Yellow); Face(new Rect(inner.center.x - 42, inner.center.y - 50, 84, 100)); }
            else Icon(new Rect(inner.x + 10, inner.y + 10, inner.width - 20, inner.height - 20), ProcArt.Texture(info.icon));
        }
        void CharacterOnPedestal(Rect area, Costume upper, Costume lower)
        {
            float pedY = area.yMax - 70;
            Circle(new Rect(area.center.x - 140, pedY + 20, 280, 50), new Color(Navy.r, Navy.g, Navy.b, .2f));
            var art = CostumeBaker.Bake(SuppliedArt.Texture("Character"), upper, lower);
            if (!art) return;
            float h = area.height - 40, w = h * art.width / art.height;
            const float bob = 0;
            var r = new Rect(area.center.x - w * .5f, pedY + 34 - h + bob, w, h);
            GUI.DrawTexture(r, art, ScaleMode.ScaleToFit);
            AccessoryBadge(new Rect(r.xMax - 40, r.y + 30, 70, 70), upper);
        }
        void AccessoryBadge(Rect r, Costume upper)
        {
            if (upper == null) return;
            Texture2D t = upper.accessory switch
            {
                SkinAccessory.Flower => ProcArt.Texture("Flower"),
                SkinAccessory.ToadBuddy => SuppliedArt.Texture("ToadIdle"),
                SkinAccessory.Butterfly => ProcArt.Texture("Butterfly0"),
                SkinAccessory.Sparkles => ProcArt.Texture("Sparkle"),
                _ => null,
            };
            if (t) Icon(r, t);
        }

        // ================================================================ modes
        void ModesScreen()
        {
            Background(new Color(.36f, .5f, 1f), new Color(.6f, .45f, 1f), new Vector2(W * .5f, H * .6f));
            TopBar("놀이 고르기");
            var modes = Modes;
            for (int i = 0; i < modes.Length; i++)
            {
                var m = modes[i];
                bool focused = i == focusMode;
                var r = At(50 + i * 270, 130, 250, 610);
                if (focused) Round(new Rect(r.x - 8, r.y - 8, r.width + 16, r.height + 16), Pink, 12);
                Card(r, Color.white, 30, 5);
                Band(r, m.color, 76, m.name, 30);
                ModeArt(new Rect(r.x + 22, r.y + 96, r.width - 44, 200), m);
                // 누가 무엇을 맡는지: 1P 청록, 2P 다홍
                var who = new Rect(r.x + 22, r.y + 312, r.width - 44, 44);
                if (m.mode == PlayMode.Story && !m.tutorial)
                {
                    Chip(new Rect(who.x, who.y, who.width * .5f - 4, who.height), "1P 윗몸", Teal, null, 18);
                    Chip(new Rect(who.center.x + 4, who.y, who.width * .5f - 4, who.height), "2P 다리", Pink, null, 18);
                }
                else if (m.mode == PlayMode.Solo) Chip(who, "혼자 · 윗몸+다리", Sky, null, 18);
                else Chip(who, "혼자도 · 둘이서도", Lavender, Navy, 18);
                Text(new Rect(r.x + 22, r.y + 372, r.width - 44, 130), m.text, 19, TextAnchor.UpperLeft, true);
                if (GUI.Button(new Rect(r.x, r.y, r.width, r.height - 92), GUIContent.none, GUIStyle.none) && !focused) { focusMode = i; Click(); }
                if (Button(new Rect(r.x + 22, r.yMax - 82, r.width - 44, 64), m.tutorial ? "배우기" : "이걸로 놀기", focused ? Pink : Lavender, 24, focused ? "Space" : null)) { PickMode(i); return; }
            }
            if (Button(At(620, 774, 200, 60), "로비", Mute, 22)) Go(Page.Lobby);
        }

        // ================================================================ stages
        // 길 지도: 길들이 점선으로 이어진 지도. 노드를 한 번 누르면 아래에 자세히, 한 번 더 누르면 출발.
        void StagesScreen()
        {
            var info = InfoFor(session.Mode);
            Background(Color.Lerp(info.color, Color.white, .25f), new Color(.45f, .5f, 1f), new Vector2(W * .5f, H * .55f));
            TopBar("길 지도");
            int count = session.stages.Length;
            focusStage = Mathf.Clamp(focusStage, 0, count - 1);
            bool timed = session.Mode == PlayMode.TimeAttack;
            Chip(At(60, 104, 220, 42), info.name, info.color, null, 21);
            if (!timed)
            {
                int earned = 0; foreach (var s in session.stages) earned += Mathf.Max(0, ProgressStore.Best(s.stageId));
                Chip(At(1180, 104, 200, 42), $"{earned} / {count * 3}", Paper, Navy, 21, Or(Art("star_on"), SuppliedArt.Texture("StarOn")));
            }
            int perRow = count > 15 ? 6 : 5;
            int rows = (count + perRow - 1) / perRow;
            float top = 262, rowGap = rows > 1 ? Mathf.Min(220, 330f / (rows - 1)) : 0, step = 1040f / (perRow - 1);
            Vector2 NodePos(int i)
            {
                int row = i / perRow, k = i % perRow;
                if (row % 2 == 1) k = perRow - 1 - k;
                return new Vector2(ox + 200 + k * step, oy + top + row * rowGap);
            }
            // 길과 길을 잇는 점선
            if (Repaint)
                for (int i = 0; i < count - 1; i++)
                {
                    Vector2 a = NodePos(i), b = NodePos(i + 1);
                    var dot = new Color(Navy.r, Navy.g, Navy.b, session.CanSelectStage(i + 1) ? .45f : .18f);
                    int n = Mathf.Max(2, (int)(Vector2.Distance(a, b) / 24));
                    for (int d = 1; d < n; d++) { var p = Vector2.Lerp(a, b, d / (float)n); Circle(new Rect(p.x - 5, p.y - 5, 10, 10), dot); }
                }
            int next = NextStage();
            for (int i = 0; i < count; i++)
            {
                var stage = session.stages[i];
                bool allowed = session.CanSelectStage(i), focused = i == focusStage;
                Vector2 c = NodePos(i);
                var node = new Rect(c.x - 46, c.y - 46, 92, 92);
                if (focused) Circle(new Rect(node.x - 10, node.y - 10, node.width + 20, node.height + 20), Pink);
                Circle(node, Navy);
                Circle(new Rect(node.x + 4, node.y + 4, node.width - 8, node.height - 8), allowed ? stage.cardColor : Stone);
                if (allowed) Text(node, $"{i + 1}", 36, TextAnchor.MiddleCenter, true, Navy);
                else Icon(new Rect(c.x - 26, c.y - 26, 52, 52), ProcArt.Texture("Lock"));
                // 물동이가 아닌 짐이면 노드 옆에 작게
                if (stage.cargo != CargoKind.Water) Icon(new Rect(c.x - 66, c.y - 62, 44, 44), ProcArt.Texture(Cargo.Icon(stage.cargo)));
                if (timed)
                {
                    float best = RecordBook.Best("ta." + stage.stageId);
                    if (best >= 0) Text(new Rect(c.x - 90, c.y + 54, 180, 30), ModeText.Seconds(best), 18, TextAnchor.MiddleCenter, true, Purple);
                }
                else if (allowed) Stars(c.x - 46, c.y + 54, 28, Mathf.Max(0, ProgressStore.Best(stage.stageId)), 4);
                // 지금 갈 차례인 길에 콩쥐가 서 있다
                if (i == next && allowed) Icon(new Rect(c.x + 30, c.y - 96, 46, 80), CostumeBaker.Current(SuppliedArt.Texture("Character")));
                if (GUI.Button(node, GUIContent.none, GUIStyle.none))
                {
                    if (focused && allowed) { Click(); session.SelectStage(i); return; }
                    focusStage = i; Click();
                }
            }
            // 아래: 고른 길 자세히
            var sel = session.stages[focusStage];
            bool open = session.CanSelectStage(focusStage);
            var panel = At(60, 610, 1320, 230);
            Card(panel, Color.white);
            var pic = new Rect(panel.x + 16, panel.y + 16, 320, panel.height - 32);
            StagePicture(pic, sel, focusStage, open);
            float tx = pic.xMax + 28, tw = panel.xMax - 380 - tx;
            Text(new Rect(tx, panel.y + 18, tw, 52), $"{focusStage + 1}. {sel.displayName}", 34, TextAnchor.MiddleLeft, true, open ? Navy : Mute);
            Text(new Rect(tx, panel.y + 76, tw, 96), open ? sel.description : "앞의 길을 끝내면 열려요", 20, TextAnchor.UpperLeft, true, Mute);
            if (timed)
            {
                float best = RecordBook.Best("ta." + sel.stageId);
                Text(new Rect(tx, panel.yMax - 50, tw, 36), best < 0 ? "기록 없음" : "최고 " + ModeText.Seconds(best), 20, TextAnchor.MiddleLeft, true, Purple);
            }
            else
            {
                float chipX = tx;
                if (sel.cargo != CargoKind.Water) { Chip(new Rect(chipX, panel.yMax - 54, 190, 38), Cargo.Name(sel.cargo), Cargo.Color(sel.cargo), Navy, 18, ProcArt.Texture(Cargo.Icon(sel.cargo))); chipX += 200; }
                if (sel.rules != GroundRule.None) { string g = GroundRules.Names(sel.rules); float gw = 40 + g.Length * 19; Chip(new Rect(chipX, panel.yMax - 54, gw, 38), g, Lavender, Navy, 18); chipX += gw + 10; }
                if (sel.wind > 0) Chip(new Rect(chipX, panel.yMax - 54, 110, 38), "바람", Sky, null, 18);
            }
            if (Button(new Rect(panel.xMax - 352, panel.y + 24, 330, 110), open ? "출발!" : "잠김", Pink, 40, open ? "Space" : null, open)) { Click(); session.SelectStage(focusStage); return; }
            if (Button(new Rect(panel.xMax - 352, panel.y + 150, 330, 60), "로비", Mute, 22)) Go(Page.Lobby);
        }
        void StagePicture(Rect r, StageDefinition stage, int index, bool allowed)
        {
            var thumb = stage.thumbnail ? stage.thumbnail : UiKit.Get("thumb_" + (index + 1));
            var tint = allowed ? Color.white : new Color(.6f, .6f, .65f);
            if (thumb) { Icon(r, thumb, tint); return; }
            var bg = StorybookPresentation.SoftBackground;
            if (bg && Repaint) { var old = GUI.color; GUI.color = tint; GUI.DrawTexture(r, bg, ScaleMode.ScaleAndCrop); GUI.color = old; }
            // 그림이 없는 길은 그 길에 나오는 것들을 붙여서 보여 준다.
            Icon(new Rect(r.x + 8, r.y + r.height - 120, 70, 112), CostumeBaker.Current(SuppliedArt.Texture("Character")), tint);
            Icon(new Rect(r.xMax - 86, r.yMax - 62, 76, 56), SuppliedArt.Texture("ToadIdle"), tint);
            if (stage.wind > 0) Icon(new Rect(r.xMax - 70, r.y + 8, 60, 40), ProcArt.Texture("Cloud"), tint);
        }

        // ================================================================ wardrobe
        void MoveWardrobe(int side, int delta)
        {
            if (delta == 0) return;
            int n = CostumeCatalog.List(side == 0 ? CostumePart.Upper : CostumePart.Lower).Length;
            wardrobeFocus[side] = (wardrobeFocus[side] + delta + n) % n;
        }
        void TryCostume(int side, int index)
        {
            var list = CostumeCatalog.List(side == 0 ? CostumePart.Upper : CostumePart.Lower);
            var c = list[index];
            wardrobeFocus[side] = index;
            if (CostumeCatalog.Owned(c)) { CostumeCatalog.Select(c); Click(); return; }
            if (CostumeCatalog.Buy(c)) { CostumeCatalog.Select(c); session.sound.Play(GameSound.Clear); Achievements.Check(session); return; }
            wardrobeDeniedUntil[side] = Time.unscaledTime + .45f;
            session.sound.PlayPitched(GameSound.Click, .7f, .6f);
        }
        void WardrobeScreen()
        {
            Background(new Color(1f, .62f, .78f), new Color(.6f, .48f, 1f), new Vector2(W * .5f, H * .6f));
            TopBar("꾸미기");
            var upper = CostumeCatalog.Upper[wardrobeFocus[0]];
            var lower = CostumeCatalog.Lower[wardrobeFocus[1]];
            CharacterOnPedestal(At(540, 100, 360, 640), upper, lower);
            // 1P는 왼쪽에서 윗몸을, 2P는 오른쪽에서 다리를 동시에 고른다
            WardrobePanel(At(30, 100, 470, 760), 0, "1P · 윗몸", Teal, new[] { "A", "D" }, "W");
            WardrobePanel(At(940, 100, 470, 760), 1, "2P · 다리", Pink, new[] { "←", "→" }, "↑");
            if (Button(At(570, 772, 300, 84), "다 골랐어요", Pink, 30, "Esc")) Go(Page.Lobby);
        }
        void WardrobePanel(Rect panel, int side, string title, Color color, string[] pick, string wear)
        {
            var part = side == 0 ? CostumePart.Upper : CostumePart.Lower;
            var list = CostumeCatalog.List(part);
            var equipped = CostumeCatalog.Selected(part);
            if (Time.unscaledTime < wardrobeDeniedUntil[side]) panel.x += Mathf.Sin(Time.unscaledTime * 60) * 5;
            Round(new Rect(panel.x - 4, panel.y - 4, panel.width + 8, panel.height + 8), color, 12);
            Card(panel, Paper, 30, 5, false);
            Band(panel, color, 56, title, 30);
            // 키 안내: [A][D] 고르기   [W] 입기
            float kx = panel.x + (panel.width - 300) * .5f, ky = panel.y + 70;
            for (int k = 0; k < pick.Length; k++) KeyCap(new Rect(kx + k * 44, ky, 38, 38), pick[k], KeyHeld(pick[k]), 18);
            Text(new Rect(kx + 92, ky, 80, 38), "고르기", 18, TextAnchor.MiddleLeft, true, Navy);
            KeyCap(new Rect(kx + 186, ky, 38, 38), wear, false, 18);
            Text(new Rect(kx + 232, ky, 80, 38), "입기", 18, TextAnchor.MiddleLeft, true, Navy);
            const int columns = 3; float cw = 136, ch = 150, gx = 12, gy = 12;
            float left = panel.x + (panel.width - (columns * cw + (columns - 1) * gx)) * .5f;
            for (int i = 0; i < list.Length; i++)
            {
                var c = list[i];
                var r = new Rect(left + i % columns * (cw + gx), panel.y + 116 + i / columns * (ch + gy), cw, ch);
                bool focused = i == wardrobeFocus[side], owned = CostumeCatalog.Owned(c), wearing = equipped.id == c.id;
                if (focused) Round(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), Navy, 10);
                Card(r, Color.white, 22, 4, false);
                CostumeIcon(new Rect(r.x + 14, r.y + 10, r.width - 28, 92), c, owned);
                if (wearing) Icon(new Rect(r.xMax - 40, r.y + 4, 36, 36), ProcArt.Texture("Check"));
                if (!owned)
                {
                    bool afford = !c.attendanceOnly && Wallet.Coins >= c.cost;
                    Chip(new Rect(r.x + 12, r.yMax - 42, r.width - 24, 32), c.attendanceOnly ? "출석 선물" : $"{c.cost}", c.attendanceOnly ? Purple : afford ? Yellow : Mute, Navy, 17, c.attendanceOnly ? null : ProcArt.Texture("Coin"));
                }
                else Text(new Rect(r.x + 4, r.yMax - 44, r.width - 8, 36), c.name, 16, TextAnchor.MiddleCenter, true);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (wardrobeFocus[side] == i) TryCostume(side, i); else { wardrobeFocus[side] = i; Click(); } }
            }
            // 고른 옷 설명과 입기/사기 버튼
            var focus = list[wardrobeFocus[side]];
            var info = new Rect(panel.x + 20, panel.yMax - 190, panel.width - 40, 170);
            Round(info, Color.white, 20);
            Text(new Rect(info.x + 18, info.y + 10, info.width - 36, 70), focus.name, 26, TextAnchor.MiddleCenter, true);
            bool own = CostumeCatalog.Owned(focus), on = equipped.id == focus.id;
            string label = on ? "입는 중" : own ? "입기" : focus.attendanceOnly ? "7일 출석 선물" : $"엽전 {focus.cost}개로 사기";
            bool can = !on && (own || (!focus.attendanceOnly && Wallet.Coins >= focus.cost));
            if (Button(new Rect(info.x + 18, info.y + 88, info.width - 36, 66), label, can ? Pink : Mute, 24, side == 0 ? "W" : "↑", can)) TryCostume(side, wardrobeFocus[side]);
        }
        void CostumeIcon(Rect r, Costume c, bool owned)
        {
            var dim = owned ? Color.white : new Color(.78f, .78f, .82f);
            if (c.part == CostumePart.Upper)
            {
                Color jar = c.jar.a > 0 ? c.jar : new Color(.72f, .45f, .28f);
                Icon(new Rect(r.center.x - 40, r.y + 4, 80, 80), ProcArt.Texture("JarIcon"), jar * dim);
                if (c.ribbon.a > 0) Circle(new Rect(r.x + 4, r.yMax - 26, 22, 22), c.ribbon * dim);
                AccessoryBadge(new Rect(r.xMax - 40, r.y - 2, 40, 40), c);
            }
            else
            {
                Color skirt = c.skirt.a > 0 ? c.skirt : new Color(.97f, .6f, .66f);
                Color shoes = c.shoes.a > 0 ? c.shoes : new Color(.6f, .38f, .26f);
                Icon(new Rect(r.center.x - 40, r.y, 80, 80), ProcArt.Texture("SkirtIcon"), skirt * dim);
                Icon(new Rect(r.xMax - 46, r.yMax - 32, 44, 30), ProcArt.Texture("ShoeIcon"), shoes * dim);
                if (!string.IsNullOrEmpty(c.trail)) Icon(new Rect(r.x + 2, r.yMax - 30, 26, 26), ProcArt.Texture(c.trail), c.trailColor * dim);
            }
        }

        // ================================================================ records
        void RecordsScreen()
        {
            Background(new Color(.3f, .78f, .86f), new Color(.42f, .5f, 1f), new Vector2(W * .5f, H * .6f));
            TopBar("기록실");
            string[] tabs = { "시간 도전", "끝없는 길", "업적" };
            for (int t = 0; t < tabs.Length; t++)
                if (Button(At(330 + t * 270, 96, 250, 62), tabs[t], t == recordsTab ? Pink : Purple, 22)) { recordsTab = t; Click(); }
            var area = At(150, 180, 1140, 620);
            Card(area, Color.white, 30, 5);
            var inner = new Rect(area.x + 30, area.y + 26, area.width - 60, area.height - 52);
            if (recordsTab == 0) TimeAttackTable(inner);
            else if (recordsTab == 1)
            {
                Text(new Rect(inner.x, inner.y, inner.width, 40), "끝없는 길 순위", 24, TextAnchor.MiddleCenter, true);
                Leaderboard(new Rect(inner.x + 120, inner.y + 54, inner.width - 240, 480), "endless", false, -1, RecordBook.Size, 24);
            }
            else AchievementTable(inner);
        }
        void TimeAttackTable(Rect area)
        {
            int count = session.stages.Length;
            float row = Mathf.Min(56, area.height / Mathf.Max(1, count));
            for (int i = 0; i < count; i++)
            {
                var stage = session.stages[i];
                var line = new Rect(area.x, area.y + i * row, area.width, row - 6);
                Round(line, i % 2 == 0 ? Lavender : new Color(1, 1, 1, 0), 14);
                Circle(new Rect(line.x + 8, line.y + (line.height - 38) * .5f, 38, 38), stage.cardColor);
                Text(new Rect(line.x + 8, line.y, 38, line.height), $"{i + 1}", 19, TextAnchor.MiddleCenter, true);
                Text(new Rect(line.x + 60, line.y, 330, line.height), stage.displayName, 21, TextAnchor.MiddleLeft, true);
                var list = RecordBook.Load("ta." + stage.stageId);
                if (list.Count == 0) { Text(new Rect(line.x + 400, line.y, 600, line.height), "아직 기록 없음", 18, TextAnchor.MiddleLeft, false, Mute); continue; }
                for (int r = 0; r < Mathf.Min(3, list.Count); r++)
                {
                    var chip = new Rect(line.x + 400 + r * 230, line.y + (line.height - 36) * .5f, 220, 36);
                    Chip(chip, $"{r + 1}위 {ModeText.Seconds(list[r].value)} {list[r].name}", r == 0 ? Yellow : r == 1 ? new Color(.8f, .82f, .9f) : new Color(.93f, .7f, .5f), Navy, 15);
                }
            }
        }
        void AchievementTable(Rect area)
        {
            var all = Achievements.All;
            int rows = Mathf.CeilToInt(all.Length / 2f);
            float h = area.height / rows, w = (area.width - 20) / 2;
            for (int i = 0; i < all.Length; i++)
            {
                var a = all[i];
                var box = new Rect(area.x + i / rows * (w + 20), area.y + i % rows * h, w, h - 8);
                Round(box, a.Unlocked ? new Color(1, .93f, .7f) : Lavender, 16);
                Star(new Rect(box.x + 10, box.y + (box.height - 40) * .5f, 40, 40), a.Unlocked);
                Text(new Rect(box.x + 60, box.y + 2, w - 160, box.height * .5f), a.title, 19, TextAnchor.MiddleLeft, true, a.Unlocked ? Navy : Mute);
                Text(new Rect(box.x + 60, box.y + box.height * .5f - 2, w - 160, box.height * .5f), a.description, 15, TextAnchor.MiddleLeft, false, Mute);
                Chip(new Rect(box.xMax - 96, box.y + (box.height - 30) * .5f, 84, 30), $"+{a.reward}", a.Unlocked ? Yellow : Mute, Navy, 16);
            }
        }

        // ================================================================ attendance
        void ClaimAttendance()
        {
            var reward = Attendance.Claim();
            if (reward == null) { session.sound.PlayPitched(GameSound.Click, .6f, .7f); return; }
            session.sound.Play(GameSound.Clear);
            claimMessage = $"{reward.label} 받았어요!";
            claimShownUntil = Time.unscaledTime + 2.5f;
        }
        void AttendanceScreen()
        {
            Background(new Color(1f, .78f, .4f), new Color(1f, .5f, .66f), new Vector2(W * .5f, H * .55f));
            TopBar("출석 선물");
            Text(At(0, 120, 1440, 60), "매일 들어오면 선물을 줘요", 32, TextAnchor.MiddleCenter, true, Navy);
            int done = Attendance.CheckedThisWeek, next = Attendance.NextDay;
            bool can = Attendance.CanClaim;
            for (int i = 0; i < 7; i++)
            {
                var reward = Attendance.Week[i];
                bool claimed = i < done, today = can && i == next;
                const float lift = 0;
                var r = At(64 + i * 190, 250 + lift, 170, 250);
                if (today) Round(new Rect(r.x - 5, r.y - 5, r.width + 10, r.height + 10), Pink, 12);
                Card(r, claimed ? new Color(.86f, .82f, .76f) : Color.white, 28, 5);
                Text(new Rect(r.x, r.y + 10, r.width, 36), $"{i + 1}일", 20, TextAnchor.MiddleCenter, true, claimed ? Mute : Navy);
                Icon(new Rect(r.center.x - 50, r.y + 52, 100, 100), ProcArt.Texture(reward.icon), claimed ? new Color(1, 1, 1, .5f) : Color.white);
                Text(new Rect(r.x + 8, r.y + 156, r.width - 16, 50), reward.label, 18, TextAnchor.MiddleCenter, true, claimed ? Mute : Navy);
                if (claimed) Icon(new Rect(r.center.x - 34, r.y + 64, 68, 68), ProcArt.Texture("Check"));
            }
            if (Button(At(520, 560, 400, 110), can ? "선물 받기!" : "내일 또 만나요", can ? Pink : Mute, 36, can ? "Space" : null, can)) ClaimAttendance();
            if (Time.unscaledTime < claimShownUntil && !string.IsNullOrEmpty(claimMessage))
                Chip(At(470, 690, 500, 56), claimMessage, Yellow, Navy, 24);
            if (Button(At(620, 780, 200, 60), "로비", Mute, 22)) Go(Page.Lobby);
        }

        // ================================================================ loading
        static readonly string[] Tips =
        {
            "발을 디딘 다음, 몸을 앞발 쪽으로 실어 주면 덜 넘어져요.",
            "발 키를 꾹 누를수록 다리가 더 크게 벌어져요.",
            "구멍 앞에서는 한 박자 쉬고 크게 한 걸음!",
            "물방울을 먹으면 물동이가 다시 차요.",
            "떡을 먹으면 잠깐 몸이 단단해져요.",
            "움직이는 두꺼비는 뛰는 박자를 보고 지나가요.",
            "넘어질 것 같으면 콩쥐가 멈추고 알려 줘요. (쉬기 화면에서 끌 수 있어요)",
            "윗몸은 1P, 아랫몸은 2P가 꾸밀 수 있어요.",
        };
        void LoadingScreen()
        {
            var stage = session.CurrentStage;
            Background(new Color(1f, .6f, .82f), new Color(.6f, .5f, 1f), new Vector2(W * .7f, H * .5f));
            // 이름 띠
            Round(new Rect(-30, 34, ox + 700, 92), Navy, 30);
            Round(new Rect(-30, 30, ox + 692, 86), Pink, 28);
            OText(new Rect(ox + 50, 30, 640, 86), (session.IsEndless || session.IsDaily ? "" : $"{session.StageIndex + 1}. ") + stage.displayName, 40, TextAnchor.MiddleLeft, Color.white, Navy, 4);
            // 큰 그림
            var pic = At(50, 150, 820, 520);
            Card(pic, Color.white, 34, 6);
            var inner = new Rect(pic.x + 16, pic.y + 16, pic.width - 32, pic.height - 32);
            var bg = StorybookPresentation.SoftBackground;
            var thumb = session.IsEndless || session.IsDaily ? null : stage.thumbnail ? stage.thumbnail : UiKit.Get("thumb_" + (session.StageIndex + 1));
            if (Repaint)
            {
                if (thumb) GUI.DrawTexture(inner, thumb, ScaleMode.ScaleAndCrop);
                else if (bg) GUI.DrawTexture(inner, bg, ScaleMode.ScaleAndCrop);
            }
            // 오른쪽: 설명과 별 기준
            float x = ox + 900;
            Card(new Rect(x - 26, oy + 132, 530, 540), Color.white, 20, 4);
            Text(new Rect(x, oy + 160, 480, 190), stage.description, 22, TextAnchor.UpperLeft, true, Navy);
            if (!session.IsEndless && (stage.cargo != CargoKind.Water || stage.rules != GroundRule.None))
            {
                Chip(new Rect(x, oy + 352, 220, 40), Cargo.Name(stage.cargo), Cargo.Color(stage.cargo), Navy, 19, ProcArt.Texture(Cargo.Icon(stage.cargo)));
                if (stage.rules != GroundRule.None) Chip(new Rect(x + 230, oy + 352, 250, 40), GroundRules.Names(stage.rules), Lavender, Navy, 17);
            }
            Text(new Rect(x, oy + 400, 500, 50), session.IsEndless ? "기록" : session.IsRace ? "순위" : "별 받는 법", 30, TextAnchor.MiddleLeft, true, Navy);
            string[] notes = { "물 2/3 이상", "물 1/3 이상", "도착하면!" };
            if (session.IsRanked)
            {
                float best = RecordBook.Best(session.BoardKey);
                var r = new Rect(x, oy + 460, 470, 120);
                Card(r, Color.white, 24, 4);
                Text(new Rect(r.x + 24, r.y + 14, r.width - 48, 40), best < 0 ? "아직 기록이 없어요. 첫 기록을 세워요!" : $"최고 기록  {Value(best, session.LowerIsBetter)}", 24, TextAnchor.MiddleLeft, true);
                var list = RecordBook.Load(session.BoardKey);
                Text(new Rect(r.x + 24, r.y + 60, r.width - 48, 40), list.Count > 0 ? $"1위 {list[0].name}" : "순위표 8칸이 비어 있어요", 19, TextAnchor.MiddleLeft, false, Mute);
            }
            else for (int i = 0; i < 3; i++)
            {
                float ry = oy + 460 + i * 56;
                Stars(x, ry, 40, 3 - i, 4);
                Text(new Rect(x + 150, ry, 320, 40), notes[i], 21, TextAnchor.MiddleLeft, true, Navy);
            }
            // 아래: 불러오는 중
            float p = session.LoadingProgress;
            string dots = new string('.', 1 + (int)(Time.unscaledTime * 3) % 3);
            OText(At(54, 700, 500, 46), "길을 준비하는 중" + dots, 28, TextAnchor.MiddleLeft, Color.white, Navy, 3);
            var bar = At(54, 752, 816, 24);
            Round(bar, Navy, 12);
            Round(new Rect(bar.x + 4, bar.y + 4, Mathf.Max(16, (bar.width - 8) * Mathf.SmoothStep(0, 1, p)), bar.height - 8), Yellow, 8);
            int tip = Mathf.Abs((int)(session.LoadingStarted * 7)) % Tips.Length;
            Text(At(54, 790, 816, 48), Tips[tip], 20, TextAnchor.MiddleLeft, true, Navy);
            if (p > .85f) Veil((p - .85f) / .15f * .25f);
        }

        // ================================================================ ready (each player)
        void ReadyScreen()
        {
            if (Repaint) Round(new Rect(-20, H - 380, W + 40, 420), new Color(Navy.r, Navy.g, Navy.b, .35f), 30);
            bool solo = session.Mode == PlayMode.Solo;
            float cx = W * .5f, y = H - 330;
            var info = InfoFor(session.Mode);
            Chip(new Rect(cx - 160, y - 64, 320, 46), info.name, info.color, null, 22);
            if (solo) PlayerReady(new Rect(cx - 210, y, 420, 230), 0);
            else { PlayerReady(new Rect(cx - 440, y, 420, 230), 1); PlayerReady(new Rect(cx + 20, y, 420, 230), 2); }
            int cakes = Inventory.Count(Inventory.RiceCake);
            if (cakes > 0 && session.CountdownStarted < 0)
            {
                if (Button(new Rect(cx - 190, H - 86, 380, 64), session.CarryRiceCake ? $"떡 챙김! (가방 {cakes}개)" : $"떡 챙기기 (가방 {cakes}개)", session.CarryRiceCake ? Pink : Mute, 21, "Tab", true, ProcArt.Texture("RiceCake")))
                { session.CarryRiceCake = !session.CarryRiceCake; Click(); }
            }
            if (session.IsRace) RivalPicker(new Rect(cx - 330, 128, 660, 84));
            if (Button(new Rect(24, H - 86, 200, 62), "뒤로", Mute, 21)) OpenStagePicker();
            // 3, 2, 1
            float left = session.CountdownLeft;
            if (left > 0)
            {
                float per = session.countdownSeconds / 3f;
                int n = Mathf.Clamp(Mathf.CeilToInt(left / per), 1, 3);
                float k = 1 - Mathf.Repeat(left, per) / per;
                int size = (int)Mathf.Lerp(220, 150, Mathf.Clamp01(k * 3));
                OText(new Rect(0, H * .16f, W, 260), n.ToString(), size, TextAnchor.MiddleCenter, Yellow, Navy, 9);
            }
        }
        // 시간 도전: 누구 유령이랑 달릴지 Q/E로 고른다.
        void RivalPicker(Rect r)
        {
            var list = session.Rivals();
            bool locked = session.CountdownStarted >= 0;
            Card(r, Color.white, 22, 4);
            if (list.Count == 0)
            {
                Text(r, "아직 대결할 기록이 없어요. 이번 판이 첫 상대가 돼요!", 21, TextAnchor.MiddleCenter, true, Mute);
                return;
            }
            var rival = session.CurrentRival;
            string title = session.Ghost ? RivalName(rival) + (rival.value > 0 ? "  ·  " + ModeText.Seconds(rival.value) : "") : "혼자 달리기";
            Text(new Rect(r.x + 90, r.y + 4, r.width - 180, 30), "대결 상대", 17, TextAnchor.MiddleCenter, true, Mute);
            Text(new Rect(r.x + 90, r.y + 30, r.width - 180, 46), title, 27, TextAnchor.MiddleCenter, true, session.Ghost ? Navy : Mute);
            if (locked) return;
            if (Button(new Rect(r.x + 10, r.y + 12, 72, 60), "←", Lavender, 24)) { session.CycleRival(-1); Click(); }
            if (Button(new Rect(r.xMax - 82, r.y + 12, 72, 60), "→", Lavender, 24)) { session.CycleRival(1); Click(); }
            KeyCap(new Rect(r.x + 88, r.y + 8, 30, 30), "Q", KeyHeld("Q"), 15);
            KeyCap(new Rect(r.xMax - 118, r.y + 8, 30, 30), "E", KeyHeld("E"), 15);
        }
        void PlayerReady(Rect r, int player)
        {
            bool ready = player == 2 ? session.ReadyP2 : session.ReadyP1;
            bool upper = player == 0 || UpperIs(player);
            Color color = player == 2 ? Pink : player == 1 ? Teal : Sky;
            Card(r, Color.white, 30, 5);
            Band(r, color, 66, player == 0 ? "혼자 · 윗몸 + 다리" : $"{player}P · {(upper ? "윗몸" : "다리")}", 28);
            string[] keys = player == 1 ? new[] { "A", "D" } : player == 2 ? new[] { "←", "→" } : new[] { "A", "D", "←", "→" };
            float cap = 64, gap = 12, total = keys.Length * cap + (keys.Length - 1) * gap;
            for (int i = 0; i < keys.Length; i++) KeyCap(new Rect(r.center.x - total * .5f + i * (cap + gap), r.y + 90, cap, cap), keys[i], false, 28);
            if (ready)
            {
                var stamp = new Rect(r.center.x - 130, r.yMax - 64, 260, 50);
                Chip(stamp, "준비 완료!", Green, null, 24, ProcArt.Texture("Check"));
            }
            else Text(new Rect(r.x, r.yMax - 66, r.width, 50), player == 0 ? "아무 키나 눌러서 준비!" : "둘 중 아무 키나 눌러서 준비!", 21, TextAnchor.MiddleCenter, true, Navy);
            if (!ready && GUI.Button(r, GUIContent.none, GUIStyle.none)) { if (player == 0) session.ReadyAll(); else session.MarkReady(player); }
        }

        // ================================================================ ranking
        void Leaderboard(Rect r, string key, bool lowerIsBetter, int highlight, int rows, int size)
        {
            var list = RecordBook.Load(key);
            if (list.Count == 0) { Text(r, "아직 기록이 없어요. 첫 기록을 남겨 봐요!", size, TextAnchor.MiddleCenter, true, Mute); return; }
            float lineH = r.height / rows;
            for (int i = 0; i < Mathf.Min(rows, list.Count); i++)
            {
                var line = new Rect(r.x, r.y + i * lineH, r.width, lineH - 4);
                Round(line, i == highlight ? Yellow : i % 2 == 0 ? Lavender : new Color(1, 1, 1, 0), 12);
                Text(new Rect(line.x + 12, line.y, 70, line.height), $"{i + 1}위", size, TextAnchor.MiddleLeft, true, i == 0 ? Pink : Navy);
                Text(new Rect(line.x + 86, line.y, line.width * .45f, line.height), list[i].name, size, TextAnchor.MiddleLeft, true);
                Text(new Rect(line.x + line.width * .5f, line.y, line.width * .32f, line.height), Value(list[i].value, lowerIsBetter), size, TextAnchor.MiddleRight, true);
                Text(new Rect(line.xMax - 90, line.y, 80, line.height), list[i].date, Mathf.Max(12, size - 6), TextAnchor.MiddleRight, false, Mute);
            }
        }
        void RankSection(Rect r, int rows, int size)
        {
            if (!session.NeedsName)
            {
                if (session.RecordSubmitted && session.LastRank >= 0)
                    Chip(new Rect(r.center.x - 150, r.y - 40, 300, 34), $"{session.LastRank + 1}위에 이름을 올렸어요!", Pink, null, 18);
                Leaderboard(r, session.BoardKey, session.LowerIsBetter, session.LastRank, rows, size);
                return;
            }
            Input.imeCompositionMode = IMECompositionMode.On;
            Text(new Rect(r.x, r.y, r.width, 34), "순위에 들었어요! 이름을 남겨 주세요", 22, TextAnchor.MiddleCenter, true, Pink);
            Rect field = new Rect(r.x + 30, r.y + 42, r.width - 220, 56), ok = new Rect(field.xMax + 12, r.y + 42, 150, 62);
            var e = Event.current;
            if (e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) { SubmitName(); e.Use(); return; }
            Round(field, Navy, 16);
            Round(new Rect(field.x + 4, field.y + 4, field.width - 8, field.height - 8), Color.white, 13);
            if (fieldStyle == null)
            {
                fieldStyle = new GUIStyle(GUI.skin.textField) { font = headingFont ? headingFont : font, fontSize = 28, alignment = TextAnchor.MiddleCenter, padding = new RectOffset(8, 8, 4, 4) };
                foreach (var state in new[] { fieldStyle.normal, fieldStyle.hover, fieldStyle.focused, fieldStyle.active }) { state.background = null; state.textColor = Navy; }
            }
            GUI.skin.settings.cursorColor = Navy;
            GUI.SetNextControlName("rankName");
            nameDraft = GUI.TextField(field, nameDraft ?? "", 10, fieldStyle);
            if (!nameFocused && Repaint) { GUI.FocusControl("rankName"); nameFocused = true; }
            if (Button(ok, "등록", Pink, 24)) { SubmitName(); return; }
            Text(new Rect(r.x, r.y + 104, r.width, 26), "Enter = 등록  ·  최대 10글자", 16, TextAnchor.MiddleCenter, false, Mute);
        }
        void SubmitName()
        {
            session.SubmitRecord(nameDraft);
            nameFocused = false; GUIUtility.keyboardControl = 0;
            Input.imeCompositionMode = IMECompositionMode.Auto;
            session.sound.Play(GameSound.Clear);
        }

        // 끝없는 길이 끝났을 때.
        void EndlessResult()
        {
            Veil(.4f);
            var card = At(380, 180, 680, 640);
            HanokFrame(card, $"{ModeText.Meters(session.Distance)} 걸었어요!", Purple, 40);
            float best = session.BestBefore;
            bool record = best >= 0 && session.Distance > best;
            string line = best < 0 ? "첫 기록이에요!" : record ? $"신기록! 전에는 {ModeText.Meters(best)}" : $"최고 기록 {ModeText.Meters(best)}  ·  {ModeText.Meters(Mathf.Max(0, best - session.Distance))} 모자랐어요";
            Chip(new Rect(card.x + 110, card.y + 94, card.width - 220, 46), line, record || best < 0 ? Pink : Lavender, Navy, 20);
            Chip(new Rect(card.center.x - 140, card.y + 150, 280, 42), $"주운 엽전 {session.RunCoins}개", Yellow, Navy, 19, ProcArt.Texture("Coin"));
            RankSection(new Rect(card.x + 110, card.y + 240, card.width - 220, 250), 6, 19);
            if (session.NeedsName) return;
            if (Button(new Rect(card.x + 110, card.yMax - 112, 260, 80), "다시 하기", Pink, 27, "Space")) { session.Retry(); return; }
            if (Button(new Rect(card.xMax - 330, card.yMax - 112, 220, 80), "로비", Teal, 23, "Esc")) OpenStagePicker();
        }
    }
}
