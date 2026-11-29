# 开场与资源粒子调整

日期：2026-10-17。

## 草团

草团保持 StaticBody2D 以支持既有武器的物理受击查询，专用 collision_layer=4、collision_mask=0。玩家与地面敌人移动检测层为1，飞行敌人为2，均不会和草团产生阻挡；近战/箭支继续检测4层来命中草团。草团不加入 flow_obstacle。FlowFieldManager 在组扫描和物理扫描两条路径显式跳过 GrassClump，掩码以后扩大时也不烘焙草团。新增测试把烘焙掩码扩大为5并故意给草团加障碍组，确认仍烘焙0格，并实际 TestMove 验证玩家和地面怪可穿过。

碎裂叶片从48增至72，每片在上次尺寸基础上再乘0.7，保留随机尺寸与六种形状，受击粒子不变。

## 木制碎片

木箱、木桶使用六种新木片 Wood0–5.png，位于 Art/Effects/WorldFragments/。包括尖楔、三角片、折角木条、梯形断板等，母图 Source/WoodFragments.png，由内置图像生成工具生成。两者通过 FlowRock.WoodenFragments 切换专属纹理；原来的石头碎片仍供石头使用，没有废弃或覆盖共享图片。切图脚本 Tools/Art/prepare_wood_fragments.gd。

## 新局开场

GameRootController 真正 BeginRun 后添加 RoundOpeningTransition：全屏黑色遮罩，0.06秒准备后以0.95秒柔边圆形扩张露出画面，宽高比校正避免椭圆，最终覆盖整个屏幕并自动移除。不会出现在选关准备面板；每次重新开局重新播放。

首次生成的 FlowRock（包括木箱、木桶、大石块）通过 Destructible.PlaySpawnAnimation 从视觉scale=0到1，持续0.55秒、随机延迟0.04–0.22秒。只缩放Sprite视觉与跟随的阴影，锚在脚底；物理形状和占地保持正常，流场可以立即正确烘焙。草团不是障碍物，不播放此动画；怪物不播放；持续补充资源也不播放。

## 为Boss预留的清场接口

调用 obstacle.DespawnAnimated(duration = 0.4f)。立即拒绝伤害并关闭碰撞，退出障碍组、请求流场重烘焙；视觉从当前比例缩至0后QueueFree，生成器随TreeExited释放计数。重复调用安全，清场不掉落钱币、不播放击碎粒子、不触发被击毁结算。若生成动画尚在运行，会先停止，再从当前比例缩小。此次没有接入Boss召唤。

## 验证

编译0警告0错误。OpeningGrassWoodTest新增18项，覆盖草团碰撞、两类流场扫描排除、生长过程及物理稳定、缩小清理无掉落、木片与开场遮罩生命周期；WorldEffectsWindupTest18项、MeadowOreTest33项、MeadowCombatFeedbackTest45项、CombatPolishV6Test23项及MeadowPropsTest通过。

实机截图：RoundOpeningEarly.png、RoundOpeningMiddle.png、RoundOpeningComplete.png、WoodLeafFragmentsV9.png。

## 图像生成提示词

Use case: stylized-concept. Game particle texture atlas, transparent background. Exactly SIX separate wooden debris sprites arranged in a strict 3 columns by 2 rows grid of equal square cells, each centered well inside its own cell with large clear gutters. Brown wood shards from a broken rustic crate and barrel: 1 long jagged plank splinter, 2 triangular wood chip, 3 bent angular broken plank elbow, 4 trapezoid board fragment, 5 narrow sharp wedge, 6 short cracked board with diagonal broken edge. Strong straight edges, sharp corners, polygonal silhouettes, avoid rounded pebble shapes. Thick nearly black cartoon outlines, simple warm medium brown flat fill, single tan cut edge, minimal grain. Chunky hand drawn mouse mining game style. No ground, shadows, text, numbers, frame, or other objects. Genuine transparent background.
