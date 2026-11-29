using Godot;
using MinerMouse.Autoload;
using MinerMouse.Player;
using MinerMouse.Upgrades;

namespace MinerMouse.Weapons;

public partial class BowController : Node2D
{
    [Export] public float MinimumChargeSeconds { get; set; } = 0.5f;
    [Export] public float FullChargeSeconds { get; set; } = 1f;
    public bool IsCharging { get; private set; }
    public float ChargeSeconds { get; private set; }
    public bool CanReleaseChargedShot => _player.Combat.QuickShotUnlocked || ChargeSeconds >= MinimumChargeSeconds;
    public Color ChargeFillColor => CanReleaseChargedShot ? Colors.Yellow : new Color(1f, 0.15f, 0.12f);

    [Export]
    public PackedScene? ArrowScene { get; set; }

    [Export]
    public NodePath SourcePath { get; set; } = "../..";

    [Export]
    public NodePath SpawnPointPath { get; set; } = "../AttackOrigin";

    private PlayerController _player = null!;
    private Marker2D _spawnPoint = null!;

    public int AdditionalPierce { get; private set; }
    public float ArrowDamage { get; private set; } = 40f;
    public float ArrowFlightSpeed { get; private set; } = 1000f;

    public override void _Ready()
    {
        AddToGroup("bow_weapon");
        _player = GetNode<PlayerController>(SourcePath);
        _spawnPoint = GetNode<Marker2D>(SpawnPointPath);
        if (ArrowScene is null)
        {
            GD.PushError($"{Name} requires an ArrowScene.");
            SetProcess(false);
        }
    }

    public void BeginCharge()
    {
        if (_player.AttacksBlocked || _player.ArrowAmmo <= 0) return;
        IsCharging = true; ChargeSeconds = 0f; QueueRedraw();
    }

    public void CancelCharge() { IsCharging = false; ChargeSeconds = 0f; QueueRedraw(); }

    public void TickCharge(float delta, bool released)
    {
        if (!IsCharging) return;
        if (_player.AttacksBlocked) { CancelCharge(); return; }
        ChargeSeconds = Mathf.Min(FullChargeSeconds, ChargeSeconds + delta * _player.DropEffects.AttackSpeedMultiplier);
        if (released)
        {
            float charge = ChargeSeconds;
            CancelCharge();
            TryShoot(GetGlobalMousePosition() - _spawnPoint.GlobalPosition, charge);
        }
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (!IsCharging) return;
        DrawRect(new Rect2(-27,-102,54,11), new Color(0.09f,0.07f,0.05f,0.95f));
        float width = 50 * Mathf.Clamp(ChargeSeconds / Mathf.Max(0.01f, FullChargeSeconds), 0f, 1f);
        if (CanReleaseChargedShot) width = Mathf.Max(2, width);
        DrawRect(new Rect2(-25,-100,width,7), ChargeFillColor);
    }

    public bool TryShoot(Vector2 worldDirection, float chargeSeconds = 1f)
    {
        if (ArrowScene is null || !_player.IsAlive || _player.AttacksBlocked || _player.Combat.PickaxeActive || worldDirection.IsZeroApprox() ||
            (!_player.Combat.QuickShotUnlocked && chargeSeconds < MinimumChargeSeconds))
        {
            return false;
        }

        if (!_player.TryConsumeArrow())
        {
            return false;
        }

        _player.GetNodeOrNull<MeleeAttackController>("CombatMount/MeleeAttack")?.InterruptAutoAttack();

        ArrowProjectile arrow = ArrowScene.Instantiate<ArrowProjectile>();
        Node projectileParent = _player.GetParent();
        projectileParent.AddChild(arrow);
        arrow.GlobalPosition = _spawnPoint.GlobalPosition;
        float ratio = Mathf.Clamp(Mathf.Max(MinimumChargeSeconds, chargeSeconds) / FullChargeSeconds, 0f, 1f);
        arrow.Initialize(_player, worldDirection, AdditionalPierce, ArrowDamage * ratio, ArrowFlightSpeed * ratio);
        GetNode<GameManager>("/root/GameManager").RecordArrowUsed();
        return true;
    }

    public void ApplyUpgradeStats(UpgradeRuntimeStats stats)
    {
        AdditionalPierce = Mathf.Max(0, stats.ArrowPierce - 3);
        ArrowDamage = stats.ArrowDamage;
        ArrowFlightSpeed = stats.ArrowFlightSpeed;
    }

    public void AddPierce(int amount)
    {
        if (amount > 0)
        {
            AdditionalPierce += amount;
        }
    }
}
