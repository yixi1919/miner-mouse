using Godot;

namespace MinerMouse.Rendering;

// Screen-space iris reveal; UI resize and camera zoom do not distort the circle.
public partial class RoundOpeningTransition : CanvasLayer
{
    public float Progress { get; private set; }
    private ShaderMaterial _material = null!;
    private ColorRect _cover = null!;
    private const string ShaderCode = @"shader_type canvas_item;
uniform float progress = 0.0;
uniform float aspect = 1.77778;
void fragment() {
 vec2 p = (UV - vec2(0.5)) * vec2(aspect, 1.0);
 float farthest = length(vec2(aspect, 1.0) * 0.5);
 float radius = mix(-0.05, farthest + 0.16, progress);
 float opacity = smoothstep(radius - 0.14, radius, length(p));
 COLOR = vec4(0.0, 0.0, 0.0, opacity);
}";
    public override void _Ready()
    {
        Layer = 200;
        _material = new ShaderMaterial { Shader = new Shader { Code = ShaderCode } };
        _cover = new ColorRect { Material = _material, MouseFilter = Control.MouseFilterEnum.Ignore };
        AddChild(_cover);
        Resize(); GetViewport().SizeChanged += Resize;
        var tween = CreateTween();
        // Let the map finish its first physics spawn before revealing it.
        tween.TweenInterval(0.06);
        tween.TweenMethod(Callable.From<float>(SetProgress), 0f, 1f, 0.95f)
            .SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        tween.TweenCallback(Callable.From(QueueFree));
    }
    private void Resize()
    {
        _cover.Size = GetViewport().GetVisibleRect().Size;
        _material.SetShaderParameter("aspect", _cover.Size.X / Mathf.Max(1, _cover.Size.Y));
    }
    private void SetProgress(float value)
    { Progress = value; _material.SetShaderParameter("progress", value); }
    public override void _ExitTree() { GetViewport().SizeChanged -= Resize; }
}
