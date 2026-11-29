using Godot;
using MinerMouse.Combat;
using MinerMouse.Rendering;
using MinerMouse.World.Grid;

namespace MinerMouse.World;

public abstract partial class Destructible : StaticBody2D, IDamageable
{
    [Signal]
    public delegate void DestroyedEventHandler();

    [Export]
    public DestructibleConfig? Config { get; set; }

    public float MaxHealth => Config?.MaxHealth ?? 0f;
    public float CurrentHealth { get; private set; }
    public bool IsDestroyed => CurrentHealth <= 0f;
    public bool IsAlive => !IsDestroyed;
    public bool IsDespawning { get; private set; }
    private Tween? _presentationTween;

    // Visual-only scaling leaves the physical footprint stable during the opening.
    public void PlaySpawnAnimation(float delay = 0, float duration = 0.55f)
    {
        if (IsDespawning || IsDestroyed) return;
        var feedback = GetNodeOrNull<ActorFeedback>("ActorFeedback");
        if (feedback is null) return;
        _presentationTween?.Kill();
        feedback.SetPresentationScale(0);
        _presentationTween = CreateTween();
        if (delay > 0) _presentationTween.TweenInterval(delay);
        _presentationTween.TweenMethod(Callable.From<float>(feedback.SetPresentationScale), 0f, 1f, duration)
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
    }

    // Boss callers can clear obstacles without breaking them or granting loot.
    public void DespawnAnimated(float duration = 0.4f)
    {
        if (IsDespawning || IsDestroyed) return;
        IsDespawning = true;
        CollisionLayer = CollisionMask = 0;
        RemoveFromGroup("flow_obstacle");
        foreach (Node node in GetTree().GetNodesInGroup("flow_field_manager"))
            if (node is FlowFieldManager flow) flow.RequestObstacleBake();
        _presentationTween?.Kill();
        var feedback = GetNodeOrNull<ActorFeedback>("ActorFeedback");
        if (feedback is null) { QueueFree(); return; }
        _presentationTween = CreateTween();
        _presentationTween.TweenMethod(Callable.From<float>(feedback.SetPresentationScale), feedback.PresentationScale, 0f, Mathf.Max(0.01f, duration))
            .SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
        _presentationTween.TweenCallback(Callable.From(QueueFree));
    }
    public DamageFaction Faction => DamageFaction.World;

    public override void _Ready()
    {
        if (Config is null || Config.MaxHealth <= 0f)
        {
            GD.PushError($"{Name} requires a DestructibleConfig with positive MaxHealth.");
            SetProcess(false);
            SetPhysicsProcess(false);
            return;
        }

        CurrentHealth = Config.MaxHealth;
    }

    public void TakeDamage(in DamageInfo damage)
    {
        if (damage.Amount <= 0f || IsDestroyed || IsDespawning)
        {
            return;
        }

        float previousHealth = CurrentHealth;
        CurrentHealth = Mathf.Max(0f, CurrentHealth - damage.Amount);
        DamagePopup.ForHit(this, damage, previousHealth - CurrentHealth);
        OnDamaged(in damage);
        if (!IsDestroyed)
        {
            return;
        }

        EmitSignal(SignalName.Destroyed);
        OnDestroyed();
    }

    protected virtual void OnDamaged(in DamageInfo damage) { }

    protected virtual void OnDestroyed()
    {
        QueueFree();
    }
}
