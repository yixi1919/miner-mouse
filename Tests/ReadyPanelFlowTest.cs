using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;
using MinerMouse.UI;

namespace MinerMouse.Tests;

public partial class ReadyPanelFlowTest : Node
{
    private bool _failed;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        GameManager gameManager = GetNode<GameManager>("/root/GameManager");
        gameManager.BeginGameplaySession();

        Node2D preparationRoot = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
        AddChild(preparationRoot);
        await Frames(2);
        ReadyPanelController firstReady = preparationRoot.GetNode<ReadyPanelController>("UI/ReadyPanel");
        Button firstCard = firstReady.GetNode<Button>("%Level0Button");
        Button startButton = firstReady.GetNode<Button>("%StartButton");
        Check(firstReady.Visible && !firstCard.ButtonPressed && startButton.Disabled &&
              string.IsNullOrEmpty(gameManager.SelectedLevelScenePath),
            "First preparation visit starts with no selected level.");

        firstCard.EmitSignal(Button.SignalName.Pressed);
        Check(firstCard.ButtonPressed && !startButton.Disabled &&
              gameManager.SelectedLevelScenePath == ReadyPanelController.FirstLevelScenePath,
            "Selecting a level enables start and stores the selection for this session.");

        preparationRoot.QueueFree();
        await Frames(2);
        GetTree().Paused = false;
        gameManager.SetState(GameState.Playing);

        Node2D runRoot = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
        AddChild(runRoot);
        await Frames(2);
        ReadyPanelController ready = runRoot.GetNode<ReadyPanelController>("UI/ReadyPanel");
        TechTreePanelController techTree = runRoot.GetNode<TechTreePanelController>("UI/TechTreePanel");
        gameManager.EndRound(RoundEndReason.TimeExpired);
        await Frames(1);
        Check(GetTree().Paused && !ready.Visible && !techTree.Visible,
            "Round end freezes the gameplay scene before showing preparation UI.");

        await ToSignal(GetTree().CreateTimer(0.55d, true, false, true), SceneTreeTimer.SignalName.Timeout);
        Check(techTree.Visible && !ready.Visible && techTree.GetNode<Button>("%ContinueButton").Visible,
            "A timed-out round opens the tech tree after the half-second freeze.");
        techTree.ClosePanel();
        Check(ready.Visible && ready.GetNode<Button>("%Level0Button").ButtonPressed,
            "Closing the automatic tech tree returns to preparation with the last level selected.");

        GD.Print(_failed ? "READY_PANEL_FLOW_TEST_FAILED" : "READY_PANEL_FLOW_TEST_PASSED");
        GetTree().Paused = false;
        GetTree().Quit(_failed ? 1 : 0);
    }

    public override void _ExitTree() => GetTree().Paused = false;

    private async Task Frames(int count)
    {
        for (int index = 0; index < count; index++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private void Check(bool condition, string message)
    {
        if (condition) return;
        _failed = true;
        GD.PushError(message);
    }
}
