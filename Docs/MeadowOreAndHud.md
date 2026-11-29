# 绿地矿石、植被与 HUD

第一关新增五种矿石，全部继承 FlowRock，碰撞仍为 64×64、HP 仍为 75，贴图仍为 83×89。三种普通矿没有金色，稀有矿有三块金色矿粒，超级稀有矿的金色面积明显增加。统一粗黑轮廓与简化的几块明暗面，参考鼠鼠本体的画风。

| 场景（Scenes/Gameplay/Stone/Scene1） | 图片（Art/Sprite/背景与障碍物/场景1） | 基础掉钱 | 默认刷新占比 |
| --- | --- | --- | --- |
| CommonRockA.tscn | CommonRockA.png | 2 | 30% |
| CommonRockB.tscn | CommonRockB.png | 2 | 30% |
| CommonRockC.tscn | CommonRockC.png | 2 | 30% |
| MeadowRock.tscn | MossRock.png | 6 | 9% |
| RichGoldRock.tscn | RichGoldRock.png | 15 | 1% |

掉钱由每个场景 CoinDropper 的 MinimumCount=MaximumCount 固定，单枚面值 1。资源科技仍在拾取时生效，因此表中是未加成基础数量。

Region1RandomSpawnConfig 的矿石池保留初始 60、上限 60、每分钟 4 个。普通候选三种权重各 1；稀有候选（IsRare=true）权重为 9:1。RandomSpawnPool 新增 BaseRareSpawnChance，第一关设置为 0.08，与玩家初始 RareOreSpawnChance=0.02 相加得到总稀有概率 10%，所以默认是 90% 普通、9% 稀有、1% 超级稀有。升级稀有矿科技会进一步提高稀有候选池概率，稀有/超级稀有在该池中保持 9:1。总概率按现有逻辑限制在 0–1。其他池未设置新字段时默认为 0，保留原来的概率行为。怪物列表不变。

HedgeLeft/HedgeRight 重绘为少量大型叶团，匹配底部植被的形状与用色；原图透明空白按主体范围归一，再适配原切片尺寸和边界遮罩。继续使用前景渲染层级遮住玩家。没有改动 Region1 节点布局及碰撞，也没有修改 Level0、Region2。

HUD 隐藏旧版顶部 MarginContainer，并移除运行时创建的左上角技能调试 Label 及其更新逻辑；保留正式头像、血量、能量、资源数字和右侧栏位。

## 验证

dotnet build --no-restore：0 警告、0 错误。Tests/MeadowOreTest.tscn：34 项检查通过，包含每种矿实际受击销毁后的金币数量、HP/碰撞/贴图尺寸、三种普通矿与两种稀有矿候选、默认概率、真实位置搜索和加权刷矿、科技加成及 HUD。

固定随机种子的样本：零概率 100 普通；基础概率 100% 时 90 稀有+10 超级稀有；科技概率 100% 时同样 90+10；默认总稀有概率 10% 的 500 矿样本为 460 普通+37 稀有+3 超级稀有。随机样本数量不要求精确等于期望比例。

## 图片生成

使用内置 image_gen，全部请求透明背景；生成源图在 Source/，当前游戏使用同目录上层的规范尺寸 PNG。

### HedgeLeft

参考：Art/Sprite/背景与障碍物/场景1/HedgeLeft.png；Art/Sprite/背景与障碍物/场景1/HedgeHorizontal.png。

Repaint the existing LEFT map hedge boundary. Direction and footprint as first reference: solid foliage fills LEFT edge, scalloped exposed leaf silhouette on RIGHT, foliage touches top and bottom canvas edges for vertical repeating. Match the SECOND reference bottom hedge exactly in leaf scale: only 2-3 VERY LARGE overlapping bush clumps per tile, each with a few broad lobed shapes. Remove all tiny detailed fern-like leaves. Same muted olive green and deep green palette as second reference, big flat two-tone shapes, very thick dark brown outlines. ONLY leaves, no rocks or trunks. Transparent outside the right silhouette. No border, no padding at top/bottom. Simple coarse 2D cartoon game art, no gradients, fine texture or realistic detail.

### HedgeRight

参考：Art/Sprite/背景与障碍物/场景1/HedgeRight.png；Art/Sprite/背景与障碍物/场景1/HedgeHorizontal.png。

Repaint the existing RIGHT map hedge boundary. Direction and footprint as first reference: solid foliage fills RIGHT edge, scalloped exposed leaf silhouette on LEFT, foliage touches top and bottom canvas edges for vertical repeating. Match the SECOND reference bottom hedge exactly in leaf scale: only 2-3 VERY LARGE overlapping bush clumps per tile, each with a few broad lobed shapes. Remove all tiny detailed fern-like leaves. Same muted olive green and deep green palette as second reference, big flat two-tone shapes, very thick dark brown outlines. ONLY leaves, no rocks or trunks. Transparent outside the left silhouette. No border, no padding at top/bottom. Simple coarse 2D cartoon game art, no gradients, fine texture or realistic detail.

