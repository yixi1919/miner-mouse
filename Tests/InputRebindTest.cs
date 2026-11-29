using System.Linq;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;
using MinerMouse.UI;

namespace MinerMouse.Tests;

public partial class InputRebindTest : Node
{
    private const string TestSavePath = "user://input_rebind_test.json";
    private bool _failed;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        SaveManager saveManager = GetNode<SaveManager>("/root/SaveManager");
        string originalSavePath = saveManager.SavePath;
        RemoveTestSave();
        saveManager.SavePath = TestSavePath;
        saveManager.ResetInMemory();

        SettingsPanelController panel = GD.Load<PackedScene>("res://Scenes/UI/SettingsPanel.tscn")
            .Instantiate<SettingsPanelController>();
        AddChild(panel);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        panel.OpenPanel();

        Check(InputBindingUtility.SupportedActions.All(action =>
            panel.GetBindingButton(action, BindingDeviceKind.KeyboardMouse) is not null &&
            panel.GetBindingButton(action, BindingDeviceKind.Gamepad) is not null),
            "Every configurable action has keyboard/mouse and gamepad binding buttons.");

        foreach (MouseButton button in new[]
        {
            MouseButton.Left,
            MouseButton.Right,
            MouseButton.Middle,
            MouseButton.Xbutton1,
            MouseButton.Xbutton2
        })
        {
            Check(InputBindingUtility.TryCreateBinding(
                new InputEventMouseButton { ButtonIndex = button, Pressed = true },
                BindingDeviceKind.KeyboardMouse,
                out InputBindingSaveData? mouseBinding) && mouseBinding?.Code == (long)button,
                $"Mouse button {button} can be captured.");
        }

        panel.BeginRebind("active_skill", BindingDeviceKind.KeyboardMouse);
        panel._Input(new InputEventKey { PhysicalKeycode = Key.G, Pressed = true });
        panel.BeginRebind("melee_attack", BindingDeviceKind.KeyboardMouse);
        panel._Input(new InputEventMouseButton { ButtonIndex = MouseButton.Xbutton1, Pressed = true });
        panel.BeginRebind("melee_attack", BindingDeviceKind.Gamepad);
        panel._Input(new InputEventJoypadButton { ButtonIndex = JoyButton.A, Pressed = true });
        panel.BeginRebind("move_left", BindingDeviceKind.Gamepad);
        panel._Input(new InputEventJoypadMotion { Axis = (JoyAxis)0, AxisValue = -0.9f });

        Check(panel.GetBindingButton("melee_attack", BindingDeviceKind.KeyboardMouse)?.Text == "鼠标侧键 1",
            "Captured side mouse button has a clear UI label.");
        Check(panel.GetBindingButton("move_left", BindingDeviceKind.Gamepad)?.Text.Contains("-") == true,
            "Captured negative gamepad axis direction has a clear UI label.");

        panel.ApplyAndClose();
        Check(saveManager.HasSaveData && saveManager.Data.Settings.InputBindings.Count > 0,
            "Applying SettingsPanel writes input bindings into SaveData.");
        Check(HasPhysicalKey("active_skill", Key.G), "Keyboard rebinding updates InputMap.");
        Check(HasMouseButton("melee_attack", MouseButton.Xbutton1), "Mouse side-button rebinding updates InputMap.");
        Check(HasJoypadButton("melee_attack", JoyButton.A), "Gamepad button rebinding updates InputMap.");
        Check(HasJoypadAxis("move_left", (JoyAxis)0, -1f), "Gamepad axis-direction rebinding updates InputMap.");

        InputMap.ActionEraseEvents("active_skill");
        InputMap.ActionEraseEvents("melee_attack");
        InputMap.ActionEraseEvents("move_left");
        saveManager.ResetInMemory();
        Check(saveManager.LoadGame(), "Saved input bindings reload successfully.");
        Check(HasPhysicalKey("active_skill", Key.G) &&
            HasMouseButton("melee_attack", MouseButton.Xbutton1) &&
            HasJoypadButton("melee_attack", JoyButton.A) &&
            HasJoypadAxis("move_left", (JoyAxis)0, -1f),
            "Reloading SaveManager reapplies all keyboard, mouse, and gamepad bindings.");

        panel.QueueFree();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        RemoveTestSave();
        saveManager.SavePath = originalSavePath;
        saveManager.LoadGame();
        GD.Print(_failed ? "INPUT_REBIND_TEST_FAILED" : "INPUT_REBIND_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    private static bool HasPhysicalKey(string action, Key key)
    {
        return InputMap.ActionGetEvents(action).Any(inputEvent =>
            inputEvent is InputEventKey keyEvent && keyEvent.PhysicalKeycode == key);
    }

    private static bool HasMouseButton(string action, MouseButton button)
    {
        return InputMap.ActionGetEvents(action).Any(inputEvent =>
            inputEvent is InputEventMouseButton mouseEvent && mouseEvent.ButtonIndex == button);
    }

    private static bool HasJoypadButton(string action, JoyButton button)
    {
        return InputMap.ActionGetEvents(action).Any(inputEvent =>
            inputEvent is InputEventJoypadButton buttonEvent && buttonEvent.ButtonIndex == button);
    }

    private static bool HasJoypadAxis(string action, JoyAxis axis, float direction)
    {
        return InputMap.ActionGetEvents(action).Any(inputEvent =>
            inputEvent is InputEventJoypadMotion motion && motion.Axis == axis &&
            Mathf.Sign(motion.AxisValue) == Mathf.Sign(direction));
    }

    private static void RemoveTestSave()
    {
        if (FileAccess.FileExists(TestSavePath))
        {
            DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(TestSavePath));
        }
    }

    private void Check(bool condition, string message)
    {
        if (condition) return;
        _failed = true;
        GD.PushError(message);
    }
}
