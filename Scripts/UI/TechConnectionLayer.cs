using System.Collections.Generic;
using Godot;

namespace MinerMouse.UI;

public partial class TechConnectionLayer : Control
{
    [Export] public float LineWidth { get; set; } = 12f;
    [Export] public Color LineColor { get; set; } = Colors.Black;
    public int VisibleConnectionCount { get; private set; }

    private readonly List<(TechNodeController Source, TechNodeController Target, Polygon2D Line)> _lines = new();
    private IReadOnlyList<TechNodeController> _nodes = System.Array.Empty<TechNodeController>();

    public void SetNodes(IReadOnlyList<TechNodeController> nodes)
    {
        _nodes = nodes;
        RebuildStaticLines();
    }

    public void RebuildStaticLines()
    {
        _lines.Clear();
        VisibleConnectionCount = 0;
        foreach (Node child in GetChildren())
        {
            RemoveChild(child);
            child.QueueFree();
        }
        var drawn = new HashSet<string>();
        foreach (TechNodeController node in _nodes)
        {
            if (node.Definition is null) continue;
            DrawRelations(node, node.PrerequisiteTechNodes, drawn);
            DrawRelations(node, node.SubsequentTechNodes, drawn);
        }
        RefreshVisibility();
    }

    public void RefreshVisibility()
    {
        VisibleConnectionCount = 0;
        foreach (var segment in _lines)
        {
            segment.Line.Visible = segment.Source.Visible && segment.Target.Visible;
            if (segment.Line.Visible) VisibleConnectionCount++;
        }
    }

    public override void _Draw()
    {
        // Each cached segment has its own canvas item and renderer bounds.
    }
    private void DrawRelations(TechNodeController source, Godot.Collections.Array<NodePath> paths, HashSet<string> drawn)
    {
        foreach (NodePath path in paths)
        {
            if (source.GetNodeOrNull<TechNodeController>(path) is not { Definition: { } } target) continue;
            string first = source.TechId;
            string second = target.TechId;
            string key = string.CompareOrdinal(first, second) < 0 ? $"{first}|{second}" : $"{second}|{first}";
            if (!drawn.Add(key)) continue;
            Transform2D inverse = GetGlobalTransform().AffineInverse();
            Vector2 start = inverse * (source.GetGlobalTransform() * (source.Size * 0.5f));
            Vector2 end = inverse * (target.GetGlobalTransform() * (target.Size * 0.5f));
            if (start.IsEqualApprox(end)) continue;
            // Solid geometry keeps the renderer's bounds accurate during canvas zooming.
            Vector2 normal = (end - start).Normalized().Orthogonal() * Mathf.Max(0.1f, LineWidth) * 0.5f;
            var line = new Polygon2D { Polygon = new[] { start + normal, end + normal, end - normal, start - normal }, Color = LineColor };
            AddChild(line);
            _lines.Add((source, target, line));
        }
    }
}
