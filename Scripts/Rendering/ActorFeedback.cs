using Godot;

namespace MinerMouse.Rendering;

public enum IdleMotion { None, Walk, Slime, Fly, Plant }

// Owns visual transforms so idle movement and hit squash never fight over scale.
public partial class ActorFeedback : Node
{
    private Node2D _visual = null!;
    private Vector2 _scale, _position;
    private float _rotation, _clock, _hit, _flashTime;
    private ShaderMaterial? _flash;
    private Sprite2D? _sprite, _shadow;
    private IdleMotion _motion;
    public float PresentationScale { get; private set; } = 1f;
    public void SetPresentationScale(float value)
    {
        PresentationScale = Mathf.Clamp(value, 0, 1);
        _Process(0);
    }
    public float HitAmplitude { get; set; } = 0.14f;
    public float HitDuration { get; set; } = 0.16f;
    public float FlashDuration { get; set; } = 0.16f;
    public bool AnchorHitAtBase { get; set; }
    private static readonly Shader FlashShader = new() { Code = "shader_type canvas_item; uniform float flash = 0.0; varying vec4 tint; void vertex(){tint=COLOR;} void fragment(){vec4 c=texture(TEXTURE,UV); COLOR=vec4(mix(c.rgb,vec3(1.0),flash),c.a)*tint;}" };
    public bool IsFlashing => _flashTime > 0f && _flash is not null;

    public static ActorFeedback Attach(Node2D owner, Node2D visual, IdleMotion motion, bool flash = false)
    {
        var result = new ActorFeedback { Name = "ActorFeedback", _visual = visual, _scale = visual.Scale,
            _position = visual.Position, _rotation = visual.Rotation, _motion = motion,
            _clock = (float)GD.RandRange(0, Mathf.Tau) };
        owner.AddChild(result);
        result._sprite = visual as Sprite2D ?? visual.GetNodeOrNull<Sprite2D>("Sprite");
        result._shadow = owner.GetNodeOrNull<Node2D>("GroundShadow")?.GetChildOrNull<Node>(0) as Sprite2D;
        if (flash && result._sprite is { } sprite)
        {
            result._flash = new ShaderMaterial { Shader = FlashShader };
            sprite.Material = result._flash;
        }
        return result;
    }
    public void Hit() { _hit = HitDuration; FlashOnly(); }
    public void FlashOnly() { _flashTime = FlashDuration; _flash?.SetShaderParameter("flash", 1f); }
    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_visual)) return;
        if (_motion == IdleMotion.Fly && _sprite is not null && GetTree().GetFirstNodeInGroup("player") is Node2D player)
        {
            float dx = player.GlobalPosition.X - GetParent<Node2D>().GlobalPosition.X;
            if (Mathf.Abs(dx) > 1) _sprite.FlipH = dx < 0;
            _sprite.FlipV = false;
        }
        _clock += (float)delta;
        _hit = Mathf.Max(0, _hit - (float)delta);
        _flashTime = Mathf.Max(0, _flashTime - (float)delta);
        float wave = Mathf.Sin(_clock * (_motion == IdleMotion.Fly ? 17 : _motion == IdleMotion.Slime ? 6 : 8));
        Vector2 scale = Vector2.One; Vector2 offset = Vector2.Zero; float tilt = 0;
        switch (_motion)
        {
            case IdleMotion.Walk: tilt = wave * 0.045f; offset.Y = -Mathf.Abs(wave) * 1.5f; break;
            case IdleMotion.Slime: scale = new Vector2(1 + wave * 0.09f, 1 - wave * 0.09f); offset.Y = wave * 1.5f; break;
            case IdleMotion.Fly: offset.Y = wave * 2; tilt = wave * 0.025f; break;
            case IdleMotion.Plant: tilt = wave * 0.025f; scale.Y = 1 + wave * 0.025f; break;
        }
        float kick = Mathf.Sin(_hit / HitDuration * Mathf.Pi) * HitAmplitude;
        _visual.Scale = _scale * scale * new Vector2(1 + kick, 1 - kick);
        if (AnchorHitAtBase && _visual is Sprite2D spriteVisual)
            offset.Y += spriteVisual.GetRect().End.Y * _scale.Y * kick;
        _visual.Position = _position + offset;
        if (PresentationScale < 1 && _visual is Sprite2D growing)
        {
            _visual.Position += new Vector2(0, growing.GetRect().End.Y * _scale.Y * (1 - PresentationScale));
            _visual.Scale *= PresentationScale;
        }
        _visual.Visible = PresentationScale > 0;
        _visual.Rotation = _rotation + tilt;
        _flash?.SetShaderParameter("flash", _flashTime > 0.055f ? 1f : _flashTime / 0.055f);
        if (_sprite is { Hframes: > 1 } sprite)
        {
            sprite.Frame = (int)(_clock * 14) % (sprite.Hframes * sprite.Vframes);
            if (_shadow is not null) _shadow.Frame = sprite.Frame;
        }
    }
}

