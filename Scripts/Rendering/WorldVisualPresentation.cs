using Godot;

namespace MinerMouse.Rendering;

public static class WorldVisualPresentation
{
    public const float EnemyScaleMultiplier = 1.6f; // 80% of the previous 2x presentation.
    public const float RockScaleMultiplier = 1.05f; // 70% of the previous 1.5x presentation.
    public const float ShadowOpacity = 0.3f;
    private static readonly StringName Applied = "world_visual_presentation_applied";
    private static readonly System.Collections.Generic.Dictionary<string, Rect2> OpaqueBounds = new();
    public static void MatchPlayerShadow(Sprite2D shadow)
    {
        using Image image = shadow.Texture.GetImage();
        float peak = 0;
        for (int y = 0; y < image.GetHeight(); y++)
        for (int x = 0; x < image.GetWidth(); x++) peak = Mathf.Max(peak, image.GetPixel(x, y).A);
        shadow.SelfModulate = new Color(1, 1, 1, peak > 0 ? ShadowOpacity / peak : 0);
    }

    public static void ApplyEnemy(Node2D enemy)
    {
        if (enemy.HasMeta(Applied)) return;
        enemy.SetMeta(Applied, true);
        Vector2 feet = enemy.GetNodeOrNull<Node2D>("GroundPosition")?.Position ?? Vector2.Zero;
        if (enemy.GetNodeOrNull<Node2D>("VisualRoot") is { } visual)
        {
            visual.Position = feet + (visual.Position - feet) * EnemyScaleMultiplier;
            visual.Scale *= EnemyScaleMultiplier;
            AddShadow(enemy, visual);
        }
        if (enemy.GetNodeOrNull<Node2D>("HealthBar") is { } bar)
        {
            bar.Position = feet + (bar.Position - feet) * EnemyScaleMultiplier;
            bar.Scale *= EnemyScaleMultiplier;
        }
    }

    public static void ApplyRock(Node2D rock)
    {
        if (rock.HasMeta(Applied)) return;
        rock.SetMeta(Applied, true);
        if (rock.GetNodeOrNull<Sprite2D>("Sprite2D") is { } sprite)
        {
            sprite.Scale *= RockScaleMultiplier;
            AddShadow(rock, sprite);
        }
    }

    public static void FitEnemyCollision(MinerMouse.Enemies.BaseEnemy enemy)
    {
        if (enemy.GetNodeOrNull<Node2D>("VisualRoot") is not { } visual ||
            visual.GetNodeOrNull<Sprite2D>("Sprite") is not { } sprite ||
            enemy.GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is not { } collision) return;
        Rect2 bounds = visual.Transform * sprite.Transform * GetOpaqueBounds(sprite);
        // Retain the old foot-level target used by existing aim/attack code.
        if (collision.Shape is { } original) bounds = bounds.Merge(collision.Transform * original.GetRect());
        Vector2 half = bounds.Size * (enemy.IsFlying ? new Vector2(0.39f, 0.43f) : new Vector2(0.45f, 0.46f));
        var points = new Vector2[16];
        for (int i = 0; i < points.Length; i++) points[i] = Vector2.FromAngle(i * Mathf.Tau / points.Length) * half;
        collision.Position = bounds.GetCenter();
        collision.Shape = new ConvexPolygonShape2D { Points = points };
    }

    private static Rect2 GetOpaqueBounds(Sprite2D sprite)
    {
        Texture2D texture = sprite.Texture;
        string key = $"{texture.ResourcePath}:{sprite.Hframes}:{sprite.Vframes}";
        if (!OpaqueBounds.TryGetValue(key, out Rect2 opaque))
        {
            using Image fullImage = texture.GetImage();
            using Image image = fullImage.GetRegion(new Rect2I(0, 0,
                fullImage.GetWidth() / sprite.Hframes, fullImage.GetHeight() / sprite.Vframes));
            Vector2I minimum = image.GetSize();
            Vector2I maximum = new(-1, -1);
            for (int y = 0; y < image.GetHeight(); y++)
            for (int x = 0; x < image.GetWidth(); x++)
            {
                if (image.GetPixel(x, y).A < 0.5f) continue;
                minimum = new Vector2I(Mathf.Min(minimum.X, x), Mathf.Min(minimum.Y, y));
                maximum = new Vector2I(Mathf.Max(maximum.X, x), Mathf.Max(maximum.Y, y));
            }
            opaque = maximum.X >= 0 ? new Rect2(minimum, maximum - minimum + Vector2I.One)
                : new Rect2(Vector2.Zero, image.GetSize());
            OpaqueBounds[key] = opaque;
        }
        Rect2 canvas = sprite.GetRect();
        Vector2 frameSize = texture.GetSize() / new Vector2(sprite.Hframes, sprite.Vframes);
        Vector2 ratio = canvas.Size / frameSize;
        Vector2 pixelOrigin = opaque.Position;
        if (sprite.FlipH) pixelOrigin.X = frameSize.X - opaque.End.X;
        if (sprite.FlipV) pixelOrigin.Y = frameSize.Y - opaque.End.Y;
        return new Rect2(canvas.Position + pixelOrigin * ratio, opaque.Size * ratio);
    }

