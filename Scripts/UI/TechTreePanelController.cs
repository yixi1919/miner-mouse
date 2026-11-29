using System.Collections.Generic;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Economy;
using MinerMouse.Upgrades;

namespace MinerMouse.UI;

public partial class TechTreePanelController : Control
{
    [Signal] public delegate void ClosedEventHandler();
    [Signal] public delegate void ContinueRequestedEventHandler();
    private static readonly StringName ToggleTechTreeAction = "toggle_tech_tree";

    [Export] public NodePath TechSystemPath { get; set; } = "../../TechSystem";
    [Export(PropertyHint.Range, "0.01,0.5,0.001")] public float MinimumZoom { get; set; } = 0.164f;
    [Export(PropertyHint.Range, "0.01,0.5,0.01")] public float DefaultZoom { get; set; } = 0.5f;
    [Export(PropertyHint.Range, "0.01,0.5,0.01")] public float MaximumZoom { get; set; } = 0.5f;
    [Export(PropertyHint.Range, "0.001,0.5,0.001")] public float MouseWheelZoomStep { get; set; } = 0.048f;
    [Export(PropertyHint.Range, "0.1,3,0.1")] public float GamepadZoomSpeed { get; set; } = 0.8f;
    [Export(PropertyHint.Range, "0.05,0.95,0.05")] public float GamepadDeadzone { get; set; } = 0.25f;

    public float CurrentZoom { get; private set; }
    public Vector2 CanvasPosition => _canvas.Position;
    public IReadOnlyList<TechNodeController> TechNodes => _nodes;

    private readonly List<TechNodeController> _nodes = new();
    private readonly Label[] _resourceLabels = new Label[GameManager.CurrencyTypeCount];
    private GameManager _gameManager = null!;
    private SaveManager _saveManager = null!;
    private TechSystem _techSystem = null!;
    private Control _editorCanvas = null!;
    private Control _viewport = null!;
    private Control _canvas = null!;
    private Control _nodesRoot = null!;
    private TechConnectionLayer _connectionLayer = null!;
    private PanelContainer _tooltip = null!;
    private Label _tooltipTitle = null!;
    private Label _tooltipDescription = null!;
    private Button _exitButton = null!;
    private Button _continueButton = null!;
    private HBoxContainer _resourceList = null!;
    private TechNodeController? _tooltipOwner;
    private TechNodeController? _rootNode;
    private bool _dragging;
    private GameState _returnState = GameState.Playing;
    private static Vector2? _sessionCanvasPosition;
    private static float _sessionZoom;
    private bool _viewInitialized;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _gameManager = GetNode<GameManager>("/root/GameManager");
        _saveManager = GetNode<SaveManager>("/root/SaveManager");
        _techSystem = GetNode<TechSystem>(TechSystemPath);
        _viewport = GetNode<Control>("%TreeViewport");
        _canvas = GetNode<Control>("%Canvas");
        _nodesRoot = GetNode<Control>("%TechNodes");
        _connectionLayer = GetNode<TechConnectionLayer>("%Connections");
        _editorCanvas = GetNode<Control>("TechTreeEditorCanvas");
        _tooltip = GetNode<PanelContainer>("%TooltipPanel");
        _tooltipTitle = GetNode<Label>("%TooltipTitle");
        _tooltipDescription = GetNode<Label>("%TooltipDescription");
        _exitButton = GetNode<Button>("%ExitButton");
        _continueButton = GetNode<Button>("%ContinueButton");
        _resourceList = GetNode<HBoxContainer>("%ResourceList");
        _exitButton.Pressed += ClosePanel;
        _continueButton.Pressed += ContinueRound;
        if (OS.HasFeature("editor")) CreateEditorDebugButtons();
        CreateResourceIndicators();

