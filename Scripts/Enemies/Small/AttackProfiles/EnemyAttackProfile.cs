using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public abstract partial class EnemyAttackProfile : Resource
{
    public abstract bool TryAttack(
        BaseEnemy attacker,
        Node2D target,
        float distance,
        Vector2 direction);
}
