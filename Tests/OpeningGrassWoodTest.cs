using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using MinerMouse.Rendering;
using MinerMouse.World;
using MinerMouse.World.Grid;
using MinerMouse.Player;
using MinerMouse.Enemies;
using MinerMouse.Economy;
using MinerMouse.Combat;
namespace MinerMouse.Tests;
public partial class OpeningGrassWoodTest : Node2D
{
    private int _checks;
    private void Check(bool value, string message) { if (!value) throw new Exception(message); _checks++; }
    private async Task Wait(float seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
    private T Spawn<T>(string scene, Vector2 position) where T : Node2D
    { var node=GD.Load<PackedScene>(scene).Instantiate<T>();node.Position=position;AddChild(node);return node; }
    public override async void _Ready()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        try
        {
            var grid=new SharedGrid2D { Name="SharedGrid", UseBoundsShape=false, Config=GD.Load<SharedGridConfig>("res://Resources/World/Grid/Standard70GridConfig.tres") };AddChild(grid);
            var flow=new FlowFieldManager { ObstacleCollisionMask=5, NavigationAgentRadius=0, NavigationSafetyMargin=0 };AddChild(flow);
            var player=Spawn<PlayerController>("res://Scenes/Gameplay/Player.tscn",new Vector2(200,200));player.SetPhysicsProcess(false);player.Combat.SetPhysicsProcess(false);
            var enemy=Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestGreenSlime.tscn",new Vector2(200,400));enemy.SetPhysicsProcess(false);
            for(int i=0;i<3;i++)
            {
                var grass=Spawn<GrassClump>($"res://Scenes/Gameplay/Grass/Scene1/Grass{(char)('A'+i)}.tscn",new Vector2(400,200+i*200));
                Check(grass.CollisionLayer==4 && grass.CollisionMask==0 && !grass.IsInGroup("flow_obstacle"),"Grass collision settings wrong.");
                // Even a future broad bake mask or accidentally added group must not bake grass.
                grass.AddToGroup("flow_obstacle");
            }
            await Wait(0.06f);flow.BakeObstacles();
            Check(flow.LastBakedObstacleCellCount==0,"Grass blocks flow navigation.");
            Check(!player.TestMove(player.GlobalTransform,new Vector2(400,0)),"Grass blocks player.");
            Check(!enemy.TestMove(enemy.GlobalTransform,new Vector2(400,0)),"Grass blocks enemy.");
            var bush=GetChildren().OfType<GrassClump>().First();
            var leaves=FragmentBurst.Spawn(bush,Vector2.Zero,true,true);
            Check(leaves.ParticleCount==72 && leaves.TextureVariantCount==6,"Leaf burst count or shapes wrong.");
            var rock=Spawn<FlowRock>("res://Scenes/Gameplay/Stone/Scene1/CommonRockA.tscn",new Vector2(900,400));
            var feedback=rock.GetNode<ActorFeedback>("ActorFeedback");
            var collision=rock.GetNode<CollisionShape2D>("CollisionShape2D");var initialTransform=collision.GlobalTransform;
            rock.PlaySpawnAnimation();
            Check(feedback.PresentationScale==0,"Obstacle did not start invisible.");
            Check(collision.GlobalTransform==initialTransform && rock.CollisionLayer==1,"Appearance animation changes physics.");
            await Wait(0.2f);Check(feedback.PresentationScale>0 && feedback.PresentationScale<1,"Obstacle growth not progressive.");
            await Wait(0.45f);Check(Mathf.IsEqualApprox(feedback.PresentationScale,1),"Obstacle did not reach normal size.");
            rock.DespawnAnimated(0.2f);rock.DespawnAnimated();
            rock.TakeDamage(new DamageInfo(10000,Vector2.Zero,Vector2.Zero,null));
            Check(rock.IsDespawning && rock.CurrentHealth==75 && rock.CollisionLayer==0,"Boss clearing still accepts damage or blocks movement.");
            await Wait(0.3f);Check(!IsInstanceValid(rock),"Shrunk obstacle was not freed.");
            Check(!GetChildren().OfType<CoinPickup>().Any(),"Clearing obstacle grants loot.");
            var wood=Spawn<FlowRock>("res://Scenes/Gameplay/Stone/Scene1/WoodBarrel.tscn",new Vector2(900,600));
            wood.TakeDamage(new DamageInfo(10000,Vector2.Zero,Vector2.Zero,null));
            var burst=GetChildren().OfType<FragmentBurst>().Last();
            Check(burst.TextureVariantCount==6 && burst.ParticleCount==28,"Wood fragments not connected.");
            var iris=new RoundOpeningTransition();AddChild(iris);
            Check(iris.Progress==0,"Opening should begin covered.");
            await Wait(0.35f);Check(iris.Progress>0 && iris.Progress<1,"Iris is not animating.");
            await Wait(0.8f);Check(!IsInstanceValid(iris),"Opening overlay did not clean up.");
            GD.Print($"OPENING_GRASS_WOOD_TEST_PASSED ({_checks} checks)");GetTree().Quit();
        }
        catch(Exception error) { GD.PushError(error.ToString());GetTree().Quit(1); }
    }
}

