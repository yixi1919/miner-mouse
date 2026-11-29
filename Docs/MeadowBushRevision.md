# 绿地与灌木第二版（2026-10-16）

使用内置 imagegen。最终素材：`Art/Sprite/背景与障碍物/场景1/QuietGround.png`、`GrassA.png`、`GrassB.png`、`GrassC.png`。原图在同目录 Source 下的 GroundV2Source.png 与 BushASource.png、BushBSource.png、BushCSource.png。旧版图及原图在 `Art/遗产/20261016/场景1/第二次调整前/`。

石头受击缩放幅度 14%→30%，时长 0.16→0.24 秒；采矿碎屑 5→9 片，破碎碎屑 14→20 片，尺寸 2.5–4→4–7，并提高飞散速度。两类碎屑使用相同青灰色基色，可在 FlowRock.DebrisColor 单独配置。

三种灌木宽度分别为 112、136、144 像素（旧草墩最大边为 58）。全部按比例缩放并改用较大十边形凸碰撞体。生命、生成率、受击与死亡逻辑、固定掉落一个钱币均未改变。

## GroundV2

Use case: stylized-concept. Generate one square seamless top-down grass ground tile for the game. Input image is the COLOR AND MARK-MAKING REFERENCE: closely match its muted olive meadow green (approximately #738443) and small amount of earthy yellow ochre (#aa915b), NOT bright yellow green. Full canvas opaque grass, no white surrounding area. Approximately 90 percent green, 10 percent small irregular ochre bare-earth patches. Add sparse small painted grass marks exactly like reference: tiny groups of 2-4 dark green rounded dabs, no outlines, widely spaced. Very simple flat hand-painted cartoon, broad quiet shapes, low contrast, no noisy texture, no gradients, no flowers, no rocks or objects. Edges tile seamlessly. No border, no text. Reference must guide palette very closely.

## BushA

Use case: stylized-concept. Generate ONE isolated dense rounded shrub grass mound game sprite matching the provided reference's upper plain bush closely. A substantial compact mass of 8-12 large rounded leaf lobes, dark forest/olive greens, 3 flat hand-painted tones, thick charcoal black outline, chunky simple cartoon. NO individual long grass blades. Slight top-down three-quarter game view. No face, flowers, trunk, soil or cast shadow. Entire bush centered with empty margin. Transparent background. It must look like the reference bush, not a realistic detailed shrub. No text.

## BushB

Use case: stylized-concept. Generate ONE isolated broad dense rounded bush mound game sprite matching the provided reference's lower-left flowering bush. Substantial compact clustered rounded leaf masses, dark muted forest/olive green, 3 simple flat hand-painted tones, thick charcoal outline. Three small cream flowers with muted golden centers scattered on the mound. NO long grass blades. Cute chunky cartoon top-down three-quarter view. Entire bush centered, transparent background generous margins. No trunk, face, pot, dirt, shadow or text. Match the simple reference illustration closely.

## BushC

Use case: stylized-concept. Generate ONE isolated wide squat dense shrub game sprite matching the provided reference's lower-right bush very closely. A unified rounded mound of overlapping broad scalloped leaf lobes, deep forest green with olive highlights, thick dark charcoal outlines, 3 flat painted tones. Two small cream flowers with golden centers. Very simple chunky hand-painted cartoon, top-down three-quarter view, no long grass blades, no detailed individual leaves. Transparent background, whole mound centered with generous margin. No face, trunk, pot, ground, shadow, labels or text.



构建通过（0 错误、0 警告），四组回归测试共 302 项检查通过。实机预览：`MeadowBushRevision.png`。
