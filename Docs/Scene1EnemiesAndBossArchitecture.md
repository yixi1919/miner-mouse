# 绿地小怪与 Boss 架构

## 本次完成的小怪

位置：`res://Scenes/Gameplay/Enemy/Scene1/`。十个小怪场景继承 `Simple/SimpleEnemy.tscn`，保留血条、近战检测区、掉落器、脚底标记和深度排序。独立的配置子资源使用 `resource_local_to_scene`，避免修改一只怪物的配置影响另一只实例。

| 场景 | 形象 | HP | 速度 | 基础伤害 | 攻击间隔 | 行为 |
|---|---|---:|---:|---:|---:|---|
| ForestMushroom | 蘑菇投手 | 30 | 65 | 12 | 1.8秒 | 保持180–300距离，单发孢子 |
| ForestMandrake | 曼德拉草 | 38 | 75 | 14 | 1.6秒 | 保持180–300距离，单发种子 |
| ForestTreant | 树桩怪 | 75 | 55 | 18 | 1.5秒 | 慢速近战，15%护甲减伤 |
| ForestSpider | 黑蜘蛛 | 24 | 125 | 12 | 1.1秒 | 快速追击，接近后攻击 |
| ForestVenomSpider | 毒蜘蛛 | 28 | 110 | 10 | 1.4秒 | 追击，命中额外3点伤害 |
| ForestRedSlime | 红史莱姆 | 40 | 90 | 16 | 1.2秒 | 较强近距离攻击 |
| ForestGreenSlime | 绿史莱姆 | 30 | 75 | 12 | 1.4秒 | 基础追击型 |
| ForestPurpleSlime | 紫史莱姆 | 42 | 65 | 9/弹 | 2.2秒 | 三发扇形孢子，命中额外2点伤害 |
| ForestBee | 工蜂 | 20 | 155 | 10 | 1秒 | 低血量高速追击 |
| ForestQueenBee | 大黄蜂 | 65 | 105 | 18 | 1.5秒 | 较大体型的耐久追击怪 |

以上为绿地初始调试值。大黄蜂仍是普通小怪，不计为精英或 Boss。两张圆形素材分别做成 `ForestSporeProjectile.tscn` 和 `ForestSeedProjectile.tscn`，不作为怪物。

`SimpleEnemy` 的每帧顺序：处理持续伤害；选择玩家或优先级更高的箭塔；更新攻击与能力冷却；执行能力；移动；按顺序尝试攻击。近战靠检测区命中，接触型按距离命中，远程生成弹丸，由弹丸碰撞玩家时扣血。所有小怪沿用模板的流场移动，需要地图提供有效的 `FlowFieldManager`；独立预览没有流场时不会追击。工蜂与大黄蜂目前也使用地面导航，并没有越障飞行。

`PoisonOnHitTrait` 当前是立即追加一次伤害，不是持续中毒。`DetectionRange` 当前没有被 `PlayerTargetingProfile` 使用，不能依靠这个字段实现休眠/警戒范围。没有使用现有 `DashAbility`，因为它目前只进行一次移动，`Duration` 尚未驱动持续冲刺。

Scene2–6 已创建为空文件夹。本次只交付可实例化小怪节点，没有替换绿地的自动刷怪池。

## 当前已有的 Boss 基础

- `Scripts/Enemies/BossBase.cs`：抽象角色基类，实现 `IDamageable`，持有生命、目标和开战/死亡状态，提供 `HealthChanged`、`FightStarted`、`Died` 信号。
- `Scripts/Enemies/BossConfig.cs`：名称、最大生命、移动速度、激活范围。现在没有 Boss 伤害、招式或阶段配置；`ActivationRange` 在基类中尚未被使用。
- `Scripts/UI/BossHealthBarController.cs`：通过 `BossPath` 获取 Boss；开战显示血条，生命变化同步，死亡隐藏。
- `Scripts/Core/GameRootController.cs`：绑定开战和死亡信号；开始计时；死亡时解锁配置的科技组、记录通关数据、结束本局。

现在 Boss 第一次受到有效伤害会调用 `BeginFight()`。这个方法也可以由未来的警戒范围/入场触发器调用。`BeginFight()` 只改变战斗标志和发出信号，并不会自动驱动攻击。

当前 `Die()` 会立即关掉物理处理与碰撞，执行 `OnDeathStarted()`，掉落资源、发送死亡信号、隐藏并释放。它还没有等待死亡动画的阶段；如果需要动画，应把“停止战斗”与“最终结算释放”拆开，不能直接在现在的钩子里启动动画后期待它播完。

