using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Economy;
using MinerMouse.Player;
using MinerMouse.World.Grid;
using MinerMouse.Rendering;

namespace MinerMouse.Enemies;

public abstract partial class BaseEnemy : CharacterBody2D, IDamageable
{
    [Signal]
    public delegate void HealthChangedEventHandler(float currentHealth, float maximumHealth);

    [Signal]
    public delegate void DiedEventHandler();

    [Export]
    public EnemyConfig? Config { get; set; }
    [Export] public int AttackPriority { get; set; }
    [Export] public bool HeavyArmored { get; set; }
    [Export] public bool Elite { get; set; }
    public bool IsHeavyArmored => HeavyArmored || System.Linq.Enumerable.Any(Traits, trait => trait is ArmorTrait);

    [Export]
    public Godot.Collections.Array<EnemyTrait> Traits { get; set; } = new();

    [Export]
    public EnemyMovementMode MovementMode { get; set; } = EnemyMovementMode.Direct;

    [Export(PropertyHint.Range, "0.01,1,0.01")]
    public float FlowDirectionSmoothing { get; set; } = 0.2f;

    [Export] public bool IsFlying { get; set; }
    [Export] public bool FitCollisionToArtwork { get; set; }
    [Export] public IdleMotion IdleAnimation { get; set; } = IdleMotion.Walk;
    [Export] public EnemyDeathEffect? DeathEffect { get; set; }
    [Export(PropertyHint.Range, "0,2,0.05")] public float KnockbackMultiplier { get; set; } = 1f;
    public Vector2 KnockbackVelocity { get; private set; }
    private ActorFeedback? _feedback;

    public float Health => CurrentHealth;
    public float CurrentHealth { get; private set; }
    public float MaxHealth => Config?.MaxHealth ?? 0f;
    public float MoveSpeed => Config?.MoveSpeed ?? 0f;
    public float AttackDamage => Config?.AttackDamage ?? 0f;
    public bool IsAlive => CurrentHealth > 0f;
    public DamageFaction Faction => DamageFaction.Enemy;

    protected Node2D? Target { get; private set; }
    protected bool IsDying { get; private set; }
    protected virtual bool CountsAsElite => Elite;
    protected float AttackCooldownRemaining { get; private set; }
    private FlowFieldManager? _flowField;
    private Vector2 _smoothedFlowDirection;
    private sealed class PoisonEffect
    {
        public float Remaining;
        public float Tick;
        public float Damage;
        public Node? Source;
    }
    private readonly System.Collections.Generic.Dictionary<ulong, PoisonEffect> _poisons = new();
    public bool IsPoisoned => _poisons.Count > 0;
    public void ApplyPoison(ulong fieldId, float duration, float damagePerTick, Node? source)
    {
        if (!_poisons.TryGetValue(fieldId, out var effect)) _poisons[fieldId] = effect = new PoisonEffect();
        effect.Remaining = duration; effect.Damage = damagePerTick; effect.Source = source;
    }
    public override void _PhysicsProcess(double delta)
    {
        foreach (ulong id in new System.Collections.Generic.List<ulong>(_poisons.Keys))
        {
            var effect = _poisons[id];
            effect.Remaining -= (float)delta;
            effect.Tick -= (float)delta;
            if (effect.Remaining <= 0f) { _poisons.Remove(id); continue; }
            if (effect.Tick <= 0f)
            {
                effect.Tick += 0.5f;
                AttackDamageRules.Hit(this, effect.Damage, AttackKind.Poison,
                    IsInstanceValid(effect.Source) ? effect.Source : null);
            }
        }
    }

    public override void _Ready()
    {
        AddToGroup("enemy");
        WorldVisualPresentation.ApplyEnemy(this);
        if (FitCollisionToArtwork) WorldVisualPresentation.FitEnemyCollision(this);
        if (IsFlying) { CollisionLayer = 2; CollisionMask = 2; MovementMode = EnemyMovementMode.Direct; }
        if (GetNodeOrNull<Node2D>("VisualRoot") is { } visual)
        {
            _feedback = ActorFeedback.Attach(this, visual, IsFlying ? IdleMotion.Fly : IdleAnimation, true);
        }
        if (Config is null || Config.MaxHealth <= 0f)
        {
            GD.PushError($"{Name} requires a valid EnemyConfig resource.");
            SetPhysicsProcess(false);
            return;
        }

        CurrentHealth = Config.MaxHealth;
        CallDeferred(MethodName.AcquirePlayerTarget);
        CallDeferred(MethodName.AcquireFlowField);
    }

