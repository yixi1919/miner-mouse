using System.Threading.Tasks;
using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;
using MinerMouse.World;

namespace MinerMouse.Tests;

public partial class DestructibleStage4Test : Node
{
    private static readonly StringName MoveRightAction = "move_right";

    private bool _failed;

    public override async void _Ready()
    {
        var gameRootScene = GD.Load<PackedScene>("res://Scenes/Gameplay/MineDemoGameRoot.tscn");
        Node2D gameRoot = gameRootScene.Instantiate<Node2D>();
        AddChild(gameRoot);

        await WaitForPhysicsFrames(3);

        Node2D map = gameRoot.GetNode<Node2D>("World/MineDemoMap");
        PlayerController player = gameRoot.GetNode<PlayerController>("World/Player");

        Check(GetTree().GetNodesInGroup("ore").Count == 10, "Map contains 10 ores.");
        Check(GetTree().GetNodesInGroup("crate").Count == 3, "Map contains 3 crates.");
        Check(GetTree().GetNodesInGroup("destructible_wall").Count == 1, "Map contains one breakable shortcut wall.");

        await CheckOre(map.GetNode<Ore>("Destructibles/Ore01"));
        await CheckCrate(map.GetNode<Crate>("Destructibles/Crate01"));
        await CheckBreakableWall(map.GetNode<BreakableWall>("Walls/HighDurabilityShortcutWall"), player);

        ReleaseTestInput();
        GD.Print(_failed ? "DESTRUCTIBLE_STAGE_4_TEST_FAILED" : "DESTRUCTIBLE_STAGE_4_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    public override void _ExitTree()
    {
        ReleaseTestInput();
    }

    private async Task CheckOre(Ore ore)
    {
        bool destroyedSignalReceived = false;
        ore.Destroyed += () => destroyedSignalReceived = true;

        float halfHealth = ore.MaxHealth * 0.5f;
        ore.TakeDamage(CreateDamage(ore, halfHealth));
        Check(Mathf.IsEqualApprox(ore.CurrentHealth, halfHealth), "Ore tracks CurrentHealth after damage.");
        Check(!ore.IsDestroyed, "Ore survives non-lethal damage.");

        ore.TakeDamage(CreateDamage(ore, halfHealth));
        Check(destroyedSignalReceived, "Ore emits Destroyed on lethal damage.");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(!IsInstanceValid(ore), "Destroyed ore leaves the scene.");
    }

    private async Task CheckCrate(Crate crate)
    {
        bool destroyedSignalReceived = false;
        crate.Destroyed += () => destroyedSignalReceived = true;

        crate.TakeDamage(CreateDamage(crate, crate.MaxHealth));
        Check(destroyedSignalReceived, "Crate emits Destroyed on lethal damage.");
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(!IsInstanceValid(crate), "Destroyed crate leaves the scene.");
    }

    private async Task CheckBreakableWall(BreakableWall wall, PlayerController player)
    {
        Check(wall.MaxHealth > 10f * 30f, "Breakable wall health is much higher than ore health.");
        wall.TakeDamage(CreateDamage(wall, wall.MaxHealth));
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

        CollisionShape2D collision = wall.GetNode<CollisionShape2D>("CollisionShape2D");
        Check(wall.IsDestroyed, "Breakable wall reaches destroyed state.");
        Check(collision.Disabled && wall.CollisionLayer == 0, "Destroyed wall disables collision.");

        player.GlobalPosition = new Vector2(590f, 0f);
        Input.ActionPress(MoveRightAction);
        await WaitForPhysicsFrames(35);
        Input.ActionRelease(MoveRightAction);
        Check(player.GlobalPosition.X > 700f, "Player can pass through the destroyed shortcut wall.");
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
        if (condition)
        {
            return;
        }

        _failed = true;
        GD.PushError(message);
    }

    private static DamageInfo CreateDamage(Node2D target, float amount)
    {
        return new DamageInfo(amount, target.GlobalPosition, Vector2.Right, null);
    }

    private static void ReleaseTestInput()
    {
        Input.ActionRelease(MoveRightAction);
    }
}
