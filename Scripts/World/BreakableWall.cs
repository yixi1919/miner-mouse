using Godot;

namespace MinerMouse.World;

public partial class BreakableWall : Destructible
{
    protected override void OnDestroyed()
    {
        CollisionLayer = 0;
        CollisionMask = 0;
        GetNode<CollisionShape2D>("CollisionShape2D").SetDeferred(CollisionShape2D.PropertyName.Disabled, true);
        Visible = false;
    }
}
