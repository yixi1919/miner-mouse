using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Enemies;
using MinerMouse.Player;
using MinerMouse.Rendering;
using MinerMouse.Weapons;

namespace MinerMouse.Tests;

public partial class CombatPolishV6Test : Node2D
{
    private int _checks;
    private void Check(bool value, string message) { if (!value) throw new Exception(message); _checks++; }
    private async Task Frames(int count = 3)
    { for (int i=0; i<count; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame); }
    private T Spawn<T>(string path, Vector2 position) where T : Node2D
    { var node=GD.Load<PackedScene>(path).Instantiate<T>();node.Position=position;AddChild(node);return node; }
    public override async void _Ready()
    {
        try
        {
            var manager=GetNode<GameManager>("/root/GameManager");manager.ResetRun();manager.SetState(GameState.Playing);
            var player=Spawn<PlayerController>("res://Scenes/Gameplay/Player.tscn",new Vector2(-1000,0));player.SetPhysicsProcess(false);
            var shadow=player.GetNode<Sprite2D>("Visuals/Shadow");
            using(var image=shadow.Texture.GetImage())
            {
                float peak=0;
                for(int y=0;y<image.GetHeight();y++)for(int x=0;x<image.GetWidth();x++)peak=Mathf.Max(peak,image.GetPixel(x,y).A);
                Check(Mathf.IsEqualApprox(peak*shadow.SelfModulate.A,WorldVisualPresentation.ShadowOpacity),"Player actual shadow opacity differs from world shadows.");
            }
            var bee=Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestBee.tscn",Vector2.Zero);bee.SetPhysicsProcess(false);
            var sprite=bee.GetNode<Sprite2D>("VisualRoot/Sprite");var feedback=bee.GetNode<ActorFeedback>("ActorFeedback");
            feedback._Process(0);Check(sprite.FlipH && !sprite.FlipV,"Bee must face a player on its left without turning upside down.");
            player.Position=new Vector2(1000,0);feedback._Process(0);Check(!sprite.FlipH,"Bee must face right when the player moves right.");player.Position=new Vector2(-1000,0);
            bee.TakeDamage(new DamageInfo(1,Vector2.Zero,Vector2.Zero,null));
            var fill=bee.GetNode<Sprite2D>("HealthBar/Fill");var frame=bee.GetNode<Sprite2D>("HealthBar/Frame");
            using(var image=frame.Texture.GetImage())
            {
                Rect2 area=new(image.GetUsedRect().Position,image.GetUsedRect().Size);area=area.Grow(-4);
                Check(area.Encloses(fill.Transform*fill.GetRect()),"Health fill escapes the frame near full health.");
                bee.TakeDamage(new DamageInfo(bee.CurrentHealth-0.2f,Vector2.Zero,Vector2.Zero,null));
                Check(area.Encloses(fill.Transform*fill.GetRect()),"Low-health fill escapes the left frame edge.");
            }
            player.ApplyUpgradeStats(new MinerMouse.Upgrades.UpgradeRuntimeStats {ArrowCapacity=10,MaximumHealth=100,MaximumStamina=30});player.AddArrowAmmo(5);
            var bow=player.GetNode<BowController>("CombatMount/Bow");player.Combat.QuickShotUnlocked=false;
            bow.BeginCharge();bow.TickCharge(0.1f,false);Check(bow.IsCharging && !bow.CanReleaseChargedShot && bow.ChargeFillColor.R>bow.ChargeFillColor.G,"Sub-threshold charge must be red.");
            Check(!bow.TryShoot(Vector2.Right,0.1f),"Sub-threshold release must not shoot.");
            bow.TickCharge(0.4f,false);Check(bow.CanReleaseChargedShot && bow.ChargeFillColor==Colors.Yellow,"Charge threshold must turn the bar yellow.");
            bow.CancelCharge();player.Combat.QuickShotUnlocked=true;bow.BeginCharge();
            Check(bow.IsCharging && bow.CanReleaseChargedShot && bow.ChargeFillColor==Colors.Yellow,
                "Quick shot must still begin charging and show yellow immediately.");
            bow.TickCharge(0.1f,false);
            Check(bow.IsCharging && bow.ChargeSeconds<bow.MinimumChargeSeconds,
                "Quick shot must retain the charge bar below the old minimum release time.");
            int quickAmmo=player.ArrowAmmo;
            bow.TickCharge(0.01f,true);
            Check(!bow.IsCharging && player.ArrowAmmo==quickAmmo-1,
                "Quick shot must fire when released before the old charge threshold.");
            bow.BeginCharge();bow.TickCharge(1f,false);
            Check(bow.IsCharging && Mathf.IsEqualApprox(bow.ChargeSeconds,bow.FullChargeSeconds),
                "Quick shot must still permit a fully charged arrow.");
            bow.CancelCharge();
            int inputAmmo=player.ArrowAmmo;
            Input.ActionPress("shoot_arrow");
            await Frames(2);
            Check(bow.IsCharging && player.ArrowAmmo==inputAmmo && bow.ChargeFillColor==Colors.Yellow,
                "Pressing quick shot must show its charge bar without firing immediately.");
            Input.ActionRelease("shoot_arrow");
            await Frames(2);
            Check(!bow.IsCharging && player.ArrowAmmo==inputAmmo-1,
                "Releasing quick shot below the usual minimum must fire one arrow.");
            var mandrake=Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestMandrake.tscn",new Vector2(0,1000));mandrake.SetPhysicsProcess(false);
            Check(mandrake.MoveSpeed==37.5f,"Green ranged enemy speed must be halved.");
            var purple=Spawn<SimpleEnemy>("res://Scenes/Gameplay/Enemy/Scene1/ForestPurpleSlime.tscn",new Vector2(0,1200));purple.SetPhysicsProcess(false);
            var profile=(RangedAttackProfile)purple.AttackProfiles[0];
            Check(profile.ProjectileSpeed==560,"Purple volley speed must double.");
            Check(Mathf.IsEqualApprox(purple.Config!.AttackCooldown+profile.WindupSeconds,5.3f),"Purple volley total period must double.");
            var rock=Spawn<MinerMouse.World.FlowRock>("res://Scenes/Gameplay/Stone/Scene1/CommonRockA.tscn",new Vector2(500,300));
            Check(rock.GetNode<Node2D>("GroundShadow").Modulate.A==WorldVisualPresentation.ShadowOpacity,"Stone opacity not unified.");
            await Frames();
            var arrow=Spawn<ArrowProjectile>("res://Scenes/Gameplay/Weapons/ArrowProjectile.tscn",new Vector2(350,300));arrow.SetPhysicsProcess(false);
            Check(arrow.GetNode("Visual") is Sprite2D art && art.Texture.ResourcePath.EndsWith("Weapons/Arrow.png"),"Arrow still uses a placeholder.");
            arrow.Initialize(player,Vector2.Right,100,10,10000);arrow._PhysicsProcess(0.05);
            Check(arrow.IsQueuedForDeletion() && rock.CurrentHealth==74,"Arrow must still damage and stop at stone.");
            Check(GetChildren().OfType<ProjectileImpactBurst>().Count(p=>p.Style==ProjectileImpactStyle.ArrowSplinters)==1,"Arrow stone impact missing.");
            var orb=Spawn<EnemyProjectile>("res://Scenes/Gameplay/Enemy/Scene1/ForestSeedProjectile.tscn",new Vector2(350,300));orb.SetPhysicsProcess(false);
            Check(orb.Scale==new Vector2(1.5f,1.5f),"Flashing green projectile was not enlarged.");
            orb.Initialize(orb.Position,Vector2.Right,10000,1,2,mandrake);orb._PhysicsProcess(0.05);
            Check(orb.IsQueuedForDeletion(),"Fast enemy projectile skipped the stone.");
            Check(GetChildren().OfType<ProjectileImpactBurst>().Count(p=>p.Style==ProjectileImpactStyle.OrbDissolve)==1,"Enemy stone impact missing.");
            var wall=new StaticBody2D {Position=new Vector2(900,300),CollisionLayer=1};wall.AddChild(new CollisionShape2D {Shape=new RectangleShape2D {Size=new Vector2(40,120)}});AddChild(wall);await Frames();
            var wallArrow=Spawn<ArrowProjectile>("res://Scenes/Gameplay/Weapons/ArrowProjectile.tscn",new Vector2(750,300));wallArrow.SetPhysicsProcess(false);wallArrow.Initialize(player,Vector2.Right,0,10,10000);wallArrow._PhysicsProcess(0.05);
            Check(wallArrow.IsQueuedForDeletion(),"Arrow did not stop at non-damageable obstacle.");
            Check(GetChildren().OfType<ProjectileImpactBurst>().Any(p=>p.Style==ProjectileImpactStyle.ArrowSplinters && p.GlobalPosition.X>850),"Arrow obstacle impact missing.");
            var wallOrb=Spawn<EnemyProjectile>("res://Scenes/Gameplay/Enemy/Scene1/ForestPurpleOrbProjectile.tscn",new Vector2(750,350));wallOrb.SetPhysicsProcess(false);wallOrb.Initialize(wallOrb.Position,Vector2.Right,10000,1,2,mandrake);wallOrb._PhysicsProcess(0.05);
            Check(wallOrb.IsQueuedForDeletion() && GetChildren().OfType<ProjectileImpactBurst>().Any(p=>p.Style==ProjectileImpactStyle.OrbDissolve && p.GlobalPosition.X>850),"Enemy obstacle impact missing.");
            await ToSignal(GetTree().CreateTimer(0.5),SceneTreeTimer.SignalName.Timeout);
            Check(!GetChildren().OfType<ProjectileImpactBurst>().Any(),"Impact particles did not clean up.");
            foreach(Node node in GetChildren())node.QueueFree();await Frames();
            GD.Print($"COMBAT_POLISH_V6_TEST_PASSED ({_checks} checks)");GetTree().Quit();
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
    }
}
