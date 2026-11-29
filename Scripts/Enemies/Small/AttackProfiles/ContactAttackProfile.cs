using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class ContactAttackProfile : EnemyAttackProfile
{
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float DamageMultiplier { get; set; } = 1f;

    public override bool TryAttack(
        BaseEnemy attacker,
        Node2D target,
        float distance,
        Vector2 direction)
    {
        if (!((MinerMouse.Combat.IDamageable)target).IsAlive || attacker.AttackDamage <= 0f || distance > attacker.Config!.AttackRange)
        {
            return false;
        }

        var damage = new DamageInfo(
            attacker.AttackDamage * DamageMultiplier,
            target.GlobalPosition,
            direction,
            attacker);
        ((MinerMouse.Combat.IDamageable)target).TakeDamage(in damage);
        EnemyTrait.ApplyOnHit(attacker, target);
        return true;
    }
}
