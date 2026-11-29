using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class MeleeAttackProfile : EnemyAttackProfile
{
    [Export] public NodePath HitboxPath { get; set; } = "MeleeHitbox";

    public override bool TryAttack(BaseEnemy attacker, Node2D target, float distance, Vector2 direction)
    {
        if (distance > attacker.Config!.AttackRange || !((MinerMouse.Combat.IDamageable)target).IsAlive)
            return false;

        Area2D? hitbox = attacker.GetNodeOrNull<Area2D>(HitboxPath);
        if (hitbox is null)
            return false;

        foreach (Node2D body in hitbox.GetOverlappingBodies())
        {
            if (body != target)
                continue;
            var damage = new DamageInfo(attacker.AttackDamage, target.GlobalPosition, direction, attacker);
            ((MinerMouse.Combat.IDamageable)target).TakeDamage(in damage);
            EnemyTrait.ApplyOnHit(attacker, target);
            return true;
        }
        return false;
    }
}
