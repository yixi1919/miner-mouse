using Godot;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

[GlobalClass]
public abstract partial class EnemyAbility : Resource
{
    [Export(PropertyHint.Range, "0,30,0.1")]
    public float Cooldown { get; set; }

    public virtual bool TryActivate(BaseEnemy owner, Node2D target, float distance) => false;
}
