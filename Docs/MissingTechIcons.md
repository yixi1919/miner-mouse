# 科技树图标补齐记录与后续清单

核查目录：`Art/UI/图标 补充/`、全部 `TechDefinition` 资源及当前科技树场景。现有的数值成长图标文件均存在。

## 当前科技树已补齐的专用图标：17 个

以下 17 个图标已使用内置 imagegen 生成，全部为 1254×1254 透明 PNG，已绑定对应科技树资源。采用统一粗黑描边与卡通块面配色，不包含格子背景。总览见 TechIconsPreview.png，提示词见 TechIconGeneration.md。

| 分类 | 图标 | 建议路径 | 对应资源/枚举 |
|---|---|---|---|
| 掉落道具 | 混合 | `Art/UI/图标 补充/混合.png` | `DropMixedPickup` / `MixedPickup` |
| 掉落道具 | 能量药剂 | `Art/UI/图标 补充/能量药剂.png` | `DropEnergyPotion` / `EnergyPotion` |
| 掉落道具 | 转转火 | `Art/UI/图标 补充/转转火.png` | `DropSpinningFire` / `SpinningFire` |
| 掉落道具 | 血包 | `Art/UI/图标 补充/血包.png` | `DropHealthPack` / `HealthPack` |
| 掉落道具 | 护盾 | `Art/UI/图标 补充/护盾.png` | `DropShield` / `Shield` |
| 掉落道具 | 攻速buff | `Art/UI/图标 补充/攻速buff.png` | `DropAttackSpeedBuff` / `AttackSpeedBuff` |
| 掉落道具 | 无敌冲刺 | `Art/UI/图标 补充/无敌冲刺.png` | `InvincibleDashUnlock`，已绑定独立图标 |
| 掉落道具 | 兴奋剂 | `Art/UI/图标 补充/兴奋剂.png` | `DropStimulant` / `Stimulant` |
| 掉落道具 | 箭塔 | `Art/UI/图标 补充/箭塔.png` | `SkillTower` / `ArrowTower`，保留旧资源 ID |
| 掉落道具 | 饮血 | `Art/UI/图标 补充/饮血.png` | `DropLifeSteal` / `LifeSteal` |
| 可选技能 | 毒雾 | `Art/UI/图标 补充/毒雾.png` | `SkillPoison` / `PoisonMist` |
| 可选技能 | 重剑横扫 | `Art/UI/图标 补充/重剑横扫.png` | `SkillGreatsword` / `GreatswordSweep` |
| 可选技能 | 闪电 | `Art/UI/图标 补充/闪电.png` | `SkillLightning` / `LightningStrike` |
| 可选技能 | 锤子重击 | `Art/UI/图标 补充/锤子重击.png` | `SkillHammer` / `HammerSmash` |
| 可选技能 | 狙击 | `Art/UI/图标 补充/狙击.png` | `SkillSniper` / `SniperShot` |
| 永久解锁 | 快速射击 | `Art/UI/图标 补充/快速射击.png` | `QuickShotUnlock` |
| 永久解锁 | 扔出炸弹 | `Art/UI/图标 补充/扔出炸弹.png` | `BombThrowUnlock` |

普通冲刺仍使用原有冲刺图标；无敌冲刺已使用独立的人物与护盾图标。上表全部 17 个资源的 Icon 已指向补充目录，替换了占位图。

## 枚举已预留、尚未放入当前科技树的图标：14 个

魔法诱饵（`MagicBait`）、暗影催化（`ShadowCatalyst`）、暗影弓箭强化（`ShadowArrowEnhancement`）、暗影炸弹强化（`ShadowBombEnhancement`）、Boss召唤1～10（`BossSummon1`～`BossSummon10`）。这些尚无对应图标文件，也没有当前树中的节点实例；可在后续设计这些格子时制作。

此外，未使用的 `TechGroup2Placeholder.tres`（第2组占位节点）未指定 Icon。它是组解锁占位，不对应一个已有玩法枚举，可在确定主题后再定图标。

## 已有图片但资源忘记绑定：本次已修正

`科技格子0.tres` 和 `TechBranchAPlaceholder.tres` 绑定现有 `资源倍率.png`；`TechBranchBPlaceholder.tres` 绑定 `钱币获取.png`；`TechBranchCPlaceholder.tres` 绑定 `稀有矿概率.png`。这些无需另做图片。

两张装备选中背景 `格子 选中 技能.png`、`格子 选中 道具.png` 已存在，本次已接入，显示层位于科技树背景上、格子和连线下。
