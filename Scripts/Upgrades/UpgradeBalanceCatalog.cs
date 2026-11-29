using System;
using System.Collections.Generic;
using System.Linq;
using Godot;

namespace MinerMouse.Upgrades;

public readonly record struct UpgradeBalance(
    string DisplayName,
    int MaxLevel,
    float MinimumValue,
    float MaximumValue,
    string Unit = "",
    IReadOnlyList<float>? PerLevelIncrements = null)
{
    public float Calculate(int level)
    {
        if (PerLevelIncrements is { Count: > 0 })
        {
            float value = MinimumValue;
            for (int index = 0; index < Mathf.Min(level, PerLevelIncrements.Count); index++)
                value += PerLevelIncrements[index];
            return value;
        }
        if (MaxLevel <= 0) return MinimumValue;
        float ratio = Mathf.Clamp(level, 0, MaxLevel) / (float)MaxLevel;
        return Mathf.Lerp(MinimumValue, MaximumValue, ratio);
    }
}

public static class UpgradeBalanceCatalog
{
    public const int ExpectedTotalUpgradeLevels = 493;

    public static readonly IReadOnlyDictionary<UpgradeType, UpgradeBalance> All =
        new Dictionary<UpgradeType, UpgradeBalance>
        {
            [UpgradeType.MeleeDamage] = new("近战伤害", 36, 10f, 210f),
            [UpgradeType.MaximumHealth] = new("最大生命", 33, 100f, 1000f),
            [UpgradeType.HealthRegeneration] = new("回血速率", 20, 0f, 10f, "/秒"),
            [UpgradeType.MaximumStamina] = new("最高能量", 30, 30f, 120f),
            [UpgradeType.DamageReduction] = new("受伤减免", 25, 0f, 0.25f, "%"),
            [UpgradeType.MeleeCriticalChance] = new("近战暴击率", 20, 0.05f, 0.25f, "%"),
            [UpgradeType.CriticalDamage] = new("暴击伤害", 25, 1.50f, 2.50f, "倍"),

            [UpgradeType.ResourceMultiplier] = new("资源倍率", 20, 1f, 2f, "倍"),
            [UpgradeType.CoinFlatGain] = new("钱币获取", 5, 0f, 10f, "个"),
            [UpgradeType.ResourcePickupRange] = new("资源吸取范围", 10, 0f, 300f),
            [UpgradeType.RareOreSpawnChance] = new("稀有矿概率", 16, 0.02f, 0.10f, "%"),
            [UpgradeType.RareMonsterSpawnChance] = new("稀有怪概率", 10, 0f, 0.05f, "%"),
            [UpgradeType.OreRefreshRate] = new("矿石刷新率", 10, 1f, 1.5f, "倍"),
            [UpgradeType.SmallMonsterRefreshRate] = new("全局小怪刷新速率", 10, 1f, 1.5f, "倍"),
            [UpgradeType.Region1MonsterRefreshRate] = new("场景1怪物刷新", 10, 0f, 10f, "级"),

            [UpgradeType.AutoAttackUnlock] = new("自动攻击解锁", 1, 0f, 1f),
            [UpgradeType.DashUnlock] = new("解锁冲刺", 1, 0f, 1f),
            [UpgradeType.InvincibleDashUnlock] = new("无敌冲刺", 1, 0f, 1f),
            [UpgradeType.DashCooldownReduction] = new("减少冲刺冷却", 20, 2f, 0.8f, "秒"),
            [UpgradeType.MoveSpeed] = new("移动速度", 8, 156f, 420f),
            [UpgradeType.MeleeAttackSpeed] = new("近战攻速", 10, 1.4f, 2.4f, "次/秒"),
            [UpgradeType.KnockbackForce] = new("击退力", 15, 0f, 300f),
            [UpgradeType.ArmorPenetration] = new("护甲穿透", 20, 0f, 0.20f, "%"),
            [UpgradeType.CompanionCount] = new("同伴", 3, 0f, 3f),

            [UpgradeType.ArrowCapacity] = new("弓箭上限", 20, 0f, 40f),
            [UpgradeType.ArrowDamage] = new("弓箭伤害", 30, 40f, 250f),
            [UpgradeType.ArrowFlightSpeed] = new("弓箭飞行速度", 10, 1000f, 2000f),
            [UpgradeType.ArrowPierce] = new("弓箭穿透", 5, 3f, 8f),
            [UpgradeType.ArrowReplenishmentSpeed] = new("弓箭补充速度", 9, 12f / 60f, 52f / 60f, "个/秒"),
            [UpgradeType.GrenadeCapacity] = new("手雷上限", 8, 0f, 8f),
            [UpgradeType.GrenadeDamage] = new("手雷伤害", 30, 100f, 400f),
            [UpgradeType.GrenadeRange] = new("手雷范围", 15, 10f, 25f),
            [UpgradeType.GrenadeReplenishmentSpeed] = new("炸弹补充速度", 6, 3f / 60f, 21f / 60f, "个/秒"),

            [UpgradeType.MouseSelf] = new("鼠鼠我啊", 1, 0f, 0f)
        };

