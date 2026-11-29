using Godot;
using MinerMouse.Upgrades;

namespace MinerMouse.UI;

[Tool]
public partial class TechNodeController : Control
{
    [Export]
    public TechDefinition? Definition
    {
        get => _definition;
        set
        {
            _definition = value;
            UpdateIcon();
        }
    }
    [Export] public string NodeId { get; set; } = string.Empty;
    [Export] public bool OverrideGroupId { get; set; }
    [Export] public int GroupId { get; set; }
    [Export(PropertyHint.Range, "-100000,100000,0.01,or_greater,or_less")]
    public float ValuePerLevel { get; set; }
    [Export(PropertyHint.Range, "0,999,1,or_greater")]
    public int MaxLevel { get; set; }
    [Export] public Godot.Collections.Array<NodePath> PrerequisiteTechNodes { get; set; } = new();
    [Export] public Godot.Collections.Array<NodePath> SubsequentTechNodes { get; set; } = new();

    public TechNodeState CurrentState { get; private set; } = TechNodeState.Locked;
    public bool LockVisible => _lockedMark.Visible;
    public string TechId => string.IsNullOrWhiteSpace(NodeId) ? Definition?.Id ?? string.Empty : NodeId.Trim();
    public int EffectiveMaxLevel => MaxLevel > 0 ? MaxLevel : Definition?.MaxLevel ?? 1;
    public int EffectiveGroupId => OverrideGroupId ? GroupId : Definition?.GroupId ?? 0;

    private TechTreePanelController? _panel;
    private TechDefinition? _definition;
    private TechSystem? _techSystem;
    private TextureRect _icon = null!;
    private TextureRect _unavailableOverlay = null!;
    private TextureRect _lockedMark = null!;
    private TextureRect _upgradeableMark = null!;
    private TextureRect _maxedMark = null!;
    private Panel _selectionBackdrop = null!;
    private Vector2 _restScale;
    private float _restRotation;
    private bool _hovered;
    private Tween? _feedbackTween;
    private Tween? _whiteFlashTween;
    private ShaderMaterial? _whiteFlash;
    private static readonly Shader ClickFlashShader = new() { Code = "shader_type canvas_item; uniform float flash = 0.0; varying vec4 tint; void vertex(){tint=COLOR;} void fragment(){vec4 c=texture(TEXTURE,UV); COLOR=vec4(mix(c.rgb,vec3(1.0),flash),c.a)*tint;}" };

    public override void _Ready()
    {
        AddToGroup("tech_node");
        MouseDefaultCursorShape = CursorShape.PointingHand;
        _icon = GetNode<TextureRect>("Icon");
        _unavailableOverlay = GetNode<TextureRect>("UnavailableOverlay");
        _lockedMark = GetNode<TextureRect>("LockedMark");
        _upgradeableMark = GetNode<TextureRect>("UpgradeableMark");
        _maxedMark = GetNode<TextureRect>("MaxedMark");
        _selectionBackdrop = GetNode<Panel>("SelectionBackdrop");
        UpdateIcon();
        if (Engine.IsEditorHint()) return;
        _restScale = Scale; _restRotation = Rotation;
        _whiteFlash = new ShaderMaterial { Shader = ClickFlashShader };
        foreach (Node child in GetChildren())
            if (child is TextureRect texture) texture.Material = _whiteFlash;
        PivotOffset = Size / 2;
        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
        VisibilityChanged += ResetInteraction;
    }

