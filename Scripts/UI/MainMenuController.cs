using Godot;
using MinerMouse.Autoload;

namespace MinerMouse.UI;

public partial class MainMenuController : Control
{
    private Button _startButton = null!;
    private Button _settingsButton = null!;
    private Button _aboutButton = null!;
    private Button _quitButton = null!;
    private SettingsPanelController _settingsPanel = null!;
    private AboutPanelController _aboutPanel = null!;
    private SaveManager _saveManager = null!;

    public override void _Ready()
    {
        _startButton = GetNode<Button>("%StartButton");
        _settingsButton = GetNode<Button>("%SettingsButton");
        _aboutButton = GetNode<Button>("%AboutButton");
        _quitButton = GetNode<Button>("%QuitButton");
        _settingsPanel = GetNode<SettingsPanelController>("%SettingsPanel");
        _aboutPanel = GetNode<AboutPanelController>("%AboutPanel");
        _saveManager = GetNode<SaveManager>("/root/SaveManager");

        _startButton.Pressed += OnStartPressed;
        _settingsButton.Pressed += OnSettingsPressed;
        _aboutButton.Pressed += OnAboutPressed;
        _quitButton.Pressed += OnQuitPressed;
        GetNode<GameManager>("/root/GameManager").SetState(GameState.MainMenu);
    }

    public override void _ExitTree()
    {
        _startButton.Pressed -= OnStartPressed;
        _settingsButton.Pressed -= OnSettingsPressed;
        _aboutButton.Pressed -= OnAboutPressed;
        _quitButton.Pressed -= OnQuitPressed;
    }

    private void OnStartPressed()
    {
        SceneRouter router = GetNode<SceneRouter>("/root/SceneRouter");
        if (_saveManager.HasSaveData && _saveManager.LoadGame())
        {
            router.ContinueGame();
            return;
        }

        router.StartNewGame();
    }

    private void OnSettingsPressed()
    {
        _settingsPanel.OpenPanel();
    }

    private void OnAboutPressed()
    {
        _aboutPanel.OpenPanel();
    }

    public override void _Process(double delta)
    {
        if (_settingsPanel.Visible && Input.IsActionJustPressed("pause"))
        {
            _settingsPanel.ApplyAndClose();
        }
    }

    private void OnQuitPressed()
    {
        GetTree().Quit();
    }

}
