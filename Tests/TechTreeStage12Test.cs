using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;
using MinerMouse.Economy;
using MinerMouse.UI;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class TechTreeStage12Test : Node
{
    private bool _failed;

    public override async void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        GameManager gameManager = GetNode<GameManager>("/root/GameManager");
        gameManager.ResetRun();

        Node2D gameRoot = GD.Load<PackedScene>("res://Scenes/Gameplay/MineDemoGameRoot.tscn").Instantiate<Node2D>();
        AddChild(gameRoot);
        await WaitForProcessFrames(4);

        TechSystem system = gameRoot.GetNode<TechSystem>("TechSystem");
        TechTreePanelController panel = gameRoot.GetNode<TechTreePanelController>("UI/TechTreePanel");
        TechNodeController root = panel.GetTechNode("MouseSelf")!;
        TechNodeController meleeDamage = panel.GetTechNode("MeleeDamage")!;
        TechNodeController maximumHealth = panel.GetTechNode("MaximumHealth")!;
        TechNodeController maximumStamina = panel.GetTechNode("MaximumStamina")!;
        TechConnectionLayer lines = panel.GetNode<TechConnectionLayer>("%Connections");

        Check(system.RegisteredNodeCount == 20 && panel.TechNodes.Count == 20,
            "The tree contains the root and all nineteen Area1 technology nodes.");
        var groupOneCaps = new Dictionary<string, int>
        {
            ["HealthRegeneration"] = 5, ["DamageReduction"] = 5,
            ["MeleeCriticalChance"] = 3, ["CriticalDamage"] = 3,
            ["ResourceMultiplier"] = 4, ["ResourcePickupRange"] = 5,
            ["RareOreSpawnChance"] = 3, ["OreRefreshRate"] = 2,
            ["SmallMonsterRefreshRate"] = 2, ["AutoAttackUnlock"] = 1,
            ["DashUnlock"] = 1, ["DashCooldownReduction"] = 6,
            ["MoveSpeed"] = 4, ["MeleeAttackSpeed"] = 5,
            ["ArrowCapacity"] = 5, ["GrenadeCapacity"] = 1
        };
        Check(groupOneCaps.All(entry => panel.GetTechNode(entry.Key) is { } node &&
            node.Definition?.GroupId == 1 && node.EffectiveMaxLevel == entry.Value &&
            node.PrerequisiteTechNodes.Count == 0 && node.SubsequentTechNodes.Count == 0),
            "Every new Area1 node has its requested cap and no explicit dependency links.");
        Check(panel.TechNodes.Where(node => !Mathf.IsZeroApprox(node.ValuePerLevel)).All(node =>
        {
            UpgradeBalance balance = UpgradeBalanceCatalog.Get(node.Definition!.UpgradeType);
            return Mathf.IsEqualApprox(node.ValuePerLevel,
                (balance.MaximumValue - balance.MinimumValue) / balance.MaxLevel);
        }), "Every quantitative Area1 node uses the latest table's per-level increment.");
        Check(UpgradeBalanceCatalog.TotalMaxLevels == UpgradeBalanceCatalog.ExpectedTotalUpgradeLevels &&
            UpgradeBalanceCatalog.All.Keys.All(type => Enum.IsDefined(type)),
            "Every balanced upgrade has a defined enum value and the tree retains its configured level total.");
        UpgradeRuntimeStats rewardStats = UpgradeRuntimeStats.Calculate(new Dictionary<UpgradeType, int>
        {
            [UpgradeType.ResourceMultiplier] = 20,
            [UpgradeType.CoinFlatGain] = 1
        });
        Check(rewardStats.CalculateResourceReward(CurrencyType.Coin, 1) == 6 &&
            rewardStats.CalculateResourceReward(CurrencyType.Gem, 1) == 2 &&
            rewardStats.CalculateResourceReward(CurrencyType.MagicParticle, 1) == 2,
            "Coins add the flat bonus before multiplying; other resources only multiply and all results round.");
        Check(gameManager.GetCurrency(CurrencyType.Coin) == 0, "A new run starts with zero upgrade points.");
        Check(root.CurrentState == TechNodeState.Available && system.GetLevel("MouseSelf") == 0,
            "Exactly one root node begins available and unlevelled.");
        Check(meleeDamage.CurrentState == TechNodeState.HiddenGroup && !meleeDamage.Visible &&
            maximumHealth.CurrentState == TechNodeState.HiddenGroup && !maximumHealth.Visible &&
            maximumStamina.CurrentState == TechNodeState.HiddenGroup && !maximumStamina.Visible,
            "Every node in region 1 begins hidden.");
        Check(root.PrerequisiteTechNodes.Count == 0 && root.SubsequentTechNodes.Count == 3 &&
            meleeDamage.PrerequisiteTechNodes.Count == 1,
            "Nodes store multiple prerequisite and subsequent node references.");

        Check(root.GetNode("Background").GetIndex() < root.GetNode("Icon").GetIndex() &&
            root.GetNode("Icon").GetIndex() < root.GetNode("UnavailableOverlay").GetIndex() &&
            root.GetNode("UnavailableOverlay").GetIndex() < root.GetNode("LockedMark").GetIndex(),
            "Cell background, icon, unavailable overlay, and status marks render in the required order.");
        Check(root.GetNode<TextureRect>("UnavailableOverlay").Visible &&
            !root.GetNode<TextureRect>("UpgradeableMark").Visible,
            "An affordable-resource overlay covers an otherwise unlocked node when currency is insufficient.");
        Check(meleeDamage.GetNode<TextureRect>("Icon").Texture == meleeDamage.Definition!.Icon &&
            maximumHealth.GetNode<TextureRect>("Icon").Texture == maximumHealth.Definition!.Icon &&
            maximumStamina.GetNode<TextureRect>("Icon").Texture == maximumStamina.Definition!.Icon,
            "Each tech-tree instance displays the icon from its assigned resource.");
        Check(Mathf.IsEqualApprox(meleeDamage.ValuePerLevel * 36f, 200f),
            "Melee-damage points span the table's ten-to-210 total range.");
        Check(panel.GetNodeOrNull("Title") is null, "The panel displays no magic-tech-tree title.");
        Check(!InputBindingUtility.SupportedActions.Contains("toggle_tech_tree"),
            "Tech-tree UI controls are excluded from rebinding.");

        panel.OpenPanel();
        await WaitForProcessFrames(2);
        Vector2 viewportCenter = panel.GetNode<Control>("%TreeViewport").Size * 0.5f;
        Vector2 rootScreenCenter = panel.CanvasPosition + (root.Position + root.Size * 0.5f) * panel.CurrentZoom;
        Check(rootScreenCenter.DistanceTo(viewportCenter) < 1f, "The initial root is centered in the default view.");
        Check(lines.ZIndex > panel.GetNode<Control>("PanelBackground").ZIndex &&
            lines.ZIndex < panel.GetNode<Control>("%TechNodes").ZIndex &&
            lines.LineColor == Colors.Black && lines.VisibleConnectionCount == 0,
            "Black dependency lines render over the background and under visible cells.");

        panel.ShowTooltipFor(root);
        Check(panel.GetNode<Label>("%TooltipTitle").Text == "鼠鼠我啊 (0/1)" &&
            panel.GetNode<Label>("%TooltipDescription").Text.Contains("下一级需要：1 钱币"),
            "Hover information contains title, current/max level, description, and next-level resource cost.");

        HBoxContainer resourceList = panel.GetNode<HBoxContainer>("%ResourceList");
        Check(resourceList.GetChildCount() == GameManager.CurrencyTypeCount,
            "The tech-tree header displays every resource type with an icon and amount.");

        root._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        Check(system.GetLevel("MouseSelf") == 0, "Clicking cannot upgrade when points are zero.");
        gameManager.AddCurrency(CurrencyType.Coin, 10);
        HBoxContainer firstResource = (HBoxContainer)resourceList.GetChild(0);
        Check(firstResource.GetChild(0) is ColorRect &&
            ((Label)firstResource.GetChild(2)).Text == "10",
            "The first resource icon and amount update while the tech tree is open.");
        Check(!root.GetNode<TextureRect>("UnavailableOverlay").Visible &&
            root.GetNode<TextureRect>("UpgradeableMark").Visible,
            "An affordable unlocked node displays the upgrade mark without the dark overlay.");
        root._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        Check(system.GetLevel("MouseSelf") == 1 && gameManager.GetCurrency(CurrencyType.Coin) == 9,
            "MouseSelf costs exactly one coin and gives no direct player stat.");
        Check(system.IsGroupUnlocked(1) && meleeDamage.Visible && meleeDamage.CurrentState == TechNodeState.Available &&
            maximumHealth.Visible && maximumStamina.Visible,
            "Buying MouseSelf reveals every node in region 1.");
        Check(groupOneCaps.Keys.All(id => panel.GetTechNode(id) is { CurrentState: TechNodeState.Available }),
            "Unlinked Area1 nodes become available when their group is unlocked.");
        Check(lines.VisibleConnectionCount == 3,
            "Connections to region 1 appear together with that region.");

        panel.ApplyZoomDelta(-100f, viewportCenter);
        Vector2 farthestPosition = panel.CanvasPosition;
        panel._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        panel._GuiInput(new InputEventMouseMotion { Relative = new Vector2(100f, 50f) });
        Check(panel.CanvasPosition == farthestPosition, "Canvas panning is disabled at the farthest zoom.");
        panel.ApplyZoomDelta(0.4f, viewportCenter);
        panel._GuiInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true });
        panel._GuiInput(new InputEventMouseMotion { Relative = new Vector2(100f, 50f) });
        Check(panel.CanvasPosition != farthestPosition, "Dragging empty panel space pans the zoomed canvas.");
        panel.OpenPanel();
        Check(Mathf.IsEqualApprox(panel.CurrentZoom, panel.DefaultZoom), "Opening resets canvas position and zoom.");

        panel.ClosePanel();
        Check(!panel.Visible && !GetTree().Paused, "Closing the panel resumes gameplay.");

        TechNodeController reusedDefinition = GD.Load<PackedScene>("res://Scenes/UI/TechNode.tscn")
            .Instantiate<TechNodeController>();
        reusedDefinition.Name = "MeleeDamageSecondGroup";
        reusedDefinition.Definition = meleeDamage.Definition;
        reusedDefinition.NodeId = "MeleeDamage_SecondGroup";
        reusedDefinition.ValuePerLevel = 5f;
        reusedDefinition.MaxLevel = 3;
        panel.GetNode<Control>("%TechNodes").AddChild(reusedDefinition);
        system.RegisterNodes(panel.TechNodes.Concat(new[] { reusedDefinition }));
        Check(system.RegisteredNodeCount == 21 && system.GetNodeById("MeleeDamage") == meleeDamage &&
            system.GetNodeById("MeleeDamage_SecondGroup") == reusedDefinition &&
            system.GetLevel("MeleeDamage_SecondGroup") == 0 &&
            Mathf.IsEqualApprox(reusedDefinition.ValuePerLevel, 5f) &&
            reusedDefinition.EffectiveMaxLevel == 3 && meleeDamage.EffectiveMaxLevel == 6 &&
            reusedDefinition.Definition!.GetCost(2, reusedDefinition.EffectiveMaxLevel) == 1 &&
            reusedDefinition.Definition.GetCost(3, reusedDefinition.EffectiveMaxLevel) == 0,
            "Two cells may share one definition while keeping independent IDs, levels, per-point values, and level caps.");

        GD.Print(_failed ? "TECH_TREE_STAGE_12_TEST_FAILED" : "TECH_TREE_STAGE_12_TEST_PASSED");
        GetTree().Quit(_failed ? 1 : 0);
    }

    public override void _ExitTree() => GetTree().Paused = false;

    private async Task WaitForProcessFrames(int count)
    {
        for (int index = 0; index < count; index++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private void Check(bool condition, string message)
    {
        if (condition) return;
        _failed = true;
        GD.PushError(message);
    }
}
