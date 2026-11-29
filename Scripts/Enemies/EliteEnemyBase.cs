using Godot;
using MinerMouse.Economy;

namespace MinerMouse.Enemies;

public abstract partial class EliteEnemyBase : BaseEnemy
{
    protected override bool CountsAsElite => true;

    public override void Die()
    {
        if (IsDying)
        {
            return;
        }

        MagicParticlePickup? pickup = GetNodeOrNull<MagicParticleDropper>("MagicParticleDropper")?.SpawnDrop();
        GD.Print($"ELITE_MAGIC_DROP: {Name} dropped magic particle: {pickup is not null}.");
        base.Die();
    }
}
