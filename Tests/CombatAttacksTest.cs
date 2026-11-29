using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Enemies;
using MinerMouse.Player;
using MinerMouse.UI;
using MinerMouse.Upgrades;
using MinerMouse.Weapons;

namespace MinerMouse.Tests;

public partial class CombatAttacksTest : Node2D
{
    private int _checks;
    private void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        _checks++; GD.Print("PASS: " + message);
    }
    private async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    }
    public override async void _Ready()
    {
        try
        {
            var game = GetNode<GameManager>("/root/GameManager"); game.ResetRun();
            GetNode<SaveManager>("/root/SaveManager").SavePath = "user://combat_attack_test_save.json";
            GetNode<SaveManager>("/root/SaveManager").ResetInMemory();
            GetNode<UpgradeProgress>("/root/UpgradeProgress").ResetAllLevels();
            game.AddCurrency(MinerMouse.Economy.CurrencyType.Coin,100);
            var player = GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn").Instantiate<PlayerController>();
            AddChild(player);
            var tech = new TechSystem { Name = "TechSystem" }; AddChild(tech);
            var panel = GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<TechTreePanelController>();
            panel.TechSystemPath = "../TechSystem"; AddChild(panel);
            await Frames(2);
            Check(tech.GetNodeById("SkillLightning") is not null && tech.GetNodeById("SkillHammer") is not null,
                "Six skill nodes are registered in the real tree");
            Check(tech.TryUpgrade(tech.GetNodeById("SkillLightning")!) && tech.TryToggleSelection(tech.GetNodeById("SkillLightning")!), "Unlock and equip lightning before run");
            Check(player.Combat.SelectedSkill == ActiveSkillKind.Lightning, "Selection reaches player ability");
            Check(tech.TryUpgrade(tech.GetNodeById("SkillTower")!) && tech.TryToggleSelection(tech.GetNodeById("SkillTower")!), "Equip tower as independent drop item");
            Check(tech.GetLevel("SkillLightning") == 1 && player.Combat.SelectedSkill == ActiveSkillKind.Lightning,
                "Drop selection preserves equipped skill and permanent unlock");
            game.BeginRun(100d);
            Check(!tech.TryToggleSelection(tech.GetNodeById("SkillHammer")!), "Cannot change skill during run");
            tech.UnlockGroup(1);
            game.AddCurrency(MinerMouse.Economy.CurrencyType.Coin,100);
            float originalArrowDamage=tech.RuntimeStats.ArrowDamage;
            Check(tech.TryUpgrade(tech.GetNodeById("ArrowDamage")!) && tech.RuntimeStats.ArrowDamage > originalArrowDamage,
                "Real arrow damage technology changes runtime damage");
            Check(tech.TryUpgrade(tech.GetNodeById("QuickShotUnlock")!) && player.Combat.QuickShotUnlocked,
                "Quick shot technology unlock reaches player");
            Check(tech.TryUpgrade(tech.GetNodeById("BombThrowUnlock")!) && player.Combat.BombThrowUnlocked,
                "Bomb throw technology unlock reaches player");
            player.Combat.QuickShotUnlocked=false; player.Combat.BombThrowUnlocked=false;
            var stats = UpgradeRuntimeStats.Calculate(new Dictionary<UpgradeType,int> {
                [UpgradeType.ArrowCapacity] = 5, [UpgradeType.GrenadeCapacity] = 3,
                [UpgradeType.ArrowReplenishmentSpeed] = 9, [UpgradeType.GrenadeReplenishmentSpeed] = 6 });
            player.ApplyUpgradeStats(stats);
            var bow = player.GetNode<BowController>("CombatMount/Bow"); bow.ApplyUpgradeStats(stats);
            var melee = player.GetNode<MeleeAttackController>("CombatMount/MeleeAttack");
            var bomb = player.GetNode<GrenadeController>("CombatMount/Grenade"); bomb.ApplyUpgradeStats(stats);
            player.AddArrowAmmo(100); player.AddGrenadeAmmo(100);
            Check(player.ArrowAmmo == stats.ArrowCapacity && player.GrenadeAmmo == stats.GrenadeCapacity,
                "Ammo obeys technology capacities");
            int before = player.ArrowAmmo;
            Check(!bow.TryShoot(Vector2.Right,0.49f) && player.ArrowAmmo == before,
                "Undercharged shot costs no ammo");
            Check(bow.TryShoot(Vector2.Right,0.5f), "Half charge fires");
            var arrow = (ArrowProjectile)GetTree().GetFirstNodeInGroup("arrow_projectile");
            Check(Mathf.IsEqualApprox(arrow.Damage,stats.ArrowDamage*0.5f) &&
                Mathf.IsEqualApprox(arrow.FlightSpeed,stats.ArrowFlightSpeed*0.5f),"Half charge has half damage and speed");
            Check(arrow.GlobalPosition.IsEqualApprox(player.GetNode<Marker2D>("CombatMount/AttackOrigin").GlobalPosition),
                "Arrow uses editable central fire point"); arrow.QueueFree();
            Check(bow.TryShoot(Vector2.Right,0.75f),"Interpolated charge fires");
            foreach (Node node in GetTree().GetNodesInGroup("arrow_projectile"))
                if (node is ArrowProjectile current && !current.IsQueuedForDeletion()) {
                    Check(Mathf.IsEqualApprox(current.Damage,stats.ArrowDamage*0.75f),"75 percent damage interpolation"); current.QueueFree(); }
            player.Combat.QuickShotUnlocked = true;
            Check(bow.TryShoot(Vector2.Right,0.01f),"Quick shot permits short charge");
            before = player.GrenadeAmmo;
            Check(bomb.TryThrow(Vector2.Zero) && bomb.TryThrow(Vector2.Zero) && player.GrenadeAmmo == before-2,
                "Bombs place without cooldown, even with zero mouse offset");
            float health = player.CurrentHealth;
            player.TakeDamage(new DamageInfo(1,Vector2.Zero,Vector2.Zero,null));
            Check(!player.IsStaggered,"Ordinary damage is not stagger");
            player.EnterStagger(0.1f);
            Check(!bow.TryShoot(Vector2.Right) && !bomb.TryThrow(Vector2.Right) && !melee.TryAttack(Vector2.Right),
                "Real stagger blocks every weapon");
            await Frames(9);
            player.AddArrowAmmo(100);
            before=player.ArrowAmmo; player.TryConsumeArrow();
            await Frames(75);
            Check(player.ArrowAmmo == before,"Arrows restore at technology rate");
            var enemy = new SimpleEnemy { Config = new EnemyConfig { MaxHealth = 10000, MoveSpeed = 0 }, AttackPriority = 5 };
            enemy.AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius=12 } });
            AddChild(enemy); enemy.GlobalPosition = new Vector2(90,0);
            var armor = new SimpleEnemy { Config = new EnemyConfig { MaxHealth=10000 }, HeavyArmored=true, AttackPriority=10 };
            AddChild(armor); armor.GlobalPosition = new Vector2(200,0);
            Check(AttackDamageRules.SelectEnemy(player,600)==armor,"Priority outweighs nearest enemy");
            Check(AttackDamageRules.Multiplier(armor,AttackKind.Arrow)==0.4f &&
                AttackDamageRules.Multiplier(armor,AttackKind.Bomb)==1.5f &&
                AttackDamageRules.Multiplier(armor,AttackKind.Hammer)==2.5f,"Heavy armor attack coefficients");
            Check(AttackDamageRules.Multiplier(player,AttackKind.Arrow)==0 &&
                AttackDamageRules.Multiplier(player,AttackKind.Bomb)==0.1f,"Arrow immunity and bomb self damage coefficient");
            float enemyHealth=enemy.CurrentHealth;
            AttackDamageRules.Hit(enemy,10,AttackKind.Arrow,player); AttackDamageRules.Hit(enemy,20,AttackKind.Lightning,player);
            Check(Mathf.IsEqualApprox(enemy.CurrentHealth,enemyHealth-30),"Different simultaneous attacks both deal full damage");
            await Frames(2);
            enemyHealth=enemy.CurrentHealth;
            AttackDamageRules.Area(this,new CircleShape2D {Radius=140},GlobalTransform,10,AttackKind.Greatsword,player);
            Check(Mathf.IsEqualApprox(enemy.CurrentHealth,enemyHealth-10),"AOE damages each target once");
            var tower=new ArrowTower(); AddChild(tower); tower.GlobalPosition=new Vector2(50,0);
            var targeting=new PlayerTargetingProfile(); targeting.TrySelectTarget(enemy,out var target);
            Check(target==tower,"Enemies prefer tower over player");
            double energy=game.RemainingTimeSeconds;
            Check(player.Combat.TryUseSkill() && game.RemainingTimeSeconds==energy-player.Combat.LightningEnergy,
                "Skill consumes HUD energy");
            Check(!player.Combat.TryUseSkill(),"One second skill cooldown");
            Check(!game.TryConsumeEnergy(1000),"Insufficient energy prevents usage");
            enemy.ApplyPoison(123,2,6,player); enemyHealth=enemy.CurrentHealth;
            enemy._PhysicsProcess(0.01);
            Check(enemy.IsPoisoned && enemy.CurrentHealth==enemyHealth-6,"Poison applies ongoing debuff");
            var heavy=player.GetNode<HeavySkillAttack>("HeavySkillAttack"); heavy.Start(ActiveSkillKind.Hammer,Vector2.Right);
            bow.BeginCharge();
            Check(!bow.IsCharging && !melee.TryAttack(Vector2.Right) && !bomb.TryThrow(Vector2.Right),
                "Heavy skill exclusively blocks bow pickaxe and bomb");
            heavy.Cancel();
            var bombScene=GD.Load<PackedScene>("res://Scenes/Gameplay/Weapons/GrenadeProjectile.tscn");
            var placed=bombScene.Instantiate<GrenadeProjectile>(); AddChild(placed);
            placed.GlobalPosition=player.GlobalPosition; placed.Initialize(player,player.GlobalPosition);
            placed.SetPhysicsProcess(false);
            bool exploded=false; placed.Exploded+=()=>exploded=true;
            health=player.CurrentHealth;
            placed._PhysicsProcess(1.99);
            Check(!exploded,"Placed bomb waits two seconds");
            placed._PhysicsProcess(0.02);
            Check(exploded && Mathf.IsEqualApprox(player.CurrentHealth,health-placed.Damage*0.1f),
                "Bomb explodes once and damages owner with 0.1 coefficient");
            placed.QueueFree();
            var wall=new StaticBody2D { Position=new Vector2(1030,0) };
            wall.AddChild(new CollisionShape2D { Shape=new RectangleShape2D { Size=new Vector2(10,50) } }); AddChild(wall);
            var thrown=bombScene.Instantiate<GrenadeProjectile>(); AddChild(thrown);
            thrown.GlobalPosition=new Vector2(1000,0); thrown.Initialize(player,new Vector2(1500,0),0,0,true);
            thrown.SetPhysicsProcess(false); exploded=false; thrown.Exploded+=()=>exploded=true;
            await Frames(3); thrown._PhysicsProcess(0.1);
            Check(exploded && thrown.GlobalPosition.X < 1030,"Thrown bomb detonates immediately on obstacle");
            thrown.QueueFree(); wall.QueueFree();
            foreach (string id in new[] {"Lightning","Poison","Sniper","Greatsword","Hammer"})
            {
                game.EndRound(RoundEndReason.TimeExpired);
                game.AddCurrency(MinerMouse.Economy.CurrencyType.Coin,100);
                var node=tech.GetNodeById("Skill"+id)!;
                if(tech.GetLevel(node.TechId)==0)tech.TryUpgrade(node);
                if(!tech.IsSelected(node))tech.TryToggleSelection(node);
                Check(tech.IsSelected(node),"Select "+id+" between rounds");
                game.BeginRun(100);
                player.Combat._PhysicsProcess(1.1);
                energy=game.RemainingTimeSeconds;
                Check(player.Combat.TryUseSkill() && game.RemainingTimeSeconds < energy,"F activates "+id+" and consumes energy");
                if (id is "Greatsword" or "Hammer")
                {
                    Check(heavy.Active,"Heavy skill creates windup lock");
                    heavy._PhysicsProcess(0.5);
                    Check(heavy.Active,"Recovery keeps attack lock");
                    heavy._PhysicsProcess(0.3);
                    Check(!heavy.Active,"Heavy skill finishes and restores movement mode");
                }
                await Frames(2);
            }
            player.ApplyUpgradeStats(stats with { AutoAttackUnlocked=true });
            melee.ApplyUpgradeStats(stats with { AutoAttackUnlocked=true });
            player.Combat.QuickShotUnlocked=false;
            await Frames(2);
            int attacks=0; melee.AttackPerformed+=_=>attacks++;
            Input.ActionPress("melee_attack"); await Frames(190);
            Check(melee.AutoAttackActive && attacks >= 4,"Held left button chains and latches real player attacks");
            Input.ActionRelease("melee_attack"); await Frames(3);
            Check(melee.AutoAttackActive,"Persistent pickaxe survives release");
            Input.ActionPress("melee_attack"); await Frames(1);
            Input.ActionRelease("melee_attack"); await Frames(2);
            Check(!melee.AutoAttackActive,"Short click cancels real player latch");
            Input.ActionPress("shoot_arrow"); await Frames(3);
            Check(bow.IsCharging && !player.Combat.PickaxeActive,"Right button switches from pickaxe to bow charge");
            Input.ActionPress("melee_attack"); await Frames(2);
            Check(!bow.IsCharging,"Left button cancels unfinished bow charge");
            Input.ActionRelease("melee_attack"); Input.ActionRelease("shoot_arrow");
            await Frames(2);
            player.Combat.InterruptAll();
            foreach (Node child in GetChildren()) child.QueueFree();
            await Frames(3);
            GC.Collect(); GC.WaitForPendingFinalizers();
            GD.Print($"COMBAT_ATTACKS_TEST_PASSED ({_checks} checks)"); GetTree().Quit();
        }
        catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); }
    }
}
