using Godot;

namespace MinerMouse.Weapons;

[GlobalClass]
public partial class MeleeWeaponConfig : Resource
{
    [Export(PropertyHint.Range, "0.1,10000,0.1")]
    public float Damage { get; set; } = 10f;

    [Export(PropertyHint.Range, "0.05,10,0.05")]
    public float AttackCooldown { get; set; } = 0.35f;

    [Export(PropertyHint.Range, "1,1000,1")]
    public float AttackRange { get; set; } = 90f;
}
