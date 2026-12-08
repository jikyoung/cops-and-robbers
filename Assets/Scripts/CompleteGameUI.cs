using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

[DefaultExecutionOrder(-10)]
public sealed partial class CompleteGameUI : MonoBehaviour
{
    public enum Page { Main, Guide, Playing, Pause, Settings, Result, Tuning }
    public static CompleteGameUI Current { get; private set; }
    public static bool BlocksInput => Current != null && Current.ScreenPage != Page.Playing;
    public static float MouseMultiplier => Current != null ? Current._sensitivity / 100f : 1f;
    public Page ScreenPage { get; private set; }
    public int PersonalBest => _best;

    private static readonly string Preference = PreferencePrefix();
    private static string PreferencePrefix()
    {
        var args = Environment.GetCommandLineArgs();
        foreach (string flag in new[] { "-complete-ui-test", "-complete-rules-test", "-complete-tour", "-playground-test" })
            if (Array.IndexOf(args, flag) >= 0) return "CompleteGame.probe." + flag.Substring(1) + ".";
        return "CompleteGame.v1.";
    }
    private Page _settingsOrigin;
    private int _volume, _sensitivity, _detail, _best;
    private bool _thirdPerson, _fullscreen, _pendingStart;
    private PlayerMovement _runner;
    private PlayerCaptureState _thief;
    private PlayerInteraction _interaction;
    private PoliceNpc _officer;
    private Camera _menuView;
    private AudioSource _countdown;
    private AudioClip _tick;
    private int _lastTick = -1;
    private bool _tinInReach;
    private float _nextHintCheck, _alarmUntil, _escapeUntil;
    private int _previousEscapes;
    private bool _sawTrophy;
    private readonly List<(Rect rect, Action click)> _buttons = new();
    private int _keyboardSelection = -1;
    private Vector2 _lastPointer;
    private UniversalRenderPipelineAsset _pipeline;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Install()
    {
        if (!CompleteGameMode.Active || Current != null) return;
        foreach (var hud in FindObjectsByType<HudUI>(FindObjectsSortMode.None))
            hud.gameObject.SetActive(false);
        foreach (var lobby in FindObjectsByType<LobbyUI>(FindObjectsSortMode.None))
            lobby.gameObject.SetActive(false);
        new GameObject("혼자 플레이").AddComponent<CompleteGameUI>();
    }

    private void Awake()
    {
        Current = this;
        SoloTuning.Load(Preference);
        _best = PlayerPrefs.GetInt(Preference + "best", 0);
        _sensitivity = Mathf.Clamp(PlayerPrefs.GetInt(Preference + "sensitivity", 100), 25, 200);
        _volume = Mathf.Clamp(PlayerPrefs.GetInt(Preference + "volume", 85), 0, 100);
        _detail = Mathf.Clamp(PlayerPrefs.GetInt(Preference + "detail", 1), 0, 2);
        _thirdPerson = PlayerPrefs.GetInt(Preference + "third", 1) == 1;
        _fullscreen = PlayerPrefs.GetInt(Preference + "full", Screen.fullScreen ? 1 : 0) == 1;
        AudioListener.volume = _volume / 100f;
        if (!Application.isBatchMode && Screen.fullScreen != _fullscreen) SetFullScreenMode();
        if (!Application.isBatchMode)
        {
            _font = Font.CreateDynamicFontFromOSFont(new[] { "Apple SD Gothic Neo", "AppleGothic", "Arial Unicode MS", "Arial" }, 32);
            _countdown = gameObject.AddComponent<AudioSource>();
            _countdown.playOnAwake = false;
            _tick = CreateTick();
        }
        SetPage(Page.Main);
    }

