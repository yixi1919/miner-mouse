using System;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.UI;
using MinerMouse.Upgrades;
namespace MinerMouse.Tests;
public partial class Group1BalanceTest : Node
{
 public override void _Ready()
 {
  try {
   var save=GetNode<SaveManager>("/root/SaveManager");
   save.SavePath="user://group1_balance_test.json";save.ResetInMemory();
   GetNode<UpgradeProgress>("/root/UpgradeProgress").ResetAllLevels();
   var system=new TechSystem {Name="TechSystem"};AddChild(system);
   var panel=GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<TechTreePanelController>();
   var group=panel.GetNode("TreeViewport/Canvas/TechNodes/Group1");
   int total=0;
   foreach(Node child in group.GetChildren()) if(child is TechNodeController cell) {
    if(cell.EffectiveGroupId!=1)throw new Exception("Wrong group");
    if(cell.Definition!.ProvidesUpgrade && cell.Definition.UpgradeType!=UpgradeType.InvincibleDashUnlock)total+=cell.EffectiveMaxLevel;
    save.Data.TechNodeLevels[cell.TechId]=cell.EffectiveMaxLevel;
   }
   if(total!=123)throw new Exception($"Group1 table upgrade count: {total}, expected 123 excluding two extra unlocks");
   panel.TechSystemPath="../TechSystem";AddChild(panel);
   void Check(UpgradeType type,float expected) {var actual=system.GetCalculatedValue(type);if(Math.Abs(actual-expected)>.001f)throw new Exception($"{type}: {actual}, expected {expected}");}
   Check(UpgradeType.MeleeDamage,22);Check(UpgradeType.MaximumHealth,200);
   Check(UpgradeType.Region1MonsterRefreshRate,10);
   Check(UpgradeType.MaximumStamina,60);Check(UpgradeType.HealthRegeneration,1.5f);
   if(Math.Abs(system.GetRoundDurationBonusSeconds()-30d)>.001d)
     throw new Exception("Ten energy-capacity levels must add 30 seconds to the 30-second round.");
   save.Data.TechNodeLevels["MaximumStamina"]=1;
   system.RegisterNodes(panel.TechNodes);
   Check(UpgradeType.MaximumStamina,33);
   if(Math.Abs(system.GetRoundDurationBonusSeconds()-3d)>.001d)
     throw new Exception("One energy-capacity level must add exactly three seconds.");
   save.Data.TechNodeLevels["MaximumStamina"]=10;
   system.RegisterNodes(panel.TechNodes);
   Check(UpgradeType.ArrowDamage,75);Check(UpgradeType.ArrowFlightSpeed,1500);
   Check(UpgradeType.GrenadeDamage,150);Check(UpgradeType.GrenadeRange,18);
   Check(UpgradeType.KnockbackForce,100);Check(UpgradeType.ArmorPenetration,.05f);
   GD.Print("GROUP1_BALANCE_TEST_PASSED: 123 table levels, missing nodes, actual runtime values");GetTree().Quit();
  }catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
 }
}
