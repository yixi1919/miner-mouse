using System;
using System.Collections.Generic;
using Godot;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class UpgradeBalanceCatalogTest : Node
{
    public override void _Ready()
    {
        bool failed = false;
        var types = new List<UpgradeType>(UpgradeBalanceCatalog.All.Keys);
        Check(types.TrueForAll(type => Enum.IsDefined(type)),
            "Every balanced upgrade has a defined enum value.", ref failed);
        Check(UpgradeBalanceCatalog.TotalMaxLevels == UpgradeBalanceCatalog.ExpectedTotalUpgradeLevels,
            $"All upgrade caps total the configured {UpgradeBalanceCatalog.ExpectedTotalUpgradeLevels} levels.", ref failed);

        var maximumLevels = new Dictionary<UpgradeType, int>();
        foreach (UpgradeType type in types)
        {
            if (!UpgradeBalanceCatalog.All.TryGetValue(type, out UpgradeBalance balance)) continue;
            maximumLevels[type] = balance.MaxLevel;
            Check(Mathf.IsEqualApprox(balance.Calculate(0), balance.MinimumValue),
                $"{type} level zero resolves to its minimum.", ref failed);
            Check(Mathf.IsEqualApprox(balance.Calculate(balance.MaxLevel), balance.MaximumValue),
                $"{type} max level resolves to its maximum.", ref failed);
        }

        UpgradeRuntimeStats maximumStats = UpgradeRuntimeStats.Calculate(maximumLevels);
        foreach (UpgradeType type in types)
        {
            UpgradeBalance balance = UpgradeBalanceCatalog.Get(type);
            Check(Mathf.IsEqualApprox(maximumStats.GetValue(type), balance.MaximumValue),
                $"{type} is transmitted to its runtime stat field.", ref failed);
        }

        Check(Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.MeleeDamage, 0), 10f) &&
            Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.MeleeDamage, 36), 210f) &&
            Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.MaximumHealth, 33), 1000f) &&
            Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.MaximumStamina, 0), 30f) &&
            Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.MaximumStamina, 30), 120f) &&
            Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.Region1MonsterRefreshRate, 10), 10f),
            "Core attributes match the latest total levels and endpoints.", ref failed);
        Check(Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.ArrowReplenishmentSpeed, 0) * 60f, 12f) &&
            Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.ArrowReplenishmentSpeed, 9) * 60f, 52f) &&
            Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.GrenadeReplenishmentSpeed, 0) * 60f, 3f) &&
            Mathf.IsEqualApprox(UpgradeBalanceCatalog.Calculate(UpgradeType.GrenadeReplenishmentSpeed, 6) * 60f, 21f),
            "Ammo regeneration converts the table's per-minute values to runtime per-second rates.", ref failed);
        var nodeBonuses = new Dictionary<UpgradeType, float> { [UpgradeType.MeleeDamage] = 2f + 5f };
        Check(Mathf.IsEqualApprox(UpgradeRuntimeStats.Calculate(new Dictionary<UpgradeType, int>(), nodeBonuses).MeleeDamage, 17f),
            "Independent tech-node values add to the ten-point initial melee damage.", ref failed);

        GD.Print(failed ? "UPGRADE_BALANCE_CATALOG_TEST_FAILED" : "UPGRADE_BALANCE_CATALOG_TEST_PASSED");
        GetTree().Quit(failed ? 1 : 0);
    }

    private static void Check(bool condition, string message, ref bool failed)
    {
        if (condition) return;
        failed = true;
        GD.PushError(message);
    }
}
