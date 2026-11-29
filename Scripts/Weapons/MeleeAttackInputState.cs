namespace MinerMouse.Weapons;

/// <summary>Tracks held attacks and the technology-unlocked persistent attack latch.</summary>
public sealed class MeleeAttackInputState
{
    public const double AutoAttackHoldSeconds = 3d;
    public const double HoldProgressDelaySeconds = 0.15d;
    public bool AutoAttackActive { get; private set; }
    public bool HoldProgressVisible => _unlocked && _wasHeld && !_blockedUntilRelease && _heldSeconds >= HoldProgressDelaySeconds;
    public float HoldProgress => HoldProgressVisible
        ? (float)System.Math.Clamp(_heldSeconds / AutoAttackHoldSeconds, 0d, 1d) : 0f;
    private bool _wasHeld;
    private bool _blockedUntilRelease;
    private bool _unlocked;
    private double _heldSeconds;

    public bool Update(double delta, bool held, bool justPressed, bool justReleased, bool unlocked)
    {
        _unlocked = unlocked;
        if (!unlocked) AutoAttackActive = false;
        if (justPressed)
        {
            _heldSeconds = 0d;
            _wasHeld = true;
        }
        if (held && !_blockedUntilRelease)
        {
            _wasHeld = true;
            _heldSeconds += delta;
            if (unlocked && _heldSeconds >= AutoAttackHoldSeconds)
                AutoAttackActive = true;
        }
        if (justReleased || (!held && _wasHeld))
        {
            // A short click cancels even when no attack could pass the cooldown.
            if (_wasHeld && _heldSeconds < AutoAttackHoldSeconds) AutoAttackActive = false;
            _heldSeconds = 0d;
            _wasHeld = false;
        }
        if (!held) _blockedUntilRelease = false;
        return !_blockedUntilRelease && (held || justPressed || AutoAttackActive);
    }

    public void Interrupt()
    {
        AutoAttackActive = false;
        _heldSeconds = 0d;
        _wasHeld = false;
        _blockedUntilRelease = true;
    }
}
