using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;

namespace MinerMouse.Weapons;

public partial class HeavySkillAttack : Area2D
{
    [Export] public float WindupSeconds { get; set; } = 0.45f;
    [Export] public float RecoverySeconds { get; set; } = 0.25f;
    [Export] public float Damage { get; set; } = 80f;
    [Export] public float HammerRadius { get; set; } = 75f;
    public bool Active { get; private set; }
    private float _elapsed;
    private bool _hit;
    private ActiveSkillKind _kind;
    private PlayerController _player = null!;
    public override void _Ready() { _player = GetParent<PlayerController>(); Visible = false; }
    public void Start(ActiveSkillKind kind, Vector2 direction)
    {
        _kind = kind; _elapsed = 0f; _hit = false; Active = true; Visible = true;
        Rotation = direction.Angle();
    }
    public void Cancel() { Active = false; Visible = false; }
    public override void _PhysicsProcess(double delta)
    {
        if (!Active) return;
        if (!_player.IsAlive || _player.IsStaggered) { Cancel(); return; }
        _elapsed += (float)delta;
        if (!_hit && _elapsed >= WindupSeconds)
        {
            _hit = true;
            if (_kind == ActiveSkillKind.Greatsword)
            {
                var polygon = GetNode<CollisionPolygon2D>("GreatswordRange");
                if (polygon.Polygon.Length >= 3)
                    AttackDamageRules.Area(this, new ConvexPolygonShape2D { Points = polygon.Polygon },
                        polygon.GlobalTransform, Damage, AttackKind.Greatsword, _player);
            }
            else
                AttackDamageRules.Area(this, new CircleShape2D { Radius = HammerRadius },
                    new Transform2D(0f, ToGlobal(new Vector2(65,0))), Damage, AttackKind.Hammer, _player);
        }
        if (_elapsed >= WindupSeconds + RecoverySeconds) Cancel();
        QueueRedraw();
    }
    public override void _Draw()
    {
        if (!Active) return;
        var color = _hit ? new Color(1,0.7f,0.1f,0.65f) : new Color(1,0.7f,0.1f,0.2f);
        if (_kind == ActiveSkillKind.Hammer) DrawCircle(new Vector2(65,0), HammerRadius, color);
        else DrawColoredPolygon(GetNode<CollisionPolygon2D>("GreatswordRange").Polygon, color);
        // A visible windup swing, separate from the damage shape.
        DrawLine(Vector2.Zero, Vector2.FromAngle(-1.2f + Mathf.Min(1f,_elapsed / WindupSeconds) * 2.4f) * 90f,
            Colors.Orange, 10f);
    }
}
