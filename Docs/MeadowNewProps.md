# 绿地新增四种资源

旧 RichGoldRock 已从 Region1 随机生成器移除，旧节点、运行图及母图归档在 Art/遗产/20261017/退役富金矿/。

|资源|HP|固定钱币|刷新分类|分类内权重|
|---|---:|---:|---|---:|
|普通石头（三种）|75|2|普通|各1|
|木箱 WoodCrate|30|3|普通|0.15|
|木桶 WoodBarrel|75|4|普通|0.35|
|原稀有金矿 MeadowRock|75|6|稀有|9|
|大块石墙 LargeStoneWall|300|8|稀有|3|
|镶金巨石 LargeGoldBoulder|450|18|稀有|1|

木箱在普通分类中约占4.3%，木桶10%；稀有分类中石墙约23.1%、镶金巨石约7.7%。生成器先按稀有概率抽分类，再按分类内权重抽对象，实际全局概率还会受科技、空间不足影响。

Region1 总资源初始数量与上限仍为135，持续刷新6个/分钟。两种大型资源检查中心周围3×3格的可用空间，并把占地记录给后续资源刷新，防止与地形、其他资源挤在一起。现有其他区域的生成器不变。

四个节点：Scenes/Gameplay/Stone/Scene1/ 下同名 tscn。四张成品图：Art/Sprite/背景与障碍物/场景1/ 下同名 PNG，高清母图在 Source/。继承 FlowRock 的伤害、箭支抵消、挖掘反馈、轮廓阴影、掉落和寻路障碍逻辑。木制资源碎屑指定为木棕色。

美术依据用户参考图，用内置图像生成工具逐张重绘。缩图脚本 Tools/Art/prepare_meadow_props.gd 处理透明边界、去掉半透明外围杂边并等比例缩放。

编译0错误0警告；新增 MeadowPropsTest 验证HP、实际钱币、阴影、美术、占地、退役节点和稀有度；更新 MeadowOreTest 的真实生成与科技稀有概率测试，共33项通过，实机场景初始135个资源、48团草、2只敌人验证通过。实机预览：MeadowNewProps.png。

## 生成提示词

### WoodCrate

Use case: stylized-concept. Create one transparent game sprite of the single square wooden crate with X diagonal braces shown at lower left. Reference image is a strict visual design and style reference: closely redraw that object, do not redesign it. Match its chunky near-black thick contours, simple broad painted color patches and rustic cute cartoon mining game style. Three-quarter overhead view, object fully visible and isolated centered with 10% transparent padding. No ground, no cast shadow, no grass surrounding it, no flying debris, no text, no extra objects, no background. Preserve moss on wall and gray stones with bright warm yellow gold on gold boulder. Readable at small game size, avoid fine detail. Genuine transparent background.

### WoodBarrel

Use case: stylized-concept. Create one transparent game sprite of the single upright wooden barrel with two dark iron hoops shown on the left. Reference image is a strict visual design and style reference: closely redraw that object, do not redesign it. Match its chunky near-black thick contours, simple broad painted color patches and rustic cute cartoon mining game style. Three-quarter overhead view, object fully visible and isolated centered with 10% transparent padding. No ground, no cast shadow, no grass surrounding it, no flying debris, no text, no extra objects, no background. Preserve moss on wall and gray stones with bright warm yellow gold on gold boulder. Readable at small game size, avoid fine detail. Genuine transparent background.

### LargeStoneWall

Use case: stylized-concept. Create one transparent game sprite of the large chunky moss covered stone wall cluster in upper middle, three connected uneven gray stone pillars forming one broad solid obstacle. Reference image is a strict visual design and style reference: closely redraw that object, do not redesign it. Match its chunky near-black thick contours, simple broad painted color patches and rustic cute cartoon mining game style. Three-quarter overhead view, object fully visible and isolated centered with 10% transparent padding. No ground, no cast shadow, no grass surrounding it, no flying debris, no text, no extra objects, no background. Preserve moss on wall and gray stones with bright warm yellow gold on gold boulder. Readable at small game size, avoid fine detail. Genuine transparent background.

### LargeGoldBoulder

Use case: stylized-concept. Create one transparent game sprite of the broad large gray rock cluster with many chunky yellow gold deposits shown at lower right. Reference image is a strict visual design and style reference: closely redraw that object, do not redesign it. Match its chunky near-black thick contours, simple broad painted color patches and rustic cute cartoon mining game style. Three-quarter overhead view, object fully visible and isolated centered with 10% transparent padding. No ground, no cast shadow, no grass surrounding it, no flying debris, no text, no extra objects, no background. Preserve moss on wall and gray stones with bright warm yellow gold on gold boulder. Readable at small game size, avoid fine detail. Genuine transparent background.
