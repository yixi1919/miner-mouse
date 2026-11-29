# 绿地碰撞、炸弹和HUD进度

日期：2026-10-17。

## 本次调整

- 第一场景10种怪物启用 FitCollisionToArtwork。实例在视觉放大后，按当前Sprite真实透明边界计算16点椭圆凸多边形碰撞，覆盖主要图像并保留原脚下碰撞范围，兼容原有瞄准目标。地面约覆盖90%宽、92%高，飞行约78%宽、86%高；蜂翼尖端留少量余量。其他区域及Simple模板保持原设置，飞行专用层保留。
- 炸弹替换小黑圆占位符，复用 Art/UI/游戏内hub/操作提示框图标 炸弹.png，90像素母图等比例缩放0.6。保持已有粗描边画风。旧场景归档至 Art/遗产/20261017/炸弹占位符/。
- 爆炸使用 Art/Sprite/特效/爆炸中小/ 的0000–0009共10帧，AnimatedSprite2D非循环，0.55秒播放完毕并移除。原透明圆盘不再显示，伤害只在引爆瞬间结算一次；爆炸视觉最小画布直径140，较大爆炸随范围增长。伤害及伤害半径原数值未改。
- EquipmentDropController 默认道具刷新间隔10秒→20秒。
- PlayerConfig及科技平衡表的基础移速260→156（60%）；科技满级移速仍为420。
- HUD弓箭、炸弹、技能格子新增淡蓝色28%不透明矩形罩，位于框内部、图标上方、数量文字下方，忽略鼠标。弹药不足时按单个补充进度纵向缩短，数量+1后进入下一轮，补满隐藏；技能使用后按剩余CD缩短，冷却完隐藏。冲刺技能同时读取冲刺自身冷却，避免一秒公共CD结束后提前表示可用。未解锁/未选中的格子没有蓝罩。
- 弹药补满时清零剩余补充进度，包括拾取弹药直接补满的情况，避免下次消耗后沿用过期进度。

## 实现与验证

关键文件：Scripts/Rendering/WorldVisualPresentation.cs、Scripts/Weapons/GrenadeProjectile.cs、Scripts/UI/HudController.cs、Scripts/Player/PlayerController.cs。

编译0错误0警告。新增 AmmoBombHitboxTest 37项通过：逐个以真实箭支命中绿地怪物上半部；验证蓝罩比例、数量+1循环、补满隐藏、技能CD；验证炸弹美术大小、十帧资源、实际播放和清理。Scene1EnemiesTest134项、MeadowCombatFeedbackTest45项、HudInteractionSlotsTest18项通过。EquipmentChoiceTest的20秒道具刷新断言通过，但其后续无敌冲刺断言失败；CombatAttacksTest在现有科技解锁前提处失败。这两个旧测试未整体通过，本次新增检查独立覆盖本次需求。

实机截图：AmmoBombHudV12.png、BombExplosionV12.png，已检查蓝罩、炸弹大小和爆炸画面。本次复用已有图像，没有生成新图片。

