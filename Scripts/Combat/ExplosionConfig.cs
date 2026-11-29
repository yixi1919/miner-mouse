using Godot;

namespace MinerMouse.Combat;

[GlobalClass]
public partial class ExplosionConfig : Resource
{
    [Export(PropertyHint.Range, "1,1000,1")]
    public float Radius { get; set; } = 120f;

    [Export(PropertyHint.Range, "0.1,5000,0.1")]
    public float Damage { get; set; } = 35f;

    [Export(PropertyHint.Layers2DPhysics)]
    public uint CollisionMask { get; set; } = 1;

    [Export]
    public DamageFaction TargetFactions { get; set; } = DamageFaction.All;

    [Export(PropertyHint.Range, "1,512,1")]
    public int MaximumHitResults { get; set; } = 128;

    [Export(PropertyHint.Range, "0,100,0.5")]
    public float CameraShakeStrength { get; set; } = 8f;

    [Export(PropertyHint.Range, "0.01,1,0.01")]
    public float CameraShakeDuration { get; set; } = 0.1f;

    [Export(PropertyHint.Range, "0,3000,10")]
    public float CameraShakeMaximumDistance { get; set; } = 700f;
}
