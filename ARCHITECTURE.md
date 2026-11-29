# Miner Mouse

Godot 4.7 / C# / .NET 8 俯视角增量动作游戏 Demo。

## 当前阶段

阶段 1 只建立项目入口和最基础的全局管理器，不包含具体玩法。

## 目录职责

```text
Autoload/          长期存在的全局管理器
Scenes/Main/       启动与主菜单场景
Scenes/Gameplay/   游戏主场景
Scenes/UI/         可复用 UI 场景
Scripts/Core/      游戏核心逻辑
Scripts/Player/    玩家逻辑
Scripts/Enemies/   敌人逻辑
Scripts/Combat/    战斗通用逻辑
Scripts/Weapons/   武器逻辑
Scripts/World/     地图与可交互物逻辑
Scripts/Economy/   货币与资源逻辑
Scripts/Upgrades/  属性升级与科技逻辑
Scripts/UI/        UI 控制脚本
Resources/         Godot 配置资源
Art/               图形资源
Audio/             音频资源
Data/              外部数据文件
Tests/             自动化测试
```

## 全局管理器

- `GameManager`：保存 `MainMenu`、`Playing`、`Paused`、`GameOver` 状态。
- `SceneRouter`：集中管理主菜单和游戏场景之间的切换。
- `SaveManager`：仅提供最小存档接口，实际持久化后续实现。

## 验证

使用 `dotnet build MinerMouse.csproj` 验证 C# 工程。
