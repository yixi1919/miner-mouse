using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class ExplosionAbility : EnemyAbility
{
    [Export(PropertyHint.Range, "1,500,1")]
    public float Radius { get; set; } = 80f;

    [Export(PropertyHint.Range, "0,10000,1")]
    public float Damage { get; set; } = 30f;

    [Export(PropertyHint.Range, "0,500,1")]
    public float TriggerDistance { get; set; } = 70f;

    public override bool TryActivate(BaseEnemy owner, Node2D target, float distance)
    {
        if (distance > TriggerDistance)
        {
            return false;
        }

        if (distance <= Radius && ((MinerMouse.Combat.IDamageable)target).IsAlive)
        {
            var damage = new DamageInfo(Damage, target.GlobalPosition, Vector2.Zero, owner);
            ((MinerMouse.Combat.IDamageable)target).TakeDamage(in damage);
            EnemyTrait.ApplyOnHit(owner, target);
        }

        owner.Die();
        return true;
    }
}
