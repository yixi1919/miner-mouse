namespace MinerMouse.Combat;

public interface IDamageable
{
    DamageFaction Faction { get; }
    bool IsAlive { get; }
    void TakeDamage(in DamageInfo damage);
}
