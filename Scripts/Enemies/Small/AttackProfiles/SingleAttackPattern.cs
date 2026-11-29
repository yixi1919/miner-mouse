using Godot;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class SingleAttackPattern : EnemyAttackPattern
{
    public override Vector2[] BuildDirections(Vector2 aimDirection, int projectileCount)
        => new[] { aimDirection.Normalized() };
}
