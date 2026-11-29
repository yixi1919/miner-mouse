using System;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.UI;
using MinerMouse.Upgrades;
namespace MinerMouse.Tests;
public partial class TechGroupVisibilityTest : Node
{
    public override void _Ready()
    {
        try
        {
            var save = GetNode<SaveManager>("/root/SaveManager");
            save.SavePath = "user://tech_group_visibility_test.json";
            save.ResetInMemory();
            GetNode<UpgradeProgress>("/root/UpgradeProgress").ResetAllLevels();
            var system = new TechSystem { Name = "TechSystem" };
            AddChild(system);
            var panel = GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<TechTreePanelController>();
            panel.TechSystemPath = "../TechSystem";
            AddChild(panel);
            var group = panel.GetNode("TreeViewport/Canvas/TechNodes/Group1");
            var lines = panel.GetNode<TechConnectionLayer>("TreeViewport/Canvas/Connections");
            foreach (Node child in group.GetChildren())
                if (child is TechNodeController cell && (cell.Visible || cell.EffectiveGroupId != 1)) throw new Exception("Group1 visible before unlock");
            if (lines.VisibleConnectionCount != 0) throw new Exception("Locked group has visible lines");
            if (system.UnlockGroup(2) || system.UnlockGroup(5)) throw new Exception("Skipped previous group");
            var choiceGroups = new System.Collections.Generic.Dictionary<string, int>
            {
                ["DropEnergyPotion"] = 1, ["SkillPoison"] = 2, ["DropSpinningFire"] = 2,
                ["DropStimulant"] = 2, ["SkillGreatsword"] = 3, ["DropHealthPack"] = 3,
                ["SkillLightning"] = 4, ["DropShield"] = 4, ["SkillHammer"] = 5,
                ["DropAttackSpeedBuff"] = 5, ["SkillSniper"] = 6,
                ["InvincibleDashUnlock"] = 2, ["SkillTower"] = 6
            };
            void CheckChoices()
            {
                foreach (var pair in choiceGroups)
                {
                    var cell = system.GetNodeById(pair.Key)!;
                    if (cell.EffectiveGroupId != pair.Value || cell.Visible != system.IsGroupUnlocked(pair.Value))
                        throw new Exception($"Incorrect choice group visibility: {pair.Key}");
                }
            }
            CheckChoices();
            string[] skills = { "SkillPoison", "SkillGreatsword", "SkillLightning", "SkillHammer", "SkillSniper" };
            string[] items = { "DropEnergyPotion", "DropSpinningFire", "DropStimulant", "DropHealthPack", "DropShield",
                "DropAttackSpeedBuff" };
            void CheckOrder(string[] ids, bool ascending)
            {
                for (int index = 1; index < ids.Length; index++)
                {
                    float previous = system.GetNodeById(ids[index - 1])!.GlobalPosition.X;
                    float current = system.GetNodeById(ids[index])!.GlobalPosition.X;
                    if (ascending ? current < previous + 200 : current > previous - 200)
                        throw new Exception("Choice cells overlap or reveal in the wrong direction");
                }
            }
            CheckOrder(skills, true);
            CheckOrder(items, false);
            system._Input(new InputEventKey { Keycode = Key.Kp1, Pressed = true });
            CheckChoices();
            foreach (Node child in group.GetChildren())
                if (child is TechNodeController cell && !cell.Visible) throw new Exception("Group1 cell missing after unlock");
            if (lines.VisibleConnectionCount == 0) throw new Exception("Unlocked group has no lines");
            var damage = system.GetNodeById("MeleeDamage")!;
            damage.Definition!.StartsAvailable = true;
            if (system.GetState(damage) != TechNodeState.Locked) throw new Exception("Resource bypasses Inspector prerequisite");
            damage.Definition.StartsAvailable = false;
            system._Input(new InputEventKey { Keycode = Key.Kp2, Pressed = true });
            if (!system.IsGroupUnlocked(2)) throw new Exception("Keypad2 did not unlock Group2");
            CheckChoices();
            var group2 = panel.GetNode("TreeViewport/Canvas/TechNodes/Group2");
            int group2Levels = 0;
            foreach (Node child in group2.GetChildren())
            {
                if (child is not TechNodeController cell) continue;
                if (!cell.Visible || cell.EffectiveGroupId != 2) throw new Exception("Group2 missing after keypad unlock");
                if (cell.TechId != "BombThrowUnlock") group2Levels += cell.EffectiveMaxLevel;
                foreach (NodePath path in cell.PrerequisiteTechNodes)
                    if (cell.GetNodeOrNull<TechNodeController>(path) == null) throw new Exception("Invalid Group2 prerequisite");
                foreach (NodePath path in cell.SubsequentTechNodes)
                    if (cell.GetNodeOrNull<TechNodeController>(path) == null) throw new Exception("Invalid Group2 subsequent");
            }
            if (group2Levels != 116) throw new Exception("Group2 caps differ from table");
            system._Input(new InputEventKey { Keycode = Key.Kp5, Pressed = true });
            if (system.IsGroupUnlocked(5)) throw new Exception("Keypad skipped Group4");
            for (int number = 3; number <= 6; number++)
            {
                system._Input(new InputEventKey { Keycode = (Key)((long)Key.Kp2 + number - 2), Pressed = true });
                CheckChoices();
            }
            if (!system.IsGroupUnlocked(6)) throw new Exception("Sequential keypad unlock failed");
            system.ResetAllTech();
            foreach (Node child in group2.GetChildren())
                if (child is TechNodeController cell && cell.Visible) throw new Exception("Group2 remains visible after reset");
            if (system.IsGroupUnlocked(6)) throw new Exception("Debug unlock survives reset");
            CheckChoices();
            foreach (Node child in group.GetChildren())
                if (child is TechNodeController cell && cell.Visible) throw new Exception("Group1 remains visible after reset");
            if (lines.VisibleConnectionCount != 0) throw new Exception("Lines remain visible after reset");
            if (system.UnlockBossGroup(3)) throw new Exception("Boss unlock skipped previous group");
            system.UnlockGroup(1);
            if (!system.UnlockBossGroup(2)) throw new Exception("Boss did not unlock next group");
            save.ResetInMemory();
            if (!save.LoadGame()) throw new Exception("Boss progression save failed");
            system.RegisterNodes(panel.TechNodes);
            if (!system.IsGroupUnlocked(1) || !system.IsGroupUnlocked(2) || system.IsGroupUnlocked(3))
                throw new Exception("Boss progression did not survive reload");
            CheckChoices();
            system.ResetAllTech();
            if (save.Data.BossUnlockedTechGroup != 0) throw new Exception("Boss progression survives reset");
            GD.Print("TECH_GROUP_VISIBILITY_TEST_PASSED: nested registration, unlock, reset, Inspector prerequisites");
            GetTree().Quit();
        }
        catch (Exception error) { GD.PushError(error.ToString()); GetTree().Quit(1); }
    }
}
