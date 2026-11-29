using Godot;
using MinerMouse.Economy;
using MinerMouse.World.Grid;
using MinerMouse.Rendering;

namespace MinerMouse.World;

public partial class FlowRock : Destructible
{
    private ActorFeedback? _feedback;
    [Export] public Color DebrisColor { get; set; } = new(0.48f, 0.46f, 0.44f);
    [Export] public bool SampleDebrisColorFromTexture { get; set; } = true;
    [Export] public bool WoodenFragments { get; set; }
    [Export(PropertyHint.Range, "0,0.6,0.01")] public float HitSquash { get; set; } = 0.3f;
    [Export(PropertyHint.Range, "0.05,0.6,0.01")] public float HitDuration { get; set; } = 0.24f;
    public override void _Ready()
    {
        base._Ready();
        WorldVisualPresentation.ApplyRock(this);
        if (GetNodeOrNull<Sprite2D>("Sprite2D") is { } sprite)
        {
            // Sample the stone body, excluding its black contour, moss and gold.
            if (SampleDebrisColorFromTexture && sprite.Texture is { } texture)
            {
                using var image = texture.GetImage();
                if (image.IsCompressed()) image.Decompress();
                Vector3 sum = Vector3.Zero; int count = 0;
                for (int y = 0; y < image.GetHeight(); y++)
                    for (int x = 0; x < image.GetWidth(); x++)
                    {
                        Color pixel = image.GetPixel(x, y);
                        if (pixel.A < 0.8f || pixel.S > 0.2f || pixel.V < 0.25f || pixel.V > 0.85f) continue;
                        sum += new Vector3(pixel.R, pixel.G, pixel.B); count++;
                    }
                if (count > 0) { sum /= count; DebrisColor = new Color(sum.X, sum.Y, sum.Z); }
            }
            _feedback = ActorFeedback.Attach(this, sprite, IdleMotion.None, true);
            _feedback.HitAmplitude = HitSquash;
            _feedback.HitDuration = HitDuration;
            _feedback.FlashDuration = HitDuration * 0.5f;
            _feedback.AnchorHitAtBase = true;
        }
    }

    protected override void OnDamaged(in MinerMouse.Combat.DamageInfo damage)
    {
        if (damage.Kind == MinerMouse.Combat.AttackKind.Arrow) _feedback?.FlashOnly();
        else _feedback?.Hit();
        if (IsAlive && damage.Kind != MinerMouse.Combat.AttackKind.Arrow)
            FragmentBurst.Spawn(this, damage.Direction, false, tint: DebrisColor);
    }

    protected override void OnDestroyed()
    {
        FragmentBurst.Spawn(this, Vector2.Zero, true, tint: DebrisColor, wood: WoodenFragments);
        int dropCount = GetNodeOrNull<CoinDropper>("CoinDropper")?.SpawnDrops() ?? 0;
        GD.Print($"FLOW_ROCK_DROP: {Name} spawned {dropCount} currency pickups.");
        CollisionLayer = 0;
        CollisionMask = 0;
        if (GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is { } collision)
            collision.SetDeferred(CollisionShape2D.PropertyName.Disabled, true);

        foreach (Node node in GetTree().GetNodesInGroup("flow_field_manager"))
        {
            if (node is FlowFieldManager flowField) flowField.RequestObstacleBake();
        }
        base.OnDestroyed();
    }
}
