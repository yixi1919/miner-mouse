using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;
using MinerMouse.Rendering;

namespace MinerMouse.Weapons;

public partial class GrenadeProjectile : Node2D
{
    [Signal]
    public delegate void ExplodedEventHandler();

    [Export]
    public GrenadeProjectileConfig? Config { get; set; }

    private Node2D? _source;
    private Sprite2D _grenadeVisual = null!;
    private AnimatedSprite2D _explosionVisual = null!;
    private float _fuseRemaining;
    private float _visualRemaining;
    private bool _initialized;
    private bool _landed;
    private bool _exploded;
    private Vector2 _direction;
    private Sprite2D _shadow = null!;
    private ShaderMaterial _fuseFlash = null!;
    private float _nextFlash, _flashRemaining;
    public float FuseSecondsRemaining => _fuseRemaining;
    public float FlashInterval => Mathf.Lerp(0.65f, 0.07f,
        Mathf.Pow(1 - Mathf.Clamp(_fuseRemaining / Mathf.Max(0.01f, Config?.FuseDelay ?? 4), 0, 1), 1.5f));
    private static readonly Shader FlashShader = new() { Code = "shader_type canvas_item; uniform float flash = 0.0; varying vec4 tint; void vertex(){tint=COLOR;} void fragment(){vec4 c=texture(TEXTURE,UV); COLOR=vec4(mix(c.rgb,vec3(1.0),flash),c.a)*tint;}" };

    public float ExplosionRadius { get; private set; }
    public float Damage { get; private set; }

    public override void _Ready()
    {
        _grenadeVisual = GetNode<Sprite2D>("GrenadeVisual");
        _fuseFlash = new ShaderMaterial { Shader = FlashShader };
        _grenadeVisual.Material = _fuseFlash;
        _shadow = new Sprite2D { Name = "GroundShadow", Texture = _grenadeVisual.Texture,
            Scale = _grenadeVisual.Scale, Position = new Vector2(3, 10),
            Modulate = new Color(0, 0, 0, WorldVisualPresentation.ShadowOpacity), ZIndex = -1 };
        AddChild(_shadow);
        _explosionVisual = GetNode<AnimatedSprite2D>("ExplosionVisual");
        if (Config is null || Config.Explosion is null)
        {
            GD.PushError($"{Name} requires a GrenadeProjectileConfig with ExplosionConfig.");
            QueueFree();
            return;
        }

        ExplosionRadius = BaseBlastRadius();
        Damage = Config.Damage;
        var frames = new SpriteFrames();
        frames.SetAnimationLoopMode("default", SpriteFrames.LoopMode.None);
        frames.SetAnimationSpeed("default", 10 / Mathf.Max(0.1f, Config.ExplosionVisualDuration));
        for (int index = 0; index < 10; index++)
            frames.AddFrame("default", GD.Load<Texture2D>($"res://Art/Sprite/特效/爆炸中小/爆炸中小_{index:0000}.png"));
        _explosionVisual.SpriteFrames = frames;
        UpdateExplosionScale();
        _explosionVisual.Visible = false;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_initialized || Config is null)
        {
            return;
        }

        float elapsed = (float)delta;
        if (!_landed)
        {
            Vector2 end = GlobalPosition + _direction * Config.ThrowSpeed * elapsed;
            var query = PhysicsRayQueryParameters2D.Create(GlobalPosition, end, uint.MaxValue);
            query.HitFromInside = true;
            if (_source is CollisionObject2D body) query.Exclude = new Godot.Collections.Array<Rid> { body.GetRid() };
            var hit = GetWorld2D().DirectSpaceState.IntersectRay(query);
            if (hit.Count > 0)
            {
                GlobalPosition = hit["position"].AsVector2();
                _landed = true;
                return;
            }
            GlobalPosition = end;
            _fuseRemaining -= elapsed;
            UpdateFuseFlash(elapsed);
            if (_fuseRemaining <= 0f) { _landed = true; Explode(); }
            return;
        }

        if (!_exploded)
        {
            _fuseRemaining -= elapsed;
            UpdateFuseFlash(elapsed);
            if (_fuseRemaining <= 0f)
            {
                Explode();
            }
            return;
        }

        _visualRemaining -= elapsed;
        if (_visualRemaining <= 0f)
        {
            QueueFree();
        }
    }

    public void Initialize(
        Node2D source,
        Vector2 requestedTargetPosition,
        float explosionRadiusBonus = 0f,
        float damageBonus = 0f,
        bool throwMode = false)
    {
        _source = source;
        _landed = !throwMode;
        _fuseRemaining = Config?.FuseDelay ?? 4f;
        _nextFlash = FlashInterval; _flashRemaining = 0;
        Vector2 offset = requestedTargetPosition - source.GlobalPosition;
        if (offset.IsZeroApprox())
        {
            offset = Vector2.Right;
        }

        _direction = offset.Normalized();
        ExplosionRadius = BaseBlastRadius() + Mathf.Max(0f, explosionRadiusBonus) * 2f;
        Damage = (Config?.Damage ?? 0f) + Mathf.Max(0f, damageBonus);
        if (IsInstanceValid(_explosionVisual))
        {
            UpdateExplosionScale();
        }
        _initialized = true;
    }

    private void Explode()
    {
        if (_exploded) return;
        _exploded = true;
        _grenadeVisual.Visible = false;
        _shadow.Visible = false;
        _explosionVisual.Visible = true;
        _explosionVisual.Play();
        _visualRemaining = Config!.ExplosionVisualDuration;

        AttackDamageRules.Area(this, new CircleShape2D { Radius = ExplosionRadius },
            new Transform2D(0f, GlobalPosition), Damage, AttackKind.Bomb, _source);
        foreach (Node camera in GetTree().GetNodesInGroup("player_camera"))
            if (camera is PlayerCameraController playerCamera)
                playerCamera.ShakeFromWorldPosition(GlobalPosition, 3f, 0.16f, 900f);

        EmitSignal(SignalName.Exploded);
    }

    private void UpdateExplosionScale()
    {
        // Peak explosion frames fill almost the whole 340px sheet. Use the same
        // world radius for the visible blast and the damage circle.
        _explosionVisual.Scale = Vector2.One * (ExplosionRadius * 2f / 340f);
    }
    private float BaseBlastRadius() => Mathf.Max(140f, (Config?.ExplosionRadius ?? 10f) * 2f) * Mathf.Sqrt(2f) * 0.65f;
    private void UpdateFuseFlash(float delta)
    {
        _flashRemaining = Mathf.Max(0, _flashRemaining - delta);
        _nextFlash -= delta;
        if (_nextFlash <= 0) { _nextFlash = FlashInterval; _flashRemaining = Mathf.Min(0.065f, FlashInterval * 0.48f); }
        _fuseFlash.SetShaderParameter("flash", _flashRemaining > 0 ? 1f : 0f);
    }
}
