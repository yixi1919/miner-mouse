using Godot;
using MinerMouse.Combat;

namespace MinerMouse.Weapons;

[GlobalClass]
public partial class GrenadeProjectileConfig : Resource
{
    [Export(PropertyHint.Range, "1,2000,1")]
    public float ThrowSpeed { get; set; } = 500f;

    [Export(PropertyHint.Range, "1,2000,1")]
    public float MaximumThrowDistance { get; set; } = 360f;

    [Export(PropertyHint.Range, "0,5,0.05")]
    public float FuseDelay { get; set; } = 4f;

    [Export]
    public ExplosionConfig? Explosion { get; set; }

    public float ExplosionRadius => Explosion?.Radius ?? 0f;
    public float Damage => Explosion?.Damage ?? 0f;

    [Export(PropertyHint.Range, "0.05,2,0.05")]
    public float ExplosionVisualDuration { get; set; } = 0.55f;
}
