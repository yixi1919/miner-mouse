using Godot;
using MinerMouse.Combat;
using MinerMouse.Upgrades;
using MinerMouse.Weapons;
using MinerMouse.Rendering;

namespace MinerMouse.Player;

public partial class PlayerController : CharacterBody2D, IDamageable
{
    [Signal]
    public delegate void HealthChangedEventHandler(float currentHealth, float maximumHealth);

    [Signal]
    public delegate void MoveSpeedChangedEventHandler(float moveSpeed);

    [Signal]
    public delegate void ArrowAmmoChangedEventHandler(int currentAmmo, int maximumAmmo);

    [Signal]
    public delegate void GrenadeAmmoChangedEventHandler(int currentAmmo, int maximumAmmo);

    [Signal]
    public delegate void ResourceMagnetRangeChangedEventHandler(float bonusRange);

    [Signal]
    public delegate void DiedEventHandler();

    private static readonly StringName MoveLeftAction = "move_left";
    private static readonly StringName MoveRightAction = "move_right";
    private static readonly StringName MoveUpAction = "move_up";
    private static readonly StringName MoveDownAction = "move_down";

    [Export]
    public PlayerConfig? Config { get; set; }
    [Export] public int TargetPriority { get; set; }
    [Export(PropertyHint.Range, "0.01,1,0.01")] public float DashDurationSeconds { get; set; } = 0.2f;
    [Export(PropertyHint.Range, "1,3000,10")] public float DashSpeed { get; set; } = 900f;
    public bool DashUnlocked => _runtimeStats?.DashUnlocked ?? false;
    public bool InvincibleDashUnlocked => _runtimeStats?.InvincibleDashUnlocked ?? false;
    public bool CanInvincibleDash => DashUnlocked && InvincibleDashUnlocked &&
        Combat.SelectedSkill==ActiveSkillKind.Dash && DropEffects.InvincibleDashActive;
    public bool IsDashing => _dashRemaining > 0f;
    public bool IsDashInvulnerable => IsDashing && CanInvincibleDash;
    public Vector2 DashDirection { get; private set; }
    public float DashCooldownRemaining => _dashCooldownRemaining;
    private float _dashRemaining;
    private float _dashCooldownRemaining;

    public bool TryDash(Vector2 keyboardDirection)
    {
        if (!DashUnlocked || Combat.SelectedSkill!=ActiveSkillKind.Dash || !IsAlive || IsDashing || _dashCooldownRemaining > 0f ||
            IsStaggered || Combat.HeavyAttackActive || keyboardDirection.IsZeroApprox()) return false;
        DashDirection = new Vector2(Mathf.Sign(keyboardDirection.X), Mathf.Sign(keyboardDirection.Y)).Normalized();
        _dashRemaining = DashDurationSeconds;
        _dashCooldownRemaining = DashCooldownSeconds;
        return true;
    }

    public Vector2 MoveDirection { get; private set; }
    public float MaxHealth => _runtimeStats?.MaximumHealth ?? ((Config?.MaxHealth ?? 0f) + _maximumHealthBonus);
    public float CurrentHealth { get; private set; }
    public float MoveSpeed => _runtimeStats?.MoveSpeed ?? ((Config?.MoveSpeed ?? 0f) + _moveSpeedBonus);
    public int ArrowAmmo { get; private set; }
    public int MaxArrowAmmo => _runtimeStats?.ArrowCapacity ?? Config?.MaxArrowAmmo ?? 0;
    public int GrenadeAmmo { get; private set; }
    public int MaxGrenadeAmmo => _runtimeStats?.GrenadeCapacity ?? Config?.MaxGrenadeAmmo ?? 0;
    public float ArrowRefillProgress => ArrowAmmo >= MaxArrowAmmo ? 0 : Mathf.Clamp(_arrowRefillProgress, 0, 1);
    public float GrenadeRefillProgress => GrenadeAmmo >= MaxGrenadeAmmo ? 0 : Mathf.Clamp(_grenadeRefillProgress, 0, 1);
    public float MaximumStamina => _runtimeStats?.MaximumStamina ?? 30f;
    public float CurrentStamina { get; private set; }
    public float HealthRegenerationPerSecond => _runtimeStats?.HealthRegenerationPerSecond ?? 0f;
    public float DamageReduction => _runtimeStats?.DamageReduction ?? 0f;
    public float MeleeCriticalChance => _runtimeStats?.MeleeCriticalChance ?? 0.05f;
    public float CriticalDamageMultiplier => _runtimeStats?.CriticalDamageMultiplier ?? 1.5f;
    public float DashCooldownSeconds => _runtimeStats?.DashCooldownSeconds ?? 2f;
    public bool AutoAttackUnlocked => _runtimeStats?.AutoAttackUnlocked ?? false;
    public bool IsStaggered => _staggerRemaining > 0f;
    public PlayerCombatController Combat => GetNode<PlayerCombatController>("CombatController");
    public PlayerDropEffects DropEffects => GetNode<PlayerDropEffects>("DropEffects");
    public void Heal(float amount)
    {
        if (!IsAlive || amount<=0f)return;
        CurrentHealth=Mathf.Min(MaxHealth,CurrentHealth+amount);
        EmitSignal(SignalName.HealthChanged,CurrentHealth,MaxHealth);
    }
    public void LoseHealthFraction(float fraction)
    {
        CurrentHealth*=1f-Mathf.Clamp(fraction,0f,0.99f);
        EmitSignal(SignalName.HealthChanged,CurrentHealth,MaxHealth);
    }
    public bool AttacksBlocked => IsStaggered || Combat.HeavyAttackActive;
    private float _staggerRemaining;

