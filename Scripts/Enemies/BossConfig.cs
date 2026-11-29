using Godot;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class BossConfig : Resource
{
    [Export]
    public string DisplayName { get; set; } = "Boss";

    [Export(PropertyHint.Range, "1,50000,1")]
    public float MaxHealth { get; set; } = 600f;

    [Export(PropertyHint.Range, "0,1000,1")]
    public float MoveSpeed { get; set; } = 75f;

    [Export(PropertyHint.Range, "1,5000,1")]
    public float ActivationRange { get; set; } = 500f;
}
