using Godot;
using MinerMouse.Autoload;

namespace MinerMouse.UI;

public partial class VictoryPanelController : Control
{
    private Button _restartButton = null!;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _restartButton = GetNode<Button>("%RestartButton");
        _restartButton.Pressed += RestartGame;
        Visible = false;
    }

    public override void _ExitTree()
    {
        _restartButton.Pressed -= RestartGame;
    }

    public void ShowPanel()
    {
        Visible = true;
    }

    private void RestartGame()
    {
        GetTree().Paused = false;
        GetNode<SceneRouter>("/root/SceneRouter").StartNewGame();
    }
}
