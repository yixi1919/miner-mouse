using Godot;
using MinerMouse.Autoload;
using MinerMouse.Economy;

namespace MinerMouse.World;

public partial class Crate : Destructible
{
    protected override void OnDestroyed()
    {
        GetNode<GameManager>("/root/GameManager").RecordCrateDestroyed();
        int coinCount = GetNode<CoinDropper>("CoinDropper").SpawnDrops();
        bool droppedArrows = GetNode<ArrowAmmoDropper>("ArrowAmmoDropper").TrySpawnDrop();
        bool droppedGrenade = GetNode<GrenadeAmmoDropper>("GrenadeAmmoDropper").TrySpawnDrop();
        GD.Print($"CRATE_COIN_DROP: {Name} spawned {coinCount} coins.");
        GD.Print($"CRATE_ARROW_DROP: {Name} dropped arrows: {droppedArrows}.");
        GD.Print($"CRATE_GRENADE_DROP: {Name} dropped grenade: {droppedGrenade}.");
        base.OnDestroyed();
    }
}
