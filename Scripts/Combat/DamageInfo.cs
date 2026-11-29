using Godot;

namespace MinerMouse.Combat;

public readonly record struct DamageInfo(
    float Amount,
    Vector2 HitPoint,
    Vector2 Direction,
    Node? Source,
    AttackKind? Kind = null,
    float Knockback = 0f,
    bool Critical = false);
