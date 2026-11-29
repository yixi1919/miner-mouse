using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using MinerMouse.Autoload;
using MinerMouse.Player;
using MinerMouse.UI;
using MinerMouse.Upgrades;
using MinerMouse.Weapons;
using MinerMouse.Enemies;
using MinerMouse.Economy;
namespace MinerMouse.Tests;
public partial class AmmoBombHitboxTest : Node2D
{
    private int _checks;
    private void Check(bool ok,string message){if(!ok)throw new Exception(message);_checks++;}
    private async Task Frames(){await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    public override async void _Ready()
    {
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        try
        {
            var game=GetNode<GameManager>("/root/GameManager");game.ResetRun();
            var save=GetNode<SaveManager>("/root/SaveManager");save.SavePath="user://ammo-bomb-hitbox-test.json";save.ResetInMemory();
            save.Data.TechNodeLevels["ArrowCapacity"]=1;save.Data.TechNodeLevels["GrenadeCapacity"]=1;save.Data.TechNodeLevels["SkillPoison"]=1;
            save.Data.EquippedTechNodes["active_skill"]="SkillPoison";save.Data.BossUnlockedTechGroup=6;
            var player=GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn").Instantiate<PlayerController>();player.Name="Player";player.Position=new Vector2(-1000,-1000);AddChild(player);
            player.SetPhysicsProcess(false);player.Combat.SetPhysicsProcess(false);
            var tech=new TechSystem {Name="TechSystem"};AddChild(tech);
            var panel=GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<TechTreePanelController>();panel.TechSystemPath="../TechSystem";AddChild(panel);
            var hud=GD.Load<PackedScene>("res://Scenes/UI/Hud.tscn").Instantiate<HudController>();hud.PlayerPath="../Player";AddChild(hud);
            game.BeginRun(30);
            player.ApplyUpgradeStats(new UpgradeRuntimeStats {MaximumHealth=100,MaximumStamina=30,MoveSpeed=156,ArrowCapacity=2,GrenadeCapacity=2,ArrowReplenishmentPerSecond=1,GrenadeReplenishmentPerSecond=0.5f});
            ColorRect Cover(string slot)=>hud.GetNode<ColorRect>("RightSlots/"+slot+"/CooldownCover");
            hud.RefreshInteractionSlots();
            Check(Cover("BowSlot").Visible && Cover("GrenadeSlot").Visible && !Cover("MagicSlot").Visible,"Initial refill/ready covers wrong.");
            player._PhysicsProcess(0.25);hud.RefreshInteractionSlots();
            Check(Mathf.IsEqualApprox(player.ArrowRefillProgress,0.25f) && Mathf.IsEqualApprox(Cover("BowSlot").Size.Y,75),"Arrow cover does not follow fractional refill.");
            Check(Mathf.IsEqualApprox(Cover("GrenadeSlot").Size.Y,87.5f),"Bomb cover does not follow fractional refill.");
            player._PhysicsProcess(0.8);hud.RefreshInteractionSlots();
            Check(player.ArrowAmmo==1 && player.ArrowRefillProgress<0.1f && Cover("BowSlot").Size.Y>90,"Next refill cycle did not reset.");
            player.AddArrowAmmo(100);player.AddGrenadeAmmo(100);hud.RefreshInteractionSlots();
            Check(!Cover("BowSlot").Visible && !Cover("GrenadeSlot").Visible,"Full ammunition cover remains.");
            player.TryConsumeArrow();hud.RefreshInteractionSlots();Check(Cover("BowSlot").Size.Y==100,"Spending full ammo retained stale refill progress.");
            Check(player.Combat.TryUseSkill(),"Poison skill failed.");
            hud.RefreshInteractionSlots();Check(Cover("MagicSlot").Visible && Cover("MagicSlot").Size.Y==100,"Skill cooldown cover missing.");
            player.Combat._PhysicsProcess(0.4);hud.RefreshInteractionSlots();Check(Mathf.IsEqualApprox(Cover("MagicSlot").Size.Y,60),"Skill cover does not shrink.");
            player.Combat._PhysicsProcess(0.7);hud.RefreshInteractionSlots();Check(!Cover("MagicSlot").Visible,"Ready skill cover remains.");
            var dropDefaults=new EquipmentDropController();
            Check(dropDefaults.DropIntervalSeconds==20,"Equipment interval not halved.");dropDefaults.Free();
            Check(new PlayerConfig().MoveSpeed==156 && UpgradeBalanceCatalog.Calculate(UpgradeType.MoveSpeed,0)==156,"Initial movement speed mismatch.");
            string[] names={"ForestMushroom","ForestMandrake","ForestTreant","ForestSpider","ForestVenomSpider","ForestRedSlime","ForestGreenSlime","ForestPurpleSlime","ForestBee","ForestQueenBee"};
            foreach(string name in names)
            {
                var enemy=GD.Load<PackedScene>("res://Scenes/Gameplay/Enemy/Scene1/"+name+".tscn").Instantiate<SimpleEnemy>();enemy.Position=new Vector2(700,0);AddChild(enemy);enemy.SetPhysicsProcess(false);
                var shape=enemy.GetNode<CollisionShape2D>("CollisionShape2D");
                Check(enemy.FitCollisionToArtwork && shape.Shape is ConvexPolygonShape2D,"Artwork collision missing: "+name);
                var rect=shape.Shape.GetRect();float y=shape.Position.Y-rect.Size.Y*0.2f;
                await Frames();
                float before=enemy.CurrentHealth;
                var arrow=GD.Load<PackedScene>("res://Scenes/Gameplay/Weapons/ArrowProjectile.tscn").Instantiate<ArrowProjectile>();AddChild(arrow);arrow.Position=new Vector2(500,y);arrow.SetPhysicsProcess(false);
                arrow.Initialize(player,Vector2.Right,0,1,10000);arrow._PhysicsProcess(0.04);
                Check(enemy.CurrentHealth<before,"Arrow misses upper artwork: "+name);
                arrow.QueueFree();enemy.QueueFree();await Frames();
            }
            var bomb=GD.Load<PackedScene>("res://Scenes/Gameplay/Weapons/GrenadeProjectile.tscn").Instantiate<GrenadeProjectile>();AddChild(bomb);bomb.Position=new Vector2(2000,2000);bomb.SetPhysicsProcess(false);bomb.Initialize(player,bomb.Position);
            var sprite=bomb.GetNode<Sprite2D>("GrenadeVisual");Check(sprite.Texture is not null && sprite.Scale.X*sprite.Texture.GetWidth()>40,"Bomb still too small.");
            int explosions=0;bomb.Exploded+=()=>explosions++;bomb._PhysicsProcess(4.01);
            var animation=bomb.GetNode<AnimatedSprite2D>("ExplosionVisual");
            Check(explosions==1 && !sprite.Visible && animation.Visible && animation.IsPlaying(),"Explosion animation did not start.");
            Check(animation.SpriteFrames.GetFrameCount("default")==10 && animation.SpriteFrames.GetFrameTexture("default",3).ResourcePath.Contains("爆炸中小"),"Wrong explosion frames.");
            await ToSignal(GetTree().CreateTimer(0.16),SceneTreeTimer.SignalName.Timeout);Check(animation.Frame>0,"Explosion frames do not advance.");
            bomb._PhysicsProcess(0.6);await Frames();Check(!IsInstanceValid(bomb) && explosions==1,"Explosion cleanup or duplicate damage.");
            GD.Print($"AMMO_BOMB_HITBOX_TEST_PASSED ({_checks} checks)");GetTree().Quit();
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
    }
}

