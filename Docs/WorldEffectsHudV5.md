# 闪烁弹幕、碎屑调整与局内操作格（2026-10-16）

## 表现调整

- 曼德拉草的绿色种子取消光圈，改用绿色/黄色交替闪烁，每秒3个完整周期；轮廓与高光保留。使用 ShaderMaterial 的浮点参数切换颜色，已检查绿色与黄色的实际渲染结果。
- 草团叶片粒子保持原有形状，对红、绿、蓝通道分别乘以0.55、0.70、0.90，使嫩黄绿变为更贴近草团的深翠绿。本次没有重绘叶片纹理。
- 箭命中石头仍按10%系数造成伤害并被阻挡，但不触发缩放反馈，也不产生采矿碎屑；击碎石头时仍产生完整破碎效果。其他采矿命中继续使用旧版9片小碎屑。
- 石头破碎纹理重绘为六种圆钝不规则石块。28片爆散碎石按小块6–10、中块13–18、大块23–29像素的最大边长混合，大小差别更明显。

## 右上角四格

| 格子 | 显示条件 | 数量 |
|---|---|---|
| 镐子 | 始终 | 无穷 |
| 弓箭 | 科技有效弓箭容量大于0 | 实际余量，允许0 |
| 炸弹 | 科技有效炸弹容量大于0 | 实际余量，允许0 |
| 技能 | 科技树中已解锁并选中技能，且与玩家装备一致 | 剩余能量除以该技能单次消耗，向下取整，允许0 |

默认后三格只保留空框。技能解锁但未选中、取消选中、无效的未解锁选择均不显示图标与数量。技能图标复用科技树对应节点的图标。余量和能量消耗后会同步更新；所有图标保持原始长宽比。

## 素材、归档与生成

生成方式：内置 imagegen，仅重新生成了圆钝碎石图集。原图保留在 `Art/Effects/WorldFragments/Source/StoneFragmentsSource.png`，六个运行素材为同目录上一级 `Stone0.png`–`Stone5.png`。旧六张尖锐碎片和旧图集原图全部移入 `Art/遗产/20261016/场景1/第五次调整前/`。持续遵循重绘后把旧美术保留在遗产文件夹的要求。

制作脚本：`Tools/Art/prepare_world_effects.gd`。HUD复用现有 `Art/UI/游戏内hub/操作提示框图标 弓箭.png`、`操作提示框图标 炸弹.png` 与科技树技能图，不需要生成替代图。

## 验证

构建0错误、0警告。六组测试共353项检查通过：新增默认空格、零弹药仍显示、技能解锁与选中双条件、能量可施放次数同步、绿黄闪烁、箭击不缩放等检查，并保留原有碰撞、受击、蓄力、掉落与屏外刷新回归。

截图：`Docs/HudInteractionUnlocked.png`（已解锁、弓箭与炸弹余量均为0）、`WorldEffectsGreenFlash.png`、`WorldEffectsYellowFlash.png`、`WorldEffectsDebris.png`。可用 `Tests/WorldEffectsPreview.tscn` 并传入 `--hud-unlocked` 生成效果预览，预览使用独立测试存档。

## 生成提示词

One game VFX sprite atlas: SIX rounded irregular pebble chunks in a precise 3 columns x 2 rows grid of equal square cells, transparent background. One isolated rock chunk per cell, centered with generous margin. Cartoon blue-gray stone pieces with softened chipped corners and blunt uneven silhouettes: broad lumpy pebble, small squat chunk, rounded asymmetric trapezoid chunk, plump bent pebble, tiny uneven rock, broad rounded fragment. No sharp points, needles, triangles, thin shards, perfect circles or squares. 2-3 broad flat shaded faces, thick dark charcoal outline, simple coarse cartoon matching a cute mining game. Distinct big and small pieces visible across cells, all shapes fully contained and clearly separated, no cast shadows, glow, background, text or grid lines. 1536x1024 atlas.

