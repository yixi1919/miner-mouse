using Godot;
using MinerMouse.Player;

namespace MinerMouse.Rendering;

public partial class PlayerDamageVignette : CanvasLayer
{
    private ShaderMaterial _material = null!;
    private ColorRect _cover = null!;
    private float _remaining, _strength;
    public bool IsActive => _remaining > 0;
    public static void Pulse(PlayerController player, float healthFraction)
    {
        var effect = player.GetNodeOrNull<PlayerDamageVignette>("DamageVignette");
        if (effect is null)
        { effect = new PlayerDamageVignette { Name = "DamageVignette" }; player.AddChild(effect); }
        effect._remaining = 0.5f;
        effect._strength = Mathf.Max(effect._strength, Mathf.Clamp(0.55f + healthFraction, 0.55f, 0.9f));
        effect.UpdateOpacity();
    }
    public override void _Ready()
    {
        Layer = 150;
        ProcessMode = ProcessModeEnum.Always;
        _material = new ShaderMaterial { Shader = new Shader { Code = @"shader_type canvas_item;
uniform float intensity = 0.0;
void fragment() {
 vec2 p = abs(UV - vec2(0.5)) * 2.0;
 float edge = smoothstep(0.55, 1.0, max(p.x, p.y));
 COLOR = vec4(0.85, 0.015, 0.025, edge * intensity);
}" } };
        _cover = new ColorRect { MouseFilter = Control.MouseFilterEnum.Ignore, Material = _material };
        AddChild(_cover); Resize(); GetViewport().SizeChanged += Resize;
    }
    private void Resize() => _cover.Size = GetViewport().GetVisibleRect().Size;
    private void UpdateOpacity() => _material.SetShaderParameter("intensity", _strength * Mathf.Pow(_remaining / 0.5f, 1.3f));
    public override void _Process(double delta)
    {
        _remaining = Mathf.Max(0, _remaining - (float)delta);
        UpdateOpacity();
        if (_remaining == 0) _strength = 0;
    }
    public override void _ExitTree() { GetViewport().SizeChanged -= Resize; }
}
