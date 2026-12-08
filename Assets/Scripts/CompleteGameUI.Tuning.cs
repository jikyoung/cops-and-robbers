using CopsAndRobbers.Phase0;
using Unity.Netcode;
using UnityEngine;

internal enum FeelSetting { Acceleration, Brake, AirSteering, MantleTime, PoseBlend, Patrol, Chase, Sight, Exposure, Search }

internal static class SoloTuning
{
    internal static readonly (string name, int min, int max)[] Controls =
    {
        ("지상 가속", 60, 150), ("지상 감속", 60, 150), ("공중 방향 전환", 60, 150),
        ("턱 넘는 시간", 70, 135), ("자세 전환 시간", 50, 160),
        ("순찰 속도", 65, 145), ("추격 속도", 70, 135), ("시야 거리", 75, 140),
        ("발견까지 노출 시간", 55, 150), ("시야 상실 후 수색 시간", 65, 160)
    };
    private static readonly int[] _values = new int[Controls.Length];
    private static string _prefix;
    internal static bool UseB { get; private set; }
    internal static bool InspectExits { get; private set; }
    internal static bool ExitExperiment => (PursuitNeighborhood.Current != null || UseB) && InspectExits;
    private static int Preset(int row) => PursuitNeighborhood.Current == null ? 100 : (FeelSetting)row switch
    {
        FeelSetting.Acceleration => 115, FeelSetting.Brake => 110, FeelSetting.AirSteering => 120,
        FeelSetting.MantleTime => 85, FeelSetting.PoseBlend => 115, _ => 100
    };
    internal static int Edited(int row) => _values[row];

    internal static void Load(string prefix)
    {
        _prefix = prefix + (PursuitNeighborhood.Current != null ? "district3." : "feel.");
        for (int i = 0; i < _values.Length; i++)
            _values[i] = Mathf.Clamp(PlayerPrefs.GetInt(_prefix + (FeelSetting)i, Preset(i)), Controls[i].min, Controls[i].max);
        UseB = PlayerPrefs.GetInt(_prefix + "useB", 1) == 1 && !MovementPlayground.HasArgument("-v3-move-a");
        InspectExits = PlayerPrefs.GetInt(_prefix + "exits", 1) == 1;
    }

    internal static float Apply(FeelSetting key, float original) =>
        UseB && CompleteGameUI.Current != null ? original * (_values[(int)key] * .01f) : original;

    // The solo host owns these edits. Other game modes use their original parameters.
    private static bool Host => CompleteGameUI.Current != null && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
    internal static void Select(bool useB) { if (Host) UseB = useB; }
    internal static void ToggleExits() { if (Host) { UseB = true; InspectExits = !InspectExits; } }
    internal static void Adjust(int row, int step)
    {
        if (!Host) return;
        UseB = true;
        _values[row] = Mathf.Clamp(_values[row] + step * 5, Controls[row].min, Controls[row].max);
    }

    internal static void Restore()
    {
        if (!Host) return;
        for (int i = 0; i < _values.Length; i++) _values[i] = Preset(i);
        InspectExits = UseB = true;
    }

    internal static void Save()
    {
        if (!Host) return;
        for (int i = 0; i < _values.Length; i++) PlayerPrefs.SetInt(_prefix + (FeelSetting)i, _values[i]);
        PlayerPrefs.SetInt(_prefix + "exits", InspectExits ? 1 : 0);
        PlayerPrefs.SetInt(_prefix + "useB", UseB ? 1 : 0);
        PlayerPrefs.Save();
    }
}

public sealed partial class CompleteGameUI
{
    private Page _tuningOrigin;
    private float _settingsSavedUntil;

    private void OpenTuning()
    {
        if (CoreRound.Current?.IsServer != true || ScreenPage is not (Page.Playing or Page.Pause)) return;
        _tuningOrigin = ScreenPage;
        if (ScreenPage == Page.Playing) Back();
        SetPage(Page.Tuning);
    }

    private static string TuningBasis(FeelSetting setting)
    {
        var practice = MovementPlayground.Instance;
        return setting switch
        {
            FeelSetting.Acceleration => $"{NeighborhoodExperience.Current?.Acceleration ?? practice.GroundAcceleration:0} u/s²",
            FeelSetting.Brake => $"{NeighborhoodExperience.Current?.Brake ?? practice.GroundBrake:0} u/s²",
            FeelSetting.AirSteering => $"{practice.JumpSteering:0} u/s²",
            FeelSetting.MantleTime => "최소 0.66초",
            FeelSetting.PoseBlend => "0.10초",
            FeelSetting.Patrol => "7 u/s",
            FeelSetting.Chase => $"{CoreExperienceCourse.Current.FlatChaseSpeed:0} u/s",
            FeelSetting.Sight => "26 u",
            FeelSetting.Exposure => "0.33–0.67초",
            _ => "5.6–6.2초"
        };
    }

    private void DrawTuning()
    {
        bool district = PursuitNeighborhood.Current != null;
        var p = Card(830, district ? 525 : 470, Mint);
        float x = p.x, y = p.y;
        Text(x, y, 380, 42, "플레이 수치 조절", 30, White, true);
        Button(x + 394, y, 175, 36, "A   기준값", () => SoloTuning.Select(false), !SoloTuning.UseB, true);
        Button(x + 580, y, 190, 36, "B   조정값", () => SoloTuning.Select(true), SoloTuning.UseB, true);
        Text(x, y + 48, 770, 25, "기준값 · 권장 범위   /   변경값은 다음 이동 또는 판정부터 적용됩니다.", 15, Muted);
        for (int i = 0; i < SoloTuning.Controls.Length; i++)
        {
            int row = i;
            var control = SoloTuning.Controls[i];
            float left = x + (i / 5) * 393;
            float top = y + 104 + (i % 5) * 42;
            if (i % 5 == 0) Text(left, y + 78, 360, 22, i == 0 ? "이동" : "경찰", 15, Mint, true);
            Fill(left, top - 2, 371, 1, Line);
            Text(left, top, 159, 23, control.name, 15, White);
            Text(left, top + 20, 162, 16, $"{TuningBasis((FeelSetting)i)} · {control.min}–{control.max}%", 11, Muted);
            Button(left + 166, top + 3, 36, 29, "−", () => SoloTuning.Adjust(row, -1), center: true);
            Text(left + 205, top + 2, 122, 31, $"100 → {SoloTuning.Edited(i)}%", 15, SoloTuning.UseB ? Gold : Muted, true, TextAnchor.MiddleCenter);
            Button(left + 332, top + 3, 36, 29, "+", () => SoloTuning.Adjust(row, 1), center: true);
        }
        Button(x, y + 322, 372, 34, "B  경보 후 출구 수색   " + (SoloTuning.InspectExits ? "켬" : "끔"), SoloTuning.ToggleExits, center: true);
        Text(x + 394, y + 321, 385, 36, SoloTuning.UseB ? "현재 B 조정값 적용 중" : "현재 A 기준값 적용 중", 16, Mint);
        if (district) DrawDistrictChoices(x, y + 366, 770, true);
        float bottom = district ? 428 : 380;
        Button(x, y + bottom, 155, 39, "기본값 복원", SoloTuning.Restore, center: true);
        Button(x + 166, y + bottom, 168, 39, Time.unscaledTime < _settingsSavedUntil ? "저장됨" : "현재 설정 저장",
            () => { SoloTuning.Save(); _settingsSavedUntil = Time.unscaledTime + 2; }, center: true);
        Button(x + 546, y + bottom, 224, 39, "돌아가기", Back, true, true);
    }
}
