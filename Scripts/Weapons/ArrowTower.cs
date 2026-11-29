using Godot;
using MinerMouse.Combat;

namespace MinerMouse.Weapons;

public partial class ArrowTower : StaticBody2D, IDamageable
{
    [Export] public int TargetPriority { get; set; } = 10;
    public float Range { get; set; } = 350f;
    public float Damage { get; set; } = 20f;
    public float Lifetime { get; set; } = 10f;
    public Node? Source { get; set; }
    public float Health { get; private set; } = 80f;
    public bool IsAlive => Health > 0f && Lifetime > 0f;
    public DamageFaction Faction => DamageFaction.Player;
    private float _cooldown;
    private Vector2 _shot;
    private float _shotVisual;
    public override void _Ready()
    {
        AddToGroup("enemy_targets");
        CollisionLayer = 1;
        CollisionMask = 0;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = 16f } });
    }
    public void TakeDamage(in DamageInfo damage)
    {
        Health = Mathf.Max(0f, Health - damage.Amount);
        if (!IsAlive) QueueFree();
    }
    public override void _Draw()
    {
        DrawRect(new Rect2(-14, -30, 28, 30), Colors.SkyBlue);
        DrawCircle(Vector2.Zero, Range, new Color(0.3f, 0.6f, 1f, 0.15f), false);
        if (_shotVisual > 0f) DrawLine(new Vector2(0,-20), ToLocal(_shot), Colors.Yellow, 3f);
    }
    public override void _PhysicsProcess(double delta)
    {
        Lifetime -= (float)delta;
        if (!IsAlive) { QueueFree(); return; }
        _shotVisual -= (float)delta;
        _cooldown -= (float)delta;
        if (_cooldown <= 0f && AttackDamageRules.SelectEnemy(this, Range) is { } enemy)
        {
            _shot = enemy.GlobalPosition;
            _shotVisual = 0.1f;
            AttackDamageRules.Hit(enemy, Damage, AttackKind.Tower, Source);
            _cooldown = 0.5f;
        }
        QueueRedraw();
    }
}
