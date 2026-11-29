using Godot;

namespace MinerMouse.Rendering;

// Separate from gameplay death policies (e.g. execution requirements).
[GlobalClass]
public partial class EnemyDeathEffect : Resource
{
    [Export(PropertyHint.Range, "0.05,3,0.05")] public float Duration { get; set; } = 0.4f;
    public virtual void Play(Node2D body)
    {
        body.GetNodeOrNull<CanvasItem>("HealthBar")?.Hide();
        Tween tween = body.CreateTween();
        tween.TweenProperty(body, "modulate:a", 0f, Duration);
        tween.TweenCallback(Callable.From(body.QueueFree));
    }
}
