using System.Collections.Generic;
using Godot;
using MinerMouse.Combat;
using MinerMouse.Rendering;

namespace MinerMouse.Weapons;

public partial class ArrowProjectile : Area2D
{
    [Export]
    public ArrowProjectileConfig? Config { get; set; }

    [Export(PropertyHint.Layers2DPhysics)]
    public uint TargetCollisionMask { get; set; } = 7;

    private readonly HashSet<ulong> _hitObjects = new();
    private readonly Godot.Collections.Array<Rid> _excludedBodies = new();
    private Node2D? _source;
    private Vector2 _direction = Vector2.Right;
    private float _lifetimeRemaining;
    private int _remainingPierces;
    private bool _initialized;
    private float _damage;
    private float _speed;

    public int RemainingPierces => _remainingPierces;
    public float Damage => _damage;
    public float FlightSpeed => _speed;
    private void ObstacleImpact(Vector2 point)
    {
        ProjectileImpactBurst.Spawn(this, point, _direction, ProjectileImpactStyle.ArrowSplinters, new Color(0.8f, 0.68f, 0.43f));
    }

    public override void _Ready()
    {
        if (Config is null)
        {
            GD.PushError($"{Name} requires an ArrowProjectileConfig resource.");
            QueueFree();
            return;
        }

        _lifetimeRemaining = Config.Lifetime;
        _remainingPierces = Config.ArrowPierceCount;
        _damage = Config.Damage;
        _speed = Config.Speed;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (!_initialized || Config is null)
        {
            return;
        }

        MoveAndDamage(_speed * (float)delta);
        _lifetimeRemaining -= (float)delta;
        if (_lifetimeRemaining <= 0f)
        {
            QueueFree();
        }
    }

    public void Initialize(Node2D source, Vector2 direction, int additionalPierce = 0, float damage = 0f, float speed = 0f)
    {
        _source = source;
        if (source is CollisionObject2D collisionSource)
        {
            _excludedBodies.Add(collisionSource.GetRid());
        }
        _direction = direction.IsZeroApprox() ? Vector2.Right : direction.Normalized();
        _remainingPierces += Mathf.Max(0, additionalPierce);
        if (damage > 0f) _damage = damage;
        if (speed > 0f) _speed = speed;
        Rotation = _direction.Angle();
        _initialized = true;
    }

    private void MoveAndDamage(float distance)
    {
        if (Config is null || distance <= 0f)
        {
            return;
        }

        Vector2 segmentStart = GlobalPosition;
        Vector2 segmentEnd = segmentStart + _direction * distance;

        while (segmentStart.DistanceSquaredTo(segmentEnd) > 0.01f)
        {
            PhysicsRayQueryParameters2D query = PhysicsRayQueryParameters2D.Create(
                segmentStart,
                segmentEnd,
                TargetCollisionMask,
                _excludedBodies);
            query.CollideWithBodies = true;
            query.CollideWithAreas = false;

            Godot.Collections.Dictionary hit = GetWorld2D().DirectSpaceState.IntersectRay(query);
            if (hit.Count == 0)
            {
                GlobalPosition = segmentEnd;
                return;
            }

            GodotObject? collider = hit["collider"].AsGodotObject();
            Vector2 hitPoint = hit["position"].AsVector2();
            if (collider is not CollisionObject2D collisionBody || collider is not Node2D target)
            {
                if (collider is Node2D) ObstacleImpact(hitPoint);
                QueueFree();
                return;
            }

            _excludedBodies.Add(collisionBody.GetRid());
            segmentStart = hitPoint + _direction * 0.1f;

            if (target == _source || target is not IDamageable damageable || !damageable.IsAlive)
            {
                if (target is StaticBody2D or TileMapLayer) ObstacleImpact(hitPoint);
                QueueFree();
                return;
            }

            if (!_hitObjects.Add(target.GetInstanceId()))
            {
                continue;
            }

            AttackDamageRules.Hit(target, _damage, AttackKind.Arrow, _source);
            _remainingPierces--;
            // A rock always absorbs the arrow, even when this hit destroys the rock.
            if (target is MinerMouse.World.FlowRock || _remainingPierces <= 0)
            {
                if (target is MinerMouse.World.FlowRock) ObstacleImpact(hitPoint);
                GlobalPosition = hitPoint;
                QueueFree();
                return;
            }
        }
    }
}
