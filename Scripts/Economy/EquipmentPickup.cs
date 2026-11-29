using Godot;
using MinerMouse.Player;
using MinerMouse.Rendering;
using MinerMouse.Upgrades;

namespace MinerMouse.Economy;

public partial class EquipmentPickup : Area2D
{
    public UpgradeType ItemType { get; set; }
    public string Title { get; set; } = "道具";
    public Texture2D? Icon { get; set; }
    public bool HasLanded { get; private set; }

    private const float DropDuration = 0.62f;
    private const float FirstBounceDuration = 0.44f;
    private const float SecondBounceDuration = 0.34f;
    private const float PresentationSize = 81f;
    private Sprite2D _visual = null!;
    private Sprite2D _shadow = null!;
    private float _dropStartOffsetY;
    private float _entryAge;
    private bool _collected;

    public override void _Ready()
    {
        AddToGroup("equipment_pickup");
        CollisionLayer = 0;
        CollisionMask = 1;
        Monitoring = true;
        AddChild(new CollisionShape2D { Name = "PickupArea", Shape = new CircleShape2D { Radius = 33 } });
        Texture2D? texture = EquipmentPickupArt.Get(ItemType) ?? Icon;
        if (texture is null)
        {
            GD.PushWarning($"No pickup art for {ItemType}.");
            return;
        }
        Vector2 iconScale = Vector2.One * (PresentationSize / Mathf.Max(texture.GetWidth(), texture.GetHeight()));
        _shadow = new Sprite2D
        {
            Name = "GroundShadow", Texture = texture, Scale = iconScale,
            Position = new Vector2(3, 11), Modulate = new Color(0, 0, 0, WorldVisualPresentation.ShadowOpacity), ZIndex = -1
        };
        AddChild(_shadow);
        _visual = new Sprite2D
        {
            Name = "ItemVisual", Texture = texture, Scale = iconScale * 0.65f,
            Position = new Vector2(0, CalculateOffscreenStartOffset())
        };
        _dropStartOffsetY = _visual.Position.Y;
        AddChild(_visual);
        if (GetNodeOrNull<Marker2D>("SortAnchor") is null)
            AddChild(new Marker2D { Name = "SortAnchor", Position = new Vector2(3, 11) });
        AddChild(new WorldDepthSorter { Name = "WorldDepthSorter", UpdateContinuously = true,
            SortOriginPath = new NodePath("../SortAnchor") });
        BodyEntered += OnBodyEntered;
    }

    public override void _Process(double delta)
    {
        if (!IsInstanceValid(_visual) || _collected) return;
        _entryAge += (float)delta;
        if (_entryAge < DropDuration)
        {
            float t = _entryAge / DropDuration;
            _visual.Position = new Vector2(0, _dropStartOffsetY * (1f - t * t));
            float landingStretch = Mathf.Pow(t, 6) * 0.27f;
            Vector2 dropScale = new(Mathf.Lerp(0.68f, 1f, t) * (1f - landingStretch * 0.4f),
                Mathf.Lerp(0.68f, 1f, t) * (1f + landingStretch));
            _visual.Scale = Vector2.One * (PresentationSize / Mathf.Max(_visual.Texture.GetWidth(), _visual.Texture.GetHeight())) * dropScale;
            return;
        }
        if (!HasLanded)
        {
            HasLanded = true;
            foreach (Node2D body in GetOverlappingBodies())
                if (body is PlayerController player && TryCollect(player)) return;
        }
        Vector2 baseScale = Vector2.One * (PresentationSize / Mathf.Max(_visual.Texture.GetWidth(), _visual.Texture.GetHeight()));
        float afterLanding = _entryAge - DropDuration;
        if (afterLanding < FirstBounceDuration)
        {
            float t = afterLanding / FirstBounceDuration;
            float impact = Mathf.Max(0f, 1f - t / 0.22f);
            float stretch = Mathf.Sin(Mathf.Pi * t);
            _visual.Position = new Vector2(0, -32f * stretch);
            _visual.Scale = baseScale * new Vector2(1f + 0.35f * impact - 0.12f * stretch,
                1f - 0.35f * impact + 0.25f * stretch);
            return;
        }
        float secondAge = afterLanding - FirstBounceDuration;
        if (secondAge < SecondBounceDuration)
        {
            float t = secondAge / SecondBounceDuration;
            float impact = Mathf.Max(0f, 1f - t / 0.27f);
            float stretch = Mathf.Sin(Mathf.Pi * t);
            _visual.Position = new Vector2(0, -11f * stretch);
            _visual.Scale = baseScale * new Vector2(1f + 0.2f * impact - 0.06f * stretch,
                1f - 0.24f * impact + 0.11f * stretch);
            return;
        }
        float settle = Mathf.Max(0f, 1f - (secondAge - SecondBounceDuration) / 0.12f);
        _visual.Position = Vector2.Zero;
        _visual.Scale = baseScale * new Vector2(1f + 0.09f * settle, 1f - 0.1f * settle);
    }

    private float CalculateOffscreenStartOffset()
    {
        var viewport = GetViewport();
        Transform2D toWorld = viewport.GetCanvasTransform().AffineInverse();
        float topY = Mathf.Min((toWorld * Vector2.Zero).Y,
            (toWorld * new Vector2(viewport.GetVisibleRect().Size.X, 0)).Y);
        return Mathf.Min(-600f, topY - GlobalPosition.Y - PresentationSize - 80f);
    }

    public bool TryCollect(PlayerController player)
    {
        if (_collected || !HasLanded || !player.IsAlive) return false;
        _collected = true;
        player.DropEffects.ApplyItem(ItemType);
        QueueFree();
        return true;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is PlayerController player) TryCollect(player);
    }
}
