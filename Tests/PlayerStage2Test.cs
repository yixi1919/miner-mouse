using System.Threading.Tasks;
using Godot;
using MinerMouse.Player;

namespace MinerMouse.Tests;

public partial class PlayerStage2Test : Node
{
    private static readonly StringName MoveRightAction = "move_right";
    private static readonly StringName MoveDownAction = "move_down";

    private bool _failed;

    public override async void _Ready()
    {
        var playerScene = GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn");
        PlayerController player = playerScene.Instantiate<PlayerController>();
        AddChild(player);

        await WaitForPhysicsFrames(2);

        Input.ActionPress(MoveRightAction);
        await WaitForPhysicsFrames(2);

        Check(player.Position.X > 0f, "WASD input moves the player.");
        Check(Mathf.IsZeroApprox(player.Position.Y), "Horizontal input does not add vertical movement.");
        Check(Mathf.IsEqualApprox(player.Velocity.Length(), player.Config!.MoveSpeed), "Cardinal movement uses configured speed.");

        Input.ActionPress(MoveDownAction);
        await WaitForPhysicsFrames(2);

        Check(Mathf.IsEqualApprox(player.MoveDirection.Length(), 1f), "Diagonal input direction is normalized.");
        Check(Mathf.IsEqualApprox(player.Velocity.Length(), player.Config.MoveSpeed), "Diagonal movement does not exceed configured speed.");

        Camera2D camera = player.GetNode<Camera2D>("Camera2D");
        Check(camera.Enabled, "Player camera is enabled.");
        Check(GetViewport().GetCamera2D() == camera, "Player camera is the active viewport camera.");
        Check(camera.GlobalPosition.IsEqualApprox(player.GlobalPosition), "Camera follows the player position.");

        ReleaseTestInput();
        GD.Print(_failed ? "PLAYER_STAGE_2_TEST_FAILED" : "PLAYER_STAGE_2_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    public override void _ExitTree()
    {
        ReleaseTestInput();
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

    private static void ReleaseTestInput()
    {
        Input.ActionRelease(MoveRightAction);
        Input.ActionRelease(MoveDownAction);
    }
}
