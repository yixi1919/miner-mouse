using Godot;
using MinerMouse.Autoload;
using MinerMouse.Enemies;
using MinerMouse.Player;
using MinerMouse.UI;
using MinerMouse.Upgrades;
using MinerMouse.Rendering;

namespace MinerMouse.Core;

public partial class GameRootController : Node2D
{
    [Export]
    public NodePath MapPath { get; set; } = "World/Level1";

    [Export]
    public NodePath PlayerPath { get; set; } = "World/Player";

    [Export]
    public NodePath GameOverPanelPath { get; set; } = "UI/GameOverPanel";

    [Export]
    public NodePath BossPath { get; set; } = new();

    [Export(PropertyHint.Range, "2,6,1")]
    public int BossUnlocksTechGroupId { get; set; } = 2;

    [Export]
    public NodePath ResultsPanelPath { get; set; } = "UI/ResultsPanel";

    [Export]
    public NodePath ReadyPanelPath { get; set; } = "UI/ReadyPanel";

    [Export(PropertyHint.Range, "10,3600,1")]
    public double RoundDurationSeconds { get; set; } = 30d;

    public double EffectiveRoundDurationSeconds =>
        RoundDurationSeconds + (_techSystem?.GetRoundDurationBonusSeconds() ?? 0d);

    private PlayerController _player = null!;
    private GameOverPanelController _gameOverPanel = null!;
    private BossBase? _boss;
    private ResultsPanelController _resultsPanel = null!;
    private ReadyPanelController _readyPanel = null!;
    private GameManager _gameManager = null!;
    private TechSystem _techSystem = null!;
    private bool _roundEndTransitionActive;

    public override void _Ready()
    {
        _gameManager = GetNode<GameManager>("/root/GameManager");
        Node2D map = ResolveSelectedMap();
        _player = GetNode<PlayerController>(PlayerPath);
        _gameOverPanel = GetNode<GameOverPanelController>(GameOverPanelPath);
        _boss = BossPath.IsEmpty ? null : GetNodeOrNull<BossBase>(BossPath);
        _resultsPanel = GetNode<ResultsPanelController>(ResultsPanelPath);
        _readyPanel = GetNode<ReadyPanelController>(ReadyPanelPath);
        _techSystem = GetNode<TechSystem>("TechSystem");
        Marker2D playerSpawn = map.GetNode<Marker2D>("%PlayerSpawn");

        _player.GlobalPosition = playerSpawn.GlobalPosition;
        if (_player.GetNodeOrNull<PlayerCameraController>("Camera2D") is { } camera)
        {
            camera.ApplyCameraBounds();
            camera.ResetSmoothing();
            camera.ForceUpdateScroll();
        }
        _player.Died += OnPlayerDied;
        _readyPanel.StartRequested += StartSelectedRound;
        _gameManager.RoundEnded += OnRoundEnded;
        if (_boss is not null)
        {
            _boss.FightStarted += OnBossFightStarted;
            _boss.Died += OnBossDied;
        }

        bool preparationRequested = _gameManager.ConsumePreparationRequest();
        bool embeddedGameplayScene = GetTree().CurrentScene != this;
        if (!preparationRequested && (_gameManager.CurrentState == GameState.Playing || embeddedGameplayScene))
        {
            _readyPanel.Visible = false;
            _gameManager.BeginRun(EffectiveRoundDurationSeconds);
            GetTree().Paused = false;
            AddChild(new RoundOpeningTransition { Name = "RoundOpeningTransition" });
        }
        else
        {
            _gameManager.EnterPreparation();
            _readyPanel.ShowInitial();
            GetTree().Paused = true;
        }
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_player))
        {
            _player.Died -= OnPlayerDied;
        }
        if (IsInstanceValid(_boss))
        {
            _boss.FightStarted -= OnBossFightStarted;
            _boss.Died -= OnBossDied;
        }
        if (IsInstanceValid(_readyPanel)) _readyPanel.StartRequested -= StartSelectedRound;
        if (IsInstanceValid(_gameManager)) _gameManager.RoundEnded -= OnRoundEnded;
    }

    private void OnPlayerDied()
    {
        _gameManager.FinishBossFight();
        _gameManager.EndRound(RoundEndReason.PlayerDefeated);
    }

    private void OnBossFightStarted()
    {
        _gameManager.BeginBossFight();
    }

    private void OnBossDied()
    {
        int levelIndex = LevelCatalog.IndexOf(_gameManager.SelectedLevelScenePath);
        if (levelIndex < 0) _techSystem.UnlockBossGroup(BossUnlocksTechGroupId);
        else if (levelIndex < 5) _techSystem.UnlockBossGroup(levelIndex + 2);
        _gameManager.UnlockNextLevel();
        double bossTime = _gameManager.FinishBossFight();
        RunStatistics statistics = _gameManager.GetRunStatistics();
        GetNode<SaveManager>("/root/SaveManager").RecordVictory(
            statistics.ElapsedSeconds,
            statistics.CoinsEarned,
            bossTime);
        _gameManager.EndRound(RoundEndReason.BossDefeated);
    }

    private async void OnRoundEnded(int reasonValue)
    {
        if (_roundEndTransitionActive) return;
        _roundEndTransitionActive = true;
        GetTree().Paused = true;
        RoundEndReason reason = (RoundEndReason)reasonValue;
        RunStatistics statistics = _gameManager.GetRunStatistics();

        if (reason is RoundEndReason.PlayerDefeated or RoundEndReason.TimeExpired)
        {
            await ToSignal(GetTree().CreateTimer(0.5d, true, false, true), SceneTreeTimer.SignalName.Timeout);
            if (!IsInsideTree() || !IsInstanceValid(_readyPanel)) return;
        }

        _readyPanel.ShowRoundResult(reason, statistics);
        if (reason is RoundEndReason.PlayerDefeated or RoundEndReason.TimeExpired)
        {
            _readyPanel.OpenTechTreeAfterRound();
        }
        _roundEndTransitionActive = false;
    }

    private void StartSelectedRound(string levelScenePath)
    {
        if (!_gameManager.SelectLevel(levelScenePath)) return;
        GetTree().Paused = false;
        string gameplayScenePath = SceneFilePath;
        if (string.IsNullOrWhiteSpace(gameplayScenePath))
        {
            GD.PushError("GameRoot must be saved as a scene before a fresh round can start.");
            GetTree().Paused = true;
            return;
        }

        GetNode<SceneRouter>("/root/SceneRouter").ReloadGameplayScene(gameplayScenePath);
    }

    private Node2D ResolveSelectedMap()
    {
        if (string.IsNullOrWhiteSpace(_gameManager.SelectedLevelScenePath))
            return GetNode<Node2D>(MapPath);

        PackedScene? levelScene = GD.Load<PackedScene>(_gameManager.SelectedLevelScenePath);
        if (levelScene is null)
        {
            GD.PushError($"Failed to load selected level '{_gameManager.SelectedLevelScenePath}'.");
            return GetNode<Node2D>(MapPath);
        }

        Node2D world = GetNode<Node2D>("World");
        Node2D previousMap = GetNode<Node2D>(MapPath);
        world.RemoveChild(previousMap);
        previousMap.QueueFree();

        Node2D selectedMap = levelScene.Instantiate<Node2D>();
        if (selectedMap.GetNodeOrNull<PlayerController>("Player") is { } embeddedPlayer)
        {
            selectedMap.RemoveChild(embeddedPlayer);
            embeddedPlayer.QueueFree();
        }
        selectedMap.Name = "SelectedLevel";
        world.AddChild(selectedMap);
        return selectedMap;
    }
}
