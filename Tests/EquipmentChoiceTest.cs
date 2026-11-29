using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Core;
using MinerMouse.Economy;
using MinerMouse.Enemies;
using MinerMouse.Player;
using MinerMouse.UI;
using MinerMouse.Upgrades;
using MinerMouse.Weapons;

namespace MinerMouse.Tests;

public partial class EquipmentChoiceTest : Node2D
{
    private int _checks;
    private void Check(bool condition,string message) {if(!condition)throw new Exception(message);_checks++;GD.Print("PASS: "+message);}
    private async Task Frames(int count) {for(int i=0;i<count;i++)await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);}
    private static void Click(TechNodeController node,MouseButton button)=>node._GuiInput(new InputEventMouseButton {ButtonIndex=button,Pressed=true});
    public override async void _Ready()
    {
        try
        {
            var game=GetNode<GameManager>("/root/GameManager");game.ResetRun();
            var save=GetNode<SaveManager>("/root/SaveManager");save.SavePath="user://equipment_choice_test.json";save.ResetInMemory();
            GetNode<UpgradeProgress>("/root/UpgradeProgress").ResetAllLevels();
            var player=GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn").Instantiate<PlayerController>();AddChild(player);
            var tech=new TechSystem {Name="TechSystem"};AddChild(tech);
            var panel=GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<TechTreePanelController>();panel.TechSystemPath="../TechSystem";AddChild(panel);
            await Frames(2);
            for (int group = 1; group <= 6; group++)
                tech._Input(new InputEventKey { Keycode = (Key)((long)Key.Kp1 + group - 1), Pressed = true });
            var drops=player.GetNode<EquipmentDropController>("EquipmentDrops");drops.SetPhysicsProcess(false);
            Check(tech.GetSelectedId("drop_item")=="" && tech.GetSelectedId("active_skill")=="" && player.Combat.SelectedSkill==ActiveSkillKind.None,"Fresh save starts with both equipment slots empty");
            var mixed=tech.GetNodeById("DropMixedPickup")!;var health=tech.GetNodeById("DropHealthPack")!;
            var energy=tech.GetNodeById("DropEnergyPotion")!;var lightning=tech.GetNodeById("SkillLightning")!;
            var poison=tech.GetNodeById("SkillPoison")!;var life=tech.GetNodeById("DropLifeSteal")!;
            Check(!tech.TryToggleSelection(mixed),"Cannot equip a locked item");
            Check(!tech.TryUpgrade(mixed),"Unlock requires currency");
            game.AddCurrency(CurrencyType.Coin,100);
            Click(mixed,MouseButton.Left);
            Check(tech.GetLevel(mixed.TechId)==1 && !tech.IsSelected(mixed),"Left click unlocks without equipping");
            Click(mixed,MouseButton.Right);
            Check(tech.IsSelected(mixed),"Right click equips unlocked item");
            var backdrop=mixed.GetNode<Panel>("SelectionBackdrop");
            var outline=(StyleBoxFlat)backdrop.GetThemeStylebox("panel");
            Check(backdrop.Visible && !outline.DrawCenter && outline.BorderColor == new Color(1f,0.08f,0.22f),"Item selection uses a vivid red outline without center fill");
            Check(mixed.GetNode<TextureRect>("Icon").Modulate == Colors.White,"Selected item preserves original icon colors");
            Check(backdrop.ZIndex==-2 && mixed.GetNode<TextureRect>("Icon").ZIndex>backdrop.ZIndex,"Selected background stays below node and icon");
            game.BeginRun(100);
            Check(drops.TrySpawnDrop() is null,"Mixed alone without unlocked candidates drops nothing");
            game.EndRound(RoundEndReason.TimeExpired);game.AddCurrency(CurrencyType.Coin,100);
            Click(health,MouseButton.Left);game.BeginRun(100);
            var single=drops.TrySpawnDrop();
            Check(single?.ItemType==UpgradeType.HealthPack,"Mixed with one candidate always produces that candidate");
            float distance=single!.GlobalPosition.DistanceTo(player.GlobalPosition);
            Check(distance>=drops.MinimumDropDistance && distance<=drops.MaximumDropDistance,"Drop appears within configured nearby distance");
            single.QueueFree();await Frames(2);
            drops._PhysicsProcess(19.99);
            Check(GetTree().GetNodesInGroup("equipment_pickup").Count==0,"No drop before twenty seconds");
            drops._PhysicsProcess(0.02);
            Check(GetTree().GetNodesInGroup("equipment_pickup").Count==1,"A drop appears at twenty seconds");
            var timed=(EquipmentPickup)GetTree().GetFirstNodeInGroup("equipment_pickup");
            player.TakeDamage(new DamageInfo(30,Vector2.Zero,Vector2.Zero,null));float beforeHealth=player.CurrentHealth;
            Check(!timed.TryCollect(player),"Airborne pickup cannot be collected before first ground contact");
            timed._Process(0.63);
            Check(timed.TryCollect(player) && player.CurrentHealth>beforeHealth,"Collecting a health pack restores HP");
            Check(!timed.TryCollect(player),"Pickup cannot be collected twice");await Frames(2);
            game.EndRound(RoundEndReason.TimeExpired);game.AddCurrency(CurrencyType.Coin,100);
            Click(health,MouseButton.Right);
            Check(tech.IsSelected(health) && !tech.IsSelected(mixed) && tech.GetLevel(mixed.TechId)==1,"Selecting second item unequips first without removing unlock");
            Click(health,MouseButton.Right);
            Check(tech.GetSelectedId("drop_item")=="","Right click on equipped item clears the slot");
            Click(lightning,MouseButton.Left);Click(poison,MouseButton.Left);
            Check(player.Combat.SelectedSkill==ActiveSkillKind.None,"Unlocking multiple skills does not auto-equip them");
            Click(lightning,MouseButton.Right);Click(health,MouseButton.Right);
            Check(tech.IsSelected(lightning) && tech.IsSelected(health),"Skill and item selections coexist independently");
            Click(poison,MouseButton.Right);
            Check(tech.IsSelected(poison) && !tech.IsSelected(lightning) && tech.GetLevel(lightning.TechId)==1 && tech.IsSelected(health),"Skill selection replaces only skill equipment");
            Check(poison.GetNode<Panel>("SelectionBackdrop").Visible && poison.GetNode<TextureRect>("Icon").Modulate == Colors.White,"Selected skill uses outline only and preserves original icon colors");
            Click(poison,MouseButton.Right);
            Check(player.Combat.SelectedSkill==ActiveSkillKind.None,"Repeated right click removes equipped skill");
            Click(energy,MouseButton.Left);Click(mixed,MouseButton.Right);
            game.BeginRun(100);
            var pool=tech.GetUnlockedDropItems();Check(pool.Count==2 && !pool.Contains(UpgradeType.MixedPickup),"Mixed pool only contains unlocked real items");
            for(int i=0;i<12;i++){var pickup=drops.TrySpawnDrop();Check(pickup is not null && pool.Contains(pickup.ItemType),"Random mixed drop never chooses a locked item");pickup!.QueueFree();}
            Check(!tech.TryToggleSelection(health) && !tech.TryToggleSelection(lightning),"Both equipment slots are locked during a run");
            Check(player.Combat.SelectedSkill==ActiveSkillKind.None,"No equipped skill means skill key does nothing");
            Check(!player.Combat.TryUseSkill(),"Empty skill slot cannot spend energy");
            game.EndRound(RoundEndReason.TimeExpired);await Frames(2);game.AddCurrency(CurrencyType.Coin,100);
            Click(lightning,MouseButton.Right);save.ResetInMemory();Check(save.LoadGame(),"Selection save reload succeeds");
            tech.RegisterNodes(panel.TechNodes);
            Check(tech.IsSelected(lightning) && tech.IsSelected(mixed) && tech.GetLevel(poison.TechId)==1,"Unlocked levels and independent equipment persist separately");
            panel.ResetView();panel.ApplyZoomDelta(-0.15f,Vector2.Zero);float zoom=panel.CurrentZoom;
            save.Data.Settings.TechTreeZoomInverted=false;
            panel._GuiInput(new InputEventMouseButton {ButtonIndex=MouseButton.WheelUp,Pressed=true});
            Check(panel.CurrentZoom>zoom,"Default wheel up zooms in");
            zoom=panel.CurrentZoom;save.Data.Settings.TechTreeZoomInverted=true;
            panel._GuiInput(new InputEventMouseButton {ButtonIndex=MouseButton.WheelUp,Pressed=true});
            Check(panel.CurrentZoom<zoom,"Checked inversion makes wheel up zoom out");
            InputBindingUtility.ApplyBindings(new Dictionary<string,ActionBindingSaveData>());
            Check(InputBindingUtility.ReadCurrentBinding("active_skill",BindingDeviceKind.KeyboardMouse)?.Code==(long)Key.F,"Default active skill binding is F");
            Click(life,MouseButton.Left);life.MaxLevel=2;Click(life,MouseButton.Right);Click(life,MouseButton.Left);
            Check(tech.GetLevel(life.TechId)==2 && tech.IsSelected(life),"Selected exclusive node can still upgrade with left click");
            var dash=tech.GetNodeById("DashUnlock")!;var invincible=tech.GetNodeById("InvincibleDashUnlock")!;
            tech.UnlockGroup(1);dash.PrerequisiteTechNodes.Clear();Click(dash,MouseButton.Left);Click(invincible,MouseButton.Left);Click(dash,MouseButton.Right);
            game.BeginRun(100);Check(player.Combat.SelectedSkill==ActiveSkillKind.Dash,"Equipped dash occupies the skill slot");
            player.SetPhysicsProcess(false);player._PhysicsProcess(3);Input.ActionPress("move_right");player._PhysicsProcess(0.01);
            Check(player.Combat.TryUseSkill() && player.IsDashing && !player.IsDashInvulnerable,"F skill produces ordinary dash before pickup");
            player._PhysicsProcess(3);player.DropEffects.ApplyItem(UpgradeType.InvincibleDashUnlock);
            player.Combat._PhysicsProcess(1.1);
            Check(player.Combat.TryUseSkill() && player.IsDashInvulnerable,"Invincible dash pickup enables temporary dash immunity");
            Input.ActionRelease("move_right");player._PhysicsProcess(0.3);
            player.DropEffects.ResetEffects();beforeHealth=player.CurrentHealth;
            player.DropEffects.ApplyItem(UpgradeType.Stimulant);
            Check(Mathf.IsEqualApprox(player.CurrentHealth,beforeHealth*0.8f) && player.DropEffects.MoveSpeedMultiplier==1.5f && player.DropEffects.AttackSpeedMultiplier==1.5f,"Stimulant costs twenty percent HP and boosts speed fifty percent");
            player.DropEffects.ResetEffects();player.DropEffects.ApplyItem(UpgradeType.LifeSteal);
            var enemy=new SimpleEnemy {Config=new EnemyConfig {MaxHealth=100,MoveSpeed=0}};AddChild(enemy);
            beforeHealth=player.CurrentHealth;AttackDamageRules.Hit(enemy,10,AttackKind.Pickaxe,player);
            Check(Mathf.IsEqualApprox(player.CurrentHealth,beforeHealth+1),"Life steal restores health from actual attack damage");
            game.TryConsumeEnergy(20);double beforeEnergy=game.RemainingTimeSeconds;player.DropEffects.ApplyItem(UpgradeType.EnergyPotion);
            Check(game.RemainingTimeSeconds==beforeEnergy+10,"Energy potion restores gameplay energy");
            player.DropEffects.ResetEffects();player.DropEffects.ApplyItem(UpgradeType.Shield);beforeHealth=player.CurrentHealth;
            player.TakeDamage(new DamageInfo(10,Vector2.Zero,Vector2.Zero,null));
            Check(player.CurrentHealth==beforeHealth && player.DropEffects.ShieldRemaining==20,"Shield absorbs incoming damage");
            player.DropEffects.ApplyItem(UpgradeType.ArrowTower);
            Check(GetTree().GetNodesInGroup("enemy_targets").Count>0,"Tower is generated from pickup rather than active skill");
            player.DropEffects._PhysicsProcess(11);
            Check(!player.DropEffects.InvincibleDashActive && !player.DropEffects.LifeStealActive && player.DropEffects.AttackSpeedMultiplier==1,"Temporary pickup effects expire");
            foreach(Node child in GetChildren())child.QueueFree();await Frames(3);GC.Collect();GC.WaitForPendingFinalizers();
            GD.Print($"EQUIPMENT_CHOICE_TEST_PASSED ({_checks} checks)");GetTree().Quit();
        }
        catch(Exception ex){GD.PushError(ex.ToString());GetTree().Quit(1);}
    }
}
