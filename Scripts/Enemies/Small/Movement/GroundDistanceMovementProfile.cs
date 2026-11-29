using Godot;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class GroundDistanceMovementProfile : EnemyMovementProfile
{
    [Export(PropertyHint.Range, "0,1000,1")] public float PreferredMinDistance { get; set; }
    [Export(PropertyHint.Range, "0,2000,1")] public float PreferredMaxDistance { get; set; } = 500f;

    public override void ApplyMovement(BaseEnemy owner, Node2D target, float distance, Vector2 direction, float delta)
    {
        if (distance > PreferredMaxDistance) owner.MoveTowardTarget(direction);
        else if (distance < PreferredMinDistance) owner.MoveInDirection(-direction);
        else owner.StopMoving();
    }
}
