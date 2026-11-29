using Godot;
using MinerMouse.Combat;
using MinerMouse.Economy;
using MinerMouse.Rendering;

namespace MinerMouse.World;

public partial class GrassClump : Destructible
{
    private ActorFeedback? _feedback;
    public override void _Ready()
    {
        base._Ready();
        CollisionLayer = 4;
        CollisionMask = 0;
        RemoveFromGroup("flow_obstacle");
        WorldVisualPresentation.ApplyRock(this);
        _feedback = ActorFeedback.Attach(this, GetNode<Sprite2D>("Sprite2D"), IdleMotion.None);
    }
    protected override void OnDamaged(in DamageInfo damage)
    {
        _feedback?.Hit();
        if (IsAlive) FragmentBurst.Spawn(this, damage.Direction, false, true);
    }
    protected override void OnDestroyed()
    {
        FragmentBurst.Spawn(this, Vector2.Zero, true, true);
        // A grass clump always yields exactly one coin, independent of ore rewards.
        if (GetNodeOrNull<CoinDropper>("CoinDropper") is { } dropper)
        {
            dropper.MinimumCount = dropper.MaximumCount = dropper.ValuePerPickup = 1;
            dropper.SpawnDrops();
        }
        base.OnDestroyed();
    }
}
