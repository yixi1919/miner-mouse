using Godot;
using MinerMouse.Upgrades;

namespace MinerMouse.Economy;

public static class EquipmentPickupArt
{
    public static Texture2D? Get(UpgradeType type)
    {
        string? file = type switch
        {
            UpgradeType.EnergyPotion => "EnergyPotion",
            UpgradeType.HealthPack => "HealthPack",
            UpgradeType.Shield => "Shield",
            UpgradeType.AttackSpeedBuff => "AttackSpeedBuff",
            UpgradeType.Stimulant => "Stimulant",
            UpgradeType.LifeSteal => "LifeSteal",
            UpgradeType.SpinningFire => "SpinningFire",
            UpgradeType.MixedPickup => "MixedPickup",
            UpgradeType.InvincibleDashUnlock => "InvincibleDashUnlock",
            UpgradeType.ArrowTower => "ArrowTower",
            _ => null
        };
        return file is null ? null : GD.Load<Texture2D>($"res://Art/Sprite/Pickups/{file}.png");
    }
}
