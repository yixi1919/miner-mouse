using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Economy;
using MinerMouse.UI;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class TechLateGroupsTest : Node
{
    private int _checks;
    private void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        _checks++;
    }

    public override void _Ready()
    {
        try
        {
            var save = GetNode<SaveManager>("/root/SaveManager");
            save.SavePath = "user://tech_late_groups_test.json";
            save.ResetInMemory();
            GetNode<UpgradeProgress>("/root/UpgradeProgress").ResetAllLevels();
            var game = GetNode<GameManager>("/root/GameManager");
            game.ResetRun();
            var system = new TechSystem { Name = "TechSystem" };
            AddChild(system);
            var panel = GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<TechTreePanelController>();
            panel.TechSystemPath = "../TechSystem";
            AddChild(panel);
            using var source = JsonDocument.Parse(FileAccess.GetFileAsString("res://Data/TechGroups3To6.json"));
            var groups = source.RootElement.GetProperty("groups");
            var newNodes = panel.TechNodes.Where(n => n.TechId.StartsWith("Group3_") || n.TechId.StartsWith("Group4_") ||
                n.TechId.StartsWith("Group5_") || n.TechId.StartsWith("Group6_")).ToList();
            Check(newNodes.Count == 57, "Missing late-group nodes");
            Check(newNodes.All(n => !n.Visible), "Late groups visible on a fresh save");
            Check(panel.TechNodes.Select(n => n.TechId).Distinct().Count() == panel.TechNodes.Count,
                "Duplicate persistent technology IDs");

            foreach (var group in groups.EnumerateObject())
            {
                int groupId = int.Parse(group.Name);
                var cells = group.Value.GetProperty("nodes");
                Check(newNodes.Count(n => n.EffectiveGroupId == groupId) == cells.GetArrayLength(), "Group count differs from Excel");
                foreach (var row in cells.EnumerateArray())
                {
                    var cell = system.GetNodeById(row.GetProperty("id").GetString()!)!;
                    Check(cell.EffectiveMaxLevel == row.GetProperty("maxLevel").GetInt32(), "Cap differs from Excel");
                    Check(Math.Abs(cell.ValuePerLevel - row.GetProperty("valuePerLevel").GetDouble()) < 0.00001,
                        "Remaining gain was calculated incorrectly");
                    Check(cell.Position == new Vector2(row.GetProperty("x").GetSingle(), row.GetProperty("y").GetSingle()),
                        "Shape position differs from layout");
                    Check(cell.Size == new Vector2(200, 200), "Unexpected cell dimensions");
                    var visited = new HashSet<string>();
                    var current = cell;
                    while (current.TechId != "InvincibleDashUnlock")
                    {
                        Check(visited.Add(current.TechId), "Cycle in prerequisites");
                        Check(current.PrerequisiteTechNodes.Count == 1, "Missing or ambiguous branch parent");
                        var parent = current.GetNodeOrNull<TechNodeController>(current.PrerequisiteTechNodes[0]);
                        Check(parent is not null, "Invalid branch path");
                        Check(parent!.EffectiveGroupId <= current.EffectiveGroupId, "Branch depends on a later group");
                        current = parent;
                    }
                }
            }

            foreach (var cell in newNodes)
                foreach (var other in panel.TechNodes)
                    if (cell != other) Check(!cell.GetGlobalRect().Intersects(other.GetGlobalRect()), "Technology cells overlap");

            for (int number = 1; number <= 6; number++)
            {
                system._Input(new InputEventKey { Keycode = (Key)((long)Key.Kp1 + number - 1), Pressed = true });
                Check(newNodes.All(n => n.Visible == (n.EffectiveGroupId <= number)), "Keypad visibility does not follow progression");
            }
            var entry = system.GetNodeById("Group3_MaximumStamina")!;
            Check(system.GetState(entry) == TechNodeState.Locked, "Group3 bypassed InvincibleDashUnlock prerequisite");
            save.Data.TechNodeLevels["DashUnlock"] = 1;
            system.RegisterNodes(panel.TechNodes);
            game.AddCurrency(CurrencyType.Coin, 10000);
            Check(system.TryUpgrade(system.GetNodeById("InvincibleDashUnlock")!), "Could not purchase preceding unlock");
            Check(system.GetState(entry) == TechNodeState.Available, "InvincibleDashUnlock does not open Group3 branch");
            Check(system.TryUpgrade(entry), "Group3 entry cannot be purchased");
            foreach (var path in entry.SubsequentTechNodes)
                Check(system.GetState(entry.GetNode<TechNodeController>(path)) == TechNodeState.Available,
                    "Purchasing a branch parent does not open its child");

            foreach (var cell in panel.TechNodes) save.Data.TechNodeLevels[cell.TechId] = cell.EffectiveMaxLevel;
            system.RegisterNodes(panel.TechNodes);
            foreach (var row in source.RootElement.GetProperty("table").EnumerateObject())
            {
                if (!row.Value.TryGetProperty("maximum", out var maximum)) continue;
                var type = Enum.Parse<UpgradeType>(row.Name);
                Check(Math.Abs(system.GetCalculatedValue(type) - maximum.GetDouble()) < 0.002,
                    $"Full-tree {type} does not reach spreadsheet target");
            }
            Check(save.SaveGame(), "Could not save late-group levels");
            save.ResetInMemory();
            Check(save.LoadGame(), "Could not reload late-group levels");
            system.RegisterNodes(panel.TechNodes);
            Check(newNodes.All(n => system.GetLevel(n.TechId) == n.EffectiveMaxLevel), "Late-group levels do not survive reload");
            system.ResetAllTech();
            Check(newNodes.All(n => !n.Visible && system.GetLevel(n.TechId) == 0), "Reset leaves late-group progression behind");
            GD.Print($"TECH_LATE_GROUPS_TEST_PASSED ({_checks} checks): Excel caps, shapes, progression, endpoints, saves");
            GetTree().Quit();
        }
        catch (Exception error) { GD.PushError(error.ToString()); GetTree().Quit(1); }
    }
}
