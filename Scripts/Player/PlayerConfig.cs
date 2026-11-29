using Godot;

namespace MinerMouse.Player;

[GlobalClass]
public partial class PlayerConfig : Resource
{
    [Export(PropertyHint.Range, "1,1000,1")]
    public float MaxHealth { get; set; } = 100f;

    [Export(PropertyHint.Range, "1,1000,1")]
    public float MoveSpeed { get; set; } = 156f;

    [Export(PropertyHint.Range, "0,999,1")]
    public int MaxArrowAmmo { get; set; } = 0;

    [Export(PropertyHint.Range, "0,999,1")]
    public int MaxGrenadeAmmo { get; set; } = 0;
}
