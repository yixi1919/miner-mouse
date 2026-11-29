using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Player;

namespace MinerMouse.Weapons;

/// <summary>Single input owner, so simultaneous inputs cannot create conflicting attacks.</summary>
public partial class PlayerCombatController : Node2D
{
    [Export] public float LightningEnergy { get; set; } = 2f;
    [Export] public float PoisonEnergy { get; set; } = 3f;
    [Export] public float SniperEnergy { get; set; } = 4f;
    [Export] public float TowerEnergy { get; set; } = 5f;
    [Export] public float GreatswordEnergy { get; set; } = 3f;
    [Export] public float HammerEnergy { get; set; } = 4f;
    [Export] public float DashEnergy { get; set; } = 1f;
    [Export] public float LightningDamage { get; set; } = 60f;
    [Export] public float LightningRange { get; set; } = 600f;
    [Export] public float SniperRange { get; set; } = 10000f;
    [Export] public float PoisonRadius { get; set; } = 140f;
    [Export] public float PoisonDamagePerTick { get; set; } = 6f;
    [Export] public float PoisonLifetime { get; set; } = 6f;
    [Export] public float TowerRange { get; set; } = 350f;
    [Export] public float TowerDamage { get; set; } = 20f;
    [Export] public float TowerLifetime { get; set; } = 10f;
    public ActiveSkillKind SelectedSkill { get; private set; }
    public bool QuickShotUnlocked { get; set; }
    public bool BombThrowUnlocked { get; set; }
    public bool HeavyAttackActive => _heavy.Active;
    public bool PickaxeActive => _pickaxeRemaining > 0f;
    public float SkillCooldownRemaining => _skillCooldown;
    public float SkillCooldownFraction => SelectedSkill == ActiveSkillKind.Dash
        ? Mathf.Clamp(Mathf.Max(_skillCooldown, _player.DashCooldownRemaining / Mathf.Max(0.01f, _player.DashCooldownSeconds)), 0, 1)
        : Mathf.Clamp(_skillCooldown, 0, 1);
    public string SkillName => SelectedSkill switch
    {
        ActiveSkillKind.Lightning => "闪电", ActiveSkillKind.Poison => "毒雾",
        ActiveSkillKind.Sniper => "狙击", ActiveSkillKind.Tower => "箭塔",
        ActiveSkillKind.Greatsword => "重剑横扫", ActiveSkillKind.Hammer => "锤子重击",
        ActiveSkillKind.Dash => "冲刺", _ => "未选择"
    };
    private PlayerController _player = null!;
    private BowController _bow = null!;
    private MeleeAttackController _melee = null!;
    private GrenadeController _bomb = null!;
    private HeavySkillAttack _heavy = null!;
    private GameManager _game = null!;
    private float _skillCooldown;
    private float _pickaxeRemaining;
    private Vector2 _instantTarget;
    private float _instantVisual;

    public override void _Ready()
    {
        _player = GetParent<PlayerController>();
        _bow = _player.GetNode<BowController>("CombatMount/Bow");
        _melee = _player.GetNode<MeleeAttackController>("CombatMount/MeleeAttack");
        _bomb = _player.GetNode<GrenadeController>("CombatMount/Grenade");
        _heavy = _player.GetNode<HeavySkillAttack>("HeavySkillAttack");
        _game = GetNode<GameManager>("/root/GameManager");
    }

