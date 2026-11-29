using System.Threading.Tasks;
using Godot;
using MinerMouse.Weapons;
using MinerMouse.World;

namespace MinerMouse.Tests;

public partial class MeleeStage5Test : Node
{
    private bool _failed;

    public override async void _Ready()
    {
        var playerScene = GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn");
        Node2D player = playerScene.Instantiate<Node2D>();
        AddChild(player);

        MeleeAttackController melee = player.GetNode<MeleeAttackController>("CombatMount/MeleeAttack");
        var testConfig = (MeleeWeaponConfig)melee.Config!.Duplicate();
        melee.Config = testConfig;

        Ore nearOre = Spawn<Ore>("res://Scenes/Gameplay/World/Ore.tscn", new Vector2(60f, -10f));
        Crate nearCrate = Spawn<Crate>("res://Scenes/Gameplay/World/Crate.tscn", new Vector2(60f, 12f));
        Ore outOfRangeOre = Spawn<Ore>("res://Scenes/Gameplay/World/Ore.tscn", new Vector2(140f, 0f));
        BreakableWall wall = Spawn<BreakableWall>("res://Scenes/Gameplay/World/BreakableWall.tscn", new Vector2(300f, 0f));

        AddDuplicateCollisionShape(nearOre);
        await WaitForPhysicsFrames(3);

        bool firstAttack = melee.TryAttack(Vector2.Right);
        bool blockedByCooldown = !melee.TryAttack(Vector2.Right);

        Check(firstAttack, "First melee attack is accepted.");
        Check(blockedByCooldown, "Attack cooldown blocks an immediate second attack.");
        Check(Mathf.IsEqualApprox(melee.Rotation, Vector2.Right.Angle()), "Melee attack faces the requested direction.");
        Check(Mathf.IsEqualApprox(nearOre.CurrentHealth, nearOre.MaxHealth - testConfig.Damage), "Ore takes melee damage once despite multiple collision shapes.");
        Check(nearCrate.IsDestroyed, "One attack can hit and destroy a crate alongside an ore.");
        Check(Mathf.IsEqualApprox(outOfRangeOre.CurrentHealth, outOfRangeOre.MaxHealth), "Objects beyond AttackRange are not damaged.");

        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(!IsInstanceValid(nearCrate), "Destroyed crate leaves the scene.");

        await WaitForCooldown(testConfig.AttackCooldown);
        melee.TryAttack(Vector2.Right);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Check(!IsInstanceValid(nearOre), "Repeated melee attacks destroy ore.");

        await WaitForCooldown(testConfig.AttackCooldown);
        melee.TryAttack(Vector2.Up);
        Check(Mathf.IsEqualApprox(melee.Rotation, Vector2.Up.Angle()), "Melee orientation follows a different attack direction.");
        Check(Mathf.IsEqualApprox(outOfRangeOre.CurrentHealth, outOfRangeOre.MaxHealth), "Directional attack does not hit targets outside its forward range.");

        wall.GlobalPosition = new Vector2(60f, 0f);
        testConfig.Damage = wall.MaxHealth * 0.5f;
        testConfig.AttackCooldown = 0.05f;
        await WaitForPhysicsFrames(2);
        await WaitForCooldown(0.35f);

        melee.TryAttack(Vector2.Right);
        await WaitForCooldown(testConfig.AttackCooldown);
        melee.TryAttack(Vector2.Right);
        await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);

        CollisionShape2D wallCollision = wall.GetNode<CollisionShape2D>("CollisionShape2D");
        Check(wall.IsDestroyed, "Melee attacks can destroy the breakable wall.");
        Check(wallCollision.Disabled && wall.CollisionLayer == 0, "Destroyed wall removes its collision.");

        GD.Print(_failed ? "MELEE_STAGE_5_TEST_FAILED" : "MELEE_STAGE_5_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    private T Spawn<T>(string scenePath, Vector2 position) where T : Node2D
    {
        T instance = GD.Load<PackedScene>(scenePath).Instantiate<T>();
        instance.Position = position;
        AddChild(instance);
        return instance;
    }

    private static void AddDuplicateCollisionShape(Ore ore)
    {
        var duplicateCollision = new CollisionShape2D
        {
            Shape = new CircleShape2D { Radius = 19f }
        };
        ore.AddChild(duplicateCollision);
    }

    private async Task WaitForCooldown(float seconds)
    {
        int frameCount = Mathf.CeilToInt(seconds * 60f) + 2;
        await WaitForPhysicsFrames(frameCount);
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
}
