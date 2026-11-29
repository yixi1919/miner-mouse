using Godot;
using MinerMouse.Economy;

namespace MinerMouse.Upgrades;

public enum TechNodeKind
{
    PermanentUpgrade, // 常驻成长
    ExclusiveChoice, // 专精选择
    NextRoundBoost // 单局强化
}

public enum TechChoiceCategory { None, DropItem, ActiveSkill }

[Tool]
[GlobalClass]
public partial class TechDefinition : Resource
{
    [Export] public string Id { get; set; } = string.Empty;
    [Export] public TechNodeKind Kind { get; set; } = TechNodeKind.PermanentUpgrade;
    [Export] public string ChoiceGroup { get; set; } = string.Empty;
    [Export] public TechChoiceCategory ChoiceCategory { get; set; }
    public string EffectiveChoiceGroup => ChoiceCategory switch
    {
        TechChoiceCategory.DropItem => "drop_item",
        TechChoiceCategory.ActiveSkill => "active_skill",
        _ => ChoiceGroup
    };
    [Export] public string Title { get; set; } = string.Empty;
    [Export] public Texture2D? Icon { get; set; }
    [Export(PropertyHint.MultilineText)] public string Description { get; set; } = string.Empty;
    [Export(PropertyHint.Range, "1,99,1")] public int MaxLevel { get; set; } = 1;
    [Export] public Godot.Collections.Array<int> LevelCosts { get; set; } = new() { 1 };
    [Export] public CurrencyType CostCurrency { get; set; } = CurrencyType.Coin;
    [Export] public int GroupId { get; set; } = 1;
    [Export] public int UnlocksGroupId { get; set; }
    [Export] public bool StartsAvailable { get; set; }
    [Export] public bool ProvidesUpgrade { get; set; }
    [Export] public UpgradeType UpgradeType { get; set; }
    [Export] public MinerMouse.Weapons.ActiveSkillKind ActiveSkill { get; set; }
    [Export(PropertyHint.Range, "0,600,1")] public double RoundDurationBonusSecondsPerLevel { get; set; }

    public int GetCost(int currentLevel, int maxLevel)
    {
        if (currentLevel < 0 || currentLevel >= maxLevel || LevelCosts.Count == 0) return 0;
        int index = Mathf.Min(currentLevel, LevelCosts.Count - 1);
        return Mathf.Max(0, LevelCosts[index]);
    }

    public int GetCost(int currentLevel) => GetCost(currentLevel, MaxLevel);
}
