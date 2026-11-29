using Godot;

namespace MinerMouse.Economy;

public partial class MagicParticleDropper : Node
{
    [Export]
    public PackedScene? PickupScene { get; set; }

    [Export(PropertyHint.Range, "1,99,1")]
    public int Amount { get; set; } = 1;

    [Export(PropertyHint.Range, "0,200,1")]
    public float ScatterRadius { get; set; } = 20f;

    public MagicParticlePickup? SpawnDrop()
    {
        if (PickupScene is null || GetParent() is not Node2D source)
        {
            GD.PushError($"{Name} requires a pickup scene and a Node2D parent.");
            return null;
        }

        MagicParticlePickup pickup = PickupScene.Instantiate<MagicParticlePickup>();
        source.GetParent().AddChild(pickup);
        if (pickup.Config is not null)
        {
            pickup.Config = (MagicParticlePickupConfig)pickup.Config.Duplicate();
            pickup.Config.Value = Amount;
        }
        pickup.GlobalPosition = source.GlobalPosition + RandomOffset();
        return pickup;
    }

    private Vector2 RandomOffset()
    {
        float radius = Mathf.Sqrt(GD.Randf()) * ScatterRadius;
        return Vector2.FromAngle(GD.Randf() * Mathf.Tau) * radius;
    }
}
