using Godot;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public abstract partial class EnemyMovementProfile : Resource
{
    public abstract void ApplyMovement(BaseEnemy owner, Node2D target, float distance, Vector2 direction, float delta);
}