    public void SetSelectedSkill(ActiveSkillKind skill)
    {
        SelectedSkill = skill;
    }
    public void InterruptPickaxe()
    {
        _pickaxeRemaining = 0f;
        _melee.InterruptAutoAttack();
        _player.GetNode<PlayerVisualController>("Visuals").CancelAttack();
    }
    public void InterruptAll()
    {
        InterruptPickaxe(); _bow.CancelCharge(); _heavy.Cancel();
    }
    public void BeginPickaxe()
    {
        _bow.CancelCharge();
        _pickaxeRemaining = 0.3f;
    }

    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta;
        _skillCooldown = Mathf.Max(0f, _skillCooldown - dt);
        _pickaxeRemaining = Mathf.Max(0f, _pickaxeRemaining - dt);
        _instantVisual -= dt;
        QueueRedraw();
        if (!_player.IsAlive || _player.IsStaggered) { InterruptAll(); return; }
        // Heavy skills override every other input this frame.
        if (Input.IsActionJustPressed("active_skill")) TryUseSkill();
        if (HeavyAttackActive) return;
        bool meleePressed = Input.IsActionJustPressed("melee_attack");
        bool bowPressed = Input.IsActionJustPressed("shoot_arrow");
        // A fresh right press switches out of pickaxe; a fresh left press switches out of bow.
        if (bowPressed)
        {
            InterruptPickaxe();
            _bow.BeginCharge();
        }
        else if (meleePressed) _bow.CancelCharge();
        _bow.TickCharge(dt, Input.IsActionJustReleased("shoot_arrow"));
        _melee.UpdateAttackInput(delta, !bowPressed && !_bow.IsCharging);
        if (Input.IsActionJustPressed("throw_grenade")) _bomb.TryThrow(GetGlobalMousePosition() - _player.GlobalPosition);
    }

    public float EnergyCost(ActiveSkillKind kind) => kind switch
    {
        ActiveSkillKind.Lightning => LightningEnergy, ActiveSkillKind.Poison => PoisonEnergy,
        ActiveSkillKind.Sniper => SniperEnergy, ActiveSkillKind.Tower => TowerEnergy,
        ActiveSkillKind.Greatsword => GreatswordEnergy, ActiveSkillKind.Hammer => HammerEnergy,
        ActiveSkillKind.Dash => DashEnergy, _ => 0f
    };
    public ArrowTower SpawnTower()
    {
        var tower=new ArrowTower {Range=TowerRange,Damage=TowerDamage,Lifetime=TowerLifetime,Source=_player};
        _player.GetParent().AddChild(tower);tower.GlobalPosition=_player.GlobalPosition;return tower;
    }

    public bool TryUseSkill()
    {
        if (SelectedSkill == ActiveSkillKind.None || _skillCooldown > 0f || HeavyAttackActive ||
            !_player.IsAlive || _player.IsStaggered) return false;
        if (SelectedSkill==ActiveSkillKind.Dash && (!_player.DashUnlocked || _player.IsDashing ||
            _player.DashCooldownRemaining>0f || _player.MoveDirection.IsZeroApprox())) return false;
        BaseEnemyTarget(out var enemy);
        if ((SelectedSkill is ActiveSkillKind.Lightning or ActiveSkillKind.Sniper) && enemy is null) return false;
        if (!_game.TryConsumeEnergy(EnergyCost(SelectedSkill))) return false;
        _skillCooldown = 1f;
        switch (SelectedSkill)
        {
            case ActiveSkillKind.Dash:
                _player.TryDash(_player.MoveDirection);
                break;
            case ActiveSkillKind.Lightning:
            case ActiveSkillKind.Sniper:
                _instantTarget = enemy!.GlobalPosition; _instantVisual = 0.18f;
                // Damage runs through normal enemy traits; a sniper hit overcomes armor.
                AttackDamageRules.Hit(enemy, SelectedSkill == ActiveSkillKind.Sniper ? enemy.MaxHealth * 100f : LightningDamage,
                    SelectedSkill == ActiveSkillKind.Sniper ? AttackKind.Sniper : AttackKind.Lightning, _player);
                break;
            case ActiveSkillKind.Poison:
                var mist = new SkillField { Radius = PoisonRadius, DamagePerTick = PoisonDamagePerTick,
                    Lifetime = PoisonLifetime, Source = _player };
                _player.GetParent().AddChild(mist); mist.GlobalPosition = _player.GlobalPosition;
                break;
            case ActiveSkillKind.Tower:
                var tower = new ArrowTower { Range = TowerRange, Damage = TowerDamage, Lifetime = TowerLifetime, Source = _player };
                _player.GetParent().AddChild(tower); tower.GlobalPosition = _player.GlobalPosition;
                break;
            default:
                InterruptPickaxe(); _bow.CancelCharge();
                _heavy.Start(SelectedSkill, GetGlobalMousePosition() - _player.GlobalPosition);
                break;
        }
        return true;
    }
    private void BaseEnemyTarget(out MinerMouse.Enemies.BaseEnemy? enemy) => enemy =
        AttackDamageRules.SelectEnemy(_player, SelectedSkill == ActiveSkillKind.Sniper ? SniperRange : LightningRange);
    public override void _Draw()
    {
        if (_instantVisual > 0f) DrawLine(Vector2.Zero, ToLocal(_instantTarget), Colors.Cyan, 5f);
        if (!_melee.AutoAttackHoldProgressVisible) return;
        const float width = 58f;
        const float innerWidth = 52f;
        DrawRect(new Rect2(-width * 0.5f, -119f, width, 13f), new Color(0.08f, 0.06f, 0.04f, 0.96f));
        DrawRect(new Rect2(-innerWidth * 0.5f, -116f, innerWidth * _melee.AutoAttackHoldProgress, 7f),
            _melee.AutoAttackActive ? new Color(1f, 0.89f, 0.3f) : new Color(1f, 0.62f, 0.18f));
    }
}
