using Godot;

namespace MinerMouse.Economy;

[GlobalClass]
public partial class MagicParticlePickupConfig : Resource
{
    [Export(PropertyHint.Range, "1,99,1")]
    public int Value { get; set; } = 1;

    [Export(PropertyHint.Range, "1,1000,1")]
    public float AttractionRadius { get; set; } = 140f;

    [Export(PropertyHint.Range, "1,2000,1")]
    public float AttractionSpeed { get; set; } = 360f;

    [Export(PropertyHint.Range, "1,100,1")]
    public float CollectionDistance { get; set; } = 10f;
}
