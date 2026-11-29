using Godot;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public abstract partial class EnemyTargetingProfile : Resource
{
    public abstract bool TrySelectTarget(BaseEnemy owner, out Node2D target);
}
