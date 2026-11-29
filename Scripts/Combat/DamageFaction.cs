using System;

namespace MinerMouse.Combat;

[Flags]
public enum DamageFaction
{
    None = 0,
    Player = 1 << 0,
    Enemy = 1 << 1,
    World = 1 << 2,
    All = Player | Enemy | World
}
