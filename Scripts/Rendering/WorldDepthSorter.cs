using Godot;

namespace MinerMouse.Rendering;

[GlobalClass]
public partial class WorldDepthSorter : Node
{
    [Export] public NodePath TargetPath { get; set; } = "..";
    [Export] public NodePath SortOriginPath { get; set; } = "../SortAnchor";
    [Export] public bool UpdateContinuously { get; set; } = true;
    [Export(PropertyHint.Range, "0.1,100,0.1")] public float PixelsPerZLayer { get; set; } = 1f;
    [Export(PropertyHint.Range, "-4096,4096,1")] public int MinimumZIndex { get; set; } = 0;
    [Export(PropertyHint.Range, "-4096,4096,1")] public int MaximumZIndex { get; set; } = 3000;

    private Node2D _target = null!;
    private Node2D _sortOrigin = null!;

    public override void _Ready()
    {
        _target = GetNode<Node2D>(TargetPath);
        _sortOrigin = GetNode<Node2D>(SortOriginPath);
        _target.ZAsRelative = false;
        RefreshDepth();
        SetProcess(UpdateContinuously);
    }

    public override void _Process(double delta)
    {
        RefreshDepth();
    }

    public void RefreshDepth()
    {
        if (!IsInstanceValid(_target)) return;

        float layerSize = Mathf.Max(0.1f, PixelsPerZLayer);
        if (!IsInstanceValid(_sortOrigin)) return;
        float sortOriginY = _sortOrigin.GlobalPosition.Y;
        int depth = Mathf.RoundToInt(sortOriginY / layerSize);
        _target.ZIndex = Mathf.Clamp(depth, MinimumZIndex, MaximumZIndex);
    }
}
