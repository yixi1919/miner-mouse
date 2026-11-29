using Godot;
using MinerMouse.Enemies;
using MinerMouse.Combat;

namespace MinerMouse.Rendering;

// Per-enemy cast state; attack resources may be shared by many enemy instances.
public partial class RangedAttackWindup : Node2D
{
    private BaseEnemy _attacker = null!;
    private Node2D _target = null!;
    private RangedAttackProfile _profile = null!;
    private float _elapsed;
    public bool IsCharging { get; private set; } = true;
    public void Configure(BaseEnemy attacker, Node2D target, RangedAttackProfile profile)
    {
        _attacker = attacker; _target = target; _profile = profile;
        Name = "RangedWindup"; Position = profile.MuzzleOffset; ZIndex = 5;
    }
    public override void _PhysicsProcess(double delta)
    {
        if (!_attacker.IsAlive || !IsInstanceValid(_target) || _target is not IDamageable { IsAlive: true })
        { IsCharging = false; QueueFree(); return; }
        _attacker.StopMoving();
        _elapsed += (float)delta;
        QueueRedraw();
        if (_elapsed < _profile.WindupSeconds) return;
        IsCharging = false;
        _profile.Fire(_attacker, _target);
        QueueFree();
    }
    public override void _Draw()
    {
        float progress = Mathf.Clamp(_elapsed / Mathf.Max(0.01f, _profile.WindupSeconds), 0, 1);
        Color color = _profile.ProjectileColor;
        for (int i = 0; i < 28; i++)
        {
            float delay = i % 7 * 0.055f;
            float t = Mathf.Clamp((progress - delay) / (1 - delay), 0, 1);
            if (progress < delay || t >= 1) continue;
            float angle = i * 2.39996f + progress * 0.6f;
            float radius = (28 + i % 4 * 5) * (1 - t);
            Color dot = color.Lerp(Colors.White, i % 3 * 0.25f);
            dot.A = Mathf.Sin(t * Mathf.Pi) * 0.95f;
            DrawCircle(Vector2.FromAngle(angle) * radius, 1.7f + i % 3 * 0.45f, dot);
        }
        Color core = color.Lerp(Colors.White, 0.65f); core.A = progress * 0.85f;
        DrawCircle(Vector2.Zero, 2 + progress * 4, core);
    }
}
