using Godot;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class RangedAttackProfile : EnemyAttackProfile
{
    [Export] public PackedScene? ProjectileScene { get; set; }
    [Export] public EnemyAttackPattern? Pattern { get; set; }
    [Export(PropertyHint.Range, "0,5000,10")] public float MinimumDistance { get; set; } = 180f;
    [Export(PropertyHint.Range, "1,5000,10")] public float MaximumDistance { get; set; } = 700f;
    [Export(PropertyHint.Range, "1,5000,10")] public float ProjectileSpeed { get; set; } = 500f;
    [Export(PropertyHint.Range, "0,1000,1")] public float ProjectileDamage { get; set; } = 8f;
    [Export(PropertyHint.Range, "0.1,20,0.1")] public float ProjectileLifetime { get; set; } = 4f;
    [Export(PropertyHint.Range, "1,32,1")] public int ProjectileCount { get; set; } = 1;
    [Export(PropertyHint.Range, "0.1,2,0.05")] public float WindupSeconds { get; set; } = 0.45f;
    [Export] public Color ProjectileColor { get; set; } = new(0.75f, 0.3f, 1f);
    [Export] public Vector2 MuzzleOffset { get; set; } = new(0, 6);

    public override bool TryAttack(BaseEnemy attacker, Node2D target, float distance, Vector2 direction)
    {
        if (!((MinerMouse.Combat.IDamageable)target).IsAlive || ProjectileScene is null || distance < MinimumDistance || distance > MaximumDistance)
            return false;

        if (attacker.GetNodeOrNull<MinerMouse.Rendering.RangedAttackWindup>("RangedWindup") is { IsCharging: true }) return false;
        var windup = new MinerMouse.Rendering.RangedAttackWindup();
        windup.Configure(attacker, target, this);
        attacker.AddChild(windup);
        attacker.StopMoving();
        return true;
    }

    public void Fire(BaseEnemy attacker, Node2D target)
    {
        if (!attacker.IsAlive || !GodotObject.IsInstanceValid(target) || target is not MinerMouse.Combat.IDamageable { IsAlive: true } || ProjectileScene is null) return;
        Vector2 origin = attacker.GlobalPosition + MuzzleOffset;
        Vector2 direction = (target.GlobalPosition - origin).Normalized();
        Vector2[] directions = Pattern?.BuildDirections(direction, ProjectileCount) ?? new[] { direction };
        Node parent = attacker.GetTree().CurrentScene ?? attacker.GetTree().Root;
        foreach (Vector2 projectileDirection in directions)
        {
            Node instance = ProjectileScene.Instantiate();
            if (instance is not EnemyProjectile projectile)
            {
                instance.QueueFree();
                continue;
            }
            parent.AddChild(projectile);
            projectile.Initialize(origin, projectileDirection, ProjectileSpeed, ProjectileDamage, ProjectileLifetime, attacker);
        }
    }
}