    public override void _ExitTree()
    {
        if (Engine.IsEditorHint()) return;
        MouseEntered -= OnMouseEntered;
        MouseExited -= OnMouseExited;
        VisibilityChanged -= ResetInteraction;
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton { Pressed: true } mouse) return;
        bool success;
        if (mouse.ButtonIndex == MouseButton.Left) success = _techSystem?.TryUpgrade(this) ?? false;
        else if (mouse.ButtonIndex == MouseButton.Right && Definition?.Kind == TechNodeKind.ExclusiveChoice)
            success = _techSystem?.TryToggleSelection(this) ?? false;
        else return;
        PlayClickFeedback(success, mouse.ButtonIndex == MouseButton.Left && success);
        AcceptEvent();
    }

    public void Configure(TechTreePanelController panel, TechSystem techSystem)
    {
        _panel = panel;
        _techSystem = techSystem;
    }

    public void RefreshVisual()
    {
        UpdateIcon();
        if (_techSystem is null || Definition is null) return;
        CurrentState = _techSystem.GetState(this);
        Visible = CurrentState != TechNodeState.HiddenGroup;
        bool locked = CurrentState is TechNodeState.HiddenGroup or TechNodeState.Locked;
        bool maxed = _techSystem.GetLevel(TechId) >= EffectiveMaxLevel;
        bool selected = CurrentState == TechNodeState.Selected;
        bool upgradeable = !locked && !maxed && _techSystem.CanAffordUpgrade(this);

        _icon.Modulate = Colors.White;
        _unavailableOverlay.Visible = locked || (!maxed && !selected && !upgradeable);
        _lockedMark.Visible = locked;
        _upgradeableMark.Visible = upgradeable;
        _maxedMark.Visible = maxed;
        _selectionBackdrop.Visible = selected;
    }

    private void OnMouseEntered()
    { _hovered = true; AnimateRest(); _panel?.ShowTooltipFor(this); }
    private void OnMouseExited()
    { _hovered = false; AnimateRest(); _panel?.HideTooltipFor(this); }
    private Tween NewFeedbackTween()
    {
        _feedbackTween?.Kill(); PivotOffset = Size / 2;
        _feedbackTween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
        return _feedbackTween;
    }
    private void AnimateRest()
    {
        var tween = NewFeedbackTween().SetParallel();
        tween.TweenProperty(this, "scale", _restScale * (_hovered ? 1.07f : 1), 0.13)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(this, "rotation", _restRotation + (_hovered ? 0.018f : 0), 0.13);
    }
    private void PlayClickFeedback(bool success, bool upgraded)
    {
        _whiteFlashTween?.Kill();
        _whiteFlash?.SetShaderParameter("flash", upgraded ? 1f : 0f);
        if (upgraded)
        {
            _whiteFlashTween = CreateTween().SetPauseMode(Tween.TweenPauseMode.Process);
            _whiteFlashTween.TweenInterval(0.04);
            _whiteFlashTween.TweenMethod(Callable.From<float>(amount => _whiteFlash?.SetShaderParameter("flash", amount)), 1f, 0f, 0.13);
        }
        var tween = NewFeedbackTween().SetParallel();
        tween.TweenProperty(this, "scale", _restScale * 0.94f, 0.055);
        tween.TweenProperty(this, "rotation", _restRotation - 0.035f, 0.055);
        tween.Chain().TweenProperty(this, "scale", _restScale * (success ? 1.14f : 1.02f), 0.11)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.Parallel().TweenProperty(this, "rotation", _restRotation + (success ? 0.035f : 0.055f), 0.11);
        tween.Chain().TweenProperty(this, "scale", _restScale * (_hovered ? 1.07f : 1), 0.13);
        tween.Parallel().TweenProperty(this, "rotation", _restRotation + (_hovered ? 0.018f : 0), 0.13);
    }
    private void ResetInteraction()
    {
        if (IsVisibleInTree()) return;
        _feedbackTween?.Kill(); _hovered = false;
        _whiteFlashTween?.Kill(); _whiteFlash?.SetShaderParameter("flash", 0f);
        Scale = _restScale; Rotation = _restRotation;
    }

    private void UpdateIcon()
    {
        if (!IsInsideTree() || Definition?.Icon is null) return;
        if (GetNodeOrNull<TextureRect>("Icon") is { } icon) icon.Texture = Definition.Icon;
    }
}
