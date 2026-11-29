# Region1 绿地细节调整

资源仍位于 res://Art/Sprite/背景与障碍物/场景1/。使用内置 image_gen 编辑 GrassGround、HedgeHorizontal、HedgeLeft、HedgeRight；Source 保存本轮生成原图，成品仍按原始像素尺寸处理并保留切片边界约束。

1. 地面删除黑描边小草团、石子形绿点等装饰，只保留低对比绿/土色块和两簇很小的白花。
2. 墙体 底、墙体 左、墙体 右设为绝对 Z=3200，高于 WorldDepthSorter 对玩家和敌人的最大 Z=3000；叶丛现在能遮挡进入其范围的角色。
3. 顶部仍为 Z=-180，岩壁底部改为深冷橄榄色接触阴影，代替原亮绿色草边。
4. 左右边界贴图去掉全部岩石，替换为纯叶丛。

场景对比核验仅三处边界渲染层级发生变化；所有节点位置、缩放、碰撞、地块、出生点和刷新配置保留；Level0 和 Region2 保持原样。运行验证六种贴图原尺寸、60 块矿石生成和原 64×64 碰撞通过。边缘截图：Region1BoundaryBottom.png、Region1BoundaryLeft.png、Region1BoundaryRight.png、Region1BoundaryTop.png。

## 本轮完整提示词

### GrassGround

Edit ONLY the ground detail density. Remove ALL small dark-outlined tufts, pebble-like green blobs, black contour marks and little outlined leaf clusters throughout the ground. Paint those areas back into broad subdued olive/sage grass and tan soil patches, with no outlined ground objects whatsoever. Keep original overall muted green/tan palette and broad patch distribution. A few extremely subtle flat non-outlined grass flecks are fine. Also reduce white flowers to at most 2 tiny sparse clusters. The ground should be quiet and low contrast so small enemies stand out. Flat top-down repeatable ground, no obstacles, no shadows, no path or frame. Keep original square footprint.

### HedgeHorizontal

Keep the same hedge canopy, mossy stone wall arrangement, exact composition, dimensions, silhouette and transparency. Improve ONLY lighting at the wall base: replace the light yellow-green band directly under rocks with a distinct dark cool olive contact shadow, darkest directly touching rock feet and softly fading down onto the ground. Shadow should clearly read as cast shade below a raised wall, not another grass border. Keep simple thick-line cartoon shading and upper-left light on rocks, same colors otherwise. Do not add ground/background outside original transparent silhouette.

### HedgeLeft

Replace every visible gray rock, stone lump and cliff fragment along the RIGHT edge of this LEFT boundary slice with dense leaf clusters. ONLY LEAVES AND BUSH CANOPY, no stone, earth, trunks, flowers or ground anywhere. Keep exactly the same left-sided solid mass and scalloped right-hand silhouette, top and bottom full bleed for vertical repetition, same olive/deep green colors, big simple shapes and thick outlines. Preserve transparent background and same proportions.

### HedgeRight

Replace every visible gray rock, stone lump and cliff fragment along the LEFT edge of this RIGHT boundary slice with dense leaf clusters. ONLY LEAVES AND BUSH CANOPY, no stone, earth, trunks, flowers or ground anywhere. Keep exactly the same right-sided solid mass and scalloped left-hand silhouette, top and bottom full bleed for vertical repetition, same olive/deep green colors, big simple shapes and thick outlines. Preserve transparent background and same proportions.