    // Damage alone does not stagger. Abilities must explicitly enter this state.
    public void EnterStagger(float seconds)
    {
        if (seconds <= 0f || !IsAlive) return;
        _staggerRemaining = Mathf.Max(_staggerRemaining, seconds);
        _dashRemaining = 0f;
        GetNodeOrNull<MeleeAttackController>("CombatMount/MeleeAttack")?.InterruptAutoAttack();
        GetNodeOrNull<PlayerCombatController>("CombatController")?.InterruptAll();
        Velocity = Vector2.Zero;
    }
    public int CompanionCount => _runtimeStats?.CompanionCount ?? 0;
    public bool SprintUnlocked { get; private set; }
    public float SprintMultiplier { get; private set; } = 1f;
    public float ResourceMagnetRangeBonus { get; private set; }
    public bool IsAlive => CurrentHealth > 0f;
    public DamageFaction Faction => DamageFaction.Player;

    private float _maximumHealthBonus;
    private float _moveSpeedBonus;
    private UpgradeRuntimeStats? _runtimeStats;
    private float _arrowRefillProgress;
    private float _grenadeRefillProgress;

    public override void _Ready()
    {
        if (Config is not null)
        {
            CurrentHealth = Config.MaxHealth;
            ArrowAmmo = Config.MaxArrowAmmo;
            GrenadeAmmo = Config.MaxGrenadeAmmo;
            CurrentStamina = MaximumStamina;
            return;
        }

        GD.PushError($"{Name} requires a PlayerConfig resource.");
        SetPhysicsProcess(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        _dashCooldownRemaining = Mathf.Max(0f, _dashCooldownRemaining - (float)delta);
        _dashRemaining = Mathf.Max(0f, _dashRemaining - (float)delta);
        Regenerate((float)delta);
        if (IsStaggered)
        {
            _staggerRemaining = Mathf.Max(0f, _staggerRemaining - (float)delta);
            MoveDirection = Vector2.Zero;
            Velocity = Vector2.Zero;
            return;
        }
        MoveDirection = ReadMoveDirection();
        if (Combat.HeavyAttackActive) _dashRemaining = 0f;
        if (IsDashing)
        {
            MoveDirection = DashDirection;
            Velocity = DashDirection * DashSpeed;
        }
        else Velocity = MoveDirection * MoveSpeed * DropEffects.MoveSpeedMultiplier * (Combat.HeavyAttackActive ? 0.5f : 1f);
        MoveAndSlide();
    }

    public void TakeDamage(in DamageInfo damage)
    {
        if (damage.Amount <= 0f || !IsAlive || IsDashInvulnerable)
        {
            return;
        }

        float previousHealth = CurrentHealth;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - DropEffects.AbsorbDamage(damage.Amount * (1f - DamageReduction)));
        if (previousHealth > CurrentHealth)
        {
            DamagePopup.Spawn(this, previousHealth - CurrentHealth, new Color(1, 0.2f, 0.18f));
            PlayerDamageVignette.Pulse(this, (previousHealth - CurrentHealth) / Mathf.Max(1, MaxHealth));
        }
        EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
        if (!IsAlive)
        {
            Velocity = Vector2.Zero;
            _dashRemaining = 0f;
            SetPhysicsProcess(false);
            EmitSignal(SignalName.Died);
        }
    }

    public void AddMaximumHealth(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        _maximumHealthBonus += amount;
        CurrentHealth += amount;
        EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
    }

    public void AddMoveSpeed(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        _moveSpeedBonus += amount;
        EmitSignal(SignalName.MoveSpeedChanged, MoveSpeed);
    }

    public bool TryConsumeArrow()
    {
        if (!IsAlive || ArrowAmmo <= 0)
        {
            return false;
        }

        ArrowAmmo--;
        EmitSignal(SignalName.ArrowAmmoChanged, ArrowAmmo, MaxArrowAmmo);
        return true;
    }

