using Godot;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class FlyingMovementProfile : EnemyMovementProfile
{
    public override void ApplyMovement(BaseEnemy owner, Node2D target, float distance, Vector2 direction, float delta)
    {
        // Flight pursues the player directly; towers and ground navigation never redirect it.
        if (owner.GetTree().GetFirstNodeInGroup("player") is not Node2D player) { owner.StopMoving(); return; }
        owner.SetTarget(player);
        owner.MoveInDirection(player.GlobalPosition - owner.GlobalPosition);
    }
}
