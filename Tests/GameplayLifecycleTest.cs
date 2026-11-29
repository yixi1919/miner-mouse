using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Core;
using MinerMouse.Economy;
using MinerMouse.Player;
using MinerMouse.UI;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class GameplayLifecycleTest : Node
{
    private bool _failed;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        GameManager gameManager = GetNode<GameManager>("/root/GameManager");
        gameManager.BeginGameplaySession();
        Check(gameManager.CurrentState == GameState.Preparing && gameManager.ConsumePreparationRequest(),
            "A new gameplay session requests preparation instead of starting immediately.");
        gameManager.SetState(GameState.Playing);
        Check(gameManager.SelectLevel(ReadyPanelController.FirstLevelScenePath),
            "The first selectable card is bound to an existing level scene.");

        Node2D gameRoot = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
        AddChild(gameRoot);
        await Frames(3);

        GameRootController gameRootController = (GameRootController)gameRoot;
        ReadyPanelController readyPanel = gameRoot.GetNode<ReadyPanelController>("UI/ReadyPanel");
        TechTreePanelController techPanel = gameRoot.GetNode<TechTreePanelController>("UI/TechTreePanel");
        TechSystem techSystem = gameRoot.GetNode<TechSystem>("TechSystem");
        Check(gameManager.IsRunActive && gameManager.CurrentState == GameState.Playing,
            "Embedded gameplay begins a round for automated integration tests.");
        Node2D selectedLevel = gameRoot.GetNode<Node2D>("World/SelectedLevel");
        Check(selectedLevel.SceneFilePath == ReadyPanelController.FirstLevelScenePath &&
            selectedLevel.GetNodeOrNull("Player") is null,
            "GameRoot loads Level0 as the selected map and keeps player ownership at the game-root level.");
        Check(Mathf.IsEqualApprox((float)gameRootController.RoundDurationSeconds, 30f) &&
            gameManager.RemainingTimeSeconds <= 30d && gameManager.RemainingTimeSeconds > 29d,
            "A selected round starts with the new 30-second base duration.");
        Check(!readyPanel.Visible && gameRoot.GetNode<Label>("UI/HUD/MarginContainer/Stats/RemainingTimeLabel").Visible,
            "Gameplay hides preparation and exposes the remaining-time HUD.");
        Control leftHub = gameRoot.GetNode<Control>("UI/HUD/LeftStatus");
        Control rightHub = gameRoot.GetNode<Control>("UI/HUD/RightSlots");
        Check(leftHub.Visible && rightHub.Visible,
            "Both corner hubs are visible during gameplay.");
        PlayerController player = gameRoot.GetNode<PlayerController>("World/Player");
        Control healthFill = gameRoot.GetNode<Control>("UI/HUD/LeftStatus/HealthFillMask");
        Label healthValue = gameRoot.GetNode<Label>("UI/HUD/LeftStatus/HealthValue");
        float fullHealthWidth = healthFill.Size.X;
        var damage = new DamageInfo(20f, player.GlobalPosition, Vector2.Zero, null);
        player.TakeDamage(in damage);
        Check(healthFill.Size.X < fullHealthWidth &&
            Mathf.IsEqualApprox(healthFill.Size.X, 401f * player.CurrentHealth / player.MaxHealth) &&
            healthValue.Text == $"{player.CurrentHealth:0} / {player.MaxHealth:0}",
            "The red health bar and its text follow the player's actual health after damage.");
        Control timeFill = gameRoot.GetNode<Control>("UI/HUD/LeftStatus/TimeFillMask");
        Label timeValue = gameRoot.GetNode<Label>("UI/HUD/LeftStatus/TimeValue");
        Check(timeFill.Size.X > 400f && timeFill.Size.X <= 401f && timeValue.Text == "00:30",
            "The blue bar starts nearly full and displays the round's remaining time.");
        gameManager._Process(5d);
        Check(timeFill.Size.X < 401f && timeFill.Size.X > 0f && timeValue.Text == "00:25",
            "The blue bar shrinks as the round timer counts down.");

        gameManager.AddCurrency(CurrencyType.Coin, 4);
        gameManager.AddCurrency(CurrencyType.Gem, 7);
        gameManager._Process(gameManager.RemainingTimeSeconds + 1d);
        Check(gameManager.RemainingTimeSeconds == 0d && timeFill.Size.X == 0f &&
            gameManager.CurrentState == GameState.Preparing,
            "A depleted blue time bar ends the round.");
        await Frames(1);
        Check(GetTree().Paused && !readyPanel.Visible && !techPanel.Visible &&
              gameManager.CurrentState == GameState.Preparing,
            "Time expiry freezes the gameplay scene before preparation UI appears.");
        await ToSignal(GetTree().CreateTimer(0.55d, true, false, true), SceneTreeTimer.SignalName.Timeout);
        Check(techPanel.Visible && !readyPanel.Visible && techPanel.GetNode<Button>("%ContinueButton").Visible,
            "A completed round automatically opens the tech tree after the half-second hold.");
        Check(!leftHub.Visible && !rightHub.Visible,
            "Both corner hubs stay hidden over the tech tree.");
        techPanel.ClosePanel();
        Check(readyPanel.GetNode<PanelContainer>("Panel").AnchorLeft == 0f &&
            readyPanel.GetNode<PanelContainer>("Panel").AnchorRight == 1f &&
            readyPanel.GetNode<Button>("%Level0Button").ButtonPressed &&
            readyPanel.GetNode<Button>("%Level1Button").Disabled &&
            readyPanel.GetNode<Button>("%Level2Button").Disabled,
            "The enlarged level-selection layout uses the full screen with the first card selected and two locked cards.");
        Check(readyPanel.GetNode<Button>("%Level0Button").GetNodeOrNull("Number") is null &&
            readyPanel.GetNode<Button>("%Level1Button").GetNodeOrNull("Number") is null &&
            readyPanel.GetNode<Button>("%Level2Button").GetNodeOrNull("Number") is null,
            "Level cards no longer display the yellow number badges.");
        HBoxContainer actions = readyPanel.GetNode<HBoxContainer>("Panel/Margin/Content/Actions");
        Check(actions.GetChild(0).Name == "StartButton" &&
            actions.GetChild(1).Name == "TechTreeButton" &&
            actions.GetChild(2).Name == "AttributesButton" &&
            actions.GetChild(3).Name == "MainMenuButton" &&
            readyPanel.GetNodeOrNull("Panel/Margin/Content/Title") is null,
            "Preparation shows no panel-name heading and orders actions as start, tech, attributes, and main menu.");
        Check(readyPanel.GetNode<Label>("%SummaryLabel").Text.Contains("宝石: 7"),
            "Settlement reports independently configured currency balances.");

        readyPanel.GetNode<Button>("%TechTreeButton").EmitSignal(Button.SignalName.Pressed);
        await Frames(1);
        Check(techPanel.Visible && !readyPanel.Visible && GetTree().Paused,
            "Preparation opens the existing tech tree without resuming gameplay.");
        Check(techPanel.GetNode<Button>("%ExitButton").Text == "返回" &&
            techPanel.GetNode<Button>("%ExitButton").GetParent().Name == "BottomActions" &&
            !techPanel.GetNode<Button>("%ContinueButton").Visible,
            "A manually opened tech tree exposes only its fixed bottom exit button.");
        TechNodeController root = techPanel.GetTechNode("MouseSelf")!;
        root._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        Check(techSystem.GetLevel("MouseSelf") == 1 && gameManager.GetCurrency(CurrencyType.Coin) == 3 &&
            techSystem.IsGroupUnlocked(1),
            "MouseSelf spends one coin and unlocks the first technology region.");
        Check(Mathf.IsEqualApprox((float)gameRootController.EffectiveRoundDurationSeconds, 30f),
            "MouseSelf provides no direct player or round-duration benefit.");
        techPanel.GetNode<Button>("%ExitButton").EmitSignal(Button.SignalName.Pressed);
        Check(readyPanel.Visible && gameManager.CurrentState == GameState.Preparing && GetTree().Paused,
            "Closing a preparation child panel returns to preparation.");

        gameManager.BeginRun(gameRootController.EffectiveRoundDurationSeconds);
        Check(leftHub.Visible && rightHub.Visible,
            "Both corner hubs reappear when gameplay resumes.");
        Check(gameManager.GetCurrency(CurrencyType.Coin) == 0 && gameManager.GetCurrency(CurrencyType.Gem) == 0,
            "Starting the next round clears every previous-round currency.");
        Check(GetNode<SaveManager>("/root/SaveManager").Data.TechNodeLevels.GetValueOrDefault("MouseSelf") == 1,
            "Purchased permanent tech persists independently of the current gameplay session.");
        Check(Mathf.IsEqualApprox((float)gameManager.RemainingTimeSeconds, 30f),
            "The next round keeps the base duration because MouseSelf has no stat bonus.");

        GetTree().Paused = false;
        GD.Print(_failed ? "GAMEPLAY_LIFECYCLE_TEST_FAILED" : "GAMEPLAY_LIFECYCLE_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    public override void _ExitTree() => GetTree().Paused = false;

    private async Task Frames(int count)
    {
        for (int index = 0; index < count; index++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private void Check(bool condition, string message)
    {
        if (condition) return;
        _failed = true;
        GD.PushError(message);
    }
}
