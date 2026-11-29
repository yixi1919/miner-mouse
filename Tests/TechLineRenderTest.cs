using Godot;
using MinerMouse.UI;
using MinerMouse.Upgrades;

namespace MinerMouse.Tests;

public partial class TechLineRenderTest : Node
{
    public override async void _Ready()
    {
        var viewport = new SubViewport { Size = new Vector2I(512, 512), RenderTargetUpdateMode = SubViewport.UpdateMode.Always };
        AddChild(viewport);
        var canvas = new Node2D();
        viewport.AddChild(canvas);
        var lines = new TechConnectionLayer();
        canvas.AddChild(lines);
        PackedScene cell = GD.Load<PackedScene>("res://Scenes/UI/TechNode.tscn");
        var first = cell.Instantiate<TechNodeController>();
        first.Name = "A";
        first.Definition = new TechDefinition { Id = "A" };
        var second = cell.Instantiate<TechNodeController>();
        second.Name = "B";
        second.Definition = new TechDefinition { Id = "B" };
        canvas.AddChild(first);
        canvas.AddChild(second);
        first.Position = new Vector2(0, -2400);
        second.Position = new Vector2(300, -2500);
        first.SubsequentTechNodes.Add(new NodePath("../B"));
        lines.LineColor = Colors.Magenta;
        lines.SetNodes(new[] { first, second });
        bool passed = true;
        float[] zooms = { 0.15f, 0.5f, 0.3f, 0.5f };
        foreach (float zoom in zooms)
        {
            canvas.Scale = Vector2.One * zoom;
            foreach (Vector2 pan in new[] { new Vector2(170, 180), new Vector2(250, 280) })
            {
                Vector2 middle = (first.Position + second.Position) * 0.5f + first.Size * 0.5f;
                canvas.Position = pan - middle * zoom;
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
                using Image picture = viewport.GetTexture().GetImage();
                Color pixel = picture.GetPixel((int)pan.X, (int)pan.Y);
                bool visible = pixel.R > 0.8f && pixel.B > 0.8f && pixel.G < 0.2f;
                passed &= visible;
                if (!visible) GD.PushError($"Missing line: zoom={zoom}, pan={pan}, pixel={pixel}");
            }
        }
        // Group visibility changes must hide and restore cached geometry without rebuilding it.
        first.Visible = false;
        lines.RefreshVisibility();
        passed &= lines.VisibleConnectionCount == 0;
        foreach (Node child in lines.GetChildren()) passed &= child is Polygon2D { Visible: false };
        first.Visible = true;
        lines.RefreshVisibility();
        passed &= lines.VisibleConnectionCount == 1;
        first.SubsequentTechNodes.Clear();
        lines.RebuildStaticLines();
        passed &= lines.VisibleConnectionCount == 0 && lines.GetChildCount() == 0;
        second.PrerequisiteTechNodes.Add(new NodePath("../A"));
        lines.RebuildStaticLines();
        passed &= lines.VisibleConnectionCount == 1;
        GD.Print(passed ? "TECH_LINE_RENDER_TEST_PASSED: 8 rendered zoom/pan checks" : "TECH_LINE_RENDER_TEST_FAILED");
        GetTree().Quit(passed ? 0 : 1);
    }
}
