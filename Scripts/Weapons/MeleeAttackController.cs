using System.Collections.Generic;
using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;
using MinerMouse.Upgrades;

namespace MinerMouse.Weapons;

public partial class MeleeAttackController : Node2D
{
    [Signal]
    public delegate void StatsChangedEventHandler(float damage, float attackCooldown);

    [Signal]
    public delegate void AttackPerformedEventHandler(Vector2 direction);

    private static readonly StringName MeleeAttackAction = "melee_attack";
    private const int MaximumHitResults = 64;
    private const float AttackVisualDuration = 0.1f;
    private const int AttackVisualSegments = 20;

    [Export]
    public MeleeWeaponConfig? Config { get; set; }

    [Export]
    public NodePath SourcePath { get; set; } = "../..";

    [Export(PropertyHint.Layers2DPhysics)]
    public uint TargetCollisionMask { get; set; } = 7;

    [Export] public bool ShowPlaceholderVisual { get; set; }

    private Node2D _source = null!;
    private Polygon2D _attackVisual = null!;
    private CollisionPolygon2D _attackPolygon = null!;
    private float _cooldownRemaining;
    private float _visualRemaining;
    private float _damageBonus;
    private float _attackSpeedBonus;
    private float _attackRangeBonus;
    private UpgradeRuntimeStats? _runtimeStats;
    private readonly MeleeAttackInputState _attackInput = new();
    public bool AutoAttackActive => _attackInput.AutoAttackActive;
    public bool AutoAttackHoldProgressVisible => _attackInput.HoldProgressVisible;
    public float AutoAttackHoldProgress => _attackInput.HoldProgress;

    public float Damage => _runtimeStats?.MeleeDamage ?? ((Config?.Damage ?? 0f) + _damageBonus);
    public float AttackCooldown => Config is null
        ? 0f
        : (_runtimeStats is null ? Config.AttackCooldown / (1f + _attackSpeedBonus) : 1f / _runtimeStats.MeleeAttacksPerSecond)
            / ((_source as PlayerController)?.DropEffects.AttackSpeedMultiplier ?? 1f);
    public float AttackRange => (Config?.AttackRange ?? 0f) + _attackRangeBonus;
    public float KnockbackForce => _runtimeStats?.KnockbackForce ?? 0f;
    public float ArmorPenetration => _runtimeStats?.ArmorPenetration ?? 0f;

    public override void _Ready()
    {
        AddToGroup("melee_weapon");
        _source = GetNode<Node2D>(SourcePath);
        _attackVisual = GetNode<Polygon2D>("AttackVisual");
        _attackPolygon = _source.GetNode<CollisionPolygon2D>(
            "Visuals/MotionRoot/SlashOrbit/Slash/SlashHitbox/CollisionPolygon2D");

        if (Config is null)
        {
            GD.PushError($"{Name} requires a MeleeWeaponConfig resource.");
            SetPhysicsProcess(false);
            return;
        }

        _attackVisual.Polygon = CreateRangePolygon(AttackRange);
        _attackVisual.Visible = false;
    }

    public override void _PhysicsProcess(double delta)
    {
        float elapsed = (float)delta;
        _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - elapsed);
        UpdateAttackVisual(elapsed);
    }

    public void UpdateAttackInput(double delta, bool allowed)
    {
        if (!allowed || (_source is PlayerController player && (!player.IsAlive || player.AttacksBlocked)))
        {
            InterruptAutoAttack();
            return;
        }

        if (_attackInput.Update(delta,
            Input.IsActionPressed(MeleeAttackAction),
            Input.IsActionJustPressed(MeleeAttackAction),
            Input.IsActionJustReleased(MeleeAttackAction),
            (_source as PlayerController)?.AutoAttackUnlocked ?? false))
        {
            TryAttack(GetGlobalMousePosition() - GlobalPosition);
        }
    }

    public void InterruptAutoAttack() => _attackInput.Interrupt();

    public bool TryAttack(Vector2 worldDirection)
    {
        if (Config is null || _cooldownRemaining > 0f ||
            (_source is PlayerController playerSource && (!playerSource.IsAlive || playerSource.AttacksBlocked || playerSource.Combat.PickaxeActive)))
        {
            return false;
        }

        Vector2 attackDirection = worldDirection.IsZeroApprox()
            ? Vector2.Right
            : worldDirection.Normalized();

        Rotation = attackDirection.Angle();
        _cooldownRemaining = AttackCooldown;
        _visualRemaining = ShowPlaceholderVisual ? AttackVisualDuration : 0f;
        _attackVisual.Visible = ShowPlaceholderVisual;
        if (_source is PlayerController sourcePlayer) sourcePlayer.Combat.BeginPickaxe();

        EmitSignal(SignalName.AttackPerformed, attackDirection);
        DamageTargets(attackDirection);
        return true;
    }

    public void AddDamage(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        _damageBonus += amount;
        EmitSignal(SignalName.StatsChanged, Damage, AttackCooldown);
    }

    public void AddAttackSpeed(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        _attackSpeedBonus += amount;
        EmitSignal(SignalName.StatsChanged, Damage, AttackCooldown);
    }

    public void AddAttackRange(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        _attackRangeBonus += amount;
        _attackVisual.Polygon = CreateRangePolygon(AttackRange);
    }

    public void ApplyUpgradeStats(UpgradeRuntimeStats stats)
    {
        _runtimeStats = stats;
        if (!stats.AutoAttackUnlocked) InterruptAutoAttack();
        EmitSignal(SignalName.StatsChanged, Damage, AttackCooldown);
    }

    private void DamageTargets(Vector2 attackDirection)
    {
        if (_attackPolygon.Polygon.Length < 3) return;
        var attackShape = new ConvexPolygonShape2D { Points = _attackPolygon.Polygon };
        var query = new PhysicsShapeQueryParameters2D
        {
            Shape = attackShape,
            Transform = _attackPolygon.GlobalTransform,
            CollisionMask = TargetCollisionMask,
            CollideWithBodies = true,
            CollideWithAreas = false
        };

        var damagedObjects = new HashSet<ulong>();
        var hits = GetWorld2D().DirectSpaceState.IntersectShape(query, MaximumHitResults);

        foreach (var hit in hits)
        {
            GodotObject? collider = hit["collider"].AsGodotObject();
            if (collider is not Node2D target || target == _source || collider is not IDamageable damageable || !damageable.IsAlive)
            {
                continue;
            }

            if (!damagedObjects.Add(target.GetInstanceId()))
            {
                continue;
            }

            float dealtDamage = Damage;
            bool critical = _source is PlayerController player && GD.Randf() < player.MeleeCriticalChance;
            if (critical)
                dealtDamage *= ((PlayerController)_source!).CriticalDamageMultiplier;
            AttackDamageRules.Hit(target,dealtDamage,AttackKind.Pickaxe,_source,critical);
        }
    }

    private void UpdateAttackVisual(float delta)
    {
        if (_visualRemaining <= 0f)
        {
            return;
        }

        _visualRemaining = Mathf.Max(0f, _visualRemaining - delta);
        if (_visualRemaining <= 0f)
        {
            _attackVisual.Visible = false;
        }
    }

    private static Vector2[] CreateRangePolygon(float attackRange)
    {
        float radius = attackRange * 0.5f;
        var points = new Vector2[AttackVisualSegments];

        for (int index = 0; index < AttackVisualSegments; index++)
        {
            float angle = Mathf.Tau * index / AttackVisualSegments;
            points[index] = new Vector2(radius, 0f) + Vector2.FromAngle(angle) * radius;
        }

        return points;
    }
}
