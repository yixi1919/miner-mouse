# Region1 绿地美术替换

使用内置 image_gen 生成六种素材，最终资源在 res://Art/Sprite/背景与障碍物/场景1/；生成原图放在其 Source/ 目录，目录内 .gdignore 避免重复导入源图。导入前用 Godot Image.Resize 适配原始像素尺寸，透明切片以旧图 alpha 限制边界，保留现有拼接轮廓。未重新地编。

| 资源 | 尺寸 | 用途 |
| --- | --- | --- |
| GrassGround.png | 1254 × 1254 | 原 BG 下六个背景节点 |
| HedgeHorizontal.png | 314 × 301 | 顶部、底部重复边界 |
| HedgeLeft.png | 162 × 171 | 左侧边界 |
| HedgeRight.png | 162 × 171 | 右侧边界 |
| HedgeCorner.png | 344 × 120 | 原角部填充 |
| MossRock.png | 83 × 89 | 绿地矿石 |

Region1.tscn 替换五条贴图引用，并对相邻背景块设置水平/垂直镜像，令重复边缘完全吻合。所有节点、位置、缩放、图层顺序、地块数据、碰撞和出生点保持原样。Region1RandomSpawnConfig.tres 仅将石块场景切换为 Scenes/Gameplay/Stone/Scene1/MeadowRock.tscn；此场景继承 FlowRock.tscn，只覆盖 Sprite2D 贴图，保留 HP、64 × 64 碰撞、掉落和寻路行为。敌人列表及刷新数量/速度不变。Level0、Region2 和共享 FlowRock.tscn 的文件哈希与修改前一致。

运行验证：六种贴图尺寸正确，初始 60 块矿石均使用新贴图且保留原碰撞。截图：Region1MeadowGameplay.png、Region1MeadowOverview.png。草地沿用原有六块重复方式，边界沿用现有切片排布。镜像仅调整 Sprite2D 贴图采样方向，不移动、缩放节点，不影响碰撞。

## 生成提示词

每次使用原始对应切片作几何参考，以及原第一关封面作配色/风格参考；透明切片请求透明背景，地面请求不透明。

### GrassGround

Use case: stylized-concept game environment texture. Seamless repeatable top-down meadow ground tile. Muted moss and olive grass dominant, broad irregular subdued sage green grass patches, small patches of sandy tan earth visible between grass, VERY sparse tiny grass tufts and a handful of small white daisies. Completely FLAT walkable ground. No obstacles, bushes, trees, cliffs, buildings, paths, borders, heavy shadows, water or objects. Uniform edge-to-edge density so repetitions don't form square frames; match all opposite edges for seamless tiling. Low contrast surface for clearly readable monsters. Match the original game's chunky hand-drawn 2D cartoon art, large shapes, thick dark outlines and restrained flat shading; no realistic noise, no fine painterly texture, no fine detail. World region is a sunny green meadow around an abandoned mine entrance. Reference image is the EXACT existing tile geometry/composition to replace; second reference is color/style only. Required final logical pixel footprint 1254x1254. No text or watermark.

### HedgeHorizontal

Use case: stylized-concept game environment texture. Replace this horizontal cave wall tile with an outdoor forest boundary: dense chunky dark olive green bush canopy fills exactly the upper dark mass, moss-covered gray stone / compact earth cliff face in the lower strip, grassy edge at bottom. Preserve input outer silhouette, transparent pixels, composition, proportions, occupied area, cut-off left/right edges for horizontal repetition. No isolated tree, no sky, no background. Large simple leaf clusters, thick outlines, very limited detail. Match the original game's chunky hand-drawn 2D cartoon art, large shapes, thick dark outlines and restrained flat shading; no realistic noise, no fine painterly texture, no fine detail. World region is a sunny green meadow around an abandoned mine entrance. Reference image is the EXACT existing tile geometry/composition to replace; second reference is color/style only. Required final logical pixel footprint 314x301. No text or watermark.

### HedgeLeft

Use case: stylized-concept game environment texture. Repaint this LEFT map boundary slice as a chunky olive green forest hedge, solid foliage mass on LEFT, scalloped vertical bush silhouette on RIGHT, with a few broad mossy rock tones at right edge. Preserve EXACT input transparent outer shape, proportions and full-bleed top/bottom cut edges so vertical repeated slices connect. No standalone tree, no background, no rounded isolated object. Simple dark and medium green foliage shapes, thick dark outlines, sparse details. Match the original game's chunky hand-drawn 2D cartoon art, large shapes, thick dark outlines and restrained flat shading; no realistic noise, no fine painterly texture, no fine detail. World region is a sunny green meadow around an abandoned mine entrance. Reference image is the EXACT existing tile geometry/composition to replace; second reference is color/style only. Required final logical pixel footprint 162x171. No text or watermark.

### HedgeRight

Use case: stylized-concept game environment texture. Repaint this RIGHT map boundary slice as a chunky olive green forest hedge, solid foliage mass on RIGHT, scalloped vertical bush silhouette on LEFT, with a few broad mossy rock tones at left edge. Preserve EXACT input transparent outer shape, proportions and full-bleed top/bottom cut edges so vertical repeated slices connect. No standalone tree, no background, no rounded isolated object. Simple dark and medium green foliage shapes, thick dark outlines, sparse details. Match the original game's chunky hand-drawn 2D cartoon art, large shapes, thick dark outlines and restrained flat shading; no realistic noise, no fine painterly texture, no fine detail. World region is a sunny green meadow around an abandoned mine entrance. Reference image is the EXACT existing tile geometry/composition to replace; second reference is color/style only. Required final logical pixel footprint 162x171. No text or watermark.

### HedgeCorner

Use case: stylized-concept game environment texture. Repaint this rectangular dark cave wall filler as a dense flat forest hedge canopy filler tile. Broad chunky overlapping dark olive foliage clusters, all four edges full-bleed continuous foliage without an outline frame. Exact same wide rectangle proportions as reference. No background or empty gaps, no separate isolated bush, no tree trunks. Match forest hedge tile dark olive palette and thick stylized cartoon shading. Match the original game's chunky hand-drawn 2D cartoon art, large shapes, thick dark outlines and restrained flat shading; no realistic noise, no fine painterly texture, no fine detail. World region is a sunny green meadow around an abandoned mine entrance. Reference image is the EXACT existing tile geometry/composition to replace; second reference is color/style only. Required final logical pixel footprint 344x120. No text or watermark.

### MossRock

Use case: stylized-concept game environment texture. Repaint this single mine rock as a mineable outdoor meadow boulder: chunky rounded gray stone, a small cap of olive green moss on top and sparse grass around the base, two or three simple gold ore flecks to show resource value. Preserve exact centered silhouette/footprint and transparent background, same three-quarter top-down camera, thick dark brown-black outline. One isolated object, not scene. Sparse details and simple flat shading, no glow, no extra scattered rocks. Match the original game's chunky hand-drawn 2D cartoon art, large shapes, thick dark outlines and restrained flat shading; no realistic noise, no fine painterly texture, no fine detail. World region is a sunny green meadow around an abandoned mine entrance. Reference image is the EXACT existing tile geometry/composition to replace; second reference is color/style only. Required final logical pixel footprint 83x89. No text or watermark.

