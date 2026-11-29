using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Economy;
using MinerMouse.Player;
using MinerMouse.UI;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class DashUnlockTest : Node2D
{
    private int _checks;
    private void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
        _checks++; GD.Print("PASS: " + message);
    }
    private async Task Frames(int count)
    {
        for (int i=0;i<count;i++) await ToSignal(GetTree(),SceneTree.SignalName.PhysicsFrame);
    }
    public override async void _Ready()
    {
        try
        {
            var save=GetNode<SaveManager>("/root/SaveManager");
            save.SavePath="user://dash_unlock_test.json"; save.ResetInMemory();
            var progress=GetNode<UpgradeProgress>("/root/UpgradeProgress"); progress.ResetAllLevels();
            var game=GetNode<GameManager>("/root/GameManager"); game.ResetRun();
            var player=GD.Load<PackedScene>("res://Scenes/Gameplay/Player.tscn").Instantiate<PlayerController>(); AddChild(player);
            var tech=new TechSystem {Name="TechSystem"}; AddChild(tech);
            var panel=GD.Load<PackedScene>("res://Scenes/UI/TechTreePanel.tscn").Instantiate<TechTreePanelController>();
            panel.TechSystemPath="../TechSystem"; AddChild(panel);
            await Frames(2);
            Check(!player.DashUnlocked && !player.InvincibleDashUnlocked && !player.TryDash(Vector2.Right),
                "Fresh save starts with neither technology and cannot dash");
            var onlyInvincible=UpgradeRuntimeStats.Calculate(new Dictionary<UpgradeType,int> { [UpgradeType.InvincibleDashUnlock]=1 });
            player.ApplyUpgradeStats(onlyInvincible);
            Check(player.InvincibleDashUnlocked && !player.CanInvincibleDash && !player.TryDash(Vector2.Right),
                "Invincibility technology alone grants no dash or immunity");
            float health=player.CurrentHealth;
            player.TakeDamage(new DamageInfo(5,Vector2.Zero,Vector2.Zero,null));
            Check(player.CurrentHealth==health-5,"Invincibility-only state still takes damage");
            var ordinary=UpgradeRuntimeStats.Calculate(new Dictionary<UpgradeType,int> { [UpgradeType.DashUnlock]=1 });
            player.ApplyUpgradeStats(ordinary);
            player.Combat.SetSelectedSkill(MinerMouse.Weapons.ActiveSkillKind.Dash);
            player.SetPhysicsProcess(false);
            Check(!player.TryDash(Vector2.Zero),"No directional input does not consume dash");
            foreach(var direction in new[] {Vector2.Right,Vector2.Left,Vector2.Up,Vector2.Down,
                new Vector2(1,1),new Vector2(1,-1),new Vector2(-1,1),new Vector2(-1,-1)})
            {
                player._PhysicsProcess(3);
                Check(player.TryDash(direction),"Dash accepts direction "+direction);
                var expected=direction.Normalized();
                player._PhysicsProcess(0.01);
                Check(player.DashDirection.IsEqualApprox(expected) && Mathf.IsEqualApprox(player.Velocity.Length(),player.DashSpeed),
                    "Dash direction normalized with equal speed "+direction);
            }
            health=player.CurrentHealth;
            Check(player.IsDashing && !player.IsDashInvulnerable,"Ordinary dash has no invincibility window");
            player.TakeDamage(new DamageInfo(5,Vector2.Zero,Vector2.Zero,null));
            Check(player.CurrentHealth==health-5,"Ordinary dash takes damage");
            Check(!player.TryDash(Vector2.Right),"Active dash cannot be retriggered");
            player._PhysicsProcess(0.3);
            Check(!player.TryDash(Vector2.Right),"Cooldown blocks another dash after movement ends");
            player._PhysicsProcess(3);
            var both=ordinary with {InvincibleDashUnlocked=true}; player.ApplyUpgradeStats(both);
            player.DropEffects.ApplyItem(UpgradeType.InvincibleDashUnlock);
            Check(player.TryDash(Vector2.Up) && player.IsDashInvulnerable,"Both unlocks grant invincible dash");
            health=player.CurrentHealth;
            player.TakeDamage(new DamageInfo(20,Vector2.Zero,Vector2.Zero,null));
            Check(player.CurrentHealth==health,"Incoming damage ignored during invincible dash");
            player._PhysicsProcess(player.DashDurationSeconds+0.01);
            player.TakeDamage(new DamageInfo(5,Vector2.Zero,Vector2.Zero,null));
            Check(!player.IsDashInvulnerable && player.CurrentHealth==health-5,"Immunity ends precisely with dash");
            player._PhysicsProcess(3);
            player.TryDash(Vector2.Right); player.EnterStagger(0.1f);
            Check(!player.IsDashing && !player.IsDashInvulnerable,"Real stagger cancels dash and immunity");
            player._PhysicsProcess(3);
            // Verify real keyboard input rather than only the public ability method.
            game.BeginRun(100);
            player.ApplyUpgradeStats(both);player.Combat.SetSelectedSkill(MinerMouse.Weapons.ActiveSkillKind.Dash);
            player.DropEffects.ApplyItem(UpgradeType.InvincibleDashUnlock);
            Input.ActionPress("move_left"); Input.ActionPress("move_up"); Input.ActionPress("active_skill");
            player.SetPhysicsProcess(true); await Frames(3);
            Check(player.IsDashing && player.DashDirection.IsEqualApprox(new Vector2(-1,-1).Normalized()),
                "Skill key plus diagonal keyboard input starts northwest dash");
            Input.ActionRelease("move_left"); Input.ActionRelease("move_up"); Input.ActionRelease("active_skill");
            await Frames(20);
            Check(!player.IsDashing,"Holding or releasing input cannot extend duration");
            game.EndRound(RoundEndReason.TimeExpired);
            tech.RegisterNodes(panel.TechNodes); tech.UnlockGroup(1);
            var dash=tech.GetNodeById("DashUnlock")!; dash.PrerequisiteTechNodes.Clear();
            var invincible=tech.GetNodeById("InvincibleDashUnlock")!;
            game.AddCurrency(CurrencyType.Coin,10);
            Check(!tech.TryUpgrade(invincible),"Invincible dash tree node requires dash prerequisite");
            Check(tech.TryUpgrade(dash) && player.DashUnlocked && !player.InvincibleDashUnlocked,
                "Purchasing dash node grants only ordinary dash");
            for (int group = 2; group <= 6; group++) tech.UnlockGroup(group);
            Check(tech.TryUpgrade(invincible) && player.InvincibleDashUnlocked && !player.CanInvincibleDash,
                "Unlocking invincible dash item does not activate buff until picked up");
            tech.TryToggleSelection(dash);player.DropEffects.ApplyItem(UpgradeType.InvincibleDashUnlock);
            Check(player.CanInvincibleDash,"Equipped dash and collected item grant invincible dash");
            Check(!tech.TryUpgrade(dash) && !tech.TryUpgrade(invincible),"Permanent nodes cannot be toggled off");
            save.ResetInMemory(); Check(save.LoadGame(),"Dash save reload succeeds");
            tech.RegisterNodes(panel.TechNodes);
            Check(player.CanInvincibleDash && save.Data.TechNodeLevels["DashUnlock"]==1 &&
                save.Data.TechNodeLevels["InvincibleDashUnlock"]==1,"Both unlocks survive save reload");
            game.BeginRun(100); game.EndRound(RoundEndReason.TimeExpired);
            Check(player.DashUnlocked && player.InvincibleDashUnlocked && !player.CanInvincibleDash,
                "Round changes preserve unlocks but clear temporary pickup effects");
            progress.SetLevel(UpgradeType.DashUnlock,1); progress.SetLevel(UpgradeType.InvincibleDashUnlock,1);
            Check(!progress.SetLevel(UpgradeType.DashUnlock,0) && !progress.SetLevel(UpgradeType.InvincibleDashUnlock,0),
                "Progress API refuses ordinary downgrade of permanent dash purchases");
            tech.ResetAllTech();
            Check(!player.DashUnlocked && !player.InvincibleDashUnlocked && save.Data.TechNodeLevels.Count==0,
                "Editor reset clears abilities and persisted nodes");
            foreach(Node child in GetChildren()) child.QueueFree(); await Frames(3);
            GC.Collect(); GC.WaitForPendingFinalizers();
            GD.Print($"DASH_UNLOCK_TEST_PASSED ({_checks} checks)"); GetTree().Quit();
        }
        catch(Exception ex) {GD.PushError(ex.ToString()); GetTree().Quit(1);}
    }
}
