using Godot;

namespace MinerMouse.World.Grid;

[GlobalClass]
public partial class SharedGridConfig : Resource
{
    [Export(PropertyHint.Range, "1,512,1")]
    public int CellSize { get; set; } = 70;

    [Export]
    public Vector2 WorldSize { get; set; } = new(3000f, 2000f);

    [Export]
    public Vector2 WorldOrigin { get; set; } = Vector2.Zero;

    [Export(PropertyHint.Range, "1,255,1")]
    public int DefaultTraversalCost { get; set; } = 1;

    [Export]
    public bool AllowDiagonalFlow { get; set; } = true;
}
