using Godot;

namespace MinerMouse.Enemies;

[GlobalClass]
public partial class SpreadAttackPattern : EnemyAttackPattern
{
    [Export(PropertyHint.Range, "0,180,1")] public float SpreadDegrees { get; set; } = 20f;

    public override Vector2[] BuildDirections(Vector2 aimDirection, int projectileCount)
    {
        int count = Mathf.Max(1, projectileCount);
        Vector2[] directions = new Vector2[count];
        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : i / (float)(count - 1);
            directions[i] = aimDirection.Rotated(Mathf.DegToRad(Mathf.Lerp(-SpreadDegrees, SpreadDegrees, t))).Normalized();
        }
        return directions;
    }
}
