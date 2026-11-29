using Godot;

namespace MinerMouse.Economy;

[GlobalClass]
public partial class CoinPickupConfig : Resource
{
    [Export(PropertyHint.Range, "1,1000,1")]
    public int Value { get; set; } = 1;

    [Export(PropertyHint.Range, "1,1000,1")]
    public float AttractionRadius { get; set; } = 120f;

    [Export(PropertyHint.Range, "1,2000,1")]
    public float AttractionSpeed { get; set; } = 420f;

    [Export(PropertyHint.Range, "1,100,1")]
    public float CollectionDistance { get; set; } = 10f;
}
