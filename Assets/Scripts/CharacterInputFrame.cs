using System;
using UnityEngine;
using UnityEngine.InputSystem;

[Flags]
public enum CharacterButton
{
    Jump = 1 << 0,
    Sprint = 1 << 1,
    Slam = 1 << 2,
    Interact = 1 << 3,
    RotateItem = 1 << 4,
    Grab = 1 << 5,
    Slide = 1 << 6
}

/// <summary>One owner-side input sample. Positive axes mean right/forward and right/up.</summary>
public readonly struct CharacterInputFrame
{
    public readonly Vector2 Move;
    public readonly Vector2 LookDelta;
    private readonly CharacterButton _held;
    private readonly CharacterButton _pressed;

    // LookDelta uses the same units as the existing Look action, before sensitivity.
    public CharacterInputFrame(Vector2 move, Vector2 lookDelta, CharacterButton held = 0, CharacterButton pressed = 0)
    {
        Move = move;
        LookDelta = lookDelta;
        _held = held;
        _pressed = pressed;
    }

    public bool IsHeld(CharacterButton button) => (_held & button) != 0;
    public bool WasPressed(CharacterButton button) => (_pressed & button) != 0;
}

/// <summary>Supplies movement intent and button edges for one active owner.</summary>
public interface ICharacterInputSource
{
    CharacterInputFrame ReadFrame();
}

internal sealed class HumanCharacterInput : ICharacterInputSource
{
    private readonly PlayerInput _player;
    private readonly InputAction _move;
    private readonly InputAction _look;
    private readonly InputAction _jump;
    private readonly InputAction _sprint;
    private readonly InputAction _slam;
    private readonly InputAction _interact;

    public HumanCharacterInput(PlayerInput player)
    {
        _player = player;
        _move = Enable("Move");
        _look = Enable("Look");
        _jump = Enable("Jump");
        _sprint = Enable("Sprint");
        _slam = Enable("Slam");
        _interact = Enable("Interact");
    }

    private InputAction Enable(string name)
    {
        var action = _player.actions.FindAction(name);
        action?.Enable();
        return action;
    }

    public CharacterInputFrame ReadFrame()
    {
        CharacterButton held = 0;
        CharacterButton pressed = 0;
        ReadButton(_jump, CharacterButton.Jump, ref held, ref pressed);
        ReadButton(_sprint, CharacterButton.Sprint, ref held, ref pressed);
        ReadButton(_slam, CharacterButton.Slam, ref held, ref pressed);
        ReadButton(_interact, CharacterButton.Interact, ref held, ref pressed);

        // Read direct bindings from this owner's paired devices.
        foreach (var device in _player.devices)
        {
            if (device is Mouse mouse && mouse.rightButton.isPressed) held |= CharacterButton.RotateItem;
            if (device is not Keyboard keyboard) continue;
            if (keyboard.fKey.wasPressedThisFrame) pressed |= CharacterButton.Grab;
            if (keyboard.cKey.wasPressedThisFrame) pressed |= CharacterButton.Slide;
        }
        return new CharacterInputFrame(_move?.ReadValue<Vector2>() ?? Vector2.zero,
            _look?.ReadValue<Vector2>() ?? Vector2.zero, held, pressed);
    }

    private static void ReadButton(InputAction action, CharacterButton button, ref CharacterButton held, ref CharacterButton pressed)
    {
        if (action == null) return;
        if (action.IsPressed()) held |= button;
        if (action.WasPressedThisFrame()) pressed |= button;
    }
}
