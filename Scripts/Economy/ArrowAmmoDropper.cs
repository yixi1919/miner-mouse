using Godot;

namespace MinerMouse.Economy;

public partial class ArrowAmmoDropper : Node
{
    [Export]
    public PackedScene? PickupScene { get; set; }

    [Export(PropertyHint.Range, "0,1,0.01")]
    public float DropChance { get; set; } = 0.35f;

    [Export(PropertyHint.Range, "1,99,1")]
    public int Amount { get; set; } = 2;

    [Export(PropertyHint.Range, "0,100,1")]
    public float ScatterRadius { get; set; } = 24f;

    public bool TrySpawnDrop()
    {
        if (PickupScene is null || GetParent() is not Node2D owner || GD.Randf() > DropChance)
        {
            return false;
        }

        ArrowAmmoPickup pickup = PickupScene.Instantiate<ArrowAmmoPickup>();
        Node pickupParent = owner.GetParent();
        pickupParent.AddChild(pickup);
        pickup.Amount = Amount;
        pickup.GlobalPosition = owner.GlobalPosition + RandomOffset();
        return true;
    }

    private Vector2 RandomOffset()
    {
        float radius = Mathf.Sqrt(GD.Randf()) * ScatterRadius;
        return Vector2.FromAngle(GD.Randf() * Mathf.Tau) * radius;
    }
}
