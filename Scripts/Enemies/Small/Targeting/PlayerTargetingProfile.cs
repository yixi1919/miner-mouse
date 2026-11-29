using Godot;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class PlayerTargetingProfile : EnemyTargetingProfile
{
    public override bool TrySelectTarget(BaseEnemy owner, out Node2D target)
    {
        var candidate = owner.GetTree().GetFirstNodeInGroup("player") as PlayerController;
        if (candidate is null || !IsInstanceValid(candidate) || !candidate.IsAlive)
        {
            target = null!;
            return false;
        }

        Node2D best = candidate;
        if (owner.IsFlying) { target = candidate; owner.SetTarget(target); return true; }
        int priority = candidate.TargetPriority;
        float distance = owner.GlobalPosition.DistanceSquaredTo(candidate.GlobalPosition);
        foreach (Node node in owner.GetTree().GetNodesInGroup("enemy_targets"))
        {
            if (node is not MinerMouse.Weapons.ArrowTower { IsAlive: true } tower) continue;
            float towerDistance = owner.GlobalPosition.DistanceSquaredTo(tower.GlobalPosition);
            if (tower.TargetPriority > priority || (tower.TargetPriority == priority && towerDistance < distance))
            { best = tower; priority = tower.TargetPriority; distance = towerDistance; }
        }
        target = best;
        owner.SetTarget(target);
        return true;
    }
}
