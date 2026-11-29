using Godot;
using MinerMouse.Player;

namespace MinerMouse.Enemies;

public partial class SimpleEnemy : BaseEnemy
{
    [Export] public EnemyTargetingProfile? TargetingProfile { get; set; }
    [Export] public EnemyMovementProfile? MovementProfile { get; set; }
    [Export] public Godot.Collections.Array<EnemyAttackProfile> AttackProfiles { get; set; } = new();
    [Export] public Godot.Collections.Array<EnemyAbility> Abilities { get; set; } = new();

    private float[] _abilityCooldowns = System.Array.Empty<float>();

    public override void _Ready()
    {
        base._Ready();
        _abilityCooldowns = new float[Abilities.Count];
    }

    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (!IsAlive) return;
        if (ProcessKnockback((float)delta)) return;
        if (GetNodeOrNull<MinerMouse.Rendering.RangedAttackWindup>("RangedWindup") is { IsCharging: true }) { StopMoving(); return; }
        if (Config is null || TargetingProfile is null || MovementProfile is null ||
            !TargetingProfile.TrySelectTarget(this, out Node2D target))
        {
            StopMoving();
            return;
        }

        float dt = (float)delta;
        TickAttackCooldown(dt);
        for (int i = 0; i < Abilities.Count; i++)
            _abilityCooldowns[i] = Mathf.Max(0f, _abilityCooldowns[i] - dt);

        Vector2 toTarget = target.GlobalPosition - GlobalPosition;
        float distance = toTarget.Length();
        Vector2 direction = toTarget.IsZeroApprox() ? Vector2.Zero : toTarget.Normalized();

        for (int i = 0; i < Abilities.Count; i++)
        {
            EnemyAbility ability = Abilities[i];
            if (_abilityCooldowns[i] <= 0f && ability.TryActivate(this, target, distance))
            {
                _abilityCooldowns[i] = ability.Cooldown;
                return;
            }
        }

        MovementProfile.ApplyMovement(this, target, distance, direction, dt);

        if (!IsAttackReady)
            return;

        foreach (EnemyAttackProfile profile in AttackProfiles)
        {
            if (profile.TryAttack(this, target, distance, direction))
            {
                RestartAttackCooldown();
                return;
            }
        }
    }
}
