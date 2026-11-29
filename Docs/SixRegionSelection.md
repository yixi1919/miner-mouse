# 六区域选关

选关入口：`res://Scenes/UI/ReadyPanel.tscn`。当前界面放大为 332 宽卡片，五张完整可见，滚轮或水平滚动条浏览第六张。前两关使用原封面，第 3–6 关使用 1024 × 1536 的简化粗线条重绘封面。详见 `Docs/ReadyPanelScrollUpdate.md`。

| 区域 | 场景 | 封面 |
| --- | --- | --- |
| 1 矿山外围 | `Levels/Region1.tscn` | `关卡卡片1.png` |
| 2 废弃矿坑 | `Levels/Region2.tscn` | `关卡卡片2.png` |
| 3 地下菌窟 | `Levels/Region3.tscn` | `Covers/Region3Simple.png` |
| 4 爆破作业区 | `Levels/Region4.tscn` | `Covers/Region4Simple.png` |
| 5 魔晶矿脉 | `Levels/Region5.tscn` | `Covers/Region5Simple.png` |
| 6 古代矿井核心 | `Levels/Region6.tscn` | `Covers/Region6Simple.png` |

场景目录：`res://Scenes/Gameplay/Levels/`。封面目录：`res://Art/UI/选关界面/Covers/`。

六个场景是保存时 Level0 的独立副本，去除内嵌 Player，由 GameRoot 统一管理玩家。第二关保留 Level0 的布局和美术；1、3–6 暂时也复用这些已有环境素材。没有生成新的背景、障碍物、石头资源。第一区域的独立刷怪配置已使用 ForestGreenSlime，其余暂保留模板怪物。每关有自己的 `RegionNRandomSpawnConfig.tres`，可以单独替换其怪物和资源。

绑定由 `Scripts/Core/LevelCatalog.cs` 统一维护。新存档和旧版存档迁移都默认仅解锁第一关；版本升级为 6，新增 `UnlockedLevelCount`。GameRoot 收到 Boss 死亡事件后调用 GameManager.UnlockNextLevel，解锁当前区域的下一关并保存。第六关不会产生第七关。现阶段没有新增 Boss 实例，因此正常游玩仍需后续接入 Boss 才会触发解锁。测试通过独立测试存档验证，不会修改玩家存档。

检查：`Tests/RegionSelectionTest.tscn`，108 项通过，包括新存档锁定、图片尺寸、布局范围、独占选中、解锁保存再加载及六个地图在 GameRoot 中实际加载。真实渲染截图：`Docs/ReadyPanelFiveVisible.png`、`Docs/ReadyPanelScrolled.png`。

## 首版封面生成提示词（已替换，留作记录）

使用内置 image_gen，每张独立生成一次；未使用 CLI。完整提示词如下。

### 1

Use case: stylized-concept. Generate ONE portrait game level-selection cover illustration, aspect ratio 2:3, same consistent hand-painted cartoon mining roguelike art direction across a six-cover set. Theme 1: 矿山外围：绿草野花、灌木、废弃矿口、木栅栏、装金矿的矿车. Thick dark ink outlines, chunky readable shapes, subtle textured flat shading, elevated three-quarter view. Rich environmental vignette fills the image, visually clear at small thumbnail size. No characters, no text, no numbers, no title plaque, no border, no watermark. The cover represents only this one theme, not a collage.

### 2

Use case: stylized-concept. Generate ONE portrait game level-selection cover illustration, aspect ratio 2:3, same consistent hand-painted cartoon mining roguelike art direction across a six-cover set. Theme 2: 废弃矿坑：褐色岩壁、破旧木支架、暖色矿灯、弯曲铁轨与矿车. Thick dark ink outlines, chunky readable shapes, subtle textured flat shading, elevated three-quarter view. Rich environmental vignette fills the image, visually clear at small thumbnail size. No characters, no text, no numbers, no title plaque, no border, no watermark. The cover represents only this one theme, not a collage.

### 3

Use case: stylized-concept. Generate ONE portrait game level-selection cover illustration, aspect ratio 2:3, same consistent hand-painted cartoon mining roguelike art direction across a six-cover set. Theme 3: 地下菌窟：幽暗青绿色洞穴、巨大蓝紫发光蘑菇、浅水与石桥. Thick dark ink outlines, chunky readable shapes, subtle textured flat shading, elevated three-quarter view. Rich environmental vignette fills the image, visually clear at small thumbnail size. No characters, no text, no numbers, no title plaque, no border, no watermark. The cover represents only this one theme, not a collage.

### 4

Use case: stylized-concept. Generate ONE portrait game level-selection cover illustration, aspect ratio 2:3, same consistent hand-painted cartoon mining roguelike art direction across a six-cover set. Theme 4: 爆破作业区：赤褐矿洞、成捆炸药、矿车轨道、吊链与橙色熔岩裂隙. Thick dark ink outlines, chunky readable shapes, subtle textured flat shading, elevated three-quarter view. Rich environmental vignette fills the image, visually clear at small thumbnail size. No characters, no text, no numbers, no title plaque, no border, no watermark. The cover represents only this one theme, not a collage.

### 5

Use case: stylized-concept. Generate ONE portrait game level-selection cover illustration, aspect ratio 2:3, same consistent hand-painted cartoon mining roguelike art direction across a six-cover set. Theme 5: 魔晶矿脉：深紫矿洞、紫水晶矿簇、矿车与跨越裂缝的木桥. Thick dark ink outlines, chunky readable shapes, subtle textured flat shading, elevated three-quarter view. Rich environmental vignette fills the image, visually clear at small thumbnail size. No characters, no text, no numbers, no title plaque, no border, no watermark. The cover represents only this one theme, not a collage.

### 6

Use case: stylized-concept. Generate ONE portrait game level-selection cover illustration, aspect ratio 2:3, same consistent hand-painted cartoon mining roguelike art direction across a six-cover set. Theme 6: 古代矿井核心：古老石质机械、中央金色能量炉、齿轮平台、青绿深渊与轨道. Thick dark ink outlines, chunky readable shapes, subtle textured flat shading, elevated three-quarter view. Rich environmental vignette fills the image, visually clear at small thumbnail size. No characters, no text, no numbers, no title plaque, no border, no watermark. The cover represents only this one theme, not a collage.