    public int AddArrowAmmo(int amount)
    {
        if (amount <= 0 || ArrowAmmo >= MaxArrowAmmo)
        {
            return 0;
        }

        int previousAmmo = ArrowAmmo;
        ArrowAmmo = Mathf.Min(MaxArrowAmmo, ArrowAmmo + amount);
        if (ArrowAmmo >= MaxArrowAmmo) _arrowRefillProgress = 0;
        EmitSignal(SignalName.ArrowAmmoChanged, ArrowAmmo, MaxArrowAmmo);
        return ArrowAmmo - previousAmmo;
    }

    public bool TryConsumeGrenade()
    {
        if (!IsAlive || GrenadeAmmo <= 0)
        {
            return false;
        }

        GrenadeAmmo--;
        EmitSignal(SignalName.GrenadeAmmoChanged, GrenadeAmmo, MaxGrenadeAmmo);
        return true;
    }

    public int AddGrenadeAmmo(int amount)
    {
        if (amount <= 0 || GrenadeAmmo >= MaxGrenadeAmmo)
        {
            return 0;
        }

        int previousAmmo = GrenadeAmmo;
        GrenadeAmmo = Mathf.Min(MaxGrenadeAmmo, GrenadeAmmo + amount);
        if (GrenadeAmmo >= MaxGrenadeAmmo) _grenadeRefillProgress = 0;
        EmitSignal(SignalName.GrenadeAmmoChanged, GrenadeAmmo, MaxGrenadeAmmo);
        return GrenadeAmmo - previousAmmo;
    }

    public void UnlockSprint(float multiplier)
    {
        SprintUnlocked = true;
        SprintMultiplier = Mathf.Max(1f, multiplier);
    }

    public float GetEffectiveMoveSpeed(bool sprintRequested)
    {
        return sprintRequested && SprintUnlocked ? MoveSpeed * SprintMultiplier : MoveSpeed;
    }

    public void ApplyUpgradeStats(UpgradeRuntimeStats stats)
    {
        float previousMaximumHealth = MaxHealth;
        _runtimeStats = stats;
        CurrentHealth = previousMaximumHealth <= 0f
            ? MaxHealth
            : Mathf.Clamp(CurrentHealth / previousMaximumHealth * MaxHealth, 0f, MaxHealth);
        CurrentStamina = Mathf.Clamp(CurrentStamina, 0f, MaximumStamina);
        ArrowAmmo = Mathf.Min(ArrowAmmo, MaxArrowAmmo);
        GrenadeAmmo = Mathf.Min(GrenadeAmmo, MaxGrenadeAmmo);
        SprintUnlocked = stats.DashUnlocked;
        if (!stats.DashUnlocked) _dashRemaining = 0f;
        ResourceMagnetRangeBonus = stats.ResourcePickupRangeBonus;
        EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
        EmitSignal(SignalName.MoveSpeedChanged, MoveSpeed);
        EmitSignal(SignalName.ArrowAmmoChanged, ArrowAmmo, MaxArrowAmmo);
        EmitSignal(SignalName.GrenadeAmmoChanged, GrenadeAmmo, MaxGrenadeAmmo);
        EmitSignal(SignalName.ResourceMagnetRangeChanged, ResourceMagnetRangeBonus);
    }

    private void Regenerate(float delta)
    {
        if (_runtimeStats is null || !IsAlive) return;
        if (HealthRegenerationPerSecond > 0f && CurrentHealth < MaxHealth)
        {
            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + HealthRegenerationPerSecond * delta);
            EmitSignal(SignalName.HealthChanged, CurrentHealth, MaxHealth);
        }
        RefillAmmo(ref _arrowRefillProgress, _runtimeStats.ArrowReplenishmentPerSecond * delta, true);
        RefillAmmo(ref _grenadeRefillProgress, _runtimeStats.GrenadeReplenishmentPerSecond * delta, false);
    }

    private void RefillAmmo(ref float progress, float amount, bool arrow)
    {
        if (arrow ? ArrowAmmo >= MaxArrowAmmo : GrenadeAmmo >= MaxGrenadeAmmo) { progress = 0f; return; }
        progress += amount;
        int whole = Mathf.FloorToInt(progress);
        if (whole <= 0) return;
        progress -= whole;
        int added = arrow ? AddArrowAmmo(whole) : AddGrenadeAmmo(whole);
        if (arrow ? ArrowAmmo >= MaxArrowAmmo : GrenadeAmmo >= MaxGrenadeAmmo) progress = 0;
        if (added < whole) progress = Mathf.Min(progress, 0.999f);
    }

    public void AddResourceMagnetRange(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        ResourceMagnetRangeBonus += amount;
        EmitSignal(SignalName.ResourceMagnetRangeChanged, ResourceMagnetRangeBonus);
    }

    private static Vector2 ReadMoveDirection()
    {
        var rawDirection = new Vector2(
            Input.GetActionStrength(MoveRightAction) - Input.GetActionStrength(MoveLeftAction),
            Input.GetActionStrength(MoveDownAction) - Input.GetActionStrength(MoveUpAction));

        return rawDirection.LengthSquared() > 1f
            ? rawDirection.Normalized()
            : rawDirection;
    }
}
