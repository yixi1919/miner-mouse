using Godot;
using MinerMouse.Autoload;
using MinerMouse.Player;
using MinerMouse.Upgrades;

namespace MinerMouse.Economy;

public partial class EquipmentDropController : Node
{
    [Export] public double DropIntervalSeconds { get; set; } = 20d;
    [Export] public float MinimumDropDistance { get; set; } = 80f;
    [Export] public float MaximumDropDistance { get; set; } = 160f;
    private PlayerController _player=null!;
    private GameManager _game=null!;
    private double _elapsed;
    public double ElapsedSinceDrop => _elapsed;
    public override void _Ready()
    {
        _player=GetParent<PlayerController>(); _game=GetNode<GameManager>("/root/GameManager");
        _game.RoundStarted+=OnRoundStarted; _game.RoundEnded+=OnRoundEnded;
    }
    public override void _ExitTree()
    {
        if (!IsInstanceValid(_game)) return;
        _game.RoundStarted-=OnRoundStarted; _game.RoundEnded-=OnRoundEnded;
    }
    private void OnRoundStarted() { _elapsed=0d; _player.DropEffects.ResetEffects(); }
    private void OnRoundEnded(int reason)
    {
        _elapsed=0d; _player.DropEffects.ResetEffects();
        foreach(Node node in GetTree().GetNodesInGroup("equipment_pickup")) node.QueueFree();
    }
    public override void _PhysicsProcess(double delta)
    {
        if (!_game.IsRunActive || _game.CurrentState!=GameState.Playing || !_player.IsAlive) return;
        _elapsed+=delta;
        if (_elapsed<Mathf.Max(0.1d,DropIntervalSeconds)) return;
        _elapsed%=Mathf.Max(0.1d,DropIntervalSeconds);
        TrySpawnDrop();
    }
    public EquipmentPickup? TrySpawnDrop()
    {
        if (!_game.IsRunActive || GetTree().GetFirstNodeInGroup(TechSystem.TechSystemGroup) is not TechSystem tech) return null;
        var selected=tech.GetSelectedDefinition("drop_item");
        if (selected is null) return null;
        UpgradeType type=selected.UpgradeType;
        if (type==UpgradeType.MixedPickup)
        {
            var pool=tech.GetUnlockedDropItems();
            if (pool.Count==0) return null;
            type=pool.Count==1?pool[0]:pool[GD.RandRange(0,pool.Count-1)];
        }
        TechDefinition? actual=selected;
        foreach(var node in tech.GetTree().GetNodesInGroup("tech_node"))
            if (node is MinerMouse.UI.TechNodeController { Definition: { } definition } &&
                definition.ChoiceCategory==TechChoiceCategory.DropItem && definition.UpgradeType==type) { actual=definition; break; }
        Vector2 position=Vector2.Zero; bool found=false;
        for(int i=0;i<24;i++)
        {
            float near=Mathf.Max(0f,MinimumDropDistance), far=Mathf.Max(near,MaximumDropDistance);
            position=_player.GlobalPosition+Vector2.FromAngle(GD.Randf()*Mathf.Tau)*(float)GD.RandRange(near,far);
            var query=new PhysicsPointQueryParameters2D {Position=position,CollisionMask=1,CollideWithAreas=false,CollideWithBodies=true};
            if (_player.GetWorld2D().DirectSpaceState.IntersectPoint(query,1).Count==0) {found=true;break;}
        }
        if (!found) return null;
        var pickup=GD.Load<PackedScene>("res://Scenes/Gameplay/Pickups/EquipmentPickup.tscn").Instantiate<EquipmentPickup>();
        pickup.ItemType=type;pickup.Title=actual?.Title??type.ToString();pickup.Icon=actual?.Icon;
        pickup.Position=_player.GetParent<Node2D>().ToLocal(position);
        _player.GetParent().AddChild(pickup); return pickup;
    }
}
