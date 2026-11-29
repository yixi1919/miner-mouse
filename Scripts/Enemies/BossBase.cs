using Godot;
using MinerMouse.Combat;
using MinerMouse.Economy;
using MinerMouse.Player;
using MinerMouse.Rendering;

namespace MinerMouse.Enemies;

public abstract partial class BossBase : CharacterBody2D, IDamageable
{
    [Signal]
    public delegate void HealthChangedEventHandler(float currentHealth, float maximumHealth);

    [Signal]
    public delegate void FightStartedEventHandler();

    [Signal]
    public delegate void DiedEventHandler();

    [Export]
    public BossConfig? Config { get; set; }

    public float CurrentHealth { get; private set; }
    public float MaxHealth => Config?.MaxHealth ?? 0f;
    public float MoveSpeed => Config?.MoveSpeed ?? 0f;
    public bool IsAlive => CurrentHealth > 0f;
    public bool FightActive { get; private set; }
    public DamageFaction Faction => DamageFaction.Enemy;

    protected PlayerController? Target { get; private set; }
    protected bool IsDying { get; private set; }

    public override void _Ready()
    {
        if (Config is null || Config.MaxHealth <= 0f)
        {
            GD.PushError($"{Name} requires a valid BossConfig.");
            SetPhysicsProcess(false);
            return;
        }

        CurrentHealth = Config.MaxHealth;
        CallDeferred(MethodName.AcquirePlayerTarget);
    }

    public void TakeDamage(in DamageInfo damage)
    {
        if (damage.Amount <= 0f || !IsAlive)
        {
            return;
        }

        BeginFight();
        float previousHealth = CurrentHealth;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage.Amount);
        DamagePopup.ForHit(this, damage, previousHealth - CurrentHealth);
        EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
        if (!IsAlive)
        {
            Die();
        }
    }

    public void BeginFight()
    {
        if (FightActive || !IsAlive)
        {
            return;
        }

        FightActive = true;
        EmitSignal(SignalName.FightStarted);
    }

    public virtual void Die()
    {
        if (IsDying)
        {
            return;
        }

        IsDying = true;
        FightActive = false;
        CurrentHealth = 0f;
        Velocity = Vector2.Zero;
        SetPhysicsProcess(false);
        CollisionLayer = 0;
        CollisionMask = 0;
        OnDeathStarted();

        CoinDropper? dropper = GetNodeOrNull<CoinDropper>("CoinDropper");
        int dropCount = dropper?.SpawnDrops() ?? 0;
        string resourceName = dropper?.DroppedCurrency.GetDisplayName() ?? "资源";
        GD.Print($"BOSS_RESOURCE_DROP: {Name} spawned {dropCount} {resourceName}.");
        EmitSignal(SignalName.Died);
        Visible = false;
        QueueFree();
    }

    public void SetTarget(PlayerController player)
    {
        Target = player;
    }

    protected virtual void OnDeathStarted()
    {
    }

    private void AcquirePlayerTarget()
    {
        if (GetTree().GetFirstNodeInGroup("player") is PlayerController player)
        {
            SetTarget(player);
        }
    }
}
