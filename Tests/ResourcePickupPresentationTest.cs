using System;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Economy;
using MinerMouse.Player;
using MinerMouse.Rendering;
using MinerMouse.World;

namespace MinerMouse.Tests;

public partial class ResourcePickupPresentationTest : Node2D
{
    private int _checks;
    private void Check(bool value, string message)
    {
        if (!value) throw new Exception(message);
        _checks++;
    }

    public override async void _Ready()
    {
        try
        {
            var game = GetNode<GameManager>("/root/GameManager");
            game.ResetRun();
            var player = GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn").Instantiate<PlayerController>();
            player.Position = new Vector2(600, 500);
            AddChild(player);
            player.SetPhysicsProcess(false);
            var rock = GD.Load<PackedScene>("res://Scenes/Gameplay/Stone/Scene1/CommonRockA.tscn").Instantiate<FlowRock>();
            rock.Position = player.Position;
            AddChild(rock);
            var feedback = rock.GetNode<ActorFeedback>("ActorFeedback");
            var sprite = rock.GetNode<Sprite2D>("Sprite2D");
            Vector2 restScale = sprite.Scale;
            rock.TakeDamage(new DamageInfo(1, rock.GlobalPosition, Vector2.Right, player, AttackKind.Arrow));
            Check(feedback.IsFlashing && sprite.Material is ShaderMaterial, "Arrow damage makes stone flash white.");
            feedback._Process(0.07);
            Check(sprite.Scale == restScale, "Arrow damage still does not squash stone.");
            feedback._Process(0.3);
            rock.TakeDamage(new DamageInfo(1, rock.GlobalPosition, Vector2.Right, player, AttackKind.Pickaxe));
            feedback._Process(0.05);
            Check(feedback.IsFlashing && sprite.Scale != restScale, "Mining damage flashes and squashes stone.");
            var dropper = rock.GetNode<CoinDropper>("CoinDropper");
            dropper.MinimumCount = dropper.MaximumCount = 1;
            dropper.ScatterRadius = 0;
            Check(Mathf.IsEqualApprox(dropper.AbsorptionDelaySeconds, 0.5f), "Destroyed resource drops lock attraction for half a second.");
            int oldCoins = game.CurrentCoins;
            rock.TakeDamage(new DamageInfo(1000, rock.GlobalPosition, Vector2.Right, player, AttackKind.Pickaxe));
            var coin = GetTree().GetFirstNodeInGroup("coin_pickup") as CoinPickup;
            Check(coin is not null && coin.AbsorptionLockRemaining > 0.49f, "Broken stone spawns a temporarily locked coin.");
            await ToSignal(GetTree().CreateTimer(0.25f), SceneTreeTimer.SignalName.Timeout);
            Check(game.CurrentCoins == oldCoins && IsInstanceValid(coin) && coin!.AbsorptionLockRemaining > 0f,
                "Coin cannot be pulled toward a nearby player during lockout.");
            await ToSignal(GetTree().CreateTimer(0.45f), SceneTreeTimer.SignalName.Timeout);
            Check(game.CurrentCoins == oldCoins + 1 && !IsInstanceValid(coin), "Coin becomes collectible after lockout even when the player was already in range.");

            var gem = GD.Load<PackedScene>("res://Scenes/Gameplay/Pickups/GemPickup.tscn").Instantiate<CoinPickup>();
            gem.Position = new Vector2(1600, 500);
            AddChild(gem);
            Check(gem.Currency == CurrencyType.Gem && gem.GetNode<Polygon2D>("Visual/GemBody").Polygon.Length >= 5,
                "Second resource has a usable simple gem pickup scene.");
            var magic = GD.Load<PackedScene>("res://Scenes/Gameplay/Pickups/MagicParticlePickup.tscn").Instantiate<MagicParticlePickup>();
            magic.ConfigureDropDelay(0.5f);
            magic.Position = new Vector2(1800, 500);
            AddChild(magic);
            Check(magic.GetNode<Polygon2D>("Visual/Body").Polygon.Length >= 6 && magic.AbsorptionLockRemaining > 0f,
                "Third resource has a usable simple magic particle pickup scene.");
            GD.Print($"RESOURCE_PICKUP_PRESENTATION_TEST_PASSED ({_checks} checks)");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }
    }
}