    private void Start()
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-complete-ui-test") >= 0)
            StartCoroutine(ProbeUi());
#endif
        if (Application.isBatchMode) return;
        _pipeline = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
        ApplyDetail();
        var cameraObject = new GameObject("메인 메뉴 골목 전경");
        cameraObject.transform.SetParent(transform, false);
        _menuView = cameraObject.AddComponent<Camera>();
        if (Camera.main != null) _menuView.CopyFrom(Camera.main);
        cameraObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
        _menuView.depth = 40;
        _menuView.fieldOfView = 48;
        _menuView.nearClipPlane = 0.3f;
        _menuView.farClipPlane = 350;
        _menuView.transform.position = new Vector3(26, 24, -48);
        _menuView.transform.LookAt(new Vector3(-27, 11, 1));
        if (PursuitNeighborhood.Current != null)
        {
            _menuView.transform.position = new Vector3(181, 49, -51);
            _menuView.transform.LookAt(new Vector3(101, 8, 49));
        }
        _menuView.enabled = ScreenPage is Page.Main or Page.Guide or Page.Settings;
    }

    private static AudioClip CreateTick()
    {
        const int rate = 16000;
        float[] samples = new float[1520];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = i / (float)rate;
            samples[i] = Mathf.Sin(2 * Mathf.PI * 585 * t) * Mathf.Min(1, t * 200) * Mathf.Exp(-39 * t) * 0.48f;
        }
        var clip = AudioClip.Create("마지막 15초", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }

    private void Update()
    {
        var round = CoreRound.Current;
        if (_runner == null && NetworkManager.Singleton?.LocalClient?.PlayerObject is { } local)
        {
            _runner = local.GetComponent<PlayerMovement>();
            _thief = local.GetComponent<PlayerCaptureState>();
            _interaction = local.GetComponent<PlayerInteraction>();
            ApplyCamera();
        }
        if (round != null && round.IsSpawned)
        {
            var phase = round.Status.Value.Phase;
            if (phase == RoundPhase.Result && ScreenPage != Page.Result)
            {
                _best = Mathf.Max(_best, round.FinalScore);
                PlayerPrefs.SetInt(Preference + "best", _best);
                PlayerPrefs.Save();
                SetPage(Page.Result);
            }
            else if (phase is RoundPhase.Preparation or RoundPhase.Hunt && ScreenPage is Page.Main or Page.Guide or Page.Result)
                SetPage(Page.Playing);
            else if (phase == RoundPhase.Lobby && ScreenPage is Page.Playing or Page.Result)
                SetPage(Page.Main);
            if (_pendingStart && CompleteGameMode.StartupError == null && round.Begin()) SetPage(Page.Playing);
            if (ScreenPage == Page.Playing) ReadPlayState(round);
        }
        var keys = Keyboard.current;
        if (keys?.f3Key.wasPressedThisFrame == true && ScreenPage is Page.Playing or Page.Pause or Page.Tuning)
        {
            if (ScreenPage == Page.Tuning) Back();
            else OpenTuning();
            return;
        }
        if (keys?.escapeKey.wasPressedThisFrame == true) { Back(); return; }
        if (ScreenPage == Page.Playing) return;
        if (keys != null && (keys.downArrowKey.wasPressedThisFrame || keys.upArrowKey.wasPressedThisFrame) && _buttons.Count > 0)
        {
            int step = keys.downArrowKey.wasPressedThisFrame ? 1 : -1;
            _keyboardSelection = _keyboardSelection < 0 ? (step > 0 ? 0 : _buttons.Count - 1)
                : (_keyboardSelection + step + _buttons.Count) % _buttons.Count;
        }
        if (keys != null && (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))
        {
            if (_keyboardSelection >= 0 && _keyboardSelection < _buttons.Count) _buttons[_keyboardSelection].click();
            else Accept();
            return;
        }
        var mouse = Mouse.current;
        if (mouse == null) return;
        var pointer = Pointer();
        if ((pointer - _lastPointer).sqrMagnitude > 0.1f) _keyboardSelection = -1;
        _lastPointer = pointer;
        if (!mouse.leftButton.wasPressedThisFrame) return;
        for (int i = 0; i < _buttons.Count; i++)
            if (_buttons[i].rect.Contains(pointer)) { _buttons[i].click(); break; }
    }

    private void ReadPlayState(CoreRound round)
    {
        if (round.Status.Value.Phase != RoundPhase.Hunt)
        {
            _sawTrophy = false;
            _previousEscapes = 0;
            _escapeUntil = _alarmUntil = 0;
            _lastTick = -1;
        }
        else
        {
            if (round.RecoveredTrophy && !_sawTrophy) _alarmUntil = Time.time + 4;
            if (round.Escapes > _previousEscapes) _escapeUntil = Time.time + 2;
            _sawTrophy = round.RecoveredTrophy;
            _previousEscapes = round.Escapes;
            int seconds = Remaining(round);
            if (seconds is > 0 and <= 15 && seconds != _lastTick)
            {
                if (_countdown != null && (seconds == 15 || seconds <= 5)) _countdown.PlayOneShot(_tick, 0.65f);
                _lastTick = seconds;
            }
        }
        if (_runner == null || Time.time < _nextHintCheck) return;
        _nextHintCheck = Time.time + 0.18f;
        if (_officer == null) _officer = FindFirstObjectByType<PoliceNpc>();
        _tinInReach = PlayerInteraction.FindPickupTarget(_runner.InteractRay, _runner.InteractRange, _runner.transform) != null;
    }

    private static int Remaining(CoreRound round) =>
        Mathf.CeilToInt((float)Math.Max(0, round.Status.Value.EndsAt - round.ClockNow));

    public void Accept()
    {
        switch (ScreenPage)
        {
            case Page.Main: SetPage(Page.Guide); break;
            case Page.Guide:
            case Page.Result:
                if (CompleteGameMode.StartupError != null) break;
                if (CoreRound.Current?.Begin() == true) SetPage(Page.Playing);
                else _pendingStart = true;
                break;
            case Page.Pause:
            case Page.Settings: Back(); break;
        }
    }

    public void Back()
    {
        switch (ScreenPage)
        {
            case Page.Guide: SetPage(Page.Main); break;
            case Page.Result: MainMenu(); break;
            case Page.Playing:
                CoreRound.Current?.SetSoloPaused(true);
                Time.timeScale = 0;
                AudioListener.pause = true;
                SetPage(Page.Pause);
                break;
            case Page.Pause:
                ResumeTime();
                SetPage(Page.Playing);
                break;
            case Page.Settings: SetPage(_settingsOrigin); break;
            case Page.Tuning:
                if (_tuningOrigin == Page.Playing) ResumeTime();
                SetPage(_tuningOrigin);
                break;
        }
    }

    public void OpenSettings()
    {
        if (ScreenPage is not (Page.Main or Page.Pause)) return;
        _settingsOrigin = ScreenPage;
        SetPage(Page.Settings);
    }

    public void MainMenu()
    {
        if (ScreenPage is Page.Playing or Page.Result or Page.Pause)
        {
            ResumeTime();
            CoreRound.Current?.ReturnSoloToLobby();
        }
        SetPage(Page.Main);
    }

    private static void ResumeTime()
    {
        CoreRound.Current?.SetSoloPaused(false);
        Time.timeScale = 1;
        AudioListener.pause = false;
    }

    private void SetPage(Page page)
    {
        ScreenPage = page;
        _pendingStart = false;
        _keyboardSelection = -1;
        _buttons.Clear();
        bool playing = page == Page.Playing;
        Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !playing;
        if (_menuView != null)
            _menuView.enabled = page is Page.Main or Page.Guide || page == Page.Settings && _settingsOrigin == Page.Main;
        Debug.Log($"COMPLETE_UI {page}");
    }

    public void RememberCamera(bool thirdPerson)
    {
        _thirdPerson = thirdPerson;
        PlayerPrefs.SetInt(Preference + "third", thirdPerson ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void ApplyCamera()
    {
        if (_runner != null && _runner.PlaygroundThirdPerson != _thirdPerson) _runner.TogglePlaygroundView();
    }

    private void ApplyDetail()
    {
        if (_pipeline == null) return;
        _pipeline.renderScale = _detail == 0 ? 0.60f : _detail == 1 ? 0.75f : 1f;
        _pipeline.shadowDistance = _detail == 0 ? 12 : _detail == 1 ? 20 : 40;
    }

    private void SetFullScreenMode()
    {
        Screen.fullScreenMode = _fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }

    private void ChangeSetting(int row, int step)
    {
        switch (row)
        {
            case 0:
                _sensitivity = Mathf.Clamp(_sensitivity + step * 25, 25, 200);
                PlayerPrefs.SetInt(Preference + "sensitivity", _sensitivity);
                break;
            case 1:
                _volume = Mathf.Clamp(_volume + step * 5, 0, 100);
                AudioListener.volume = _volume / 100f;
                PlayerPrefs.SetInt(Preference + "volume", _volume);
                break;
            case 2:
                _fullscreen = !_fullscreen;
                SetFullScreenMode();
                PlayerPrefs.SetInt(Preference + "full", _fullscreen ? 1 : 0);
                break;
            case 3:
                _detail = Mathf.Clamp(_detail + step, 0, 2);
                ApplyDetail();
                PlayerPrefs.SetInt(Preference + "detail", _detail);
                break;
            case 4:
                RememberCamera(!_thirdPerson);
                ApplyCamera();
                break;
        }
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        if (Current != this) return;
        Current = null;
        Time.timeScale = 1;
        AudioListener.pause = false;
        if (_font != null) Destroy(_font);
        if (_tick != null) Destroy(_tick);
    }
}
