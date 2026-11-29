# 五张可见的横向选关

入口场景：res://Scenes/UI/ReadyPanel.tscn。

卡片宽度 332，卡片间距 28，1920 × 1080 基准视口内可完整显示五张卡片。ScrollContainer 负责水平滚动条、裁剪和键盘焦点跟随；鼠标位于卡片区域时，滚轮下/右向右浏览，滚轮上/左向左浏览。选中卡片会自动滚动到可见位置。未来追加第七个入口时滚动范围自动扩展，本次未添加隐藏关。

前两关恢复原有 Art/UI/选关界面/关卡卡片1.png 和关卡卡片2.png。第 3–6 关使用 Covers/Region3Simple.png 至 Region6Simple.png（1024 × 1536），由内置 image_gen 以原始两张封面为风格参考，分别生成。原始图片均保留。

验证：C# 编译通过；RegionSelectionTest 共 108 项检查通过，包括五张可见、第六张在滚动后完整显示、滚轮方向、解锁及存档和实际加载六个地图。运行截图：ReadyPanelFiveVisible.png、ReadyPanelScrolled.png。

## 当前重绘提示词

### 第 3 关

Use case: stylized-concept. Create ONE portrait 2:3 game level-selection illustration. Theme: 地下菌窟：青绿暗洞、几簇大大的蓝紫发光蘑菇、简单石块与小水洼，一条清楚的行走道路. Use the provided two original cover images ONLY as the exact stylistic and complexity references. Match their simple hand-drawn 2D cartoon game look: VERY THICK dark brown outlines, large chunky shapes, flat matte colors, only one or two flat shadow tones, very sparse detail. Simple elevated top-down view, shallow space, no dramatic vista. A few clear foreground and background props around an uncluttered central path. Comparable object density and simplicity to the reference mine entrance and abandoned mine. Absolutely NO realistic texture, fine hatching, painterly detail, tiny rocks, complex structures, dramatic volumetric light, intricate machinery or sweeping deep landscape. No people, text, title, border or watermark. Render large clean bold shapes, readability first.

### 第 4 关

Use case: stylized-concept. Create ONE portrait 2:3 game level-selection illustration. Theme: 爆破作业区：褐红岩洞，一小捆红色炸药、几段简单铁轨、一辆矿车、一处橙色裂隙. Use the provided two original cover images ONLY as the exact stylistic and complexity references. Match their simple hand-drawn 2D cartoon game look: VERY THICK dark brown outlines, large chunky shapes, flat matte colors, only one or two flat shadow tones, very sparse detail. Simple elevated top-down view, shallow space, no dramatic vista. A few clear foreground and background props around an uncluttered central path. Comparable object density and simplicity to the reference mine entrance and abandoned mine. Absolutely NO realistic texture, fine hatching, painterly detail, tiny rocks, complex structures, dramatic volumetric light, intricate machinery or sweeping deep landscape. No people, text, title, border or watermark. Render large clean bold shapes, readability first.

### 第 5 关

Use case: stylized-concept. Create ONE portrait 2:3 game level-selection illustration. Theme: 魔晶矿脉：暗紫色岩洞，少量大块紫水晶矿簇，一辆装晶体的矿车，一条短木桥. Use the provided two original cover images ONLY as the exact stylistic and complexity references. Match their simple hand-drawn 2D cartoon game look: VERY THICK dark brown outlines, large chunky shapes, flat matte colors, only one or two flat shadow tones, very sparse detail. Simple elevated top-down view, shallow space, no dramatic vista. A few clear foreground and background props around an uncluttered central path. Comparable object density and simplicity to the reference mine entrance and abandoned mine. Absolutely NO realistic texture, fine hatching, painterly detail, tiny rocks, complex structures, dramatic volumetric light, intricate machinery or sweeping deep landscape. No people, text, title, border or watermark. Render large clean bold shapes, readability first.

### 第 6 关

Use case: stylized-concept. Create ONE portrait 2:3 game level-selection illustration. Theme: 古代矿井核心：灰色巨石机械室，一台中央金色发光古代炉，几个大齿轮与少量轨道. Use the provided two original cover images ONLY as the exact stylistic and complexity references. Match their simple hand-drawn 2D cartoon game look: VERY THICK dark brown outlines, large chunky shapes, flat matte colors, only one or two flat shadow tones, very sparse detail. Simple elevated top-down view, shallow space, no dramatic vista. A few clear foreground and background props around an uncluttered central path. Comparable object density and simplicity to the reference mine entrance and abandoned mine. Absolutely NO realistic texture, fine hatching, painterly detail, tiny rocks, complex structures, dramatic volumetric light, intricate machinery or sweeping deep landscape. No people, text, title, border or watermark. Render large clean bold shapes, readability first.

