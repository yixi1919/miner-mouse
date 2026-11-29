using Godot;

namespace MinerMouse.Player;

public partial class PlayerCameraController : Camera2D
{
	[Export] public Rect2 ManualWorldBounds { get; set; } = new(Vector2.Zero, new Vector2(3000f, 2000f));
	[Export] public NodePath BoundsShapePath { get; set; } = "../../Level1/CameraBounds/CollisionShape2D";
	[Export(PropertyHint.Range, "0.01,1,0.01")] public float DefaultShakeDuration { get; set; } = 0.1f;

	public bool IsShaking => _shakeRemaining > 0f;
	public float CurrentShakeStrength => _shakeStrength;
	public Rect2 ActiveWorldBounds { get; private set; }

	private readonly RandomNumberGenerator _random = new();
	private float _shakeRemaining;
	private float _shakeDuration;
	private float _shakeStrength;

	public override void _Ready()
	{
		AddToGroup("player_camera");
		_random.Randomize();
		ApplyCameraBounds();
	}

	public override void _Process(double delta)
	{
		if (_shakeRemaining <= 0f)
		{
			Offset = Vector2.Zero;
			return;
		}
		_shakeRemaining = Mathf.Max(0f, _shakeRemaining - (float)delta);
		float weight = _shakeDuration > 0f ? _shakeRemaining / _shakeDuration : 0f;
		Offset = Vector2.FromAngle(_random.RandfRange(0f, Mathf.Tau)) * _shakeStrength * weight;
		if (_shakeRemaining <= 0f)
		{
			Offset = Vector2.Zero;
			_shakeStrength = 0f;
		}
	}

	public void ApplyCameraBounds()
	{
		Rect2 bounds = ManualWorldBounds;
		CollisionShape2D? shape = ResolveBoundsShape();
		if (shape?.Shape is RectangleShape2D rectangle)
		{
			Vector2 scaledSize = rectangle.Size * shape.GlobalScale.Abs();
			bounds = new Rect2(shape.GlobalPosition - scaledSize * 0.5f, scaledSize);
		}
		ActiveWorldBounds = bounds.Abs();
		LimitLeft = Mathf.RoundToInt(ActiveWorldBounds.Position.X);
		LimitTop = Mathf.RoundToInt(ActiveWorldBounds.Position.Y);
		LimitRight = Mathf.RoundToInt(ActiveWorldBounds.End.X);
		LimitBottom = Mathf.RoundToInt(ActiveWorldBounds.End.Y);
		LimitSmoothed = true;
	}

	private CollisionShape2D? ResolveBoundsShape()
	{
		if (BoundsShapePath.IsEmpty) return null;
		if (GetNodeOrNull<CollisionShape2D>(BoundsShapePath) is { } explicitShape) return explicitShape;

		foreach (Node candidate in GetTree().GetNodesInGroup("camera_bounds"))
		{
			if (candidate is CollisionShape2D collisionShape) return collisionShape;
			if (candidate.GetNodeOrNull<CollisionShape2D>("CollisionShape2D") is { } childShape)
				return childShape;
		}
		return null;
	}

	public void ShakeOnce(float strength, float duration = -1f)
	{
		if (strength <= 0f) return;
		float resolvedDuration = duration > 0f ? duration : DefaultShakeDuration;
		_shakeStrength += strength;
		_shakeDuration = Mathf.Max(_shakeDuration, resolvedDuration);
		_shakeRemaining = Mathf.Max(_shakeRemaining, resolvedDuration);
	}

	public void ShakeFromWorldPosition(Vector2 origin, float strength, float duration, float maximumDistance)
	{
		float distance = GlobalPosition.DistanceTo(origin);
		if (maximumDistance > 0f && distance > maximumDistance) return;
		float falloff = maximumDistance > 0f ? 1f - distance / maximumDistance : 1f;
		ShakeOnce(strength * Mathf.Clamp(falloff, 0f, 1f), duration);
	}
}
