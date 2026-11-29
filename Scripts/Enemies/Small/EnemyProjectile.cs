using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;
using MinerMouse.Rendering;

namespace MinerMouse.Enemies;

public partial class EnemyProjectile : Area2D
{
    [Export] public Color AccentColor { get; set; } = new(0.65f, 0.3f, 1f);
    [Export] public bool PulseVisual { get; set; } = true;
    [Export] public bool FlashGreenYellow { get; set; }
    private ShaderMaterial? _flashMaterial;
    private Sprite2D? _sprite;
    private Vector2 _baseScale;
    private float _clock;
    private Vector2 _direction;
    private float _speed;
    private float _damage;
    private float _lifetime;
    private Node? _source;
    [Export(PropertyHint.Range, "0.1,3,0.1")] public float ImpactScale { get; set; } = 1;
    private bool _resolved;
    private readonly Godot.Collections.Array<Rid> _rayExcludes = new();

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
        _sprite = GetNodeOrNull<Sprite2D>("Sprite");
        _baseScale = _sprite?.Scale ?? Vector2.One;
        if (FlashGreenYellow && _sprite is not null)
        {
            _flashMaterial = new ShaderMaterial { Shader = new Shader { Code = "shader_type canvas_item; uniform float yellow = 0.0; varying vec4 tint; void vertex(){tint=COLOR;} void fragment(){ vec4 c=texture(TEXTURE,UV); float light=dot(c.rgb,vec3(0.299,0.587,0.114)); vec3 hue=mix(vec3(0.04,0.75,0.26),vec3(1.0,0.9,0.08),yellow); vec3 rgb=hue*(0.35+light*0.65); if(light<0.18)rgb=c.rgb; if(light>0.8)rgb=mix(rgb,vec3(1.0),0.55); COLOR=vec4(rgb,c.a)*tint; }" } };
            _sprite.Material = _flashMaterial;
        }
    }
    public override void _Process(double delta)
    {
        if (_sprite is null) return;
        _clock += (float)delta;
        _flashMaterial?.SetShaderParameter("yellow", (float)((int)(_clock * 6) % 2));
        if (!PulseVisual) return;
        _sprite.Scale = _baseScale * (1 + Mathf.Sin(_clock * 15) * 0.12f);
        QueueRedraw();
    }
    public override void _Draw()
    {
        if (_sprite?.Texture is null || !PulseVisual) return;
        float radius = _sprite.Texture.GetWidth() * _baseScale.X * 0.55f;
        Color halo = AccentColor.Lerp(Colors.White, 0.55f);
        halo.A = 0.45f + Mathf.Sin(_clock * 15) * 0.15f;
        DrawArc(Vector2.Zero, radius * (1 + Mathf.Sin(_clock * 15) * 0.07f), 0, Mathf.Tau, 32, halo, 1.5f, true);
    }
    public override void _ExitTree() => BodyEntered -= OnBodyEntered;

    public void Initialize(Vector2 position, Vector2 direction, float speed, float damage, float lifetime, Node source)
    {
        GlobalPosition = position;
        _direction = direction.IsZeroApprox() ? Vector2.Right : direction.Normalized();
        _speed = speed;
        _damage = damage;
        _lifetime = lifetime;
        _source = source;
        if (source is CollisionObject2D body) _rayExcludes.Add(body.GetRid());
        Rotation = _direction.Angle();
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_resolved) return;
        Vector2 end = GlobalPosition + _direction * _speed * (float)delta;
        Vector2 start = GlobalPosition;
        // Sweep the path as well as the Area2D, so fast bullets cannot skip thin obstacles.
        while (start.DistanceSquaredTo(end) > 0.01f)
        {
            var query = PhysicsRayQueryParameters2D.Create(start, end, CollisionMask, _rayExcludes);
            var hit = GetWorld2D().DirectSpaceState.IntersectRay(query);
            if (hit.Count == 0) break;
            if (hit["collider"].AsGodotObject() is not Node2D body) break;
            Vector2 point = hit["position"].AsVector2();
            GlobalPosition = point;
            if (ResolveBody(body)) return;
            _rayExcludes.Add(hit["rid"].AsRid());
            start = point + _direction * 0.1f;
        }
        GlobalPosition = end;
        _lifetime -= (float)delta;
        if (_lifetime <= 0f) QueueFree();
    }

    private void OnBodyEntered(Node2D body) => ResolveBody(body);
    private bool ResolveBody(Node2D body)
    {
        if (_resolved || body == _source) return false;
        if (body is IDamageable { IsAlive: true, Faction: DamageFaction.Player } player)
        {
            var damage = new DamageInfo(_damage, body.GlobalPosition, _direction, _source);
            player.TakeDamage(in damage);
            if (_source is BaseEnemy owner) EnemyTrait.ApplyOnHit(owner, body);
            _resolved = true;
            QueueFree();
            return true;
        }
        else if (body is StaticBody2D or TileMapLayer)
        {
            Color tint = FlashGreenYellow ? ((int)(_clock * 6) % 2 == 0 ? new Color(0.04f, 0.75f, 0.26f) : new Color(1, 0.9f, 0.08f)) : AccentColor;
            ProjectileImpactBurst.Spawn(this, GlobalPosition, _direction, ProjectileImpactStyle.OrbDissolve,
                tint, ImpactScale * Mathf.Max(GlobalScale.X, GlobalScale.Y));
            _resolved = true;
            QueueFree();
            return true;
        }
        return false;
    }
}
