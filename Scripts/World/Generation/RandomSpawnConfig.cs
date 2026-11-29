using Godot;

namespace MinerMouse.World.Generation;

[GlobalClass]
public partial class RandomSpawnConfig : Resource
{
    [Export] public Godot.Collections.Array<RandomSpawnPool> Pools { get; set; } = new();
    [Export(PropertyHint.Range, "1,1000,1")] public int PositionSearchAttempts { get; set; } = 100;
    [Export] public ulong RandomSeed { get; set; }
    [Export(PropertyHint.Range, "0,7,1")] public int RegionId { get; set; }
}
