using Godot;
using MinerMouse.Autoload;

namespace MinerMouse.UI;

public partial class GameOverPanelController : Control
{
    private Button _restartButton = null!;
    private Button _mainMenuButton = null!;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _restartButton = GetNode<Button>("%RestartButton");
        _mainMenuButton = GetNode<Button>("%MainMenuButton");
        _restartButton.Pressed += RestartGame;
        _mainMenuButton.Pressed += ReturnToMainMenu;
        Visible = false;
    }

    public override void _ExitTree()
    {
        _restartButton.Pressed -= RestartGame;
        _mainMenuButton.Pressed -= ReturnToMainMenu;
    }

    public void ShowPanel()
    {
        Visible = true;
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
