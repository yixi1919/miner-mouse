using Godot;

namespace MinerMouse.Weapons;

[GlobalClass]
public partial class ArrowProjectileConfig : Resource
{
    [Export(PropertyHint.Range, "1,3000,1")]
    public float Speed { get; set; } = 1000f;

    [Export(PropertyHint.Range, "0.1,1000,0.1")]
    public float Damage { get; set; } = 40f;

    [Export(PropertyHint.Range, "0.1,10,0.1")]
    public float Lifetime { get; set; } = 2f;

    [Export(PropertyHint.Range, "1,99,1")]
    public int ArrowPierceCount { get; set; } = 3;
}
