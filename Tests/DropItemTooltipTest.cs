using System;
using Godot;
using MinerMouse.UI;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class DropItemTooltipTest : Node2D
{
    public override async void _Ready()
    {
        try
        {
            GetWindow().Size = new Vector2I(1280, 720);
            var tech = new TechSystem { Name = "TechSystem" };
            AddChild(tech);
            var panel = GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<TechTreePanelController>();
            panel.TechSystemPath = "../TechSystem";
            AddChild(panel);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            for (int group = 1; group <= 6; group++) tech.UnlockGroup(group);
            var details = panel.GetNode<Label>("%TooltipDescription");
            string[] itemIds = { "DropMixedPickup", "DropEnergyPotion", "DropSpinningFire",
                "DropHealthPack", "DropShield", "DropAttackSpeedBuff", "DropStimulant", "DropLifeSteal" };
            foreach (string id in itemIds)
            {
                TechNodeController node = tech.GetNodeById(id) ?? throw new Exception("Missing item: " + id);
                panel.ShowTooltipFor(node);
                if (!details.Text.Contains("右键装备") || !details.Text.Contains("再次右键取消"))
                    throw new Exception("Missing right-click instruction: " + id + " text=" + details.Text + " visible=" + node.Visible);
            }
            GD.Print("DROP_ITEM_TOOLTIP_TEST_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError("DROP_ITEM_TOOLTIP_TEST_FAILED " + error);
            GetTree().Quit(1);
        }
    }
}