    private static void AddShadow(Node2D owner, Node2D artwork)
    {
        var sprites = new System.Collections.Generic.List<(Sprite2D Sprite, Transform2D Transform)>();
        var polygons = new System.Collections.Generic.List<(Polygon2D Polygon, Transform2D Transform)>();
        Rect2? bounds = null;
        Gather(artwork, Transform2D.Identity);
        if (bounds is not { } area) return;
        float bottom = area.End.Y;
        float center = area.GetCenter().X;
        var shadow = new ArtworkShadow
        {
            Name = "GroundShadow", Modulate = new Color(0, 0, 0, ShadowOpacity), ZIndex = -1, ProcessPriority = 10
        };
        if (owner is MinerMouse.Enemies.BaseEnemy { IsFlying: true })
        {
            var points = new Vector2[48];
            float radius = Mathf.Clamp(area.Size.X * 0.32f, 16, 32);
            float ground = Mathf.Max(bottom, owner.GetNodeOrNull<Node2D>("GroundPosition")?.Position.Y ?? bottom);
            for (int i = 0; i < points.Length; i++)
                points[i] = new Vector2(center, ground + 24) + Vector2.FromAngle(i * Mathf.Tau / points.Length) * new Vector2(radius, radius * 0.5f);
            shadow.AddChild(new Polygon2D { Polygon = points });
            owner.AddChild(shadow);
            return;
        }
        foreach (var item in sprites)
        {
            Sprite2D source = item.Sprite;
            var copy = new Sprite2D
            {
                Texture = source.Texture, Centered = source.Centered, Offset = source.Offset,
                Hframes = source.Hframes, Vframes = source.Vframes, Frame = source.Frame,
                FlipH = source.FlipH, FlipV = source.FlipV,
                RegionEnabled = source.RegionEnabled, RegionRect = source.RegionRect,
                Transform = new Transform2D(0, new Vector2(3, 10)) * item.Transform
            };
            shadow.AddChild(copy);
            shadow.Track(source, copy);
        }
        foreach (var item in polygons)
        {
            var copy = new Polygon2D { Polygon = item.Polygon.Polygon,
                Transform = new Transform2D(0, new Vector2(3, 10)) * item.Transform };
            shadow.AddChild(copy);
            shadow.Track(item.Polygon, copy);
        }
        owner.AddChild(shadow);

        void Gather(Node2D node, Transform2D parent)
        {
            if (!node.Visible) return;
            Transform2D transform = parent * node.Transform;
            Rect2? shape = null;
            if (node is Sprite2D { Texture: not null } sprite)
            {
                sprites.Add((sprite, transform));
                shape = GetOpaqueBounds(sprite);
            }
            else if (node is Polygon2D { Polygon.Length: > 0 } polygon)
            {
                polygons.Add((polygon, transform));
                Rect2 rect = new(polygon.Polygon[0], Vector2.Zero);
                foreach (Vector2 point in polygon.Polygon) rect = rect.Expand(point);
                shape = rect;
            }
            if (shape is { } rectShape)
            {
                Rect2 transformed = transform * rectShape;
                bounds = bounds is { } previous ? previous.Merge(transformed) : transformed;
            }
            foreach (Node child in node.GetChildren())
                if (child is Node2D item) Gather(item, transform);
        }
    }

    public static Rect2 GetArtworkBounds(Node2D owner, bool includeHealthBar = false)
    {
        Rect2? bounds = null;
        if (owner.GetNodeOrNull<Node2D>("VisualRoot") is { } visual)
            Collect(visual, Transform2D.Identity, ref bounds);
        else if (owner.GetNodeOrNull<Sprite2D>("Sprite2D") is { } sprite)
            Collect(sprite, Transform2D.Identity, ref bounds);
        if (includeHealthBar && owner.GetNodeOrNull<Node2D>("HealthBar") is { } bar)
            Collect(bar, Transform2D.Identity, ref bounds);
        return bounds ?? new Rect2(-32, -32, 64, 64);
    }

    private static void Collect(Node2D node, Transform2D parentTransform, ref Rect2? bounds)
    {
        if (!node.Visible) return;
        Transform2D transform = parentTransform * node.Transform;
        Rect2? local = node is Sprite2D { Texture: not null } sprite ? sprite.GetRect() : null;
        if (node is Polygon2D { Polygon.Length: > 0 } polygon)
        {
            Rect2 rect = new(polygon.Polygon[0], Vector2.Zero);
            foreach (Vector2 point in polygon.Polygon) rect = rect.Expand(point);
            local = rect;
        }
        if (local is { } area)
        {
            Rect2 transformed = transform * area;
            bounds = bounds is { } previous ? previous.Merge(transformed) : transformed;
        }
        foreach (Node child in node.GetChildren())
            if (child is Node2D item) Collect(item, transform, ref bounds);
    }
}

