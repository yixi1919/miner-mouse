using System;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Player;
using MinerMouse.UI;
using MinerMouse.Upgrades;
using MinerMouse.Weapons;

namespace MinerMouse.Tests;

public partial class HudInteractionSlotsTest : Node2D
{
    private int _checks;
    private void Check(bool value, string message) { if (!value) throw new Exception(message); _checks++; }
    public override async void _Ready()
    {
        try
        {
            var manager = GetNode<GameManager>("/root/GameManager"); manager.ResetRun();
            var save = GetNode<SaveManager>("/root/SaveManager"); save.SavePath = "user://hud-interaction-test.json"; save.ResetInMemory();
            GetNode<UpgradeProgress>("/root/UpgradeProgress").ResetAllLevels();
            var player = GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn").Instantiate<PlayerController>(); player.Name = "Player"; AddChild(player); player.SetPhysicsProcess(false);
            var tech = new TechSystem { Name = "TechSystem" }; AddChild(tech);
            var panel = GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<TechTreePanelController>(); panel.TechSystemPath = "../TechSystem"; AddChild(panel); panel.Hide();
            var hud = GD.Load<PackedScene>("res://Scenes/UI/Hud.tscn").Instantiate<HudController>(); hud.PlayerPath = "../Player"; AddChild(hud);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            TextureRect Icon(string slot) => hud.GetNode<TextureRect>($"RightSlots/{slot}/Icon");
            Label Amount(string slot) => hud.GetNode<Label>($"RightSlots/{slot}/Amount");
            hud.RefreshInteractionSlots();
            Check(hud.GetNode<TextureRect>("RightSlots/PickaxeSlot/PickaxeIcon").Visible, "Pickaxe must always be visible.");
            Check(hud.GetNode<TextureRect>("RightSlots/PickaxeSlot/Unlimited").Visible, "Pickaxe must show infinity.");
            Check(!Icon("BowSlot").Visible && !Amount("BowSlot").Visible, "Locked bow slot must stay empty.");
            Check(!Icon("GrenadeSlot").Visible && !Amount("GrenadeSlot").Visible, "Locked bomb slot must stay empty.");
            Check(!Icon("MagicSlot").Visible, "Default skill slot must stay empty.");
            save.Data.TechNodeLevels["ArrowCapacity"] = 1;
            save.Data.TechNodeLevels["GrenadeCapacity"] = 1;
            save.Data.TechNodeLevels["SkillPoison"] = 1;
            save.Data.BossUnlockedTechGroup = 6;
            tech.RegisterNodes(panel.TechNodes); hud.RefreshInteractionSlots();
            Check(Icon("BowSlot").Visible && Amount("BowSlot").Text == "0", "Unlocked zero-ammo bow must show its icon and zero.");
            Check(Icon("GrenadeSlot").Visible && Amount("GrenadeSlot").Text == "0", "Unlocked zero-ammo bomb must show its icon and zero.");
            Check(!Icon("MagicSlot").Visible, "Unlocked but unequipped skill must not appear.");
            Check(tech.TryToggleSelection(tech.GetNodeById("SkillPoison")!), "Could not select unlocked poison skill.");
            manager.BeginRun(30); hud.RefreshInteractionSlots();
            Check(Icon("MagicSlot").Visible && Icon("MagicSlot").Texture is not null, "Selected unlocked skill icon is missing.");
            Check(Amount("MagicSlot").Text == "10", "Skill count must reflect 30 energy / 3 cost.");
            Check(manager.TryConsumeEnergy(3), "Could not spend skill energy.");
            hud.RefreshInteractionSlots();
            Check(Amount("MagicSlot").Text == "9", "Skill count did not update after energy use.");
            player.AddArrowAmmo(1); player.AddGrenadeAmmo(1); hud.RefreshInteractionSlots();
            Check(Amount("BowSlot").Text == "1" && Amount("GrenadeSlot").Text == "1", "Ammo counts failed to update.");
            player.TryConsumeArrow(); player.TryConsumeGrenade(); hud.RefreshInteractionSlots();
            Check(Icon("BowSlot").Visible && Amount("BowSlot").Text == "0" && Icon("GrenadeSlot").Visible && Amount("GrenadeSlot").Text == "0", "Empty ammunition must not hide unlocked icons.");
            manager.EndRound(RoundEndReason.TimeExpired);
            Check(tech.TryToggleSelection(tech.GetNodeById("SkillPoison")!), "Could not unequip skill.");
            hud.RefreshInteractionSlots();
            Check(!Icon("MagicSlot").Visible && !Amount("MagicSlot").Visible, "Unequipped skill must clear icon and count.");
            save.Data.EquippedTechNodes["active_skill"] = "SkillLightning";
            tech.RegisterNodes(panel.TechNodes); hud.RefreshInteractionSlots();
            Check(!Icon("MagicSlot").Visible, "A selected but locked skill must not appear.");
            foreach (Node item in GetChildren()) item.QueueFree();
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GD.Print($"HUD_INTERACTION_SLOTS_TEST_PASSED ({_checks} checks)"); GetTree().Quit();
        }
        catch (Exception error) { GD.PushError(error.ToString()); GetTree().Quit(1); }
    }
}

