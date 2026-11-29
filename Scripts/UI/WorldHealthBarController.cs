using System;
using Godot;
using MinerMouse.Enemies;

namespace MinerMouse.UI;

public partial class WorldHealthBarController : Node2D
{
    [Export] public NodePath FillPath { get; set; } = "Fill";

    private BaseEnemy _enemy = null!;
    private Sprite2D _fill = null!;
    private Vector2 _fillBaseScale;
    [Export] public Rect2 FillArea { get; set; } = new(9, 7, 64, 11);

    public override void _Ready()
    {
        _enemy = GetParent() as BaseEnemy
            ?? throw new InvalidOperationException("WorldHealthBarController must be a child of BaseEnemy.");
        _fill = GetNode<Sprite2D>(FillPath);
        using Image image = _fill.Texture.GetImage();
        Rect2I opaque = image.GetUsedRect();
        _fill.Centered = false;
        _fill.RegionEnabled = true;
        _fill.RegionRect = new Rect2(opaque.Position, opaque.Size);
        _fill.Position = FillArea.Position;
        _fillBaseScale = FillArea.Size / opaque.Size;
        _enemy.HealthChanged += OnHealthChanged;
        OnHealthChanged(_enemy.CurrentHealth, _enemy.MaxHealth);
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_enemy)) _enemy.HealthChanged -= OnHealthChanged;
    }

    private void OnHealthChanged(float currentHealth, float maximumHealth)
    {
        float ratio = maximumHealth > 0f ? Mathf.Clamp(currentHealth / maximumHealth, 0f, 1f) : 0f;
        _fill.Scale = new Vector2(ratio * _fillBaseScale.X, _fillBaseScale.Y);
        Visible = ratio > 0f;
    }
}
