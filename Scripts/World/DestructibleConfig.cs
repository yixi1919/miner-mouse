using Godot;

namespace MinerMouse.World;

[GlobalClass]
public partial class DestructibleConfig : Resource
{
    [Export(PropertyHint.Range, "1,10000,1")]
    public float MaxHealth { get; set; } = 1f;
}