## 建议的 Boss 场景结构（尚未制作）

```text
ForestBoss (CharacterBody2D，继承 BossBase)
├─ VisualRoot
│  └─ Sprite2D / AnimatedSprite2D
├─ AnimationPlayer
├─ CollisionShape2D
├─ GroundPosition
├─ WorldDepthSorter
├─ AttackOrigin
├─ MeleeHitbox
│  └─ CollisionShape2D（仅在招式命中窗口启用）
├─ TelegraphRoot（范围、方向、落点预警）
├─ CoinDropper
└─ AbilityController（招式选择与状态推进）
```

屏幕 Boss 血条继续放在游戏 UI 层，不挂在 Boss 脚下；普通怪的 `WorldHealthBarController` 要求父节点是 `BaseEnemy`，不能直接挂到 `BossBase`。

## 建议的配置拆分（尚未实现）

1. `BossConfig` 管整体基础属性、阶段列表和开战条件。
2. `BossPhaseDefinition` 管阶段血量阈值、可用招式、速度与冷却修正，以及转阶段时是否清场。
3. `BossAbilityDefinition` 管招式伤害、距离限制、权重、冷却、前摇、攻击窗口、后摇、范围/弹丸参数、动画和预警。
4. 每个实例的控制器单独保存当前阶段、状态计时器、冷却和已命中对象。共享资源只描述招式，不能存运行中的计时器或目标。

## 推荐的运行状态

```text
休眠 → 入场 → 移动/选招 → 预警前摇 → 执行攻击 → 后摇恢复 → 移动/选招
                         ↓ 血量跨阈值
                     转阶段 → 移动/选招
任意战斗状态 → 死亡 → 结算与释放
```

休眠时只检查激活条件；入场可以锁玩家操作，但必须明确持续时间。开战后每帧推进状态计时器，不能每帧重新选招。选招先筛选距离、阶段、冷却与目标有效性，再按权重挑选，并限制连续重复。没有可用招式时继续移动。

前摇显示清楚的攻击范围和方向，决定何时锁定玩家位置；攻击窗口开始时生成弹丸或启用伤害区；同一挥击对同一目标只结算一次；后摇禁用该次伤害区并提供玩家输出机会。伤害由招式配置给出，传入玩家 `TakeDamage`，让玩家自己处理减伤、护盾和冲刺无敌。

阶段切换在血量越过阈值时触发一次。先取消未执行的预警、关掉伤害区，再播放转阶段动作。需要明确旧弹丸与召唤物是否保留；一招将生命打过多个阈值时，应直接选择正确阶段，避免连播多个转阶段。若切换给予无敌，应设定有限时长。

死亡时先设置不可再次死亡的标志，停用所有攻击、取消预警、处理 Boss 生成的弹丸和召唤物，再播放死亡动画。最后只掉落一次、发出一次 `Died` 信号、释放节点。当前游戏控制器一收到这个信号就开始结束本局，所以若希望先播完动画，应在动画结束后才发出最终死亡信号。

## 与关卡和科技衔接

Boss 应在 `GameRootController._Ready()` 绑定前已经存在，并正确填写游戏控制器和 UI 的 `BossPath`。当前逻辑只在 Ready 时绑定；如果未来动态生成 Boss，需要新增注册/注销流程，不能只实例化后等待自动绑定。

首区域击败 Boss 解锁组2，后续依次解锁组3–6；区域6的最终 Boss 不应再创建组7，可使用明确的“最终通关”配置。现有 `BossUnlocksTechGroupId` 默认值为2，后续关卡需要分别配置。

现有局内倒计时与 Boss 战耗时统计是两套记录；开始 Boss 战并不会自动暂停或延长局内倒计时。需先决定 Boss 是否独立计时，否则不能用35秒目标战斗时长搭配只有30秒基础局时长。

当前 Boss 与普通怪存在目标识别差异：`BossBase` 没有自动加入 `enemy` 组，部分技能与自动选敌只接受 `BaseEnemy`。接入 Boss 前应把攻击目标筛选统一为 `IDamageable` 和敌方阵营，或显式扩展各技能对 Boss 的支持；只加入组并不能解决代码里的类型筛选。

建议绿地 Boss 首版只做三个招式：可躲避的定向冲撞、扇形种子弹、范围落点攻击。每招具有独立且可辨认的预警；初始阶段轮流教学，后半血再缩短间隔或组合使用。先验证完整开战、受伤、转阶段、死亡和结算闭环，再增加召唤、护甲等机制。
