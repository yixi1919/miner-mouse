using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;

namespace MinerMouse.UI;

public partial class ResultsPanelController : Control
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

    public void ShowResults(RunStatistics statistics)
    {
        GetNode<Label>("%TimeValue").Text = FormatTime(statistics.ElapsedSeconds);
        GetNode<Label>("%CoinsValue").Text = statistics.CoinsEarned.ToString();
        GetNode<Label>("%MagicValue").Text = statistics.MagicParticlesEarned.ToString();
        GetNode<Label>("%NormalKillsValue").Text = statistics.NormalEnemiesKilled.ToString();
        GetNode<Label>("%EliteKillsValue").Text = statistics.ElitesKilled.ToString();
        GetNode<Label>("%OresValue").Text = statistics.OresDestroyed.ToString();
        GetNode<Label>("%CratesValue").Text = statistics.CratesDestroyed.ToString();
        GetNode<Label>("%ArrowsValue").Text = statistics.ArrowsUsed.ToString();
        GetNode<Label>("%GrenadesValue").Text = statistics.GrenadesUsed.ToString();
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

    public static string FormatTime(double seconds)
    {
        int totalCentiseconds = Mathf.Max(0, Mathf.FloorToInt(seconds * 100d));
        int minutes = totalCentiseconds / 6000;
        int remainingSeconds = totalCentiseconds / 100 % 60;
        int centiseconds = totalCentiseconds % 100;
        return $"{minutes:00}:{remainingSeconds:00}.{centiseconds:00}";
    }
}
