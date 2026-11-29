using System.Collections.Generic;
using System.Text;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;
using MinerMouse.Economy;

namespace MinerMouse.UI;

public partial class ReadyPanelController : Control
{
    public const string FirstLevelScenePath = "res://Scenes/Gameplay/Levels/Region1.tscn";

    [Signal] public delegate void StartRequestedEventHandler(string levelScenePath);

    [Export] public NodePath TechTreePanelPath { get; set; } = "../TechTreePanel";
    [Export] public NodePath AttributesPanelPath { get; set; } = "../UpgradePanel";

    private TechTreePanelController _techTreePanel = null!;
    private UpgradePanelController _attributesPanel = null!;
    private Label _summaryLabel = null!;
    private Button _startButton = null!;
    private ScrollContainer _levelScroll = null!;
    private readonly List<Button> _levelButtons = new();
    private Texture2D _selectedFrame = null!;
    private Texture2D _normalFrame = null!;
    private GameManager _gameManager = null!;
    private string _selectedLevelScenePath = string.Empty;
    private bool _hasRoundResult;
    private RoundEndReason _lastReason;
    private RunStatistics _lastStatistics = null!;
    private readonly Dictionary<Control, MouseFilterEnum> _savedMouseFilters = new();

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _techTreePanel = GetNode<TechTreePanelController>(TechTreePanelPath);
        _attributesPanel = GetNode<UpgradePanelController>(AttributesPanelPath);
        _summaryLabel = GetNode<Label>("%SummaryLabel");
        _startButton = GetNode<Button>("%StartButton");
        _levelScroll = GetNode<ScrollContainer>("%LevelScroll");
        _gameManager = GetNode<GameManager>("/root/GameManager");
        _selectedFrame = GD.Load<Texture2D>("res://Art/UI/选关界面/关卡卡片外边框 选中.png");
        _normalFrame = GD.Load<Texture2D>("res://Art/UI/选关界面/关卡卡片外边框 未选中.png");
        for (int index = 0; index < LevelCatalog.Names.Length; index++)
        {
            int levelIndex = index;
            Button button = GetNode<Button>($"%Level{index}Button");
            _levelButtons.Add(button);
            button.Pressed += () => SelectLevel(levelIndex);
        }

