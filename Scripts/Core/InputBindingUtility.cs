using System.Collections.Generic;
using Godot;

namespace MinerMouse.Core;

public enum BindingDeviceKind
{
    KeyboardMouse,
    Gamepad
}

public static class InputBindingUtility
{
    public static readonly string[] SupportedActions =
    {
        "move_up",
        "move_down",
        "move_left",
        "move_right",
        "active_skill",
        "melee_attack",
        "shoot_arrow",
        "throw_grenade",
        "toggle_upgrade_panel",
        "pause"
    };

    public static bool TryCreateBinding(
        InputEvent inputEvent,
        BindingDeviceKind deviceKind,
        out InputBindingSaveData? binding)
    {
        binding = null;
        if (deviceKind == BindingDeviceKind.KeyboardMouse)
        {
            if (inputEvent is InputEventKey key && key.Pressed && !key.Echo)
            {
                bool physical = key.PhysicalKeycode != Key.None;
                binding = new InputBindingSaveData
                {
                    Type = "Key",
                    Code = (long)(physical ? key.PhysicalKeycode : key.Keycode),
                    PhysicalKey = physical
                };
                return binding.Code != 0;
            }

            if (inputEvent is InputEventMouseButton mouse && mouse.Pressed && IsSupportedMouseButton(mouse.ButtonIndex))
            {
                binding = new InputBindingSaveData
                {
                    Type = "MouseButton",
                    Code = (long)mouse.ButtonIndex
                };
                return true;
            }
            return false;
        }

        if (inputEvent is InputEventJoypadButton button && button.Pressed)
        {
            binding = new InputBindingSaveData
            {
                Type = "JoypadButton",
                Code = (long)button.ButtonIndex
            };
            return true;
        }

        if (inputEvent is InputEventJoypadMotion motion && Mathf.Abs(motion.AxisValue) >= 0.5f)
        {
            binding = new InputBindingSaveData
            {
                Type = "JoypadMotion",
                Code = (long)motion.Axis,
                AxisValue = Mathf.Sign(motion.AxisValue)
            };
            return true;
        }
        return false;
    }

    public static InputEvent? CreateInputEvent(InputBindingSaveData? binding)
    {
        if (binding is null)
        {
            return null;
        }

        return binding.Type switch
        {
            "Key" => new InputEventKey
            {
                PhysicalKeycode = binding.PhysicalKey ? (Key)binding.Code : Key.None,
                Keycode = binding.PhysicalKey ? Key.None : (Key)binding.Code
            },
            "MouseButton" => new InputEventMouseButton
            {
                ButtonIndex = (MouseButton)binding.Code,
                Device = -1
            },
            "JoypadButton" => new InputEventJoypadButton
            {
                ButtonIndex = (JoyButton)binding.Code,
                Device = -1
            },
            "JoypadMotion" => new InputEventJoypadMotion
            {
                Axis = (JoyAxis)binding.Code,
                AxisValue = binding.AxisValue < 0f ? -1f : 1f,
                Device = -1
            },
            _ => null
        };
    }

    public static void ApplyBindings(Dictionary<string, ActionBindingSaveData> bindings)
    {
        foreach ((string action, ActionBindingSaveData actionBindings) in bindings)
        {
            if (!System.Array.Exists(SupportedActions, candidate => candidate == action) ||
                !InputMap.HasAction(action) || actionBindings is null)
            {
                continue;
            }

            ReplaceDeviceBinding(action, BindingDeviceKind.KeyboardMouse, actionBindings.KeyboardMouse);
            ReplaceDeviceBinding(action, BindingDeviceKind.Gamepad, actionBindings.Gamepad);
        }
    }

    public static InputBindingSaveData? ReadCurrentBinding(string action, BindingDeviceKind deviceKind)
    {
        if (!InputMap.HasAction(action))
        {
            return null;
        }

        foreach (InputEvent inputEvent in InputMap.ActionGetEvents(action))
        {
            if (TryCreateBindingForExistingEvent(inputEvent, deviceKind, out InputBindingSaveData? binding))
            {
                return binding;
            }
        }
        return null;
    }

