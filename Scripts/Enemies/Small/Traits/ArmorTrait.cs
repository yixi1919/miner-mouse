using Godot;
using MinerMouse.Combat;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class ArmorTrait : EnemyTrait
{
    [Export(PropertyHint.Range, "0,0.95,0.01")]
    public float DamageReduction { get; set; } = 0.25f;

    public override float ModifyIncomingDamage(
        BaseEnemy owner,
        in DamageInfo damage,
        float currentDamage)
        => currentDamage * (1f - Mathf.Clamp(DamageReduction, 0f, 0.95f));
}
