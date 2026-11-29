using Godot;
using MinerMouse.UI;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class TechGroupOverrideTest : Node
{
    public override void _Ready()
    {
        var definition = new TechDefinition { GroupId = 1 };
        var first = new TechNodeController { Definition = definition, NodeId = "GroupOverrideA" };
        var second = new TechNodeController { Definition = definition, NodeId = "GroupOverrideB", OverrideGroupId = true, GroupId = -42 };
        var system = new TechSystem();
        AddChild(system);
        system.RegisterNodes(new[] { first, second });
        bool passed = first.EffectiveGroupId == 1 && second.EffectiveGroupId == -42 && definition.GroupId == 1;
        passed &= system.GetState(second) == TechNodeState.HiddenGroup;
        passed &= system.UnlockGroup(-42) && system.GetState(second) == TechNodeState.Available;
        passed &= system.GetState(first) == TechNodeState.HiddenGroup;
        second.GroupId = 1000;
        passed &= system.GetState(second) == TechNodeState.HiddenGroup && system.UnlockGroup(1000);
        passed &= system.GetState(second) == TechNodeState.Available;
        second.GroupId = 0;
        passed &= system.GetState(second) == TechNodeState.Available;
        second.OverrideGroupId = false;
        passed &= second.EffectiveGroupId == 1 && system.GetState(second) == TechNodeState.HiddenGroup;
        GD.Print(passed ? "TECH_GROUP_OVERRIDE_TEST_PASSED" : "TECH_GROUP_OVERRIDE_TEST_FAILED");
        first.Free();
        second.Free();
        GetTree().Quit(passed ? 0 : 1);
    }
}
