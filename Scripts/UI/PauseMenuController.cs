using Godot;
using MinerMouse.Autoload;

namespace MinerMouse.UI;

public partial class PauseMenuController : Control
{
    private static readonly StringName PauseAction = "pause";

    private GameManager _gameManager = null!;
    private SettingsPanelController _settingsPanel = null!;
    private Button _resumeButton = null!;
    private Button _settingsButton = null!;
    private Button _restartButton = null!;
    private Button _mainMenuButton = null!;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _gameManager = GetNode<GameManager>("/root/GameManager");
        _settingsPanel = GetNode<SettingsPanelController>("%SettingsPanel");
        _resumeButton = GetNode<Button>("%ResumeButton");
        _settingsButton = GetNode<Button>("%SettingsButton");
        _restartButton = GetNode<Button>("%RestartButton");
        _mainMenuButton = GetNode<Button>("%MainMenuButton");

        _resumeButton.Pressed += ResumeGame;
        _settingsButton.Pressed += OpenSettings;
        _restartButton.Pressed += RestartGame;
        _mainMenuButton.Pressed += ReturnToMainMenu;
        Visible = false;
    }

    public override void _ExitTree()
    {
        _resumeButton.Pressed -= ResumeGame;
        _settingsButton.Pressed -= OpenSettings;
        _restartButton.Pressed -= RestartGame;
        _mainMenuButton.Pressed -= ReturnToMainMenu;
    }

    public override void _Process(double delta)
    {
        if (!Input.IsActionJustPressed(PauseAction))
        {
            return;
        }

        if (_settingsPanel.Visible)
        {
            _settingsPanel.ApplyAndClose();
        }
        else if (Visible)
        {
            ResumeGame();
        }
        else if (_gameManager.CurrentState == GameState.Playing)
        {
            OpenMenu();
        }
    }

    public void OpenMenu()
    {
        Visible = true;
        _gameManager.SetState(GameState.Paused);
        GetTree().Paused = true;
    }

    public void ResumeGame()
    {
        _settingsPanel.Visible = false;
        Visible = false;
        GetTree().Paused = false;
        _gameManager.SetState(GameState.Playing);
    }

    public void OpenSettings()
    {
        _settingsPanel.OpenPanel();
    }

    public void RestartGame()
    {
        GetTree().Paused = false;
        GetNode<SceneRouter>("/root/SceneRouter").StartNewGame();
    }

    public void ReturnToMainMenu()
    {
        GetTree().Paused = false;
        GetNode<SceneRouter>("/root/SceneRouter").OpenMainMenu();
    }
}
