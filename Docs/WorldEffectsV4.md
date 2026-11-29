# 世界影子、纹理碎屑与远程蓄力（2026-10-16）

## 表现与参数

石头、草堆、地面小怪的影子使用原图完整轮廓，保持原有长宽与形变，以纯黑、30%不透明度向右3、向下10像素错位。影子同步本体动作、帧、翻转与受击缩放，不复制白闪材质。玩家椭圆影子未修改。

蜜蜂和蜂后使用椭圆影子，长短轴比例约2:1；中心位于可见底部与 GroundPosition 中较低者再向下24像素，避免动画透明留白导致影子贴住本体，表现悬浮高度。

碎石新增六种不规则碎块，草堆新增六种梭形叶片。每次破碎混用全部形状：石头28片、草堆24片；受击为10片碎石或7片叶片。碎屑独立旋转、飞散、下落并在0.85秒内渐隐回收。碎石显示最大边11–21像素，叶片18–32像素。仍保留箭不触发采矿碎屑、击碎仍触发完整爆散的逻辑。

## 弹幕与前摇

| 远程怪 | 弹幕 | 辨识处理 |
|---|---|---|
| 紫色史莱姆 | 紫色圆球 | 淡紫光圈与12%大小脉动 |
| 蘑菇 | 红橙色孢子 | 奶油色描边、光圈与脉动 |
| 曼德拉草 | 深绿种子 | 比草地更深、更冷的绿，浅绿光圈与脉动 |

远程攻击前摇默认0.45秒，由28颗按圆形分布的小粒子向口部聚拢并消失；配色与弹幕一致。怪物蓄力时停止主动移动，仍响应击退。前摇结束才实际发射，并在发射时瞄准目标当前位置。死亡或目标失效时取消，不会由尸体继续出弹。

`RangedAttackProfile` 暴露 `WindupSeconds`、`ProjectileColor`、`MuzzleOffset`，分别设置蓄力时长、颜色和口部位置。`RangedAttackWindup` 在每只怪物下保存独立状态，不把计时器放到可共享的攻击资源里。`EnemyProjectile.AccentColor` 配置光圈，`PulseVisual` 控制脉动。紫史莱姆有独立 `ForestPurpleOrbProjectile.tscn`，不会再与蘑菇共用弹幕美术。

## 素材与制作

生成方式：内置 imagegen。碎屑运行素材位于 `Art/Effects/WorldFragments/Stone0.png` 至 `Stone5.png`、`Leaf0.png` 至 `Leaf5.png`。两张生成原图保留在同目录 `Source/` 中。各格裁切、等比例缩放后最大边为64像素。

弹幕素材位于 `Art/Sprite/怪物/小怪/场景1 森林/Projectiles/`：`PurpleOrb.png`、`MushroomSpore.png`、`ForestSeed.png`；生成原图在其 `Source/` 中。制作脚本为 `Tools/Art/prepare_world_effects.gd`。停用的旧弹幕和原图保留于 `Art/遗产/20261016/场景1/第四次调整前/`。

## 验证与预览

构建无错误、无警告。五组测试共332项检查通过，包括影子完整尺寸、蜜蜂悬浮间距、多形状纹理碎屑、共享资源下独立蓄力、前摇期间不提前出弹、死亡取消攻击以及既有刷怪、掉落、碰撞回归。

`Tests/WorldEffectsPreview.tscn` 可生成三个效果展示截图（临时布置，不修改正式地编）：`Docs/WorldEffectsWindup.png`、`WorldEffectsProjectiles.png`、`WorldEffectsDebris.png`。

## 生成提示词

### StoneFragments

One game VFX sprite atlas: SIX distinctly different small irregular stone chips in a precise 3 columns x 2 rows grid of equal square cells, transparent background. Each cell ONE isolated shard centered with generous space. Angular jagged slate blue-gray rocks: elongated splinter, asymmetric pentagonal chunk, bent wedge, thin flake, triangular chipped shard, squat uneven fragment. NOT circles, squares, diamonds or regular polygons. Thick charcoal outline and 2-3 flat cel-shaded gray-blue faces, same simple chunky cartoon style throughout, no texture noise or shadow, no labels, no grid lines. All six fully contained and separated. Square-ish atlas 1536x1024.

### LeafFragments

One game VFX sprite atlas: SIX distinct spindle-shaped leaf sprites in precise 3 columns x 2 rows grid of equal square cells, transparent background. One isolated leaf centered per cell, all fully separated with generous padding. Olive/forest green leaves with pointed tips, curved lanceolate silhouettes: straight narrow leaf, curved leaf, wide spindle leaf, twisted narrow leaf, long pointed leaf, small curved oval pointed leaf. Thick dark green outline, 2 simple flat green shades, single vein. No stems beyond tiny tip, no branches, no flowers, no ground, no labels or grid lines. Chunky cartoon, legible at 12px. 1536x1024.

### PurpleOrb

ONE isolated hostile purple slime orb projectile, transparent background. Round deep violet ball, bright lavender center and small white highlight, bold dark plum outline plus thin pale lavender halo rim. Simple chunky flat cartoon, 3-4 colors, no spikes, no green, no red, no text or cast shadow. Centered entire ball with margin, readable at 24 pixels. Main hue must match a purple slime body, not pink.

### MushroomSpore

ONE isolated mushroom spore hostile projectile on transparent background: small round coral-red and warm orange orb, ivory core, a few tiny rounded lobes. Thick dark reddish brown contour and narrow pale cream halo rim. Simple bold cartoon with 3 flat tones, readable at 24px, red-orange hue matches red mushroom cap. No purple, no spikes, no text or shadow, centered whole sprite with margin.

### ForestSeed

ONE isolated hostile plant seed projectile on transparent background. Compact pointed seed pointing right, deep emerald/teal green outer body, lighter mint-green central streak, thick dark forest-green outline and thin bright cream-mint halo rim. Green hues adjacent to olive plant enemy, intentionally deeper cooler green than grass. Simple bold flat cartoon 3 tones, readable at 26px. No red, purple, brown, text, soil or shadow, entire sprite centered with margin.



后续调整：普通采矿命中恢复之前的9片青灰色小碎屑（无纹理、半径4–7像素、0.6秒消失）；仅石头完全破碎使用28片不规则碎石纹理。草团粒子保持现有叶片素材。
