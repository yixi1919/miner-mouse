using System.Threading.Tasks;
using Godot;
using MinerMouse.Weapons;

namespace MinerMouse.Player;

public partial class PlayerVisualController : Node2D
{
    private static readonly Texture2D[] BodyFrames =
    {
        GD.Load<Texture2D>("res://Art/Sprite/鼠鼠/本体/shu1.png"),
        GD.Load<Texture2D>("res://Art/Sprite/鼠鼠/本体/shu2.png"),
        GD.Load<Texture2D>("res://Art/Sprite/鼠鼠/本体/shu3.png"),
        GD.Load<Texture2D>("res://Art/Sprite/鼠鼠/本体/shu4.png"),
        GD.Load<Texture2D>("res://Art/Sprite/鼠鼠/本体/shu5.png")
    };

    private static readonly Texture2D[] SlashFrames =
    {
        GD.Load<Texture2D>("res://Art/Sprite/鼠鼠/刀光/1.png"),
        GD.Load<Texture2D>("res://Art/Sprite/鼠鼠/刀光/2.png"),
        GD.Load<Texture2D>("res://Art/Sprite/鼠鼠/刀光/3.png"),
        GD.Load<Texture2D>("res://Art/Sprite/鼠鼠/刀光/4.png")
    };

    [Export] public Vector2 FlipPivotPosition { get; set; } = new(0f, -48f);
    [Export] public Vector2 BodyTextureOffset { get; set; } = new(13f, -48f);
    [Export(PropertyHint.Range, "0.01,1,0.01")] public float BodyScale { get; set; } = 0.3f;
    [Export] public Vector2 SlashOffset { get; set; } = new(69f, 0f);
    [Export(PropertyHint.Range, "0.01,1,0.01")] public float SlashScale { get; set; } = 0.35f;
    [Export(PropertyHint.Range, "0,0.25,0.005")] public float MoveScaleAmount { get; set; } = 0.055f;
    [Export(PropertyHint.Range, "0,15,0.1")] public float MoveRotationDegrees { get; set; } = 3.5f;
    [Export(PropertyHint.Range, "1,30,0.1")] public float MoveAnimationSpeed { get; set; } = 10f;
    [Export(PropertyHint.Range, "0,100,1")] public float FacingDeadZone { get; set; } = 16f;

    private PlayerController _player = null!;
    private MeleeAttackController _melee = null!;
    private Node2D _motionRoot = null!;
    private Node2D _flipPivot = null!;
    private Sprite2D _body = null!;
    private Node2D _slashOrbit = null!;
    private Sprite2D _slash = null!;
    private float _moveTime;
    private bool _facingLeft;
    private int _attackSequence;

    public override void _Ready()
    {
        _player = GetParent<PlayerController>();
        MinerMouse.Rendering.WorldVisualPresentation.MatchPlayerShadow(GetNode<Sprite2D>("Shadow"));
        _melee = _player.GetNode<MeleeAttackController>("CombatMount/MeleeAttack");
        _motionRoot = GetNode<Node2D>("MotionRoot");
        _flipPivot = GetNode<Node2D>("MotionRoot/BodyFlipPivot");
        _body = GetNode<Sprite2D>("MotionRoot/BodyFlipPivot/Body");
        _slashOrbit = GetNode<Node2D>("MotionRoot/SlashOrbit");
        _slash = GetNode<Sprite2D>("MotionRoot/SlashOrbit/Slash");
        _melee.AttackPerformed += OnAttackPerformed;
        ApplyInspectorLayout();
        _body.Texture = BodyFrames[0];
        _slash.Visible = false;
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_melee)) _melee.AttackPerformed -= OnAttackPerformed;
    }

    public override void _Process(double delta)
    {
        ApplyInspectorLayout();
        _body.Modulate = _player.IsDashInvulnerable ? new Color(0.3f, 0.9f, 1f, 0.65f)
            : _player.IsDashing ? new Color(1f, 0.85f, 0.4f) : Colors.White;
        Vector2 movement = _player.MoveDirection;
        float mouseX = GetGlobalMousePosition().X;
        float facingCenterX = _flipPivot.GlobalPosition.X;
        if (mouseX < facingCenterX - FacingDeadZone) _facingLeft = true;
        else if (mouseX > facingCenterX + FacingDeadZone) _facingLeft = false;
        _flipPivot.Scale = new Vector2(_facingLeft ? -1f : 1f, 1f);

        if (movement.LengthSquared() > 0.001f)
        {
            _moveTime += (float)delta * MoveAnimationSpeed;
            float wave = Mathf.Sin(_moveTime);
            _motionRoot.Scale = new Vector2(1f + wave * MoveScaleAmount, 1f - wave * MoveScaleAmount);
            _motionRoot.Rotation = Mathf.DegToRad(wave * MoveRotationDegrees);
        }
        else
        {
            _moveTime = 0f;
            _motionRoot.Scale = _motionRoot.Scale.Lerp(Vector2.One, Mathf.Min(1f, (float)delta * 12f));
            _motionRoot.Rotation = Mathf.Lerp(_motionRoot.Rotation, 0f, Mathf.Min(1f, (float)delta * 12f));
        }
    }

    private void ApplyInspectorLayout()
    {
        _flipPivot.Position = FlipPivotPosition;
        _body.Position = BodyTextureOffset - FlipPivotPosition;
        _body.Scale = Vector2.One * BodyScale;
        _slash.Position = SlashOffset;
        _slash.Scale = Vector2.One * SlashScale;
    }

    private void OnAttackPerformed(Vector2 direction)
    {
        _attackSequence++;
        _ = PlayAttackAsync(_attackSequence, direction);
    }

    public void CancelAttack()
    {
        _attackSequence++;
        _slash.Visible = false;
        _body.Texture = BodyFrames[0];
    }

    private async Task PlayAttackAsync(int sequence, Vector2 direction)
    {
        _body.Texture = BodyFrames[4];
        _slashOrbit.Rotation = direction.Angle();
        _slash.Visible = true;

        foreach (Texture2D frame in SlashFrames)
        {
            if (sequence != _attackSequence) return;
            _slash.Texture = frame;
            await WaitSeconds(0.025d);
        }
        if (sequence != _attackSequence) return;
        _slash.Visible = false;

        for (int frame = 4; frame >= 0; frame--)
        {
            if (sequence != _attackSequence) return;
            _body.Texture = BodyFrames[frame];
            await WaitSeconds(0.04d);
        }
        if (sequence == _attackSequence) _body.Texture = BodyFrames[0];
    }

    private async Task WaitSeconds(double seconds)
    {
        SceneTreeTimer timer = GetTree().CreateTimer(seconds, false);
        await ToSignal(timer, SceneTreeTimer.SignalName.Timeout);
    }
}
