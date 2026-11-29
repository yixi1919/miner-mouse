using Godot;
using MinerMouse.Enemies;
using MinerMouse.Player;
using MinerMouse.World;

namespace MinerMouse.Combat;

public enum AttackKind { Pickaxe, Arrow, Bomb, Lightning, Poison, Sniper, Tower, Greatsword, Hammer, Fire }

public static class AttackDamageRules
{
    public static float Multiplier(Node target, AttackKind kind)
    {
        bool armored = target is BaseEnemy enemy && enemy.IsHeavyArmored;
        bool obstacle = target is Destructible and not GrassClump;
        return kind switch
        {
            AttackKind.Arrow when target is PlayerController => 0f,
            AttackKind.Arrow when armored => 0.4f,
            AttackKind.Arrow when target is FlowRock => 0.1f,
            AttackKind.Arrow when obstacle => 0.2f,
            AttackKind.Bomb when target is PlayerController => 0.1f,
            AttackKind.Bomb when armored => 1.5f,
            AttackKind.Bomb when obstacle => 2f,
            AttackKind.Greatsword when armored || obstacle => 1.5f,
            AttackKind.Hammer when armored || obstacle => 2.5f,
            _ => 1f
        };
    }

    public static void Hit(Node2D target, float amount, AttackKind kind, Node? source, bool critical = false)
    {
        if (target is not IDamageable { IsAlive: true } damageable) return;
        float before = target is BaseEnemy enemy ? enemy.CurrentHealth : target is BossBase boss ? boss.CurrentHealth : 0f;
        var hit = new DamageInfo(amount * Multiplier(target, kind), target.GlobalPosition,
            source is Node2D origin ? (target.GlobalPosition - origin.GlobalPosition).Normalized() : Vector2.Zero, source,
            kind, source is PlayerController attacker && kind != AttackKind.Poison && kind != AttackKind.Fire
                ? 140f + (attacker.GetNodeOrNull<MinerMouse.Weapons.MeleeAttackController>("CombatMount/MeleeAttack")?.KnockbackForce ?? 0f) : 0f, critical);
        damageable.TakeDamage(in hit);
        float after = target is BaseEnemy damagedEnemy ? damagedEnemy.CurrentHealth : target is BossBase damagedBoss ? damagedBoss.CurrentHealth : before;
        if (source is PlayerController player) player.DropEffects.OnAttackDamage(Mathf.Max(0f,before-after));
    }

    public static void Area(Node2D context, Shape2D shape, Transform2D transform, float damage,
        AttackKind kind, Node? source, bool enemiesOnly = false)
    {
        var seen = new System.Collections.Generic.HashSet<ulong>();
        var query = new PhysicsShapeQueryParameters2D { Shape = shape, Transform = transform,
            CollisionMask = uint.MaxValue, CollideWithBodies = true, CollideWithAreas = false };
        foreach (var hit in context.GetWorld2D().DirectSpaceState.IntersectShape(query, 1024))
        {
            if (hit["collider"].AsGodotObject() is not Node2D target ||
                (enemiesOnly && target is not BaseEnemy) ||
                (kind != AttackKind.Bomb && target == source) || !seen.Add(target.GetInstanceId())) continue;
            Hit(target, damage, kind, source);
        }
    }

    public static BaseEnemy? SelectEnemy(Node2D origin, float range)
    {
        BaseEnemy? best = null;
        float bestDistance = float.MaxValue;
        foreach (Node node in origin.GetTree().GetNodesInGroup("enemy"))
        {
            if (node is not BaseEnemy { IsAlive: true } candidate) continue;
            float distance = origin.GlobalPosition.DistanceSquaredTo(candidate.GlobalPosition);
            if (distance > range * range) continue;
            if (best is null || candidate.AttackPriority > best.AttackPriority ||
                (candidate.AttackPriority == best.AttackPriority && distance < bestDistance))
            { best = candidate; bestDistance = distance; }
        }
        return best;
    }
}


