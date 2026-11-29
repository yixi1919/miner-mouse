using System.Collections.Generic;
using Godot;
using MinerMouse.Player;

namespace MinerMouse.Combat;

public static class ExplosionDamageResolver
{
    public static int Apply(
        Node2D worldContext,
        Vector2 center,
        ExplosionConfig config,
        Node? source,
        float radiusBonus = 0f,
        float damageBonus = 0f)
    {
        float radius = config.Radius + Mathf.Max(0f, radiusBonus);
        float damageAmount = config.Damage + Mathf.Max(0f, damageBonus);
        if (worldContext.GetTree().GetFirstNodeInGroup("player_camera") is PlayerCameraController camera)
        {
            camera.ShakeFromWorldPosition(center, config.CameraShakeStrength,
                config.CameraShakeDuration, config.CameraShakeMaximumDistance);
        }
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = new CircleShape2D { Radius = radius },
            Transform = new Transform2D(0f, center),
            CollisionMask = config.CollisionMask,
            CollideWithBodies = true,
            CollideWithAreas = false
        };

        var damagedObjects = new HashSet<ulong>();
        int damagedCount = 0;
        Godot.Collections.Array<Godot.Collections.Dictionary> hits =
            worldContext.GetWorld2D().DirectSpaceState.IntersectShape(query, config.MaximumHitResults);

        foreach (Godot.Collections.Dictionary hit in hits)
        {
            GodotObject? collider = hit["collider"].AsGodotObject();
            if (collider is not Node2D target || target == source ||
                collider is not IDamageable damageable || !damageable.IsAlive ||
                (config.TargetFactions & damageable.Faction) == DamageFaction.None ||
                !damagedObjects.Add(target.GetInstanceId()))
            {
                continue;
            }

            Vector2 direction = target.GlobalPosition - center;
            if (!direction.IsZeroApprox())
            {
                direction = direction.Normalized();
            }

            var damage = new DamageInfo(damageAmount, target.GlobalPosition, direction, source);
            damageable.TakeDamage(in damage);
            damagedCount++;
        }

        return damagedCount;
    }
}
