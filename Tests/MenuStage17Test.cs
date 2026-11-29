using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;
using MinerMouse.Player;
using MinerMouse.UI;

namespace MinerMouse.Tests;

public partial class MenuStage17Test : Node
{
    private const string TestSavePath = "user://stage17_menu_test.json";
    private bool _failed;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        SaveManager saveManager = GetNode<SaveManager>("/root/SaveManager");
        GameManager gameManager = GetNode<GameManager>("/root/GameManager");
        string originalSavePath = saveManager.SavePath;
        RemoveTestSave();
        saveManager.SavePath = TestSavePath;
        saveManager.ResetInMemory();
        saveManager.SaveSettings(new SettingsSaveData());

        Node2D gameRoot = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
        AddChild(gameRoot);
        await WaitForPhysicsFrames(3);

        PauseMenuController pauseMenu = gameRoot.GetNode<PauseMenuController>("UI/PauseMenu");
        SettingsPanelController pauseSettings = pauseMenu.GetNode<SettingsPanelController>("SettingsPanel");
        string sharedSettingsScenePath = pauseSettings.SceneFilePath;
        PlayerController player = gameRoot.GetNode<PlayerController>("World/Player");
        Check(!pauseMenu.Visible && pauseMenu.ProcessMode == ProcessModeEnum.Always,
            "PauseMenu starts hidden and remains processable while paused.");
        Check(pauseMenu.GetNode<Button>("%ResumeButton").Text == "继续" &&
            pauseMenu.GetNode<Button>("%SettingsButton").Text == "设置" &&
            pauseMenu.GetNode<Button>("%RestartButton").Text == "重新开始" &&
            pauseMenu.GetNode<Button>("%MainMenuButton").Text == "返回主菜单",
            "PauseMenu provides all four required actions.");

        Input.ActionPress("pause");
        await WaitForProcessFrames(1);
        Input.ActionRelease("pause");
        await WaitForProcessFrames(1);
        Check(pauseMenu.Visible && GetTree().Paused && gameManager.CurrentState == GameState.Paused,
            "ESC opens PauseMenu and pauses the game.");

        Vector2 pausedPosition = player.GlobalPosition;
        double pausedTime = gameManager.RunElapsedSeconds;
        Input.ActionPress("move_right");
        await WaitForPhysicsFrames(4);
        Input.ActionRelease("move_right");
        Check(player.GlobalPosition.IsEqualApprox(pausedPosition) &&
            Mathf.IsEqualApprox((float)gameManager.RunElapsedSeconds, (float)pausedTime),
            "Player movement and gameplay timing stop while paused.");

        pauseMenu.OpenSettings();
        Check(pauseSettings.Visible && GetTree().Paused, "Settings remain operable over the paused game.");
        pauseSettings.GetNode<HSlider>("%MasterSlider").Value = 70;
        pauseSettings.GetNode<HSlider>("%MusicSlider").Value = 45;
        pauseSettings.GetNode<HSlider>("%SfxSlider").Value = 25;
        pauseSettings.GetNode<CheckBox>("%FullscreenCheckBox").ButtonPressed = false;
        pauseSettings.ApplyAndClose();

        Check(!pauseSettings.Visible && pauseMenu.Visible && GetTree().Paused,
            "Applying settings returns to PauseMenu without resuming gameplay.");
        Check(Mathf.IsEqualApprox(saveManager.Data.Settings.MasterVolume, 0.7f) &&
            Mathf.IsEqualApprox(saveManager.Data.Settings.MusicVolume, 0.45f) &&
            Mathf.IsEqualApprox(saveManager.Data.Settings.SfxVolume, 0.25f) &&
            !saveManager.Data.Settings.Fullscreen,
            "All four settings are stored by the shared settings logic.");
        CheckBusVolume("Master", 0.7f);
        CheckBusVolume("Music", 0.45f);
        CheckBusVolume("SFX", 0.25f);

        saveManager.ResetInMemory();
        Check(saveManager.LoadGame() &&
            Mathf.IsEqualApprox(saveManager.Data.Settings.MusicVolume, 0.45f) &&
            Mathf.IsEqualApprox(saveManager.Data.Settings.SfxVolume, 0.25f),
            "Audio and display settings reload from user storage.");

        Input.ActionPress("pause");
        await WaitForProcessFrames(1);
        Input.ActionRelease("pause");
        await WaitForProcessFrames(1);
        Check(!pauseMenu.Visible && !GetTree().Paused && gameManager.CurrentState == GameState.Playing,
            "ESC resumes gameplay from PauseMenu.");

        gameRoot.QueueFree();
        await WaitForProcessFrames(2);
        Control mainMenu = GD.Load<PackedScene>("res://Scenes/Main/MainMenu.tscn").Instantiate<Control>();
        AddChild(mainMenu);
        await WaitForProcessFrames(1);
        SettingsPanelController mainSettings = mainMenu.GetNode<SettingsPanelController>("SettingsPanel");
        Check(mainMenu.GetNode<Button>("%StartButton").Text == "开始" &&
            mainMenu.GetNode<Button>("%SettingsButton").Text == "设置" &&
            mainMenu.GetNode<Button>("%AboutButton").Text == "关于" &&
            mainMenu.GetNode<Button>("%QuitButton").Text == "退出",
            "MainMenu provides the four required actions.");
        Check(mainMenu.GetNodeOrNull<Button>("%NewGameButton") is null &&
            mainMenu.GetNodeOrNull<Button>("%ContinueButton") is null,
            "MainMenu merges new and continue into a single start action.");
        Check(mainSettings.SceneFilePath == sharedSettingsScenePath &&
            mainSettings.SceneFilePath == "res://Scenes/UI/SettingsPanel.tscn",
            "MainMenu and PauseMenu instantiate the same SettingsPanel scene.");
        mainSettings.OpenPanel();
        Check(Mathf.IsEqualApprox((float)mainSettings.GetNode<HSlider>("%MasterSlider").Value, 70f),
            "Main-menu settings use the same saved values.");
        mainMenu.GetNode<Button>("%AboutButton").EmitSignal(Button.SignalName.Pressed);
        await WaitForProcessFrames(1);
        Check(mainMenu.GetNode<AboutPanelController>("%AboutPanel").Visible,
            "About opens the skinned game information panel.");

        mainMenu.QueueFree();
        await WaitForProcessFrames(1);
        RemoveTestSave();
        saveManager.SavePath = originalSavePath;
        saveManager.LoadGame();
        GetTree().Paused = false;
        GD.Print(_failed ? "MENU_STAGE_17_TEST_FAILED" : "MENU_STAGE_17_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    public override void _ExitTree()
    {
        Input.ActionRelease("pause");
        Input.ActionRelease("move_right");
        GetTree().Paused = false;
    }

    private void CheckBusVolume(string busName, float expectedLinear)
    {
        int index = AudioServer.GetBusIndex(busName);
        Check(index >= 0 && Mathf.IsEqualApprox(Mathf.DbToLinear(AudioServer.GetBusVolumeDb(index)), expectedLinear),
            $"{busName} bus receives the configured volume.");
    }

    private static void RemoveTestSave()
    {
        if (FileAccess.FileExists(TestSavePath))
        {
            DirAccess.RemoveAbsolute(ProjectSettings.GlobalizePath(TestSavePath));
        }
    }

    private async Task WaitForPhysicsFrames(int count)
    {
        for (int index = 0; index < count; index++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private async Task WaitForProcessFrames(int count)
    {
        for (int index = 0; index < count; index++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private void Check(bool condition, string message)
    {
        if (condition) return;
        _failed = true;
        GD.PushError(message);
    }
}
