namespace MinerMouse.Core;

public sealed record RunStatistics(
    double ElapsedSeconds,
    int CoinsEarned,
    int MagicParticlesEarned,
    int NormalEnemiesKilled,
    int ElitesKilled,
    int OresDestroyed,
    int CratesDestroyed,
    int ArrowsUsed,
    int GrenadesUsed);
