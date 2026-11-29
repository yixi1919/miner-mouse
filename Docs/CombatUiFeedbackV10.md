# 战斗和科技交互反馈

后续微调：石墙在本次放大后的尺寸上再乘0.8，Sprite缩放为1.2、碰撞182.4×124.8，深度脚点同步缩小。跳字起点下移16像素，文字自身锚点也向下靠近对象。科技格子点击后全白保持0.04秒，再用0.13秒恢复原色；闪白独立于悬停和缩放动画，关闭面板立即复位。更新后的交互检查共16项。

日期：2026-10-17。

- 石墙与镶金巨石 HitSquash 从0.30降至0.08，保留原受击时长和粒子；箭支命中仍不触发石头缩放。
- 石墙图像等比例乘1.5，碰撞从152×104改为228×156，碰撞位置及深度排序脚点同步乘1.5；生成器占地半径从1格提高到2格，避免大型资源与地形、后续生成资源重叠。血量和掉落不变。
- 木制碎裂粒子尺寸乘2，数量和棱角形状保持不变，不影响石头碎片或草叶。
- DamagePopup 在目标完成伤害减免/护甲计算后按实际扣除HP显示。普通玩家攻击白色、暴击黄色放大、玩家受伤红色；深色描边，上浮48像素，0.7秒后移除。数字独立于受击者，目标死亡不截断跳字。适用于敌人、Boss和可破坏资源；无实际伤害不显示，不把超杀部分显示为额外掉血。DamageInfo新增可选Critical字段，近战暴击实际结果沿伤害流程传递；默认兼容原调用。
- PlayerDamageVignette 在玩家实际失血时出现，中央透明、四周红色，0.5秒淡出，连击刷新并限制强度。冲刺免伤、盾吸收全部伤害、治疗不触发。遮罩忽略鼠标输入。
- 科技格子保留原本缩放和位置：悬停放大7%并轻微转动；点击先压至94%，成功则回弹114%，失败则轻摇；结束恢复悬停或默认状态，反复交互不会累计缩放。动画以格子中心为轴，暂停游戏时也运行；面板隐藏后复位。仅变换，不改变图标内部颜色及已有选中外框。

实现位置：Scripts/Rendering/DamagePopup.cs、PlayerDamageVignette.cs，Scripts/UI/TechNodeController.cs；石墙和巨石设置在各自Scene1节点，木片尺寸在FragmentBurst.cs。

验证：编译0错误0警告。CombatUiFeedbackTest新增14项通过；CombatPolishV6Test23项、MeadowOreTest33项、OpeningGrassWoodTest18项、MeadowCombatFeedbackTest45项、MeadowPropsTest和TechGroupVisibilityTest均通过。

实机截图：CombatDamageFeedbackV10.png、WoodFragmentsLargeV10.png、TechHoverV10.png、TechClickV10.png。本次无图片重绘或替换。

