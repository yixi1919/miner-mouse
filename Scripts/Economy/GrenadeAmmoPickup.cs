using Godot;
using MinerMouse.Player;

namespace MinerMouse.Economy;

public partial class GrenadeAmmoPickup : Area2D
{
    [Export(PropertyHint.Range, "1,99,1")]
    public int Amount { get; set; } = 1;

    private bool _collected;

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
    }

    public override void _ExitTree()
    {
        BodyEntered -= OnBodyEntered;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_collected)
        {
            return;
        }

        foreach (Node2D body in GetOverlappingBodies())
        {
            if (body is PlayerController)
            {
                OnBodyEntered(body);
                break;
            }
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_collected || body is not PlayerController player || player.AddGrenadeAmmo(Amount) <= 0)
        {
            return;
        }

        _collected = true;
        QueueFree();
    }
}
