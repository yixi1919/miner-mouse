using Godot;
using MinerMouse.Autoload;
using MinerMouse.Player;
using MinerMouse.Upgrades;

namespace MinerMouse.Economy;

public partial class CoinPickup : Area2D
{
    [Signal]
    public delegate void CollectedEventHandler(int value);

    [Export]
    public CoinPickupConfig? Config { get; set; }

    [Export]
    public CurrencyType Currency { get; set; } = CurrencyType.Coin;

    [Export(PropertyHint.Range, "0,10000,1")]
    public int ValueOverride { get; set; }

    private GameManager _gameManager = null!;
    private Area2D _pickupRange = null!;
    private Node2D? _target;
    private PlayerController? _player;
    private bool _collected;
    private bool _listeningForPlayer;
    private float _absorptionLockRemaining;
    public float AbsorptionLockRemaining => _absorptionLockRemaining;

    public override void _Ready()
    {
        _pickupRange = GetNode<Area2D>("PickupRange");

        if (Config is null)
        {
            GD.PushError($"{Name} requires a CoinPickupConfig resource.");
            SetPhysicsProcess(false);
            return;
        }

        _gameManager = GetNode<GameManager>("/root/GameManager");
        var pickupShape = (CircleShape2D)_pickupRange.GetNode<CollisionShape2D>("CollisionShape2D").Shape;
        pickupShape.Radius = Config.AttractionRadius;
        _pickupRange.BodyEntered += OnBodyEntered;
        _listeningForPlayer = true;
        CallDeferred(MethodName.BindPlayerMagnetRange);
        SetPhysicsProcess(_absorptionLockRemaining > 0f);
    }

    public override void _ExitTree()
    {
        if (_listeningForPlayer)
        {
            _pickupRange.BodyEntered -= OnBodyEntered;
        }
        if (IsInstanceValid(_player))
        {
            _player.ResourceMagnetRangeChanged -= OnResourceMagnetRangeChanged;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_absorptionLockRemaining > 0f)
        {
            _absorptionLockRemaining = Mathf.Max(0f, _absorptionLockRemaining - (float)delta);
            if (_absorptionLockRemaining > 0f) return;
            foreach (Node2D body in _pickupRange.GetOverlappingBodies())
                if (body is PlayerController player) { _target = player; break; }
        }
        if (_target is null || !IsInstanceValid(_target) || Config is null)
        {
            _target = null;
            SetPhysicsProcess(false);
            return;
        }

        GlobalPosition = GlobalPosition.MoveToward(
            _target.GlobalPosition,
            Config.AttractionSpeed * (float)delta);

        if (GlobalPosition.DistanceTo(_target.GlobalPosition) <= Config.CollectionDistance)
        {
            Collect();
        }
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_absorptionLockRemaining > 0f || _target is not null || body is not PlayerController)
        {
            return;
        }

        _target = body;
        SetPhysicsProcess(true);
    }

    private void Collect()
    {
        if (_collected || Config is null || _absorptionLockRemaining > 0f)
        {
            return;
        }

        _collected = true;
        int value = ValueOverride > 0 ? ValueOverride : Config.Value;
        if (GetTree().GetFirstNodeInGroup(TechSystem.TechSystemGroup) is TechSystem techSystem)
        {
            value = techSystem.CalculateResourceReward(Currency, value);
        }
        _gameManager.AddCurrency(Currency, value);
        EmitSignal(SignalName.Collected, value);
        QueueFree();
    }

    public void ConfigureDrop(CurrencyType currency, int valueOverride = 0, float absorptionDelaySeconds = 0f)
    {
        Currency = currency;
        ValueOverride = Mathf.Max(0, valueOverride);
        _absorptionLockRemaining = Mathf.Max(0f, absorptionDelaySeconds);
    }

    private void BindPlayerMagnetRange()
    {
        if (GetTree().GetFirstNodeInGroup("player") is not PlayerController player)
        {
            return;
        }

        _player = player;
        _player.ResourceMagnetRangeChanged += OnResourceMagnetRangeChanged;
        OnResourceMagnetRangeChanged(_player.ResourceMagnetRangeBonus);
    }

    private void OnResourceMagnetRangeChanged(float bonusRange)
    {
        if (Config is null)
        {
            return;
        }

        var shape = (CircleShape2D)_pickupRange.GetNode<CollisionShape2D>("CollisionShape2D").Shape;
        shape.Radius = Config.AttractionRadius + bonusRange;
    }
}
