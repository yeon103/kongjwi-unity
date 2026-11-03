using UnityEngine;

namespace Kongjwi
{
    public sealed class GameHud : MonoBehaviour
    {
        public GameSession session;
        public Font font;
        public Vector2 referenceResolution = new Vector2(1440, 900);
        public Color paper = new Color(.98f, .97f, .92f);
        public Color ink = new Color(.16f, .24f, .2f);
        public Color green = new Color(.22f, .37f, .28f);
        public float headerHeight = 105;
        GUIStyle title, heading, text, small, button, center;
        Texture2D pixel;
        void Styles()
        {
            if (title != null) return;
            pixel = Texture2D.whiteTexture;
            title = Style(32, FontStyle.Bold); heading = Style(23, FontStyle.Bold);
            text = Style(18); small = Style(14); center = Style(21, FontStyle.Bold); center.alignment = TextAnchor.MiddleCenter;
            button = new GUIStyle(GUI.skin.button) { font = font, fontSize = 18, padding = new RectOffset(12, 12, 8, 8) };
        }
        GUIStyle Style(int size, FontStyle weight = FontStyle.Normal) => new GUIStyle(GUI.skin.label) { font = font, fontSize = size, fontStyle = weight, wordWrap = true, normal = { textColor = ink } };
        void Rect(Rect rect, Color color) { var old = GUI.color; GUI.color = color; GUI.DrawTexture(rect, pixel); GUI.color = old; }
        void Label(Rect rect, string value, GUIStyle style = null) { GUI.Label(rect, value, style ?? text); }
        bool Button(Rect rect, string label) => GUI.Button(rect, label, button);
        string Role(int player) => (player == 1) != session.Swapped ? "상체 · 중심 잡기" : "하체 · 간격으로 보폭 조절";
        string FootState(BalanceCharacter actor, FootMotor foot, int side)
        {
            if (foot.Swinging) return "내딛는 중";
            if (actor.PendingFoot == side) return "예약됨";
            return foot.Grounded ? "딛고 있음" : "공중";
        }
        void OnGUI()
        {
            if (!session || session.stages == null || session.stages.Length == 0) return;
            Styles(); var matrix = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / referenceResolution.x, Screen.height / referenceResolution.y, 1));
            Rect(new Rect(0, 0, 1440, headerHeight), paper);
            Label(new Rect(30, 15, 700, 43), "콩쥐 마 니 똑디 걸어라", title);
            Label(new Rect(32, 62, 600, 30), $"STAGE {session.StageIndex + 1:00}  {session.CurrentStage.displayName}    ·    {session.Falls}번 꽈당", small);
            float water = session.Character ? session.Character.water.Remaining : 100;
            var jar = SuppliedArt.Texture(water <= 0 ? "JarEmpty" : water < 100f/3 ? "JarLow" : water < 200f/3 ? "JarMedium" : "JarFull");
            if(jar) GUI.DrawTexture(new Rect(770, 4, 100, 95), jar, ScaleMode.ScaleToFit);
            Label(new Rect(870, 18, 310, 28), $"남은 물 {water:0}%    {new string('★', BalanceSettings.Stars(water))}{new string('☆', 3 - BalanceSettings.Stars(water))}", heading);
            Rect(new Rect(870, 60, 310, 12), new Color(.83f, .86f, .79f));
            Rect(new Rect(870, 60, water * 3.1f, 12), new Color(.38f, .7f, .78f));
            Rect(new Rect(973, 58, 2, 16), paper); Rect(new Rect(1076, 58, 2, 16), paper);
            if (Button(new Rect(1210, 24, 95, 48), "다시 R")) session.Retry();
            if (Button(new Rect(1315, 24, 95, 48), "일시정지")) session.TogglePause();
            Rect(new Rect(0, 817, 1440, 83), paper);
            Label(new Rect(30, 835, 500, 50), $"1P  A / D     {Role(1)}", heading);
            Label(new Rect(920, 835, 500, 50), $"2P  ← / →     {Role(2)}", heading);
            if (session.Character) Label(new Rect(570, 830, 300, 62), $"{session.Character.leftFoot.CompletedSteps + session.Character.rightFoot.CompletedSteps}걸음 · 보폭 {session.Character.LastStride * 100:0}cm\nEsc 메뉴", text);
            if (session.State == SessionState.Playing && session.Character)
            {
                var actor = session.Character;
                Rect(new Rect(500, 118, 440, 106), paper);
                Color left = new Color(.13f, .53f, .64f), right = new Color(.87f, .48f, .23f);
                Rect(new Rect(516, 130, 5, 29), left); Rect(new Rect(730, 130, 5, 29), right);
                Label(new Rect(528, 125, 198, 25), $"왼발 · {FootState(actor, actor.leftFoot, 0)}", small);
                Label(new Rect(742, 125, 190, 25), $"오른발 · {FootState(actor, actor.rightFoot, 1)}", small);
                Rect(new Rect(528, 153, 177, 4), new Color(.8f, .83f, .79f));
                Rect(new Rect(742, 153, 177, 4), new Color(.8f, .83f, .79f));
                if (actor.leftFoot.Swinging) Rect(new Rect(528, 153, 177 * actor.leftFoot.SwingProgress, 4), left);
                if (actor.rightFoot.Swinging) Rect(new Rect(742, 153, 177 * actor.rightFoot.SwingProgress, 4), right);
                Label(new Rect(550, 165, 340, 24), "접지 구간 ━    무게중심 ▏", small);
                float from = actor.SupportLeft - .45f, to = actor.SupportRight + .45f;
                float l = Mathf.InverseLerp(from, to, actor.SupportLeft), r = Mathf.InverseLerp(from, to, actor.SupportRight);
                Rect(new Rect(550, 202, 340, 4), new Color(.76f, .8f, .72f));
                if (actor.SupportCount > 0) Rect(new Rect(550 + l * 340, 198, Mathf.Max(8, (r - l) * 340), 12), green);
                float com = Mathf.InverseLerp(from, to, actor.CenterOfMass.x);
                bool outside = actor.SupportCount == 0 || actor.CenterOfMass.x < actor.SupportLeft - .1f || actor.CenterOfMass.x > actor.SupportRight + .1f;
                Rect(new Rect(546 + com * 340, 192, 8, 24), outside ? new Color(.83f, .4f, .27f) : new Color(.25f, .58f, .7f));
                if (actor.WaitingForWeightTransfer) Label(new Rect(420, 232, 600, 48), "입력 받았어요! 딛고 있는 발 쪽으로 중심을 옮겨요", center);
                else if (actor.PendingFoot >= 0) Label(new Rect(420, 232, 600, 48), "다음 발 예약 · 지금 발이 착지하면 이어져요", center);
            }
            if (Time.unscaledTime < session.ToastUntil) Label(new Rect(280, 287, 880, 60), session.Toast, center);
            if (session.State != SessionState.Playing && session.State != SessionState.Falling) Overlay();
            GUI.matrix = matrix;
        }
        void Overlay()
        {
            Rect(new Rect(0, headerHeight, 1440, 817 - headerHeight), new Color(.96f, .96f, .89f, .94f));
            string headline = session.State switch { SessionState.Ready => "둘이 한 몸, 마음은 따로.", SessionState.Failed => session.Message, SessionState.Cleared => "물 배달 성공!", _ => "잠깐 쉬어가자" };
            Label(new Rect(270, 155, 900, 65), headline, center);
            string detail = session.State == SessionState.Cleared
                ? $"{new string('★', session.ResultStars)}{new string('☆', 3 - session.ResultStars)}   남은 물 {session.Character.water.Remaining:0}%\n빈 물동이도 도착하면 성공!"
                : $"1P A/D : {Role(1)}     |     2P ←/→ : {Role(2)}\n\nA/D는 짧게! 키를 놓아도 기울던 관성이 남아요.\n앞발로 체중 이동 → 반대 발 내딛기 → 반대 키로 제동\n양발 입력 사이가 길수록 크게 딛어요. 정답 박자는 없어요.\n넘어지면 재시작 · 물이 없어도 완주 가능\n\n{session.CurrentStage.description}";
            if (session.State == SessionState.Failed && session.CurrentStage.swapOnFall) detail = "역할 교대! 이번에는 반대로.\n\n" + detail;
            Label(new Rect(300, 230, 840, 255), detail, center);
            string action = session.State switch { SessionState.Ready => "물 배달 출발  SPACE", SessionState.Failed => "다시 일어나기", SessionState.Cleared => session.StageIndex == 4 ? "처음부터 다시" : "다음 스테이지", _ => "계속하기" };
            if (Button(new Rect(530, 505, 380, 62), action))
            {
                switch (session.State) { case SessionState.Ready: session.Begin(); break; case SessionState.Failed: session.Retry(); break; case SessionState.Cleared: session.Next(); break; default: session.TogglePause(); break; }
            }
            for (int i = 0; i < session.stages.Length; i++)
            {
                GUI.enabled = i <= ProgressStore.Unlocked;
                int stars = ProgressStore.Best(session.stages[i].stageId);
                string marks = stars < 0 ? "☆ ☆ ☆" : new string('★', stars) + new string('☆', 3 - stars);
                if (Button(new Rect(85 + i * 257, 635, 245, 90), $"0{i + 1}. {session.stages[i].displayName}\n{marks}")) session.LoadStage(i, true);
            }
            GUI.enabled = true;
            if (Button(new Rect(1160, 758, 230, 38), session.sound.muted ? "소리 OFF" : "소리 ON")) session.sound.muted = !session.sound.muted;
        }
    }
}
