using System;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;
using MinerMouse.UI;

namespace MinerMouse.Tests;

public partial class RegionSelectionTest : Node
{
    private int _checks;
    private void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        _checks++;
    }

    private async Task Frames(int count = 3)
    {
        for (int index = 0; index < count; index++)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        int exitCode = 0;
        try
        {
            var manager = GetNode<GameManager>("/root/GameManager");
            var save = GetNode<SaveManager>("/root/SaveManager");
            // Never write to the player's actual save during integration checks.
            save.SavePath = "user://region-selection-test.json";
            save.ResetInMemory();
            Check(save.Data.UnlockedLevelCount == 1, "New save must unlock only region 1.");
            Check(!manager.SelectLevel(LevelCatalog.ScenePath(1)), "Locked regions must reject selection.");
            manager.BeginGameplaySession();
            var root = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
            AddChild(root);
            await Frames();
            var ready = root.GetNode<ReadyPanelController>("UI/ReadyPanel");
            var scroll = ready.GetNode<ScrollContainer>("%LevelScroll");
            for (int index = 0; index < LevelCatalog.Names.Length; index++)
            {
                Button button = ready.GetNode<Button>($"%Level{index}Button");
                Check(button.Disabled == (index != 0), $"Wrong initial lock state for {index + 1}.");
                Check(button.GetNode<TextureRect>("Lock").Visible == (index != 0), "Lock artwork mismatch.");
                var texture = button.GetNode<TextureRect>("Artwork").Texture;
                Check(index < 2 ? texture.ResourcePath.EndsWith($"关卡卡片{index + 1}.png")
                    : texture.GetSize() == new Vector2(1024, 1536), "Cover source or size mismatch.");
                Rect2 bounds = button.GetGlobalRect();
                Check(button.Size.X == 332 && bounds.End.Y <= scroll.GetGlobalRect().End.Y,
                    $"Card {index + 1} size or vertical placement is incorrect.");
                if (index < 5) Check(bounds.Position.X >= scroll.GetGlobalRect().Position.X &&
                    bounds.End.X <= scroll.GetGlobalRect().End.X + 1, "First five cards should fit.");
            }
            Check(ready.GetNode<Button>("%Level5Button").GetGlobalRect().End.X > scroll.GetGlobalRect().End.X,
                "Sixth card should require horizontal scrolling.");
            Check(!scroll.GetHScrollBar().Visible && !scroll.GetVScrollBar().Visible, "Scrollbars should be hidden.");
            ready.GetNode<Button>("%Level0Button").EmitSignal(Button.SignalName.Pressed);
            Check(manager.SelectedLevelScenePath == LevelCatalog.ScenePath(0), "First card binding.");
            Check(!ready.GetNode<Button>("%StartButton").Disabled, "Start should be enabled after selection.");
            if (Array.Exists(OS.GetCmdlineUserArgs(), argument => argument == "--capture"))
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using Image screenshot = GetViewport().GetTexture().GetImage();
                screenshot.SavePng("res://Docs/ReadyPanelFiveVisible.png");
            }
            Vector2 wheelPosition = scroll.GetGlobalTransformWithCanvas() * (scroll.Size * 0.5f);
            for (int step = 0; step < 4; step++)
                ready._Input(new InputEventMouseButton { Position = wheelPosition,
                    ButtonIndex = MouseButton.WheelDown, Pressed = true, Factor = 1f });
            await Frames();
            Button hidden = ready.GetNode<Button>("%Level6Button");
            Check(hidden.Disabled && hidden.GetNode<TextureRect>("Artwork").Visible &&
                hidden.GetNode<TextureRect>("Artwork").SelfModulate == Colors.Black &&
                hidden.GetNode<Label>("Name").Text == "？？？" && !hidden.GetNode<ColorRect>("Shade").Visible,
                "Hidden region uses a pure black cover and unknown name while locked.");
            Check(hidden.GetGlobalRect().End.X <= scroll.GetGlobalRect().End.X + 1, "Wheel can reveal the entire seventh card.");
            Check(scroll.ScrollHorizontal > 0, "Vertical mouse wheel must scroll the cards horizontally.");
            Check(ready.GetNode<Button>("%Level5Button").GetGlobalRect().End.X <= scroll.GetGlobalRect().End.X + 1,
                "Scrolling must reveal the entire sixth card.");
            if (Array.Exists(OS.GetCmdlineUserArgs(), argument => argument == "--capture"))
            {
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using Image screenshot = GetViewport().GetTexture().GetImage();
                screenshot.SavePng("res://Docs/ReadyPanelScrolled.png");
            }
            ready._Input(new InputEventMouseButton { Position = wheelPosition,
                ButtonIndex = MouseButton.WheelUp, Pressed = true, Factor = 4f });
            Check(scroll.ScrollHorizontal == 0, "Reverse wheel must return to the first card.");
            manager.UnlockNextLevel();
            Check(save.Data.UnlockedLevelCount == 2, "Region 1 completion must unlock region 2.");
            Check(save.LoadGame() && save.Data.UnlockedLevelCount == 2, "Unlocked regions must survive save reload.");
            ready.ShowInitial();
            Check(!ready.GetNode<Button>("%Level1Button").Disabled && ready.GetNode<Button>("%Level2Button").Disabled,
                "Unlock must refresh the cards without unlocking later regions.");
            save.Data.UnlockedLevelCount = 6;
            Check(manager.SelectLevel(LevelCatalog.ScenePath(5)), "Region 6 is selectable before hidden unlock.");
            manager.UnlockNextLevel();
            Check(save.Data.UnlockedLevelCount == 7 && save.LoadGame() && save.Data.UnlockedLevelCount == 7,
                "Region 6 completion unlocks and persists the hidden region.");
            ready.ShowInitial();
            Check(ready.GetNode<Button>("%Level6Button").GetNode<TextureRect>("Artwork").Visible &&
                ready.GetNode<Button>("%Level6Button").GetNode<TextureRect>("Artwork").SelfModulate == Colors.White &&
                ready.GetNode<Button>("%Level6Button").GetNode<Label>("Name").Text == "7 古墓矿层",
                "Hidden name and artwork are revealed only after unlock.");
            for (int index = 0; index < LevelCatalog.Names.Length; index++)
            {
                ready.GetNode<Button>($"%Level{index}Button").EmitSignal(Button.SignalName.Pressed);
                Check(manager.SelectedLevelScenePath == LevelCatalog.ScenePath(index), $"Card binding {index + 1}.");
                for (int other = 0; other < LevelCatalog.Names.Length; other++)
                    Check(ready.GetNode<Button>($"%Level{other}Button").ButtonPressed == (index == other),
                        "Exactly one card should be selected.");
            }
            if (Array.Exists(OS.GetCmdlineUserArgs(), argument => argument == "--capture"))
            {
                await Frames();
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using Image screenshot = GetViewport().GetTexture().GetImage();
                // Capture the revealed hidden card at the right-hand end of the list.
                scroll.ScrollHorizontal = int.MaxValue;
                await Frames();
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using Image revealedScreenshot = GetViewport().GetTexture().GetImage();
                revealedScreenshot.SavePng("res://Docs/ReadyPanelHiddenRegionUnlocked.png");
            }
            root.QueueFree();
            await Frames();
            for (int index = 0; index < LevelCatalog.Names.Length; index++)
            {
                Check(manager.SelectLevel(LevelCatalog.ScenePath(index)), "Unlocked map selection failed.");
                manager.BeginGameplaySession();
                root = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
                AddChild(root);
                await Frames();
                Node2D map = root.GetNode<Node2D>("World/SelectedLevel");
                Check(map.SceneFilePath == LevelCatalog.ScenePath(index), "Wrong map entered.");
                Check(map.GetNodeOrNull("Player") is null, "Map must not duplicate the player.");
                Check(map.GetNodeOrNull("GridRandomSpawner") is not null && map.GetNodeOrNull("%PlayerSpawn") is not null,
                    "Map infrastructure is incomplete.");
                root.QueueFree();
                await Frames();
            }
            manager.UnlockNextLevel();
            Check(save.Data.UnlockedLevelCount == 7, "Final region must not create an eighth entry.");
            GD.Print($"REGION_SELECTION_TEST_PASSED ({_checks} checks)");
        }
        catch (Exception exception)
        {
            exitCode = 1;
            GD.PushError($"REGION_SELECTION_TEST_FAILED: {exception}");
        }
        GetTree().Paused = false;
        foreach (Node child in GetChildren()) child.QueueFree();
        await Frames();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GetTree().Quit(exitCode);
    }
}