    public static int TotalMaxLevels => All.Values.Sum(value => value.MaxLevel);

    public static UpgradeBalance Get(UpgradeType type) => All[type];
    public static float Calculate(UpgradeType type, int level) => Get(type).Calculate(level);
}

public sealed record UpgradeRuntimeStats
{
    public float MeleeDamage { get; init; }
    public float MaximumHealth { get; init; }
    public float HealthRegenerationPerSecond { get; init; }
    public float MaximumStamina { get; init; }
    public float DamageReduction { get; init; }
    public float MeleeCriticalChance { get; init; }
    public float CriticalDamageMultiplier { get; init; }
    public float ResourceMultiplier { get; init; }
    public int CoinFlatGain { get; init; }
    public float ResourcePickupRangeBonus { get; init; }
    public float RareOreSpawnChance { get; init; }
    public float RareMonsterSpawnChance { get; init; }
    public float OreRefreshRateMultiplier { get; init; }
    public float SmallMonsterRefreshRateMultiplier { get; init; }
    public int Region1MonsterRefreshLevel { get; init; }
    public bool AutoAttackUnlocked { get; init; }
    public bool DashUnlocked { get; init; }
    public bool InvincibleDashUnlocked { get; init; }
    public float DashCooldownSeconds { get; init; }
    public float MoveSpeed { get; init; }
    public float MeleeAttacksPerSecond { get; init; }
    public float KnockbackForce { get; init; }
    public float ArmorPenetration { get; init; }
    public int CompanionCount { get; init; }
    public int ArrowCapacity { get; init; }
    public float ArrowDamage { get; init; }
    public float ArrowFlightSpeed { get; init; }
    public int ArrowPierce { get; init; }
    public float ArrowReplenishmentPerSecond { get; init; }
    public int GrenadeCapacity { get; init; }
    public float GrenadeDamage { get; init; }
    public float GrenadeRange { get; init; }
    public float GrenadeReplenishmentPerSecond { get; init; }

    public static UpgradeRuntimeStats Calculate(
        IReadOnlyDictionary<UpgradeType, int> levels,
        IReadOnlyDictionary<UpgradeType, float>? nodeBonuses = null)
    {
        float V(UpgradeType type) => UpgradeBalanceCatalog.Calculate(type, levels.GetValueOrDefault(type)) +
            (nodeBonuses?.GetValueOrDefault(type) ?? 0f);
        return new UpgradeRuntimeStats
        {
            MeleeDamage = V(UpgradeType.MeleeDamage),
            MaximumHealth = V(UpgradeType.MaximumHealth),
            HealthRegenerationPerSecond = V(UpgradeType.HealthRegeneration),
            MaximumStamina = V(UpgradeType.MaximumStamina),
            DamageReduction = V(UpgradeType.DamageReduction),
            MeleeCriticalChance = V(UpgradeType.MeleeCriticalChance),
            CriticalDamageMultiplier = V(UpgradeType.CriticalDamage),
            ResourceMultiplier = V(UpgradeType.ResourceMultiplier),
            CoinFlatGain = Mathf.RoundToInt(V(UpgradeType.CoinFlatGain)),
            ResourcePickupRangeBonus = V(UpgradeType.ResourcePickupRange),
            RareOreSpawnChance = V(UpgradeType.RareOreSpawnChance),
            RareMonsterSpawnChance = V(UpgradeType.RareMonsterSpawnChance),
            OreRefreshRateMultiplier = V(UpgradeType.OreRefreshRate),
            SmallMonsterRefreshRateMultiplier = V(UpgradeType.SmallMonsterRefreshRate),
            Region1MonsterRefreshLevel = Mathf.RoundToInt(V(UpgradeType.Region1MonsterRefreshRate)),
            AutoAttackUnlocked = V(UpgradeType.AutoAttackUnlock) >= 1f,
            DashUnlocked = V(UpgradeType.DashUnlock) >= 1f,
            InvincibleDashUnlocked = V(UpgradeType.InvincibleDashUnlock) >= 1f,
            DashCooldownSeconds = V(UpgradeType.DashCooldownReduction),
            MoveSpeed = V(UpgradeType.MoveSpeed),
            MeleeAttacksPerSecond = V(UpgradeType.MeleeAttackSpeed),
            KnockbackForce = V(UpgradeType.KnockbackForce),
            ArmorPenetration = V(UpgradeType.ArmorPenetration),
            CompanionCount = Mathf.RoundToInt(V(UpgradeType.CompanionCount)),
            ArrowCapacity = Mathf.RoundToInt(V(UpgradeType.ArrowCapacity)),
            ArrowDamage = V(UpgradeType.ArrowDamage),
            ArrowFlightSpeed = V(UpgradeType.ArrowFlightSpeed),
            ArrowPierce = Mathf.RoundToInt(V(UpgradeType.ArrowPierce)),
            ArrowReplenishmentPerSecond = V(UpgradeType.ArrowReplenishmentSpeed),
            GrenadeCapacity = Mathf.RoundToInt(V(UpgradeType.GrenadeCapacity)),
            GrenadeDamage = V(UpgradeType.GrenadeDamage),
            GrenadeRange = V(UpgradeType.GrenadeRange),
            GrenadeReplenishmentPerSecond = V(UpgradeType.GrenadeReplenishmentSpeed)
        };
    }

