using Godot;

namespace MinerMouse.Upgrades;

public enum UpgradeType
{
    MeleeDamage = 0, // 近战伤害
    MeleeAttackSpeed = 1, // 近战攻速
    MaximumHealth = 2, // 最大生命
    MoveSpeed = 3, // 移动速度
    HealthRegeneration = 4, // 回血速率
    MaximumStamina = 5, // 最高体力
    DamageReduction = 6, // 受伤减免
    MeleeCriticalChance = 7, // 近战暴击率
    CriticalDamage = 8, // 暴击伤害
    ResourceMultiplier = 9, // 资源倍率
    ResourcePickupRange = 10, // 资源吸取范围
    RareOreSpawnChance = 11, // 稀有矿概率
    OreRefreshRate = 12, // 矿石刷新率
    SmallMonsterRefreshRate = 13, // 小怪刷新速率
    AutoAttackUnlock = 14, // 自动攻击解锁
    DashUnlock = 15, // 可选技能：冲刺（左键永久解锁，右键装备）
    KnockbackForce = 16, // 击退力
    ArmorPenetration = 17, // 护甲穿透
    CompanionCount = 18, // 同伴
    ArrowCapacity = 19, // 弓箭上限
    ArrowDamage = 20, // 弓箭伤害
    ArrowFlightSpeed = 21, // 弓箭飞行速度
    ArrowPierce = 22, // 弓箭穿透
    GrenadeCapacity = 23, // 手雷上限
    GrenadeDamage = 24, // 手雷伤害
    GrenadeRange = 25, // 手雷范围

    MouseSelf = 27, // 鼠鼠我啊
    CoinFlatGain = 28, // 钱币获取
    RareMonsterSpawnChance = 29, // 稀有怪概率
    DashCooldownReduction = 30, // 减少冲刺冷却
    ArrowReplenishmentSpeed = 31, // 弓箭补充速度
    GrenadeReplenishmentSpeed = 32, // 炸弹补充速度

    MagicBait = 33, // 魔法诱饵（提高刷怪速率）
    ShadowCatalyst = 34, // 暗影催化（强化种群）
    ShadowArrowEnhancement = 35, // 暗影弓箭（强化）
    ShadowBombEnhancement = 36, // 暗影炸弹（强化）
    BossSummon1 = 37, // boss召唤1
    BossSummon2 = 38, // boss召唤2
    BossSummon3 = 39, // boss召唤3
    BossSummon4 = 40, // boss召唤4
    BossSummon5 = 41, // boss召唤5
    BossSummon6 = 42, // boss召唤6
    BossSummon7 = 43, // boss召唤7
    BossSummon8 = 44, // boss召唤8
    BossSummon9 = 45, // boss召唤9
    BossSummon10 = 46, // boss召唤10
    // 掉落道具（互斥装备，可选一个）：混合、能量药剂、转转火、血包、护盾、
    // 攻速buff、无敌冲刺、兴奋剂、箭塔、饮血。左键解锁/升级，右键装备/取消。
    SpinningFire = 47, // 掉落道具：转转火
    Shield = 48, // 护盾
    AttackSpeedBuff = 49, // 攻速buff
    Stimulant = 50, // 掉落道具：兴奋剂，扣除20%的HP，增加50%移动速度和攻速
    HealthPack = 51, // 血包
    EnergyPotion = 59, // 能量药剂
    MixedPickup = 52, // 掉落道具：混合，随机掉落已解锁的能量药剂、转转火、血包、护盾、攻速buff、无敌冲刺、兴奋剂、箭塔、饮血
    // 可选技能（互斥装备，可选一个）：冲刺、毒雾、重剑、闪电、锤子、狙击。
    // 玩家可同时装备一个掉落道具和一个可选技能；两组独立，初始均无装备。
    LightningStrike = 53, // 闪电，攻击最近敌人
    PoisonMist = 54, // 毒雾，范围持续伤害并施加减益
    SniperShot = 55, // 狙击，远距离智能秒杀高优先级敌人
    ArrowTower = 56, // 掉落道具：箭塔，自动攻击周围敌人
    GreatswordSweep = 57, // 重剑横扫
    HammerSmash = 58, // 锤子重击
    InvincibleDashUnlock = 60, // 掉落道具：无敌冲刺（仍需解锁并装备冲刺，拾取后暂时允许冲刺免伤）
    LifeSteal = 61, // 掉落道具：饮血，攻击命中敌人时回血
    Region1MonsterRefreshRate = 62 // 场景1专属刷怪强化
}

[GlobalClass]
public partial class UpgradeDefinition : Resource
{
    [Export]
    public UpgradeType Type { get; set; }

    [Export]
    public string DisplayName { get; set; } = string.Empty;

    [Export(PropertyHint.Range, "0,100000,1")]
    public int BasePrice { get; set; } = 10;

    [Export(PropertyHint.Range, "1,10,0.01")]
    public float PriceGrowth { get; set; } = 1.5f;

    [Export(PropertyHint.Range, "0.01,10000,0.01")]
    public float EffectPerLevel { get; set; } = 1f;

    [Export(PropertyHint.Range, "1,100,1")]
    public int MaxLevel { get; set; } = 20;

    public int GetPrice(int currentLevel)
    {
        int safeLevel = Mathf.Max(0, currentLevel);
        return Mathf.CeilToInt(BasePrice * Mathf.Pow(PriceGrowth, safeLevel));
    }
}