        _startButton.Pressed += OnStartPressed;
        GetNode<Button>("%TechTreeButton").Pressed += OpenTechTree;
        GetNode<Button>("%AttributesButton").Pressed += OpenAttributes;
        GetNode<Button>("%MainMenuButton").Pressed += ReturnToMainMenu;
        _techTreePanel.Closed += ReturnFromChildPanel;
        _techTreePanel.ContinueRequested += ContinueSelectedRound;
        _attributesPanel.Closed += ReturnFromChildPanel;
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!Visible || _attributesPanel.Visible || inputEvent is not InputEventMouseButton { Pressed: true } mouse)
            return;
        Vector2 localPosition = _levelScroll.GetGlobalTransformWithCanvas().AffineInverse() * mouse.Position;
        if (!new Rect2(Vector2.Zero, _levelScroll.Size).HasPoint(localPosition)) return;
        int direction = mouse.ButtonIndex switch
        {
            MouseButton.WheelDown or MouseButton.WheelRight => 1,
            MouseButton.WheelUp or MouseButton.WheelLeft => -1,
            _ => 0
        };
        if (direction == 0) return;
        _levelScroll.ScrollHorizontal += Mathf.RoundToInt(direction * 180f * mouse.Factor);
        GetViewport().SetInputAsHandled();
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_techTreePanel)) _techTreePanel.Closed -= ReturnFromChildPanel;
        if (IsInstanceValid(_techTreePanel)) _techTreePanel.ContinueRequested -= ContinueSelectedRound;
        if (IsInstanceValid(_attributesPanel)) _attributesPanel.Closed -= ReturnFromChildPanel;
    }

    public void ShowInitial()
    {
        _hasRoundResult = false;
        RestorePreviousSelection();
        Visible = true;
    }

    public void ShowRoundResult(RoundEndReason reason, RunStatistics statistics)
    {
        _hasRoundResult = true;
        _lastReason = reason;
        _lastStatistics = statistics;
        RestorePreviousSelection(false);
        var text = new StringBuilder(reason switch
        {
            RoundEndReason.PlayerDefeated => "本局结束：HP 归零",
            RoundEndReason.TimeExpired => "本局结束：时间归零",
            RoundEndReason.BossDefeated => "本局结束：Boss 已击败",
            _ => "本局结束"
        });
        text.Append($"\n用时 {ResultsPanelController.FormatTime(statistics.ElapsedSeconds)}");
        for (int index = 0; index < GameManager.CurrencyTypeCount; index++)
        {
            var type = (CurrencyType)index;
            int amount = _gameManager.GetCurrency(type);
            if (amount > 0) text.Append($"\n{type.GetDisplayName()}: {amount}");
        }
        _summaryLabel.Text = text.ToString();
        Visible = true;
    }

    public void OpenTechTreeAfterRound()
    {
        if (!_hasRoundResult) return;
        Visible = false;
        _techTreePanel.OpenAfterRound();
    }

    private void OnStartPressed()
    {
        if (string.IsNullOrWhiteSpace(_selectedLevelScenePath)) return;
        EmitSignal(SignalName.StartRequested, _selectedLevelScenePath);
    }

    private void ContinueSelectedRound()
    {
        if (string.IsNullOrWhiteSpace(_selectedLevelScenePath))
        {
            ReturnFromChildPanel();
            return;
        }
        EmitSignal(SignalName.StartRequested, _selectedLevelScenePath);
    }

    private void SelectLevel(int index)
    {
        if (!_gameManager.SelectLevel(LevelCatalog.ScenePath(index))) return;
        RestorePreviousSelection();
        _levelScroll.EnsureControlVisible(_levelButtons[index]);
    }

    private void RestorePreviousSelection(bool updateSummary = true)
    {
        int selectedIndex = LevelCatalog.IndexOf(_gameManager.SelectedLevelScenePath);
        bool hasPreviousSelection = _gameManager.IsLevelUnlocked(selectedIndex);
        _selectedLevelScenePath = hasPreviousSelection ? LevelCatalog.ScenePath(selectedIndex) : string.Empty;
        for (int index = 0; index < _levelButtons.Count; index++)
        {
            Button button = _levelButtons[index];
            bool unlocked = _gameManager.IsLevelUnlocked(index);
            bool selected = hasPreviousSelection && selectedIndex == index;
            button.Disabled = !unlocked;
            button.SetPressedNoSignal(selected);
            button.GetNode<TextureRect>("Frame").Texture = selected ? _selectedFrame : _normalFrame;
            button.GetNode<ColorRect>("Shade").Visible = !unlocked;
            button.GetNode<TextureRect>("Lock").Visible = !unlocked;
            if (index == 6)
            {
                // Tint only the cover; keep the same frame silhouette as every other card.
                button.GetNode<TextureRect>("Artwork").SelfModulate = unlocked ? Colors.White : Colors.Black;
                button.GetNode<ColorRect>("Shade").Visible = false;
                button.GetNode<Label>("Name").Text = unlocked ? $"7 {LevelCatalog.Names[index]}" : "？？？";
            }
        }
        _startButton.Disabled = !hasPreviousSelection;
        if (updateSummary)
        {
            _summaryLabel.Text = string.Empty;
        }
    }

    private void OpenTechTree()
    {
        Visible = false;
        _techTreePanel.OpenFromPreparation();
    }

    private void OpenAttributes()
    {
        DisableMouseInputRecursively(this);
        _attributesPanel.OpenFromPreparation();
    }

    private void ReturnFromChildPanel()
    {
        RestoreMouseInput();
        if (_hasRoundResult) ShowRoundResult(_lastReason, _lastStatistics);
        else ShowInitial();
    }

    private void DisableMouseInputRecursively(Node node)
    {
        if (node is Control control)
        {
            _savedMouseFilters.TryAdd(control, control.MouseFilter);
            control.MouseFilter = MouseFilterEnum.Ignore;
        }
        foreach (Node child in node.GetChildren()) DisableMouseInputRecursively(child);
    }

    private void RestoreMouseInput()
    {
        foreach ((Control control, MouseFilterEnum mouseFilter) in _savedMouseFilters)
            if (IsInstanceValid(control)) control.MouseFilter = mouseFilter;
        _savedMouseFilters.Clear();
    }

    private void ReturnToMainMenu()
    {
        GetTree().Paused = false;
        GetNode<SceneRouter>("/root/SceneRouter").OpenMainMenu();
    }
}
