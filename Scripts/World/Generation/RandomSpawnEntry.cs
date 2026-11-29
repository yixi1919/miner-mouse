using Godot;

namespace MinerMouse.World.Generation;

[GlobalClass]
public partial class RandomSpawnEntry : Resource
{
    [Export] public string DisplayName { get; set; } = string.Empty;
    [Export] public PackedScene? Scene { get; set; }
    [Export(PropertyHint.Range, "0,1000,0.1")] public float Weight { get; set; } = 1f;
    [Export] public bool IsRare { get; set; }
    [Export(PropertyHint.Range, "0,1000,1")] public int MaximumAlive { get; set; }
    [Export] public bool InitialSpawnOutsideView { get; set; }
    [Export(PropertyHint.Range, "0,20,1")] public int MinimumPlayerDistanceCells { get; set; } = 2;
    [Export(PropertyHint.Range, "0,10,1")] public int OutsideViewMarginCells { get; set; } = 1;
    [Export(PropertyHint.Range, "0,5,1")] public int ClearanceCells { get; set; }
    [Export(PropertyHint.Range, "0,3,1")] public int FootprintRadiusCells { get; set; }
}
