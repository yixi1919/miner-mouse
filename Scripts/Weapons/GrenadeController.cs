using Godot;
using MinerMouse.Autoload;
using MinerMouse.Player;
using MinerMouse.Upgrades;

namespace MinerMouse.Weapons;

public partial class GrenadeController : Node2D
{
    [Export]
    public PackedScene? GrenadeScene { get; set; }

    [Export]
    public NodePath SourcePath { get; set; } = "../..";

    [Export]
    public NodePath SpawnPointPath { get; set; } = "../BombOrigin";

    private PlayerController _player = null!;
    private Marker2D _spawnPoint = null!;

    public float ExplosionRadiusBonus { get; private set; }
    public float DamageBonus { get; private set; }

    public override void _Ready()
    {
        AddToGroup("grenade_weapon");
        _player = GetNode<PlayerController>(SourcePath);
        _spawnPoint = GetNode<Marker2D>(SpawnPointPath);
        if (GrenadeScene is null)
        {
            GD.PushError($"{Name} requires a GrenadeScene.");
            SetProcess(false);
        }
    }

    public bool TryThrow(Vector2 worldOffset)
    {
        if (GrenadeScene is null || !_player.IsAlive || _player.AttacksBlocked ||
            !_player.TryConsumeGrenade())
        {
            return false;
        }

        GrenadeProjectile grenade = GrenadeScene.Instantiate<GrenadeProjectile>();
        _player.GetParent().AddChild(grenade);
        grenade.GlobalPosition = _spawnPoint.GlobalPosition;
        grenade.Initialize(
            _player,
            _player.GlobalPosition + worldOffset,
            ExplosionRadiusBonus,
            DamageBonus,
            _player.Combat.BombThrowUnlocked);
        GetNode<GameManager>("/root/GameManager").RecordGrenadeUsed();
        return true;
    }

    public void AddExplosionRadius(float amount)
    {
        if (amount > 0f)
        {
            ExplosionRadiusBonus += amount;
        }
    }

    public void AddDamage(float amount)
    {
        if (amount > 0f)
        {
            DamageBonus += amount;
        }
    }

    public void ApplyUpgradeStats(UpgradeRuntimeStats stats)
    {
        float baseRadius = 0f;
        float baseDamage = 0f;
        if (GrenadeScene?.Instantiate<GrenadeProjectile>() is { } preview)
        {
            baseRadius = preview.Config?.ExplosionRadius ?? 0f;
            baseDamage = preview.Config?.Damage ?? 0f;
            preview.Free();
        }
        ExplosionRadiusBonus = Mathf.Max(0f, stats.GrenadeRange - baseRadius);
        DamageBonus = Mathf.Max(0f, stats.GrenadeDamage - baseDamage);
    }
}
