using Godot;
using System.Collections.Generic;

namespace MinerMouse.Rendering;

// Texture fragments live in world space, independently of the destroyed source.
public partial class FragmentBurst : Node2D
{
    private sealed class Chip
    {
        public Texture2D? Texture;
        public Vector2 Position, Velocity;
        public float Angle, Spin, Size;
        public Color Color;
    }
    private static readonly Dictionary<string, Texture2D[]> Textures = new();
    private readonly List<Chip> _chips = new();
    private float _age;
    private bool _miningChips;
    private float Duration => _miningChips ? 0.6f : Lifetime;
    public const float Lifetime = 0.85f;
    public int ParticleCount => _chips.Count;
    public bool Radial { get; private set; }
    public int TextureVariantCount
    {
        get { var used = new HashSet<Texture2D>(); foreach (var chip in _chips) if (chip.Texture is not null) used.Add(chip.Texture); return used.Count; }
    }
    public static FragmentBurst Spawn(Node2D source, Vector2 direction, bool radial, bool leaves = false, Color? tint = null, bool wood = false)
    {
        var burst = new FragmentBurst { Name = leaves ? "LeafBurst" : "StoneBurst", ZIndex = source.ZIndex + 2,
            TextureFilter = TextureFilterEnum.Linear, Radial = radial, _miningChips = !radial && !leaves };
        source.GetParent().AddChild(burst);
        burst.GlobalPosition = source.GlobalPosition;
        Texture2D[] textures = System.Array.Empty<Texture2D>();
        if (!burst._miningChips)
        {
            string family = wood ? "Wood" : leaves ? "Leaf" : "Stone";
            if (!Textures.TryGetValue(family, out var loaded))
            {
                loaded = new Texture2D[6];
                for (int i = 0; i < loaded.Length; i++) loaded[i] = GD.Load<Texture2D>($"res://Art/Effects/WorldFragments/{family}{i}.png");
                Textures[family] = loaded;
            }
            textures = loaded;
        }
        int count = radial ? (leaves ? 72 : 28) : (leaves ? 7 : 9);
        Color baseColor = tint ?? new Color(0.43f, 0.49f, 0.52f);
        int variantOffset = (int)(GD.Randi() % 6);
        for (int i = 0; i < count; i++)
        {
            float angle = radial ? Mathf.Tau * i / count + (float)GD.RandRange(-0.12, 0.12)
                : (direction.IsZeroApprox() ? Vector2.Up : direction).Angle() + (float)GD.RandRange(burst._miningChips ? -0.55 : -0.65, burst._miningChips ? 0.55 : 0.65);
            float shade = (float)GD.RandRange(burst._miningChips ? 0.8 : 0.85, burst._miningChips ? 1.18 : 1.12);
            burst._chips.Add(new Chip { Texture = burst._miningChips ? null : textures[(i + variantOffset) % 6],
                Position = radial ? Vector2.FromAngle(angle) * (float)GD.RandRange(0, 16) : Vector2.Zero,
                Velocity = Vector2.FromAngle(angle) * (float)GD.RandRange(burst._miningChips ? 100 : 95, radial ? 235 : 175),
                Angle = angle, Spin = (float)GD.RandRange(burst._miningChips ? -8 : -9, burst._miningChips ? 8 : 9),
                Size = burst._miningChips ? (float)GD.RandRange(4, 7) : leaves ? (float)GD.RandRange(18, 32) * (radial ? 0.49f * (float)GD.RandRange(1, 3) : 1)
                    : (wood ? 2f : 1f) * (i % 7 == 0 ? (float)GD.RandRange(23, 29) : i % 3 == 0 ? (float)GD.RandRange(13, 18) : (float)GD.RandRange(6, 10)),
                Color = burst._miningChips ? new Color(baseColor.R * shade, baseColor.G * shade, baseColor.B * shade)
                    : leaves ? new Color(shade * 0.55f, shade * 0.7f, shade * 0.9f) : StoneTint(textures[(i + variantOffset) % 6], baseColor, shade) });
        }
        return burst;
    }
    private static readonly Dictionary<Texture2D, Color> StoneColors = new();
    private static Color StoneTint(Texture2D texture, Color target, float shade)
    {
        if (!StoneColors.TryGetValue(texture, out Color average))
        {
            using var image = texture.GetImage();
            if (image.IsCompressed()) image.Decompress();
            Vector3 sum = Vector3.Zero; int count = 0;
            for (int y = 0; y < image.GetHeight(); y += 2)
                for (int x = 0; x < image.GetWidth(); x += 2)
                {
                    Color pixel = image.GetPixel(x, y);
                    if (pixel.A < 0.8f || pixel.V < 0.2f) continue;
                    sum += new Vector3(pixel.R, pixel.G, pixel.B); count++;
                }
            sum /= Mathf.Max(count, 1);
            average = new Color(Mathf.Max(sum.X, 0.01f), Mathf.Max(sum.Y, 0.01f), Mathf.Max(sum.Z, 0.01f));
            StoneColors[texture] = average;
        }
        return new Color(target.R / average.R * shade, target.G / average.G * shade, target.B / average.B * shade);
    }
    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _age += dt;
        foreach (var chip in _chips)
        {
            chip.Position += chip.Velocity * dt;
            chip.Velocity = _miningChips ? chip.Velocity + new Vector2(0, 115) * dt
                : chip.Velocity.MoveToward(Vector2.Zero, 100 * dt) + new Vector2(0, 105) * dt;
            chip.Angle += chip.Spin * dt;
        }
        QueueRedraw();
        if (_age >= Duration) QueueFree();
    }
    public override void _Draw()
    {
        foreach (var chip in _chips)
        {
            var color = chip.Color;
            float fadeStart = _miningChips ? 0.2f : 0.35f;
            color.A = 1 - Mathf.Clamp((_age - fadeStart) / (Duration - fadeStart), 0, 1);
            DrawSetTransform(chip.Position, chip.Angle);
            if (chip.Texture is null)
            {
                var points = new Vector2[4];
                for (int i = 0; i < points.Length; i++) points[i] = Vector2.FromAngle(i * Mathf.Tau / 4) * chip.Size;
                DrawColoredPolygon(points, color);
                continue;
            }
            Vector2 size = chip.Texture.GetSize();
            size *= chip.Size / Mathf.Max(size.X, size.Y);
            DrawTextureRect(chip.Texture, new Rect2(-size / 2, size), false, color);
        }
        DrawSetTransform(Vector2.Zero);
    }
}
