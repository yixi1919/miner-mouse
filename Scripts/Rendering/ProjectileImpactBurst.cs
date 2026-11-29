using Godot;
using System.Collections.Generic;

namespace MinerMouse.Rendering;

public enum ProjectileImpactStyle { ArrowSplinters, OrbDissolve }

// Two restrained impact presets; enemy variants only need tint and scale overrides.
public partial class ProjectileImpactBurst : Node2D
{
    private sealed class Particle
    {
        public Vector2 Position, Velocity;
        public float Size, Angle;
    }
    private readonly List<Particle> _particles = new();
    private Color _tint;
    private float _age, _scale;
    public ProjectileImpactStyle Style { get; private set; }
    public float Duration => Style == ProjectileImpactStyle.ArrowSplinters ? 0.28f : 0.4f;
    public static ProjectileImpactBurst Spawn(Node2D projectile, Vector2 position, Vector2 incoming,
        ProjectileImpactStyle style, Color tint, float scale = 1)
    {
        var result = new ProjectileImpactBurst { Name = "ProjectileImpact", Style = style, _tint = tint,
            _scale = scale, ZIndex = 3051, ZAsRelative = false };
        projectile.GetParent().AddChild(result); result.GlobalPosition = position;
        int count = style == ProjectileImpactStyle.ArrowSplinters ? 9 : 7;
        for (int i = 0; i < count; i++)
        {
            float angle = style == ProjectileImpactStyle.ArrowSplinters
                ? (-incoming).Angle() + (float)GD.RandRange(-0.85, 0.85) : Mathf.Tau * i / count;
            float speed = style == ProjectileImpactStyle.ArrowSplinters ? (float)GD.RandRange(95, 170) : (float)GD.RandRange(18, 40);
            result._particles.Add(new Particle { Velocity = Vector2.FromAngle(angle) * speed * scale,
                Size = (float)GD.RandRange(style == ProjectileImpactStyle.ArrowSplinters ? 3 : 2, style == ProjectileImpactStyle.ArrowSplinters ? 6 : 4.5) * scale, Angle = angle });
        }
        return result;
    }
    public override void _Process(double delta)
    {
        _age += (float)delta;
        foreach (var p in _particles) p.Position += p.Velocity * (float)delta;
        QueueRedraw(); if (_age >= Duration) QueueFree();
    }
    public override void _Draw()
    {
        float t = Mathf.Clamp(_age / Duration, 0, 1);
        Color color = _tint.Lerp(Colors.White, 0.2f);
        color.A = Style == ProjectileImpactStyle.ArrowSplinters ? 0.95f * (1 - t * t) : 0.8f * (1 - t);
        foreach (var p in _particles)
        {
            if (Style == ProjectileImpactStyle.ArrowSplinters)
                DrawLine(p.Position, p.Position - Vector2.FromAngle(p.Angle) * p.Size, color, 2f, true);
            else DrawCircle(p.Position, p.Size * (1 - t * 0.65f), color);
        }
        if (Style == ProjectileImpactStyle.OrbDissolve)
        {
            color.A *= 0.5f;
            DrawArc(Vector2.Zero, (3 + t * 9) * _scale, 0, Mathf.Tau, 28, color, 1, true);
        }
    }
}
