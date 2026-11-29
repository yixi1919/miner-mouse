using System.Threading.Tasks;
using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;
using MinerMouse.World.Grid;

namespace MinerMouse.Tests;

public partial class Level1GridTest : Node
{
    private bool _failed;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        Node2D gameRoot = GD.Load<PackedScene>("res://Scenes/Gameplay/GameRoot.tscn").Instantiate<Node2D>();
        AddChild(gameRoot);
        await WaitForPhysicsFrames(3);

        Node2D level = gameRoot.GetNode<Node2D>("World/Level1");
        SharedGrid2D grid = level.GetNode<SharedGrid2D>("%SharedGrid");
        PlayerController player = gameRoot.GetNode<PlayerController>("World/Player");
        PlayerCameraController camera = player.GetNode<PlayerCameraController>("Camera2D");
        Marker2D spawn = level.GetNode<Marker2D>("%PlayerSpawn");

        Check(level.GetNode<Node>("Generated/Resources").GetChildCount() == 60 &&
            level.GetNode<Node>("Generated/Enemies").GetChildCount() == 4 &&
            level.GetNode<Node>("Generated/Obstacles").GetChildCount() == 0,
            "Level1 creates 60 rocks and 4 enemies from its spawn pools.");
        Check(level.GetNode<Node>("Boundaries").GetChildCount() == 4,
            "Level1 has four physical room boundaries.");
        Check(player.GlobalPosition.IsEqualApprox(spawn.GlobalPosition), "GameRoot places the player at Level1 PlayerSpawn.");
        Check(ProjectSettings.GetSetting("display/window/size/viewport_width").AsInt32() == 1920 &&
            ProjectSettings.GetSetting("display/window/size/viewport_height").AsInt32() == 1080,
            "The project viewport remains 1920x1080.");

        Check(grid.CellSize == 70 && grid.Config?.WorldSize == new Vector2(3000f, 2000f),
            "Tile, procedural generation, and flow data share a 70x70 grid over 3000x2000.");
        Check(grid.GridDimensions == new Vector2I(43, 29) && grid.CellCount == 1247,
            "The grid uses ceiling coverage for partial edge cells.");
        Check(grid.WorldToCell(new Vector2(2999f, 1999f)) == new Vector2I(42, 28) &&
            !grid.IsCellInBounds(grid.WorldToCell(new Vector2(3000f, 2000f))),
            "World-to-cell conversion respects the exact level boundary.");
        Check(grid.GetCellWorldRect(new Vector2I(42, 28)).Size == new Vector2(60f, 40f),
            "The final grid cell is clipped to the 3000x2000 room.");

        Vector2I resourceCell = new(10, 10);
        Check(grid.TryReserveResourceCell(resourceCell) && !grid.CanSpawnResource(resourceCell),
            "Procedural resource generation can reserve a free cell.");
        grid.ReleaseResourceCell(resourceCell);
        Check(grid.CanSpawnResource(resourceCell), "A released resource cell becomes available again.");

        int revisionBeforeBlock = grid.NavigationRevision;
        grid.SetCellFlag(resourceCell, GridCellFlags.NavigationBlocked, true);
        Check(grid.IsNavigationBlocked(resourceCell) && grid.NavigationRevision > revisionBeforeBlock,
            "Blocking a grid cell invalidates navigation data.");
        grid.SetCellFlag(resourceCell, GridCellFlags.NavigationBlocked, false);
        grid.SetTraversalCost(resourceCell, 7);
        Check(grid.GetTraversalCost(resourceCell) == 7 && grid.GetFlowNeighbors(resourceCell).Count == 8,
            "Flow preparation exposes traversal costs and eight-way neighbors.");

        Vector2I targetCell = new(20, 12);
        grid.BeginFlowField(targetCell);
        grid.SetIntegrationCost(resourceCell, 18f);
        grid.SetFlowDirection(resourceCell, Vector2.Right);
        Check(grid.FlowTargetCell == targetCell && grid.GetIntegrationCost(targetCell) == 0f &&
            grid.GetIntegrationCost(resourceCell) == 18f && grid.GetFlowDirection(resourceCell) == Vector2.Right,
            "Flow target, integration cost, and direction fields are ready for a future solver.");

        TileMapLayer ground = level.GetNode<TileMapLayer>("TileLayers/Ground");
        Check(ground.TileSet?.TileSize == new Vector2I(70, 70) &&
            level.GetNode<TileMapLayer>("TileLayers/Terrain").TileSet == ground.TileSet &&
            level.GetNode<TileMapLayer>("TileLayers/Decorations").TileSet == ground.TileSet,
            "All TileMap layers share the standard 70x70 TileSet.");

        camera.ManualWorldBounds = new Rect2(100f, 100f, 500f, 500f);
        camera.ApplyCameraBounds();
        Check(camera.ActiveWorldBounds == new Rect2(0f, 0f, 3000f, 2000f) &&
            camera.LimitLeft == 0 && camera.LimitTop == 0 && camera.LimitRight == 3000 && camera.LimitBottom == 2000,
            "RectangleShape2D camera bounds take priority over inspector bounds.");
        Check(camera.PositionSmoothingEnabled && camera.PositionSmoothingSpeed > 0f,
            "The player camera follows with smoothing enabled.");

        camera.BoundsShapePath = new NodePath();
        camera.ApplyCameraBounds();
        Check(camera.ActiveWorldBounds == camera.ManualWorldBounds,
            "Inspector-entered bounds are used when no rectangle shape is assigned.");
        camera.BoundsShapePath = "../../Level1/CameraBounds/CollisionShape2D";
        camera.ApplyCameraBounds();

        camera.ShakeOnce(4f, 0.1f);
        float firstShakeStrength = camera.CurrentShakeStrength;
        camera.ShakeOnce(3f, 0.1f);
        Check(camera.IsShaking && camera.CurrentShakeStrength > firstShakeStrength,
            "Multiple 0.1 second shake impulses stack over camera follow.");
        camera._Process(0.02d);
        Check(!camera.Offset.IsZeroApprox(), "Active camera shake uses Camera2D offset.");
        camera._Process(0.2d);
        Check(!camera.IsShaking && camera.Offset.IsZeroApprox(), "Camera shake ends cleanly after its duration.");

        var explosion = new ExplosionConfig
        {
            Radius = 10f,
            Damage = 1f,
            CameraShakeStrength = 5f,
            CameraShakeDuration = 0.1f,
            CameraShakeMaximumDistance = 1000f
        };
        ExplosionDamageResolver.Apply(level, player.GlobalPosition, explosion, null);
        Check(camera.IsShaking, "An explosion automatically requests a camera shake.");

        player.GlobalPosition = new Vector2(55f, 1000f);
        Input.ActionPress("move_left");
        await WaitForPhysicsFrames(20);
        Input.ActionRelease("move_left");
        Check(player.GlobalPosition.X >= 35f, "The player cannot leave Level1 through the left wall.");

        GD.Print(_failed ? "LEVEL1_GRID_TEST_FAILED" : "LEVEL1_GRID_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    public override void _ExitTree()
    {
        Input.ActionRelease("move_left");
    }

    private async Task WaitForPhysicsFrames(int count)
    {
        for (int index = 0; index < count; index++)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private void Check(bool condition, string message)
    {
        if (condition) return;
        _failed = true;
        GD.PushError(message);
    }
}
