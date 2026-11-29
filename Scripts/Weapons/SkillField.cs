using Godot;
using MinerMouse.Combat;

namespace MinerMouse.Weapons;

/// <summary>Stationary poison field; each tick is a separate damage event.</summary>
public partial class SkillField : Node2D
{
    public float Radius { get; set; } = 140f;
    public float DamagePerTick { get; set; } = 6f;
    public float Lifetime { get; set; } = 6f;
    public Node? Source { get; set; }
    private float _tick;
    public override void _Draw() => DrawCircle(Vector2.Zero, Radius, new Color(0.3f, 0.9f, 0.3f, 0.22f));
    public override void _PhysicsProcess(double delta)
    {
        Lifetime -= (float)delta;
        if (Lifetime <= 0f) { QueueFree(); return; }
        _tick -= (float)delta;
        if (_tick > 0f) return;
        _tick += 0.5f;
        foreach (Node node in GetTree().GetNodesInGroup("enemy"))
            if (node is MinerMouse.Enemies.BaseEnemy { IsAlive: true } enemy &&
                enemy.GlobalPosition.DistanceSquaredTo(GlobalPosition) <= Radius * Radius)
                enemy.ApplyPoison(GetInstanceId(), 2f, DamagePerTick, Source);
    }
}
