using Godot;
using System;
using MinerMouse.Weapons;

namespace MinerMouse.Tests;

public partial class AutoAttackHoldProgressTest : Node
{
    public override void _Ready()
    {
        try
        {
            var state = new MeleeAttackInputState();
            state.Update(0.5d, true, true, false, false);
            Check(!state.HoldProgressVisible && !state.AutoAttackActive,
                "Locked auto attack must not show the hold bar");
            state.Update(0d, false, false, true, false);
            state.Update(0.14d, true, true, false, true);
            Check(!state.HoldProgressVisible, "A short pickaxe click must not show the progress bar");
            state.Update(0.01d, true, false, false, true);
            Check(state.HoldProgressVisible && Math.Abs(state.HoldProgress - 0.05f) < 0.001f,
                "The bar must appear after 0.15 seconds with elapsed progress preserved");
            state.Update(1.35d, true, false, false, true);
            Check(state.HoldProgressVisible && Math.Abs(state.HoldProgress - 0.5f) < 0.001f && !state.AutoAttackActive,
                "Holding halfway through three seconds must fill half the bar");
            state.Update(1.49d, true, false, false, true);
            Check(state.HoldProgress < 1f && !state.AutoAttackActive,
                "Auto attack must not latch before three seconds");
            state.Update(0.01d, true, false, false, true);
            Check(state.AutoAttackActive && state.HoldProgressVisible && state.HoldProgress == 1f,
                "Three seconds must complete the bar and latch auto attack");
            state.Update(0d, false, false, true, true);
            Check(state.AutoAttackActive && !state.HoldProgressVisible,
                "Releasing after the threshold must keep auto attack but hide the bar");
            GD.Print("AUTO_ATTACK_HOLD_PROGRESS_TEST_PASSED");
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError("AUTO_ATTACK_HOLD_PROGRESS_TEST_FAILED " + error);
            GetTree().Quit(1);
        }
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