    public static string FormatBinding(InputBindingSaveData? binding)
    {
        InputEvent? inputEvent = CreateInputEvent(binding);
        if (inputEvent is null)
        {
            return "未绑定";
        }

        return inputEvent switch
        {
            InputEventKey key => OS.GetKeycodeString(
                key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode),
            InputEventMouseButton mouse => FormatMouseButton(mouse.ButtonIndex),
            InputEventJoypadButton button => $"手柄 {button.ButtonIndex}",
            InputEventJoypadMotion motion => $"手柄轴 {motion.Axis} {(motion.AxisValue < 0f ? "-" : "+")}",
            _ => "未绑定"
        };
    }

    public static Dictionary<string, ActionBindingSaveData> CloneBindings(
        Dictionary<string, ActionBindingSaveData>? source)
    {
        var clone = new Dictionary<string, ActionBindingSaveData>();
        if (source is null)
        {
            return clone;
        }

        foreach ((string action, ActionBindingSaveData value) in source)
        {
            if (value is null)
            {
                continue;
            }
            clone[action] = new ActionBindingSaveData
            {
                KeyboardMouse = CloneBinding(value.KeyboardMouse),
                Gamepad = CloneBinding(value.Gamepad)
            };
        }
        return clone;
    }

    private static void ReplaceDeviceBinding(
        string action,
        BindingDeviceKind deviceKind,
        InputBindingSaveData? binding)
    {
        foreach (InputEvent existing in InputMap.ActionGetEvents(action))
        {
            if (MatchesDevice(existing, deviceKind))
            {
                InputMap.ActionEraseEvent(action, existing);
            }
        }

        InputEvent? replacement = CreateInputEvent(binding);
        if (replacement is not null)
        {
            InputMap.ActionAddEvent(action, replacement);
        }
    }

    private static bool TryCreateBindingForExistingEvent(
        InputEvent inputEvent,
        BindingDeviceKind deviceKind,
        out InputBindingSaveData? binding)
    {
        bool wasPressed = inputEvent switch
        {
            InputEventKey key => key.Pressed,
            InputEventMouseButton mouse => mouse.Pressed,
            InputEventJoypadButton button => button.Pressed,
            _ => false
        };

        switch (inputEvent)
        {
            case InputEventKey key:
                key.Pressed = true;
                break;
            case InputEventMouseButton mouse:
                mouse.Pressed = true;
                break;
            case InputEventJoypadButton button:
                button.Pressed = true;
                break;
        }

        bool result = TryCreateBinding(inputEvent, deviceKind, out binding);
        switch (inputEvent)
        {
            case InputEventKey key:
                key.Pressed = wasPressed;
                break;
            case InputEventMouseButton mouse:
                mouse.Pressed = wasPressed;
                break;
            case InputEventJoypadButton button:
                button.Pressed = wasPressed;
                break;
        }
        return result;
    }

    private static InputBindingSaveData? CloneBinding(InputBindingSaveData? binding)
    {
        return binding is null ? null : new InputBindingSaveData
        {
            Type = binding.Type,
            Code = binding.Code,
            PhysicalKey = binding.PhysicalKey,
            AxisValue = binding.AxisValue
        };
    }

    private static bool MatchesDevice(InputEvent inputEvent, BindingDeviceKind deviceKind)
    {
        return deviceKind == BindingDeviceKind.KeyboardMouse
            ? inputEvent is InputEventKey or InputEventMouseButton
            : inputEvent is InputEventJoypadButton or InputEventJoypadMotion;
    }

    private static bool IsSupportedMouseButton(MouseButton button)
    {
        return button is MouseButton.Left or MouseButton.Right or MouseButton.Middle or
            MouseButton.Xbutton1 or MouseButton.Xbutton2;
    }

    private static string FormatMouseButton(MouseButton button)
    {
        return button switch
        {
            MouseButton.Left => "鼠标左键",
            MouseButton.Right => "鼠标右键",
            MouseButton.Middle => "鼠标中键",
            MouseButton.Xbutton1 => "鼠标侧键 1",
            MouseButton.Xbutton2 => "鼠标侧键 2",
            _ => $"鼠标 {button}"
        };
    }
}
