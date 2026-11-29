using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;
using MinerMouse.Enemies;
using MinerMouse.Rendering;
using MinerMouse.UI;
using MinerMouse.World;
using MinerMouse.World.Generation;

namespace MinerMouse.Tests;

public partial class SessionPresentationSpawnTest : Node2D
{
    private int _checks;
    private void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        _checks++;
    }
    private async Task Frames(int count = 3)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }
    private void CheckOffscreen(Node container)
    {
        Rect2 view = GetViewport().CanvasTransform.AffineInverse() * GetViewportRect();
        foreach (BaseEnemy enemy in container.GetChildren().OfType<BaseEnemy>())
        {
            enemy.SetPhysicsProcess(false);
            Rect2 artwork = enemy.GlobalTransform * WorldVisualPresentation.GetArtworkBounds(enemy, true);
            Check(!view.Intersects(artwork), "Enemy artwork appeared inside the visible camera rectangle.");
        }
    }
    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        int exit = 0;
        try
        {
            var save = GetNode<SaveManager>("/root/SaveManager");
            save.SavePath = "user://session-presentation-spawn-test.json";
            save.ResetInMemory();
            var manager = GetNode<GameManager>("/root/GameManager");
            manager.SelectLevel(LevelCatalog.ScenePath(0));
            manager.SetState(GameState.Playing);

            foreach (string file in DirAccess.GetFilesAt("res://Scenes/Gameplay/Enemy/Scene1"))
            {
                if (!file.EndsWith(".tscn") || file.Contains("Projectile")) continue;
                var enemy = GD.Load<PackedScene>("res://Scenes/Gameplay/Enemy/Scene1/" + file).Instantiate<BaseEnemy>();
                var visual = enemy.GetNode<Node2D>("VisualRoot");
                Vector2 originalScale = visual.Scale;
                Vector2 feet = enemy.GetNode<Node2D>("GroundPosition").Position;
                AddChild(enemy);
                enemy.SetPhysicsProcess(false);
                Check(visual.Scale.IsEqualApprox(originalScale * WorldVisualPresentation.EnemyScaleMultiplier), "Enemy visual scale is incorrect: " + file);
                Check(enemy.GetNode<Node2D>("GroundPosition").Position == feet, "Enemy feet anchor moved.");
                Check(enemy.GetNode<Node2D>("GroundShadow").Modulate.A is > 0 and < 1, "Enemy shadow must be translucent.");
                Check(enemy.IsFlying ? enemy.GetNode("GroundShadow").GetChild(0) is Polygon2D :
                    enemy.GetNode("GroundShadow").GetChild<Sprite2D>(0).Texture == enemy.GetNode<Sprite2D>("VisualRoot/Sprite").Texture,
                    "Enemy shadow must reuse its actual alpha silhouette.");
                WorldVisualPresentation.ApplyEnemy(enemy);
                Check(visual.Scale.IsEqualApprox(originalScale * WorldVisualPresentation.EnemyScaleMultiplier), "Presentation was applied twice.");
                enemy.QueueFree();
                await Frames();
            }
            var rock = GD.Load<PackedScene>("res://Scenes/Gameplay/Stone/Scene1/CommonRockA.tscn").Instantiate<FlowRock>();
            AddChild(rock);
            Check(rock.GetNode<Sprite2D>("Sprite2D").Scale.IsEqualApprox(Vector2.One * WorldVisualPresentation.RockScaleMultiplier), "Rock visual scale is incorrect.");
            Check(rock.GetNode<Node2D>("GroundShadow").Modulate.A is > 0 and < 1, "Rock shadow missing.");
            Check(rock.GetNode("GroundShadow").GetChild<Sprite2D>(0).Texture == rock.GetNode<Sprite2D>("Sprite2D").Texture,
                "Rock shadow must reuse its actual alpha silhouette.");
            Check(((RectangleShape2D)rock.GetNode<CollisionShape2D>("CollisionShape2D").Shape).Size == new Vector2(64, 64), "Rock collision changed.");
            rock.QueueFree();
            await Frames();

            var game = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
            AddChild(game);
            var map = game.GetNode<Node2D>("World/SelectedLevel");
            var spawner = map.GetNode<GridRandomSpawner>("GridRandomSpawner");
            spawner.Config = (RandomSpawnConfig)spawner.Config!.Duplicate(true);
            var enemyPool = spawner.Config.Pools.First(p => p.Kind == RandomSpawnKind.Enemy);
            enemyPool.InitialCount = 24;
            enemyPool.MaximumAlive = 0;
            foreach (var entry in enemyPool.Entries)
            {
                entry.InitialSpawnOutsideView = false;
                entry.OutsideViewMarginCells = 0;
                entry.MinimumPlayerDistanceCells = 0;
            }
            await Frames();
            Node enemies = map.GetNode("Generated/Enemies");
            Check(enemies.GetChildCount() > 0, "Offscreen initial population should still spawn when space is available.");
            CheckOffscreen(enemies);
            foreach (Node enemy in enemies.GetChildren()) enemy.QueueFree();
            await Frames();
            var camera = game.GetNode<Camera2D>("World/Player/Camera2D");
            game.GetNode<Node2D>("World/Player").Position = new Vector2(2900, 1300);
            camera.Zoom = new Vector2(0.9f, 0.9f);
            camera.IgnoreRotation = false;
            camera.Rotation = 0.12f;
            camera.Offset = new Vector2(35, -20);
            camera.ResetSmoothing();
            camera.ForceUpdateScroll();
            int spawned = 0;
            for (int i = 0; i < 15; i++) if (spawner.TrySpawn(enemyPool, false)) spawned++;
            Check(spawned > 0, "Offscreen replenishment failed.");
            CheckOffscreen(enemies);
            camera.Zoom = new Vector2(0.05f, 0.05f);
            camera.ResetSmoothing();
            camera.ForceUpdateScroll();
            Check(!spawner.TrySpawn(enemyPool, true), "A full-map camera must suppress enemy spawns instead of spawning in view.");
            camera.Enabled = false;
            Check(!spawner.TrySpawn(enemyPool, false), "Enemy spawning must fail closed without an active camera.");
            var resourcePool = spawner.Config.Pools.First(p => p.Kind == RandomSpawnKind.Resource);
            resourcePool.MaximumAlive = 0;
            Check(spawner.TrySpawn(resourcePool, true), "Non-enemy initial spawning should remain allowed without camera.");
            camera.Enabled = true;

            var panel = game.GetNode<TechTreePanelController>("UI/TechTreePanel");
            panel.OpenFromPreparation();
            Check(Mathf.IsEqualApprox(panel.CurrentZoom, panel.DefaultZoom), "First opening in a fresh process must use default zoom.");
            panel.ApplyZoomDelta(-0.1f, new Vector2(600, 400));
            panel.GetNode<Control>("%Canvas").Position += new Vector2(217, -131);
            Vector2 position = panel.CanvasPosition;
            float zoom = panel.CurrentZoom;
            panel.ClosePanel();
            panel.OpenAfterRound();
            Check(panel.CanvasPosition.IsEqualApprox(position) && Mathf.IsEqualApprox(panel.CurrentZoom, zoom), "Reopening reset the view.");
            panel.ClosePanel();
            game.QueueFree();
            await Frames();
            manager.SetState(GameState.Playing);
            var nextGame = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
            AddChild(nextGame);
            await Frames();
            var nextPanel = nextGame.GetNode<TechTreePanelController>("UI/TechTreePanel");
            nextPanel.OpenFromPreparation();
            Check(nextPanel.CanvasPosition.IsEqualApprox(position) && Mathf.IsEqualApprox(nextPanel.CurrentZoom, zoom), "New-round scene reload lost the session view.");
            nextPanel.ClosePanel();
            nextGame.QueueFree();
            await Frames();
            GD.Print($"SESSION_PRESENTATION_SPAWN_TEST_PASSED ({_checks} checks)");
        }
        catch (Exception exception)
        {
            exit = 1;
            GD.PushError("SESSION_PRESENTATION_SPAWN_TEST_FAILED: " + exception);
        }
        GetTree().Paused = false;
        foreach (Node child in GetChildren()) child.QueueFree();
        await Frames();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GetTree().Quit(exit);
    }
}
