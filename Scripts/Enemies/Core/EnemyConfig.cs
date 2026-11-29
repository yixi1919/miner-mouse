using Godot;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class EnemyConfig : Resource
{
    [Export(PropertyHint.Range, "1,10000,1")]
    public float MaxHealth { get; set; } = 50f;

    [Export(PropertyHint.Range, "0,2000,1")]
    public float MoveSpeed { get; set; } = 100f;

    [Export(PropertyHint.Range, "0,10000,1")]
    public float AttackDamage { get; set; } = 8f;

    [Export(PropertyHint.Range, "1,5000,1")]
    public float DetectionRange { get; set; } = 450f;

    [Export(PropertyHint.Range, "1,1000,1")]
    public float AttackRange { get; set; } = 42f;

    [Export(PropertyHint.Range, "0.05,30,0.05")]
    public float AttackCooldown { get; set; } = 0.8f;
}
