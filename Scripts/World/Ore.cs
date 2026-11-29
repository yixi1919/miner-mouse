using Godot;
using MinerMouse.Autoload;
using MinerMouse.Economy;

namespace MinerMouse.World;

public partial class Ore : Destructible
{
    protected override void OnDestroyed()
    {
        GetNode<GameManager>("/root/GameManager").RecordOreDestroyed();
        int coinCount = GetNode<CoinDropper>("CoinDropper").SpawnDrops();
        GD.Print($"ORE_COIN_DROP: {Name} spawned {coinCount} coins.");
        base.OnDestroyed();
    }
}
