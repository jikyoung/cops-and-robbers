using System;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class CompleteGameUI
{
    private static readonly Color Ink = new Color32(18, 29, 35, 250);
    private static readonly Color Panel = new Color32(22, 37, 43, 242);
    private static readonly Color Dim = new Color32(12, 23, 27, 150);
    private static readonly Color White = new Color32(249, 247, 233, 255);
    private static readonly Color Muted = new Color32(192, 211, 208, 255);
    private static readonly Color Line = new Color32(74, 96, 98, 255);
    private static readonly Color Gold = new Color32(255, 208, 86, 255);
    private static readonly Color Mint = new Color32(127, 228, 190, 255);
    private static readonly Color Coral = new Color32(255, 139, 114, 255);
    private Font _font;
    private GUIStyle _label;
    private float Scale => Mathf.Max(0.25f, Mathf.Min(Screen.width / 960f, Screen.height / 540f));
    private float Width => Screen.width / Scale;
    private float Height => Screen.height / Scale;
    private Vector2 Pointer()
    {
        var point = Mouse.current?.position.ReadValue() ?? Vector2.zero;
        return new Vector2(point.x, Screen.height - point.y) / Scale;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || Application.isBatchMode) return;
        if (_label == null)
        {
            _label = new GUIStyle(GUI.skin.label) { font = _font, wordWrap = false, clipping = TextClipping.Clip };
            _label.padding = new RectOffset();
            _label.margin = new RectOffset();
        }
        var original = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(Scale, Scale, 1));
        GUI.depth = -50;
        _buttons.Clear();
        switch (ScreenPage)
        {
            case Page.Main: DrawMain(); break;
            case Page.Guide: DrawGuide(); break;
            case Page.Playing: DrawHud(); break;
            case Page.Pause: DrawPause(); break;
            case Page.Settings: DrawSettings(); break;
            case Page.Tuning: DrawTuning(); break;
            case Page.Result: DrawResult(); break;
        }
        GUI.matrix = original;
    }

    private static void Fill(float x, float y, float w, float h, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    private void Text(float x, float y, float width, float height, string text, int size, Color color,
        bool bold = false, TextAnchor align = TextAnchor.MiddleLeft)
    {
        _label.fontSize = size;
        _label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        _label.alignment = align;
        _label.normal.textColor = color;
        GUI.Label(new Rect(x, y, width, height), text, _label);
    }

    private void Button(float x, float y, float w, float h, string text, Action click, bool primary = false, bool center = false)
    {
        Rect rect = new Rect(x, y, w, h);
        bool hover = rect.Contains(Pointer()) || _keyboardSelection == _buttons.Count;
        _buttons.Add((rect, click));
        Color fill = primary ? (hover ? White : Gold) : (hover ? new Color32(61, 85, 87, 255) : new Color32(45, 62, 67, 255));
        Fill(x, y, w, h, fill);
        Text(x + (center ? 0 : 16), y - 1, w - (center ? 0 : 24), h, text, 17, primary ? Ink : White, true,
            center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft);
        if (primary && !center) Text(x + w - 45, y - 1, 34, h, "→", 22, Ink, true, TextAnchor.MiddleCenter);
    }

    private Vector2 Card(float w, float h, Color stripe)
    {
        Fill(0, 0, Width, Height, Dim);
        float x = (Width - w) / 2;
        float y = (Height - h) / 2;
        Fill(x + 5, y + 7, w, h, new Color32(6, 12, 14, 135));
        Fill(x, y, w, h, Ink);
        Fill(x, y, w, 4, stripe);
        return new Vector2(x + 30, y + 22);
    }

    private void DrawMain()
    {
        float x = 32;
        float y = (Height - 434) / 2;
        Fill(x + 5, y + 7, 343, 434, new Color32(6, 12, 14, 135));
        Fill(x, y, 343, 434, Ink);
        Fill(x, y, 343, 4, Mint);
        x += 25;
        Text(x, y + 28, 294, 28, PursuitNeighborhood.Current != null ? "도란동  /  새벽시장" : "도란마을  /  놀이터 골목", 15, Mint, true);
        Text(x - 2, y + 57, 304, 82, "경찰과 도둑", 48, White, true);
        Fill(x, y + 149, 34, 3, Gold);
        Text(x, y + 161, 304, 27, "경찰이 골목을 수색한다.", 18, White);
        Text(x, y + 188, 304, 24, "끝까지 숨거나, 황금 트로피를 노려라.", 15, Muted);
        Button(x, y + 242, 293, 48, "혼자 플레이", Accept, true);
        Button(x, y + 300, 293, 42, "환경 설정", OpenSettings);
        Button(x, y + 352, 293, 42, "게임 종료", () => Application.Quit());
    }

    private void DrawGuide()
    {
        var p = Card(728, 444, Gold);
        float x = p.x, y = p.y;
        Text(x, y + 2, 660, 47, "골목에서 살아남기", 33, White, true);
        Fill(x, y + 59, 668, 1, Line);
        var rules = CoreRound.Current;
        string prep = rules != null ? $"{(PursuitNeighborhood.Current != null ? rules.NextPreparation : rules.PreparationSeconds):0.#}초 동안 은신처를 찾으세요." : "준비 시간에 은신처를 찾으세요.";
        string hunt = rules != null ? $"수색 {rules.HuntSeconds:0.#}초를 버티면 승리합니다." : "수색이 끝날 때까지 버티면 승리합니다.";
        string hold = rules != null ? $"E를 {rules.TrophyHoldSeconds:0.#}초 유지해 트로피를 훔치세요." : "E를 유지해 트로피를 훔치세요.";
        Text(x, y + 80, 350, 27, rules != null ? $"생존  /  {rules.SurvivalScore:N0}점" : "생존", 20, Mint, true);
        Text(x, y + 116, 355, 25, prep, 16, White);
        Text(x, y + 143, 355, 25, hunt, 16, White);
        Text(x, y + 197, 355, 27, rules != null ? $"황금 트로피  /  {rules.TrophyScore:N0}점" : "황금 트로피", 20, Gold, true);
        Text(x, y + 232, 362, 24, PursuitNeighborhood.Current != null ? "북동쪽 새벽시장 지구대에서" : "북쪽 물탱크 뒤 파란 경찰 거점에서", 16, White);
        Text(x, y + 259, 362, 24, hold, 16, White);
        Text(x, y + 286, 362, 24, PursuitNeighborhood.Current != null ? "남서쪽 세탁마당으로 돌아오면" : "남쪽 횡단보도의 초록 아지트로 돌아오면", 16, White);
        Text(x, y + 313, 362, 24, "완전 승리입니다.", 16, White);
        Fill(x + 377, y + 83, 1, 239, Line);
        float rx = x + 399;
        Text(rx, y + 80, 245, 27, "조작", 20, Muted, true);
        string[] keys = { "W A S D", "Shift", "Space", "공중 Space", "Shift + C", "E", "V", "Esc" };
        string[] actions = { "이동", "달리기", "점프 · 장애물 뛰어넘기", "다시 눌러 턱 잡기 / 벽 타기", "슬라이드", "통 집기 / 던지기", "시점 전환", "일시정지" };
        for (int i = 0; i < keys.Length; i++)
        {
            Text(rx, y + 113 + 31 * i, 85, 27, keys[i], 15, Mint, true);
            Text(rx + 91, y + 113 + 31 * i, 175, 27, actions[i], 15, White);
        }
        if (CompleteGameMode.StartupError != null)
        {
            Fill(x, y + 341, 668, 66, Panel);
            Text(x + 157, y + 352, 509, 53, CompleteGameMode.StartupError.Replace(". ", ".\n"), 13, Coral, true);
            Button(x, y + 358, 145, 43, "메인 메뉴", Back);
            return;
        }
        Button(x, y + 358, 145, 43, "메인 메뉴", Back);
        if (PursuitNeighborhood.Current != null) DrawDistrictChoices(x + 153, y + 358, 304, false);
        Button(x + 465, y + 358, 203, 43, _pendingStart ? "준비 중…" : "라운드 시작", Accept, true);
    }

    private void DrawDistrictChoices(float x, float y, float width, bool next)
    {
        var round = CoreRound.Current;
        if (round == null) return;
        float half = (width - 8) * .5f;
        string scope = next ? "다음 판 " : "";
        Button(x, y, half, 39, $"{scope}경찰 {round.NextPoliceCount}명", round.CyclePoliceCount, center: true);
        Button(x + half + 8, y, half, 39, $"{scope}준비 {round.NextPreparation:0}초", round.CyclePreparation, center: true);
    }

    private void DrawPause()
    {
        var p = Card(350, 306, Mint);
        Text(p.x, p.y, 290, 54, "일시정지", 34, White, true);
        Button(p.x, p.y + 81, 290, 47, "계속 플레이", Back, true);
        Button(p.x, p.y + 141, 290, 43, "환경 설정", OpenSettings);
        Button(p.x, p.y + 198, 290, 43, "메인 메뉴", MainMenu);
        Text(p.x, p.y + 246, 290, 22, "F3   플레이 수치 조절", 13, Muted, false, TextAnchor.MiddleCenter);
    }

    private void DrawSettings()
    {
        var p = Card(524, 444, Mint);
        float x = p.x, y = p.y;
        Text(x, y, 464, 55, "환경 설정", 34, White, true);
        string[] labels = { "마우스 감도", "전체 음량", "화면 모드", "그래픽 품질", "카메라 시점" };
        string[] values = { _sensitivity + "%", _volume + "%", _fullscreen ? "전체 화면" : "창 모드",
            _detail == 0 ? "낮음" : _detail == 1 ? "기본" : "높음", _thirdPerson ? "3인칭" : "1인칭" };
        for (int row = 0; row < labels.Length; row++)
        {
            int index = row;
            float top = y + 72 + row * 51;
            Fill(x, top - 6, 464, 1, Line);
            Text(x, top, 166, 35, labels[row], 17, White);
            Button(x + 190, top, 41, 35, row < 2 ? "−" : "‹", () => ChangeSetting(index, -1), center: true);
            Text(x + 236, top, 169, 35, values[row], 17, Mint, true, TextAnchor.MiddleCenter);
            Button(x + 423, top, 41, 35, row < 2 ? "+" : "›", () => ChangeSetting(index, 1), center: true);
        }
        Button(x, y + 357, 464, 44, "돌아가기", Back, true);
    }

    private void DrawResult()
    {
        var round = CoreRound.Current;
        if (round == null) return;
        bool mission = round.Outcome == SoloOutcome.TrophyReturned;
        bool loss = round.Outcome == SoloOutcome.Captured;
        var accent = mission ? Gold : loss ? Coral : Mint;
        var p = Card(538, 421, accent);
        float x = p.x, y = p.y;
        Text(x, y + 4, 460, 24, "라운드 결과", 15, accent, true);
        Text(x, y + 33, 470, 61, mission ? "완전 승리" : loss ? "검거 패배" : "일반 승리", 41, White, true);
        Text(x, y + 97, 470, 29, mission ? "황금 트로피를 들고 아지트에 돌아왔습니다."
            : loss ? "경찰에게 붙잡혔습니다." : "경찰의 수색이 끝날 때까지 살아남았습니다.", 16, Muted);
        Fill(x, y + 142, 478, 1, Line);
        Text(x, y + 154, 162, 24, "최종 점수", 15, Muted);
        Text(x, y + 177, 196, 57, round.FinalScore.ToString("N0") + "점", 36, accent, true);
        Text(x + 233, y + 155, 115, 27, "플레이 시간", 15, Muted);
        Text(x + 353, y + 155, 125, 27, Clock(Mathf.CeilToInt(round.PlayedSeconds)), 17, White, true, TextAnchor.MiddleRight);
        Text(x + 233, y + 189, 115, 27, "추격 회피", 15, Muted);
        Text(x + 353, y + 189, 125, 27, round.Escapes + "회", 17, White, true, TextAnchor.MiddleRight);
        Text(x + 233, y + 223, 115, 27, "트로피 미션", 15, Muted);
        Text(x + 349, y + 223, 129, 27, mission ? "성공" : round.RecoveredTrophy ? "탈취 · 미복귀" : "미완료",
            16, White, true, TextAnchor.MiddleRight);
        Text(x, y + 235, 209, 31, "개인 최고   " + _best.ToString("N0") + "점", 16, White);
        Fill(x, y + 293, 478, 1, Line);
        Button(x, y + 319, 248, 48, "다시 플레이", Accept, true);
        Button(x + 262, y + 319, 216, 48, "메인 메뉴", MainMenu);
    }

    private static string Clock(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

    private void DrawHud()
    {
        var round = CoreRound.Current;
        if (round == null || !round.IsSpawned || _runner == null) return;
        bool prep = round.Status.Value.Phase == RoundPhase.Preparation;
        int seconds = Remaining(round);
        bool ending = !prep && seconds <= 15;
        var phaseColor = ending ? Coral : prep ? Mint : White;
        Fill(18, 17, 205, 62, Panel);
        Fill(18, 17, 4, 62, phaseColor);
        Text(33, 24, 91, 24, prep ? "준비" : ending ? "마지막 15초" : "경찰 수색", 15, phaseColor, true);
        Text(33, 49, 107, 20, prep ? "은신처를 찾으세요" : "끝까지 생존하세요", 12, Muted);
        Text(130, 24, 81, 44, Clock(seconds), 26, phaseColor, true, TextAnchor.MiddleRight);

        var danger = Danger(prep, out var dangerColor);
        float dx = Width - 225;
        Fill(dx, 17, 207, 55, Panel);
        Fill(dx + 13, 30, 6, 6, dangerColor);
        Text(dx + 26, 22, 166, 20, "경찰", 12, Muted);
        Text(dx + 26, 41, 173, 24, danger, 16, dangerColor, true);

        bool carrying = round.HasTrophy;
        float oy = Height - 73;
        Fill(18, oy, 314, 55, Panel);
        Fill(18, oy, 4, 55, Gold);
        Text(32, oy + 3, 288, 24, carrying ? "황금 트로피 소지 중" : "선택 미션  /  황금 트로피", 15, Gold, true);
        Vector3 target = carrying ? CompleteGameMap.HomePosition : CompleteGameMap.TrophyPosition;
        Text(32, oy + 28, 290, 21, carrying ? "초록 깃발 아래로 돌아가기" : "경찰 거점에서 E를 길게 누르기", 14, White);
        DrawNavigation(target, carrying);

        string hint = null;
        bool steal = !prep && _thief != null && round.CanStealTrophy(_thief);
        if (steal) hint = round.TrophyHoldProgress > 0 ? "트로피 탈취 중…  E 유지" : $"E  {round.TrophyHoldSeconds:0.#}초간 유지해 트로피 탈취";
        else if (Time.time < _alarmUntil) hint = "트로피 경보!  초록 아지트로 돌아가세요";
        else if (_interaction?.HeldItem != null) hint = "E  소리 나는 통 던지기";
        else if (_tinInReach) hint = "E  소리 나는 통 집기";
        else if (_runner.AvailableParkour.HasValue) hint = "점프 후 Space 한 번 더 · 턱 잡기";
        if (hint != null)
        {
            float hx = (Width - 324) / 2, hy = Height - 124;
            Fill(hx, hy, 324, 35, Panel);
            Text(hx, hy, 324, 35, hint, 16, steal || Time.time < _alarmUntil ? Gold : White, true, TextAnchor.MiddleCenter);
            if (steal) Fill(hx, hy + 32, 324 * round.TrophyHoldProgress, 3, Gold);
        }
        if (_tinInReach && !steal && _interaction?.HeldItem == null && round.RoundTin != null)
            DrawTinMarker(round.RoundTin.transform.position);
        Fill(Width / 2 - 2, Height / 2 - 2, 4, 4, new Color32(20, 28, 33, 150));
        Fill(Width / 2 - 1, Height / 2 - 1, 2, 2, White);
    }

    private int Risk(PoliceNpc officer)
    {
        int state = officer.State.Value switch
        {
            PoliceState.Caught or PoliceState.Grab or PoliceState.Windup => 6,
            PoliceState.Found or PoliceState.Chase => 5,
            PoliceState.Suspect => 4,
            PoliceState.CutOff or PoliceState.Search or PoliceState.Miss => 3,
            PoliceState.Investigate => 2, _ => 0
        };
        return state * 2 + ((_runner.transform.position - officer.transform.position).sqrMagnitude < 19 * 19 ? 1 : 0);
    }

    private string Danger(bool preparation, out Color color)
    {
        color = Mint;
        var round = CoreRound.Current;
        if (PursuitNeighborhood.Current != null && round != null)
        {
            _officer = round.LeadOfficer;
            var second = round.PatrolOfficer;
            if (second != null && (_officer == null || Risk(second) > Risk(_officer))) _officer = second;
        }
        if (preparation || _officer == null) return "출동 전";
        var state = _officer.State.Value;
        switch (state)
        {
            case PoliceState.Windup:
            case PoliceState.Grab: color = Coral; return "검거 시도! 피하세요";
            case PoliceState.Found:
            case PoliceState.Chase: color = Coral; return "발견됨 · 추격 중";
            case PoliceState.Miss: color = Gold; return "경찰이 헛손질했습니다";
            case PoliceState.Caught: color = Coral; return "붙잡힘";
            case PoliceState.Suspect: color = Gold; return "수상한 움직임 감지";
            case PoliceState.Search:
            case PoliceState.CutOff: color = Gold; return "시야 이탈 · 주변 수색";
            case PoliceState.Investigate: color = Gold; return _officer.InspectingAlarmExits ? "경보 구역 출구 수색" : "소리 난 곳 조사 중";
            case PoliceState.Released: return "추격 해제";
        }
        if (Time.time < _escapeUntil) return "추격 해제";
        if ((_runner.transform.position - _officer.transform.position).sqrMagnitude < 19 * 19)
        {
            color = Gold;
            return "가까운 곳에 경찰";
        }
        return "순찰 중";
    }
}
