using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class PoisonOnHitTrait : EnemyTrait
{
    [Export(PropertyHint.Range, "0,1000,1")]
    public float PoisonDamage { get; set; } = 3f;

    public override void OnHit(BaseEnemy owner, PlayerController target)
    {
        if (!target.IsAlive || PoisonDamage <= 0f)
        {
            return;
        }

        var damage = new DamageInfo(PoisonDamage, target.GlobalPosition, Vector2.Zero, owner);
        target.TakeDamage(in damage);
    }
}