        foreach (Node child in _nodesRoot.FindChildren("*", "", true, false))
        {
            if (child is not TechNodeController node) continue;
            _nodes.Add(node);
            node.Configure(this, _techSystem);
            if (node.Definition?.StartsAvailable == true && _rootNode is null) _rootNode = node;
        }
        _techSystem.RegisterNodes(_nodes);
        _techSystem.TechNodeChanged += OnTechNodeChanged;
        _techSystem.TechGroupChanged += OnTechGroupChanged;
        _editorCanvas.Visible = Engine.IsEditorHint();
        _viewport.ClipContents = !Engine.IsEditorHint();
        _gameManager.CurrencyChanged += OnCurrencyChanged;
        _viewport.GuiInput += HandleViewportInput;
        _connectionLayer.SetNodes(_nodes);
        RefreshAllNodes();
        _tooltip.Visible = false;
        Visible = false;
    }

    public override void _ExitTree()
    {
        RememberView();
        if (IsInstanceValid(_techSystem))
        {
            _techSystem.TechNodeChanged -= OnTechNodeChanged;
            _techSystem.TechGroupChanged -= OnTechGroupChanged;
        }
        if (IsInstanceValid(_gameManager)) _gameManager.CurrencyChanged -= OnCurrencyChanged;
        if (IsInstanceValid(_viewport)) _viewport.GuiInput -= HandleViewportInput;
        if (IsInstanceValid(_exitButton)) _exitButton.Pressed -= ClosePanel;
        if (IsInstanceValid(_continueButton)) _continueButton.Pressed -= ContinueRound;
    }

    public override void _Process(double delta)
    {
        if (Input.IsActionJustPressed(ToggleTechTreeAction))
        {
            if (Visible) ClosePanel();
            else if (_gameManager.CurrentState == GameState.Playing) OpenPanel();
        }

        if (!Visible) return;
        float axis = Input.GetJoyAxis(0, JoyAxis.RightY);
        if (Mathf.Abs(axis) >= GamepadDeadzone)
        {
            float direction = _saveManager.Data.Settings.TechTreeZoomInverted ? -axis : axis;
            ApplyZoomDelta(direction * GamepadZoomSpeed * (float)delta, _viewport.Size * 0.5f);
        }
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        HandleViewportInput(inputEvent);
    }

    private void HandleViewportInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseButton mouse)
        {
            if (mouse.ButtonIndex is MouseButton.WheelDown or MouseButton.WheelUp && mouse.Pressed)
            {
                float direction = mouse.ButtonIndex == MouseButton.WheelUp ? 1f : -1f;
                if (_saveManager.Data.Settings.TechTreeZoomInverted) direction *= -1f;
                ApplyZoomDelta(direction * MouseWheelZoomStep, mouse.Position);
                AcceptEvent();
                return;
            }
            if (mouse.ButtonIndex == MouseButton.Left)
            {
                _dragging = mouse.Pressed && CurrentZoom > MinimumZoom + 0.001f;
                AcceptEvent();
            }
        }
        else if (inputEvent is InputEventMouseMotion motion && _dragging)
        {
            _canvas.Position += motion.Relative;
            AcceptEvent();
        }
    }

    public void OpenPanel()
    {
        _returnState = GameState.Playing;
        OpenInternal(false);
    }

    public void OpenFromPreparation()
    {
        _returnState = GameState.Preparing;
        OpenInternal(false);
    }

    public void OpenAfterRound()
    {
        _returnState = GameState.Preparing;
        OpenInternal(true);
    }

    private void OpenInternal(bool showContinue)
    {
        _continueButton.Visible = showContinue;
        Visible = true;
        if (!_viewInitialized)
        {
            if (_sessionCanvasPosition is { } position)
            {
                CurrentZoom = Mathf.Clamp(_sessionZoom, MinimumZoom, MaximumZoom);
                _canvas.Scale = Vector2.One * CurrentZoom;
                _canvas.Position = position;
                _viewInitialized = true;
            }
            else ResetView();
        }
        _dragging = false;
        RefreshAllNodes();
        _connectionLayer.RebuildStaticLines();
        _gameManager.SetState(GameState.Paused);
        GetTree().Paused = true;
    }

    public void ClosePanel()
    {
        RememberView();
        _dragging = false;
        _tooltip.Visible = false;
        Visible = false;
        _gameManager.SetState(_returnState);
        GetTree().Paused = _returnState != GameState.Playing;
        EmitSignal(SignalName.Closed);
    }

    private void ContinueRound()
    {
        if (!_continueButton.Visible) return;
        RememberView();
        _dragging = false;
        _tooltip.Visible = false;
        Visible = false;
        EmitSignal(SignalName.ContinueRequested);
    }

    public void ResetView()
    {
        _viewInitialized = true;
        CurrentZoom = Mathf.Clamp(DefaultZoom, MinimumZoom, MaximumZoom);
        _canvas.Scale = Vector2.One * CurrentZoom;
        Vector2 rootCenter = _rootNode is null ? Vector2.Zero : _rootNode.Position + _rootNode.Size * 0.5f;
        _canvas.Position = _viewport.Size * 0.5f - rootCenter * CurrentZoom;
        _dragging = false;
    }

    private void RememberView()
    {
        if (!_viewInitialized || !IsInstanceValid(_canvas)) return;
        _sessionCanvasPosition = _canvas.Position;
        _sessionZoom = CurrentZoom;
    }

    public void ApplyZoomDelta(float delta, Vector2 focusPosition)
    {
        float previous = CurrentZoom;
        float next = Mathf.Clamp(previous + delta, MinimumZoom, MaximumZoom);
        if (Mathf.IsEqualApprox(previous, next)) return;
        float ratio = next / previous;
        _canvas.Position = focusPosition - (focusPosition - _canvas.Position) * ratio;
        CurrentZoom = next;
        _canvas.Scale = Vector2.One * CurrentZoom;
        if (CurrentZoom <= MinimumZoom + 0.001f) _dragging = false;
    }

    public void ShowTooltipFor(TechNodeController node)
    {
        if (!node.Visible || node.Definition is null) return;
        _tooltipOwner = node;
        int level = _techSystem.GetLevel(node.TechId);
        if (node.Definition.Kind == TechNodeKind.ExclusiveChoice)
        {
            string category=node.Definition.ChoiceCategory==TechChoiceCategory.DropItem?"掉落道具":"可选技能";
            _tooltipTitle.Text = $"{node.Definition.Title}（{category}，{level}/{node.EffectiveMaxLevel}）";
            string controls = node.Definition.ChoiceCategory == TechChoiceCategory.DropItem
                ? "操作：左键解锁或升级；解锁后右键装备，再次右键取消。道具同时只能装备一个。"
                : "操作：左键解锁或升级；解锁后右键装备，再次右键取消。技能同时只能装备一个。";
            _tooltipDescription.Text = $"{node.Definition.Description}\n\n{controls}";
            _tooltipDescription.Text += level==0 ? $"\n解锁消耗：{node.Definition.GetCost(0,node.EffectiveMaxLevel)} {node.Definition.CostCurrency.GetDisplayName()}"
                : node.CurrentState==TechNodeState.Selected ? "\n当前已装备，再次右键可取消。" : "\n已解锁，当前未装备。";
            if (_gameManager.IsRunActive)_tooltipDescription.Text+="\n局内不能更换装备。";
        }
        else
        {
            _tooltipTitle.Text = node.Definition.Kind == TechNodeKind.NextRoundBoost
                ? $"{node.Definition.Title}（单局强化，{level}/{node.EffectiveMaxLevel}）"
                : $"{node.Definition.Title} ({level}/{node.EffectiveMaxLevel})";
            _tooltipDescription.Text = level >= node.EffectiveMaxLevel
            ? $"{node.Definition.Description}\n\n已达到最高等级"
            : $"{node.Definition.Description}\n\n下一级需要：{node.Definition.GetCost(level, node.EffectiveMaxLevel)} " +
              GetCurrencyDisplayName(node.Definition.CostCurrency);
            if (node.Definition.Kind == TechNodeKind.NextRoundBoost)
                _tooltipDescription.Text += "\n仅下一局生效，本局结束后归零。";
            if (!Mathf.IsZeroApprox(node.ValuePerLevel))
                _tooltipDescription.Text += $"\n每点效果：{node.ValuePerLevel:+0.##;-0.##} ";
        }
        Rect2 displayedNodeRect = node.GetGlobalRect();
        Vector2 viewportSize = GetViewportRect().Size;
        bool placeOnLeft = displayedNodeRect.GetCenter().X >= viewportSize.X * (2f / 3f);
        float tooltipX = placeOnLeft
            ? displayedNodeRect.Position.X - _tooltip.Size.X - 7f
            : displayedNodeRect.End.X + 7f;
        _tooltip.Position = new Vector2(tooltipX, node.GlobalPosition.Y).Clamp(
            Vector2.Zero, (viewportSize - _tooltip.Size).Max(Vector2.Zero));
        _tooltip.Visible = true;
    }

    public void HideTooltipFor(TechNodeController node)
    {
        if (_tooltipOwner != node) return;
        _tooltipOwner = null;
        _tooltip.Visible = false;
    }

    public TechNodeController? GetTechNode(string id) => _techSystem.GetNodeById(id);

    private void RefreshAllNodes()
    {
        foreach (TechNodeController node in _nodes) node.RefreshVisual();
        _connectionLayer.RefreshVisibility();
        if (_tooltipOwner is { Visible: true }) ShowTooltipFor(_tooltipOwner);
        else _tooltip.Visible = false;
    }

    private void OnTechNodeChanged(string techId, int level, int state) => RefreshAllNodes();
    private void OnTechGroupChanged(int groupId, bool unlocked) => RefreshAllNodes();
    private void OnCurrencyChanged(int currencyType, int currentAmount)
    {
        if (currencyType >= 0 && currencyType < _resourceLabels.Length &&
            IsInstanceValid(_resourceLabels[currencyType]))
        {
            _resourceLabels[currencyType].Text = currentAmount.ToString();
        }
        RefreshAllNodes();
    }

    private void CreateResourceIndicators()
    {
        for (int index = 0; index < GameManager.CurrencyTypeCount; index++)
        {
            var item = new HBoxContainer { CustomMinimumSize = new Vector2(105f, 0f) };
            item.AddThemeConstantOverride("separation", 6);
            var icon = new TextureRect
            {
                CustomMinimumSize = new Vector2(28f, 28f),
                Texture = GD.Load<Texture2D>($"res://Art/UI/Resources/{(CurrencyType)index}.png"),
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                MouseFilter = MouseFilterEnum.Ignore,
                TooltipText = GetCurrencyDisplayName((CurrencyType)index)
            };
            var nameLabel = new Label { Text = $"{((CurrencyType)index).GetDisplayName()}:" };
            var amountLabel = new Label { Text = _gameManager.GetCurrency((CurrencyType)index).ToString() };
            nameLabel.AddThemeFontSizeOverride("font_size", 22);
            amountLabel.AddThemeFontSizeOverride("font_size", 22);
            item.AddChild(icon);
            item.AddChild(nameLabel);
            item.AddChild(amountLabel);
            _resourceList.AddChild(item);
            _resourceLabels[index] = amountLabel;
        }
    }

    private static string GetCurrencyDisplayName(CurrencyType currency) => currency.GetDisplayName();

    private void CreateEditorDebugButtons()
    {
        var actions = new HBoxContainer
        {
            Name = "EditorDebugActions",
            ZIndex = 120,
            MouseFilter = MouseFilterEnum.Stop
        };
        actions.AddThemeConstantOverride("separation", 12);
        var reset = new Button { Text = "调试：重置科技树", CustomMinimumSize = new Vector2(180f, 42f) };
        reset.Pressed += () => _techSystem.ResetAllTech();
        var resources = new Button { Text = "调试：增加资源", CustomMinimumSize = new Vector2(180f, 42f) };
        resources.Pressed += () =>
        {
            _gameManager.AddCurrency(CurrencyType.Coin, 1_000_000);
            _gameManager.AddCurrency(CurrencyType.Gem, 10_000);
            _gameManager.AddCurrency(CurrencyType.MagicParticle, 10_000);
        };
        actions.AddChild(reset);
        actions.AddChild(resources);
        AddChild(actions);
        actions.Position = new Vector2(24f, 82f);
    }

}
