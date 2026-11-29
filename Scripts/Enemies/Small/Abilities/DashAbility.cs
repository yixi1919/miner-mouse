using Godot;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class DashAbility : EnemyAbility
{
    [Export(PropertyHint.Range, "50,2000,10")]
    public float Speed { get; set; } = 500f;

    [Export(PropertyHint.Range, "0.05,2,0.05")]
    public float Duration { get; set; } = 0.2f;

    [Export(PropertyHint.Range, "0,5000,10")]
    public float MinimumDistance { get; set; } = 180f;

    [Export(PropertyHint.Range, "0,5000,10")]
    public float MaximumDistance { get; set; } = 500f;

    public override bool TryActivate(BaseEnemy owner, Node2D target, float distance)
    {
        if (distance < MinimumDistance || distance > MaximumDistance)
        {
            return false;
        }

        Vector2 direction = (target.GlobalPosition - owner.GlobalPosition).Normalized();
        owner.Velocity = direction * Speed;
        owner.MoveAndSlide();
        return true;
    }
}
