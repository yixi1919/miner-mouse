using Godot;

namespace MinerMouse.Economy;

public partial class CoinDropper : Node
{
    [Export]
    public PackedScene? CoinPickupScene { get; set; }

    [Export]
    public CurrencyType DroppedCurrency { get; set; } = CurrencyType.Coin;

    [Export(PropertyHint.Range, "0,10000,1")]
    public int ValuePerPickup { get; set; } = 1;

    [Export(PropertyHint.Range, "0,100,1")]
    public int MinimumCount { get; set; } = 1;

    [Export(PropertyHint.Range, "0,100,1")]
    public int MaximumCount { get; set; } = 1;

    [Export(PropertyHint.Range, "0,500,1")]
    public float ScatterRadius { get; set; } = 32f;

    [Export(PropertyHint.Range, "0,3,0.05")]
    public float AbsorptionDelaySeconds { get; set; } = 0.5f;

    private readonly RandomNumberGenerator _random = new();

    public override void _Ready()
    {
        _random.Randomize();
    }

    public int SpawnDrops()
    {
        if (CoinPickupScene is null)
        {
            GD.PushError($"{Name} requires a CoinPickup PackedScene.");
            return 0;
        }

        Node2D source = GetParent<Node2D>();
        Node worldParent = source.GetParent();
        int minimum = Mathf.Max(0, MinimumCount);
        int maximum = Mathf.Max(minimum, MaximumCount);
        int count = _random.RandiRange(minimum, maximum);

        for (int index = 0; index < count; index++)
        {
            CoinPickup coin = CoinPickupScene.Instantiate<CoinPickup>();
            coin.ConfigureDrop(DroppedCurrency, ValuePerPickup, AbsorptionDelaySeconds);
            worldParent.AddChild(coin);

            float angle = _random.RandfRange(0f, Mathf.Tau);
            float distance = Mathf.Sqrt(_random.Randf()) * ScatterRadius;
            coin.GlobalPosition = source.GlobalPosition + Vector2.FromAngle(angle) * distance;
        }

        return count;
    }
}
