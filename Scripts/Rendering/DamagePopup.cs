using Godot;
using MinerMouse.Combat;
using MinerMouse.Player;

namespace MinerMouse.Rendering;

// Lives beside the target, so killing/freeing a target does not remove its number.
public partial class DamagePopup : Node2D
{
    public float Amount { get; private set; }
    public Color TextColor { get; private set; }
    public static void ForHit(Node2D target, in DamageInfo damage, float actualLoss)
    {
        if (actualLoss <= 0 || damage.Source is not PlayerController) return;
        Spawn(target, actualLoss, damage.Critical ? new Color(1, 0.83f, 0.15f) : Colors.White, damage.Critical);
    }
    public static DamagePopup Spawn(Node2D target, float amount, Color color, bool emphasis = false)
    {
        int rounded = (int)System.Math.Round(System.Math.Max(0f, amount), System.MidpointRounding.AwayFromZero);
        if (rounded == 0) { color = Colors.White; emphasis = false; }
        var popup = new DamagePopup { Name = "DamagePopup", Amount = rounded, TextColor = color,
            ZIndex = 4090, ZAsRelative = false };
        target.GetParent().AddChild(popup);
        Rect2 bounds = WorldVisualPresentation.GetArtworkBounds(target);
        popup.GlobalPosition = target.ToGlobal(new Vector2(bounds.GetCenter().X, bounds.Position.Y + 8))
            + new Vector2((float)GD.RandRange(-12, 12), 0);
        var label = new Label { Text = rounded.ToString(System.Globalization.CultureInfo.InvariantCulture),
            MouseFilter = Control.MouseFilterEnum.Ignore };
        label.AddThemeFontSizeOverride("font_size", emphasis ? 25 : 20);
        label.AddThemeColorOverride("font_color", color);
        label.AddThemeColorOverride("font_outline_color", new Color(0.08f, 0.05f, 0.04f));
        label.AddThemeConstantOverride("outline_size", 5);
        popup.AddChild(label); label.Position = -label.GetMinimumSize() * new Vector2(0.5f, 0.8f);
        popup.Scale = Vector2.One * (emphasis ? 1.25f : 1.1f);
        var tween = popup.CreateTween().SetParallel();
        tween.TweenProperty(popup, "position", popup.Position + new Vector2((float)GD.RandRange(-14, 14), -48), 0.7)
            .SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(popup, "scale", Vector2.One, 0.16);
        tween.TweenProperty(popup, "modulate:a", 0f, 0.28).SetDelay(0.42);
        tween.Chain().TweenCallback(Callable.From(popup.QueueFree));
        return popup;
    }
}
