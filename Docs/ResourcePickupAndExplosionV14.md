# 道具落地、爆炸与资源掉落（V14）

道具入场延长到约 1.5 秒：先从高处落地，第一次弹起约 32 像素，再微弱弹起约 11 像素，最后稳定。每次着地都有更明显的横向压扁，弹起时纵向拉伸。阴影保持在落点，首次触地（约 0.62 秒）即允许玩家拾取。

炸弹本体尺寸维持 V13。爆炸动画宽高各增至 V13 的 2 倍。爆炸伤害圆的半径与动画的最大可见范围对应，基础约 198 像素；爆炸范围科技每增加 1 点逻辑范围，世界伤害半径增加 4 像素。

所有石头受有效伤害都会白闪。镐子等攻击保留原有缩放与碎屑；箭支只触发白闪，仍无缩放和受击碎屑。

所有通过 `CoinDropper` 破坏后产生的钱币会等待 0.5 秒才开始吸向玩家。玩家已站在掉落点时，延迟结束后也能自动开始吸取。已有金币外观保持原样。

新增 `res://Scenes/Gameplay/Pickups/GemPickup.tscn` 和 `res://Scenes/Gameplay/Pickups/MagicParticlePickup.tscn`。两者用与金币相近的简单多边形图案绘制，分别为青蓝宝石与紫色魔法微粒，具备资源吸取所需的场景节点和逻辑；当前生成器仍只生成原有的钱币。

验证：`dotnet build --no-restore` 通过；`BombPickupPresentationTest.tscn` 66 项、`AmmoBombHitboxTest.tscn` 37 项、`MeadowCombatFeedbackTest.tscn` 45 项、`ResourcePickupPresentationTest.tscn` 9 项通过。场景截图见 `BombPickupsFirstBounceV14.png`、`BombPickupsSecondBounceV14.png` 和 `BombExplosionLargeV14.png`。

旧的 `CoinPickupStage6Test.tscn` 依赖已不存在的 `MineDemoGameRoot.tscn`，无法运行；资源延迟与新场景由 `ResourcePickupPresentationTest.tscn` 验证。
