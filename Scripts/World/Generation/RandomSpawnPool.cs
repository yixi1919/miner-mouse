using Godot;

namespace MinerMouse.World.Generation;

[GlobalClass]
public partial class RandomSpawnPool : Resource
{
    [Export] public RandomSpawnKind Kind { get; set; }
    [Export(PropertyHint.Range, "0,1000,1")] public int InitialCount { get; set; }
    [Export(PropertyHint.Range, "0,600,0.1")] public float SpawnRatePerMinute { get; set; }
    [Export(PropertyHint.Range, "0,1000,1")] public int MaximumAlive { get; set; }
    [Export(PropertyHint.Range, "0,1,0.01")] public float BaseRareSpawnChance { get; set; }
    [Export] public Godot.Collections.Array<RandomSpawnEntry> Entries { get; set; } = new();
}