    public void TakeDamage(in DamageInfo damage)
    {
        if (damage.Amount <= 0f || !IsAlive)
        {
            return;
        }

        float finalDamage = damage.Amount;
        foreach (EnemyTrait trait in Traits)
        {
            finalDamage = trait.ModifyIncomingDamage(this, damage, finalDamage);
        }

        if (finalDamage <= 0f)
        {
            return;
        }

        float previousHealth = CurrentHealth;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - finalDamage);
        DamagePopup.ForHit(this, damage, previousHealth - CurrentHealth);
        _feedback?.Hit();
        if (damage.Knockback > 0 && damage.Source is PlayerController)
        {
            Vector2 direction = damage.Direction;
            if (direction.IsZeroApprox() && damage.Source is Node2D source) direction = GlobalPosition - source.GlobalPosition;
            KnockbackVelocity = direction.Normalized() * damage.Knockback * KnockbackMultiplier;
        }
        EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
        if (!IsAlive)
        {
            Die();
        }
    }

    public virtual void Die()
    {
        if (IsDying)
        {
            return;
        }

        IsDying = true;
        if (CurrentHealth > 0f)
        {
            CurrentHealth = 0f;
            EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
        }

        SetPhysicsProcess(false);
        CollisionLayer = 0;
        CollisionMask = 0;
        KnockbackVelocity = Vector2.Zero;
        Velocity = Vector2.Zero;

        GameManager gameManager = GetNode<GameManager>("/root/GameManager");
        if (CountsAsElite) gameManager.RecordEliteKill();
        else gameManager.RecordNormalEnemyKill();

        int coinCount = GetNodeOrNull<CoinDropper>("CoinDropper")?.SpawnDrops() ?? 0;
        GD.Print($"ENEMY_COIN_DROP: {Name} spawned {coinCount} coins.");
        EmitSignal(SignalName.Died);
        (DeathEffect ?? new EnemyDeathEffect()).Play(this);
    }

    public void SetTarget(Node2D player)
    {
        if (Target is not null && IsInstanceValid(Target) && Target != player)
        {
            if (Target is PhysicsBody2D oldBody) RemoveCollisionExceptionWith(oldBody);
        }

        Target = player;
        if (player is PhysicsBody2D body) AddCollisionExceptionWith(body);
    }

    protected bool TryGetActiveTarget(out Node2D target)
    {
        target = Target!;
        return IsAlive && target is not null && IsInstanceValid(target) && target is IDamageable { IsAlive: true };
    }

    public void TickAttackCooldown(float delta)
    {
        AttackCooldownRemaining = Mathf.Max(0f, AttackCooldownRemaining - delta);
    }

    protected bool IsAttackReady => AttackCooldownRemaining <= 0f;

    protected void RestartAttackCooldown()
    {
        AttackCooldownRemaining = Config?.AttackCooldown ?? 0f;
    }

    public void MoveInDirection(Vector2 direction)
    {
        Velocity = direction.IsZeroApprox() ? Vector2.Zero : direction.Normalized() * MoveSpeed * (IsPoisoned ? 0.8f : 1f);
        MoveAndSlide();
    }

    public void MoveTowardTarget(Vector2 directDirection)
    {
        if (Target is not PlayerController) { MoveInDirection(directDirection); return; }
        if (MovementMode == EnemyMovementMode.Direct)
        {
            MoveInDirection(directDirection);
            return;
        }

        if (_flowField is null || !IsInstanceValid(_flowField))
        {
            AcquireFlowField();
        }

        if (_flowField is null || !_flowField.IsActive)
        {
            StopMoving();
            return;
        }

        bool recoveringFromBlockedCell = _flowField.Grid is not null &&
            _flowField.Grid.IsNavigationBlocked(_flowField.Grid.WorldToCell(GlobalPosition));

        Vector2 flowDirection = _flowField.GetDirection(GlobalPosition);
        if (flowDirection.IsZeroApprox() &&
            _flowField.Grid is not null &&
            _flowField.Grid.WorldToCell(GlobalPosition) == _flowField.Grid.FlowTargetCell)
        {
            flowDirection = directDirection;
        }

        if (flowDirection.IsZeroApprox())
        {
            StopMoving();
            return;
        }

        _smoothedFlowDirection = recoveringFromBlockedCell || _smoothedFlowDirection.IsZeroApprox()
            ? flowDirection
            : _smoothedFlowDirection.Lerp(flowDirection, FlowDirectionSmoothing).Normalized();

        MoveInDirection(_smoothedFlowDirection);
    }

    public void StopMoving()
    {
        Velocity = Vector2.Zero;
    }

    public bool ProcessKnockback(float delta)
    {
        if (KnockbackVelocity.LengthSquared() < 4f) { KnockbackVelocity = Vector2.Zero; return false; }
        Velocity = KnockbackVelocity;
        MoveAndSlide();
        KnockbackVelocity = KnockbackVelocity.MoveToward(Vector2.Zero, 950f * delta);
        return true;
    }

    private void AcquirePlayerTarget()
    {
        if (GetTree().GetFirstNodeInGroup("player") is PlayerController player)
        {
            SetTarget(player);
        }
    }

    private void AcquireFlowField()
    {
        _flowField = GetTree().GetFirstNodeInGroup("flow_field_manager") as FlowFieldManager;
    }
}
