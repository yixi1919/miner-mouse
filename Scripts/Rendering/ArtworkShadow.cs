using Godot;
using System.Collections.Generic;

namespace MinerMouse.Rendering;

// Full-size black alpha silhouettes follow live frames, squash and rotation.
public partial class ArtworkShadow : Node2D
{
    private readonly List<(Node2D Source, Node2D Copy)> _parts = new();
    public void Track(Node2D source, Node2D copy) => _parts.Add((source, copy));
    public override void _Process(double delta)
    {
        foreach (var (source, copy) in _parts)
        {
            if (!IsInstanceValid(source)) continue;
            Transform2D transform = source.Transform;
            Node? parent = source.GetParent();
            while (parent is Node2D node && parent != GetParent())
            { transform = node.Transform * transform; parent = node.GetParent(); }
            copy.Transform = new Transform2D(0, new Vector2(3, 10)) * transform;
            copy.Visible = source.Visible;
            if (source is Sprite2D sprite && copy is Sprite2D clone)
            {
                clone.Texture = sprite.Texture; clone.Frame = sprite.Frame;
                clone.FlipH = sprite.FlipH; clone.FlipV = sprite.FlipV;
            }
        }
    }
}
