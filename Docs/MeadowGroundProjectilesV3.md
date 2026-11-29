# 绿地与弹幕第三版（2026-10-16）

本次仅修改 Region1 的刷新配置：石头初始 90→135、上限 90→135、持续刷新 4→6 个/分钟。小怪初始 4→2，其后刷新速度与上限不变。草堆的闲置运动改为 None，仅保留受击缩放和碎叶，生命与单币掉落不变。

使用内置 imagegen。地皮仍为 `Art/Sprite/背景与障碍物/场景1/QuietGround.png`（1254×1254），原图为同目录 `Source/GroundV3Source.png`。新地皮使用更小的小草点缀、更复杂的土黄裸地边缘和更丰富的地面层次。原有六块镜像拼接和地编保持不变。

远程怪物的两个弹幕场景改用 `Art/Sprite/怪物/小怪/场景1 森林/Projectiles/SporeBright.png`（亮粉紫孢子）和 `SeedBright.png`（橙红种子）。两类均配深色描边、浅奶油外缘，显示宽度分别约24和29像素。弹幕层级3050，低于边界前景3200、高于普通地面对象，减少被植被视觉遮挡。碰撞体、速度、伤害和弹幕模式均未改变。

弹幕原图在 Projectiles/Source；处理脚本在 `Tools/Art/prepare_forest_projectiles.gd`。替换的旧地皮与弹幕原图归档于 `Art/遗产/20261016/场景1/第三次调整前/`。

构建无错误与警告；四组测试共310项检查通过，其中新增闲置静止、受击仍反馈、实际初始生成2只小怪的验证。实机预览：`MeadowGroundProjectilesV3.png`。

## GroundV3

Use case: stylized-concept. One seamless square top-down cartoon meadow ground texture. Supplied image is a style and color reference ONLY: extract its ground, NO objects/characters/UI. Muted olive meadow green (about #738443) main color, a small portion of earthy ochre tan exposed soil. Make soil patches intricate branching organic shapes with scalloped fringes, little grass encroachments and tiny disconnected soil islands, not simple blobs. Moderately more ground detail than a plain tile: widely scattered VERY SMALL unoutlined 2-4 dab grass tufts, a few tiny lighter dry grass dots, subtle green tonal patches. Grass marks about 0.5 to 1 percent of tile width, varied sizes. Quiet flat hand-painted cartoon low contrast, no noisy realistic texture. No outlined stones, flowers, shrubs, cast shadows, roads, text, borders or white blank area. Entire image opaque ground and all four edges seamlessly tile. Keep green dominant and soil only about 15 percent.

## SporeBright

Use case: stylized-concept. One isolated enemy spore projectile game sprite on genuinely transparent background. Bold circular coral-pink/magenta spore orb with 5 small rounded lobes, saturated hot pink inner fill, cream-white bright core and small highlight, dark purple thick outline plus narrow pale cream outer rim. Cute chunky flat cartoon with only 3-4 simple colors, readable as dangerous bullet at 22 pixels. Centered entire orb, generous transparent margin, no cast shadow, no environment, no text. High contrast against olive green grass, no green or brown.

## SeedBright

Use case: stylized-concept. One isolated hostile seed projectile game sprite on genuinely transparent background. A compact pointed teardrop seed pointing RIGHT, saturated vermilion orange-red body, pale ivory central streak and small bright highlight. Bold dark burgundy outline plus thin pale cream outer rim for strong visibility against olive green grass. Simple thick-line flat cartoon, readable at 24 pixels, only 3-4 colors. No leaves, no green or brown, no cast shadow, no background objects or text, centered with generous transparent margin.


