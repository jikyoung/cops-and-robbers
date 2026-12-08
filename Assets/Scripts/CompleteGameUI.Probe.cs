#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using CopsAndRobbers.Phase0;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class CompleteGameUI
{
    internal bool TinHintForProbe => _tinInReach;
    private sealed class SingleTurn : ICharacterInputSource
    {
        public float Motion = 25;
        public CharacterInputFrame ReadFrame()
        {
            var input = new CharacterInputFrame(Vector2.zero, Vector2.right * Motion);
            Motion = 0;
            return input;
        }
    }

    // The UI probe sends Input System mouse/keyboard events to the same controls as the standalone player.
    private IEnumerator ProbeUi()
    {
        UiCheck(!Application.isBatchMode && !Preference.Equals("CompleteGame.v1."), "rendered player with isolated preferences");
        yield return UiWait(() => _runner != null && _buttons.Count == 3 && _pipeline != null, "menu ready", 45);
        var keyboard = LocalNetworkProbe.PairTestInput(_thief.NetworkObject);
        var mouse = Mouse.current;
        var round = CoreRound.Current;
        var officer = FindFirstObjectByType<PoliceNpc>();
        UiCheck(officer != null && ScreenPage == Page.Main, "opens on main menu");
        UiCheck(_font != null && _font.HasCharacter('경') && _font.HasCharacter('둑'), "Mac font supports Korean game title");
        officer.HoldWorldNavigationForProbe(true);
        yield return MouseClick(mouse, 1);
        UiCheck(ScreenPage == Page.Settings, "main settings visible");
        CaptureUi("settings");

        int sensStep = _sensitivity >= 200 ? -1 : 1;
        float before = MouseMultiplier;
        yield return MouseClick(mouse, sensStep > 0 ? 1 : 0);
        UiCheck(Mathf.Approximately(MouseMultiplier, before + sensStep * 0.25f), "sensitivity control updates multiplier");
        float oldVolume = AudioListener.volume;
        int volStep = _volume <= 0 ? 1 : -1;
        yield return MouseClick(mouse, volStep > 0 ? 3 : 2);
        UiCheck(Mathf.Approximately(AudioListener.volume, oldVolume + volStep * 0.05f), "audio listener volume changes");
        int detailStep = _detail >= 2 ? -1 : 1;
        float originalScale = _pipeline.renderScale;
        yield return MouseClick(mouse, detailStep > 0 ? 7 : 6);
        UiCheck(!Mathf.Approximately(originalScale, _pipeline.renderScale), "URP render scale changes");
        bool oldView = _runner.PlaygroundThirdPerson;
        yield return MouseClick(mouse, 9);
        UiCheck(oldView != _runner.PlaygroundThirdPerson, "camera view preference reaches owner");
        bool oldFull = Screen.fullScreen;
        yield return MouseClick(mouse, 5);
        yield return UiWait(() => Screen.fullScreen != oldFull, "window mode changed on Mac", 10);
        yield return new WaitForSecondsRealtime(1.3f);
        yield return MouseClick(mouse, 5);
        yield return UiWait(() => Screen.fullScreen == oldFull, "original window mode restored", 10);
        yield return new WaitForSecondsRealtime(1.3f);
        yield return MouseClick(mouse, 10);
        UiCheck(ScreenPage == Page.Main, "settings returns to main");
        yield return MouseClick(mouse, 0);
        UiCheck(ScreenPage == Page.Guide, "solo button opens controls");
        bool district = PursuitNeighborhood.Current != null;
        if (district)
        {
            int oldCount = round.NextPoliceCount;
            yield return MouseClick(mouse, 1);
            UiCheck(round.NextPoliceCount != oldCount, "guide switches officer count");
            yield return MouseClick(mouse, 1);
        }
        yield return MouseClick(mouse, district ? 3 : 1);
        yield return UiWait(() => ScreenPage == Page.Playing && round.Status.Value.Phase == RoundPhase.Preparation &&
            _runner.ActivePlaygroundCamera != null, "guide starts playable preparation");
        yield return KeyTap(keyboard, Key.F3);
        UiCheck(ScreenPage == Page.Tuning && round.SoloPaused, "F3 pauses the solo host");
        int restoreButton = district ? 25 : 23;
        yield return MouseClick(mouse, restoreButton);
        int adjustedAcceleration = SoloTuning.Edited(0) + 5;
        yield return MouseClick(mouse, 3);
        UiCheck(Mathf.Approximately(SoloTuning.Apply(FeelSetting.Acceleration, 100), adjustedAcceleration), "movement adjustment applies in B");
        yield return MouseClick(mouse, 13);
        UiCheck(Mathf.Approximately(SoloTuning.Apply(FeelSetting.Patrol, 100), 105), "patrol setting applies on the host");
        yield return MouseClick(mouse, 0);
        UiCheck(Mathf.Approximately(SoloTuning.Apply(FeelSetting.Acceleration, 100), 100) && SoloTuning.ExitExperiment == district, "A uses original movement settings");
        yield return MouseClick(mouse, 1);
        yield return MouseClick(mouse, restoreButton + 1);
        SoloTuning.Load(Preference);
        UiCheck(SoloTuning.Edited(0) == adjustedAcceleration && SoloTuning.Edited(5) == 105 && SoloTuning.UseB, "saved B survives reload");
        CaptureUi("tuning");
        yield return new WaitForEndOfFrame();
        yield return MouseClick(mouse, restoreButton);
        yield return MouseClick(mouse, restoreButton + 1);
        yield return KeyTap(keyboard, Key.F3);
        UiCheck(ScreenPage == Page.Playing && !round.SoloPaused, "F3 resumes the same round");
        yield return UiWait(() => _mapBuildings?.Count > 0, "minimap geometry loaded from the active scene");
        var aim = new SingleTurn();
        float yaw = _runner.transform.eulerAngles.y;
        float expectedYaw = aim.Motion * _runner.SettingsForProbe.lookSensitivity * MouseMultiplier;
        UiCheck(_runner.TrySetInputSource(aim), "paired owner accepts test look");
        yield return UiWait(() => aim.Motion == 0, "look sample consumed");
        UiCheck(Mathf.Abs(Mathf.DeltaAngle(yaw, _runner.transform.eulerAngles.y) - expectedYaw) < 0.05f,
            "sensitivity applied to actual owner yaw");
        _runner.TrySetInputSource(null);

        yield return KeyTap(keyboard, Key.Escape);
        UiCheck(ScreenPage == Page.Pause && round.SoloPaused && Time.timeScale == 0, "Escape pauses game");
        CaptureUi("pause");
        double paused = round.ClockNow;
        float look = _runner.transform.eulerAngles.y;
        var blocked = new SingleTurn();
        _runner.TrySetInputSource(blocked);
        yield return new WaitForSecondsRealtime(0.45f);
        UiCheck(Math.Abs(round.ClockNow - paused) < 0.001 && blocked.Motion == 25 &&
            Mathf.Abs(Mathf.DeltaAngle(look, _runner.transform.eulerAngles.y)) < 0.01f, "pause freezes timer and character input");
        _runner.TrySetInputSource(null);
        yield return MouseClick(mouse, 1);
        UiCheck(ScreenPage == Page.Settings && round.SoloPaused, "pause settings keep round suspended");
        yield return KeyTap(keyboard, Key.Escape);
        yield return MouseClick(mouse, 0);
        UiCheck(ScreenPage == Page.Playing && !round.SoloPaused && Time.timeScale == 1, "resume from pause");
        yield return UiWait(() => ScreenPage == Page.Result, "timed survival result", 20);
        UiCheck(round.Outcome == SoloOutcome.Survived && round.FinalScore == 1000 &&
            PersonalBest >= 1000 && PlayerPrefs.GetInt(Preference + "best") == PersonalBest, "survival score and saved personal best");
        yield return MouseClick(mouse, 0);
        UiCheck(ScreenPage == Page.Playing && round.Outcome == SoloOutcome.None && !round.RecoveredTrophy &&
            round.Escapes == 0 && round.FinalScore == 0, "result replay clears previous round");
        yield return KeyTap(keyboard, Key.Escape);
        yield return MouseClick(mouse, 2);
        UiCheck(ScreenPage == Page.Main && round.Status.Value.Phase == RoundPhase.Lobby, "return to main menu");
        Debug.Log("COMPLETE_UI_TEST PASS");
        Application.Quit(0);
    }

    private static void CaptureUi(string name)
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-complete-ui-screens");
        if (i < 0 || i + 1 >= args.Length) return;
        Directory.CreateDirectory(args[i + 1]);
        ScreenCapture.CaptureScreenshot(Path.Combine(args[i + 1], name + ".png"));
    }

    private IEnumerator MouseClick(Mouse mouse, int index)
    {
        yield return UiWait(() => _buttons.Count > index, "clickable control " + index);
        Vector2 point = _buttons[index].rect.center * Scale;
        point.y = Screen.height - point.y;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
        yield return null;
        InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
        yield return null;
    }

    private static IEnumerator KeyTap(Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        yield return null;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return null;
    }

    private static IEnumerator UiWait(Func<bool> condition, string label, float timeout = 8f)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!condition() && Time.realtimeSinceStartup < end) yield return null;
        UiCheck(condition(), label);
    }

    private static void UiCheck(bool passed, string label)
    {
        if (passed) { Debug.Log("COMPLETE_UI_TEST OK " + label); return; }
        Debug.LogError("COMPLETE_UI_TEST FAIL " + label);
        Application.Quit(3);
        throw new InvalidOperationException(label);
    }
}
#endif
