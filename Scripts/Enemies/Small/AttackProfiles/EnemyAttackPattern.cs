using Godot;

namespace MinerMouse.Enemies;

[GlobalClass]
public abstract partial class EnemyAttackPattern : Resource
{
    public abstract Vector2[] BuildDirections(Vector2 aimDirection, int projectileCount);
}
