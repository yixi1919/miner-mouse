using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public abstract partial class EnemyTrait : Resource
{
    public virtual float ModifyIncomingDamage(
        BaseEnemy owner,
        in DamageInfo damage,
        float currentDamage) => currentDamage;

    public virtual void OnHit(BaseEnemy owner, PlayerController target)
    {
    }

    public static void ApplyOnHit(BaseEnemy owner, Node2D targetNode)
    {
        if (targetNode is not PlayerController target) return;
        foreach (EnemyTrait trait in owner.Traits)
        {
            trait.OnHit(owner, target);
        }
    }
}
