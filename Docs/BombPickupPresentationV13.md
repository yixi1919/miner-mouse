# 炸弹与道具表现（V13）

炸弹实体与爆炸动画的宽高乘以 √2，画面面积约为此前的两倍。炸弹增加了轮廓阴影。默认引信为 4 秒，白色闪烁会随倒计时逐渐加快；爆炸时对附近玩家镜头施加 0.16 秒、最大 3 像素的轻微震动。投掷的炸弹碰到障碍物后停下，仍会等引信结束再爆炸。

10 种道具各有正式图像：能量药剂、血包、护盾、攻速增益、兴奋剂、饮血、转转火、混合道具、无敌冲刺、箭塔。正式游戏用图位于 `res://Art/Sprite/Pickups/`，生成的原图位于其 `Source/` 文件夹。掉落实体统一使用对应图像，尺寸按比例缩放；阴影保持在落点。道具从上方落下，首次触地后即可拾取，之后仍会弹起一次。若玩家正站在落点，触地当帧会立即尝试拾取。

旧的道具圆盘和文字占位逻辑已存档到 `res://Art/遗产/20261017/道具占位符/EquipmentPickup.cs.txt`。科技树格子的既有图标继续服务于科技树，道具实体使用本批新图。

验证：`dotnet build --no-restore` 成功；`BombPickupPresentationTest.tscn` 55 项通过；`AmmoBombHitboxTest.tscn` 37 项通过。检查了实机截图 `BombPickupsFallingV13.png`、`BombPickupsLandedV13.png`、`BombFuseLateV13.png`、`BombExplosionLargeV13.png`。历史 `EquipmentChoiceTest.tscn` 在“无敌冲刺道具启用冲刺免伤”处仍失败，失败点与本次炸弹和道具呈现修改无关。