### CommonRockA

参考：Art/Sprite/鼠鼠/本体/shu1.png；Art/Sprite/背景与障碍物/场景1/MossRock.png。

One COMMON LOW-VALUE meadow boulder: rounded squat dark-gray chunk, NO GOLD, one broad pale gray facet and one thick crack, small simple olive moss patch on top. Three broad planar shapes maximum, no tiny chips or pebbles. Style reference is the MOUSE: match its VERY THICK almost-black contour, simple slightly rough irregular outline, bold flat cartoon colors with just one broad shadow tone. NOT polished, NOT painterly or realistic, NO detailed surface texture. One isolated centered object on a genuinely transparent background, fully visible, fills 85-90% canvas with even small padding. Three-quarter top-down game sprite. NO characters, text, frame or extra objects. Intended displayed sprite size only 83x89 pixels.

### CommonRockB

参考：Art/Sprite/鼠鼠/本体/shu1.png；Art/Sprite/背景与障碍物/场景1/MossRock.png。

One COMMON LOW-VALUE meadow boulder: angular blocky medium-gray stone, NO GOLD, a wide slanted broken face, one thick crack and a broad small moss cap. Distinct squat angular silhouette. Three broad planar shapes maximum, no tiny chips or pebbles. Style reference is the MOUSE: match its VERY THICK almost-black contour, simple slightly rough irregular outline, bold flat cartoon colors with just one broad shadow tone. NOT polished, NOT painterly or realistic, NO detailed surface texture. One isolated centered object on a genuinely transparent background, fully visible, fills 85-90% canvas with even small padding. Three-quarter top-down game sprite. NO characters, text, frame or extra objects. Intended displayed sprite size only 83x89 pixels.

### CommonRockC

参考：Art/Sprite/鼠鼠/本体/shu1.png；Art/Sprite/背景与障碍物/场景1/MossRock.png。

One COMMON LOW-VALUE meadow boulder: broad low brownish slate-gray lump with split top, NO GOLD, one dark broad facet, a small simple olive moss patch. Distinct wide rounded silhouette. Three broad planar shapes maximum, no tiny chips or pebbles. Style reference is the MOUSE: match its VERY THICK almost-black contour, simple slightly rough irregular outline, bold flat cartoon colors with just one broad shadow tone. NOT polished, NOT painterly or realistic, NO detailed surface texture. One isolated centered object on a genuinely transparent background, fully visible, fills 85-90% canvas with even small padding. Three-quarter top-down game sprite. NO characters, text, frame or extra objects. Intended displayed sprite size only 83x89 pixels.

### MossRock

参考：Art/Sprite/鼠鼠/本体/shu1.png；Art/Sprite/背景与障碍物/场景1/MossRock.png。

Redraw the reference mossy gold-flecked boulder as a RARE GOLD ORE. Gray rock with a simple olive moss cap and exactly three LARGE chunky yellow gold inclusions in the middle. Keep broadly the same centered boulder silhouette but massively simplify facets and texture. Only 3 broad gray planes. Gold is visible but rock still dominates. No sparkle or tiny speckle texture. Style reference is the MOUSE: match its VERY THICK almost-black contour, simple slightly rough irregular outline, bold flat cartoon colors with just one broad shadow tone. NOT polished, NOT painterly or realistic, NO detailed surface texture. One isolated centered object on a genuinely transparent background, fully visible, fills 85-90% canvas with even small padding. Three-quarter top-down game sprite. NO characters, text, frame or extra objects. Intended displayed sprite size only 83x89 pixels.

### RichGoldRock

参考：Art/Sprite/鼠鼠/本体/shu1.png；Art/Sprite/背景与障碍物/场景1/MossRock.png。

One SUPER RARE RICH GOLD ORE meadow boulder: same chunky gray boulder family as reference, but LARGE interconnected golden yellow nuggets/veins occupy about HALF the visible stone face, clearly much more gold than rare ore. Small broad olive moss cap. Just 3 big stone/gold planes. Readable big gold shapes, no glow, no particle sparkles or fine detail. Style reference is the MOUSE: match its VERY THICK almost-black contour, simple slightly rough irregular outline, bold flat cartoon colors with just one broad shadow tone. NOT polished, NOT painterly or realistic, NO detailed surface texture. One isolated centered object on a genuinely transparent background, fully visible, fills 85-90% canvas with even small padding. Three-quarter top-down game sprite. NO characters, text, frame or extra objects. Intended displayed sprite size only 83x89 pixels.