    public int CalculateResourceReward(MinerMouse.Economy.CurrencyType currency, int baseAmount)
    {
        int additive = currency == MinerMouse.Economy.CurrencyType.Coin ? CoinFlatGain : 0;
        return Mathf.Max(0, Mathf.RoundToInt((Mathf.Max(0, baseAmount) + additive) * ResourceMultiplier));
    }

    public float GetValue(UpgradeType type) => type switch
    {
        UpgradeType.MaximumHealth => MaximumHealth,
        UpgradeType.HealthRegeneration => HealthRegenerationPerSecond,
        UpgradeType.MaximumStamina => MaximumStamina,
        UpgradeType.DamageReduction => DamageReduction,
        UpgradeType.MeleeCriticalChance => MeleeCriticalChance,
        UpgradeType.CriticalDamage => CriticalDamageMultiplier,
        UpgradeType.ResourceMultiplier => ResourceMultiplier,
        UpgradeType.CoinFlatGain => CoinFlatGain,
        UpgradeType.ResourcePickupRange => ResourcePickupRangeBonus,
        UpgradeType.RareOreSpawnChance => RareOreSpawnChance,
        UpgradeType.RareMonsterSpawnChance => RareMonsterSpawnChance,
        UpgradeType.OreRefreshRate => OreRefreshRateMultiplier,
        UpgradeType.SmallMonsterRefreshRate => SmallMonsterRefreshRateMultiplier,
        UpgradeType.Region1MonsterRefreshRate => Region1MonsterRefreshLevel,
        UpgradeType.AutoAttackUnlock => AutoAttackUnlocked ? 1f : 0f,
        UpgradeType.DashUnlock => DashUnlocked ? 1f : 0f,
        UpgradeType.InvincibleDashUnlock => InvincibleDashUnlocked ? 1f : 0f,
        UpgradeType.DashCooldownReduction => DashCooldownSeconds,
        UpgradeType.MoveSpeed => MoveSpeed,
        UpgradeType.MeleeAttackSpeed => MeleeAttacksPerSecond,
        UpgradeType.KnockbackForce => KnockbackForce,
        UpgradeType.ArmorPenetration => ArmorPenetration,
        UpgradeType.CompanionCount => CompanionCount,
        UpgradeType.ArrowCapacity => ArrowCapacity,
        UpgradeType.ArrowDamage => ArrowDamage,
        UpgradeType.ArrowFlightSpeed => ArrowFlightSpeed,
        UpgradeType.ArrowPierce => ArrowPierce,
        UpgradeType.ArrowReplenishmentSpeed => ArrowReplenishmentPerSecond,
        UpgradeType.GrenadeCapacity => GrenadeCapacity,
        UpgradeType.GrenadeDamage => GrenadeDamage,
        UpgradeType.GrenadeRange => GrenadeRange,
        UpgradeType.GrenadeReplenishmentSpeed => GrenadeReplenishmentPerSecond,
        UpgradeType.MouseSelf => 0f,
        UpgradeType.MeleeDamage => MeleeDamage,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };
}
