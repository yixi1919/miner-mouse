using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;
using MinerMouse.Player;
using MinerMouse.Weapons;
using MinerMouse.Upgrades;

namespace MinerMouse.UI;

public partial class HudController : Control
{
    private const float BarWidth = 401f;
    private const float BarHeight = 45f;

    [Export]
    public NodePath PlayerPath { get; set; } = "../../World/Player";

    private GameManager _gameManager = null!;
    private PlayerController _player = null!;
    private MeleeAttackController _melee = null!;
    private Label _healthLabel = null!;
    private Label _remainingTimeLabel = null!;
    private Label _coinLabel = null!;
    private Label _arrowLabel = null!;
    private Label _grenadeLabel = null!;
    private Label _magicParticleLabel = null!;
    private Label _gemLabel = null!;
    private Label _meleeDamageLabel = null!;
    private Label _attackCooldownLabel = null!;
    private Label _moveSpeedLabel = null!;
    private Control _healthFillMask = null!;
    private Control _timeFillMask = null!;
    private Label _healthValue = null!;
    private Label _timeValue = null!;
    private Label _coinAmount = null!;
    private Label _gemAmount = null!;
    private Label _magicParticleAmount = null!;
    private Control _leftStatus = null!;
    private Control _rightSlots = null!;
    private TextureRect _bowIcon = null!, _bombIcon = null!, _skillIcon = null!;
    private Label _bowAmount = null!, _bombAmount = null!, _skillAmount = null!;
    private TechSystem? _tech;
    private ColorRect _bowProgress = null!, _bombProgress = null!, _skillProgress = null!;

    public override void _Ready()
    {
        _healthLabel = GetNode<Label>("%HealthLabel");
        _remainingTimeLabel = GetNode<Label>("%RemainingTimeLabel");
        _coinLabel = GetNode<Label>("%CoinLabel");
        _arrowLabel = GetNode<Label>("%ArrowLabel");
        _grenadeLabel = GetNode<Label>("%GrenadeLabel");
        _magicParticleLabel = GetNode<Label>("%MagicParticleLabel");
        _gemLabel = GetNode<Label>("%GemLabel");
        _meleeDamageLabel = GetNode<Label>("%MeleeDamageLabel");
        _attackCooldownLabel = GetNode<Label>("%AttackCooldownLabel");
        _moveSpeedLabel = GetNode<Label>("%MoveSpeedLabel");
        _healthFillMask = GetNode<Control>("%HealthFillMask");
        _timeFillMask = GetNode<Control>("%TimeFillMask");
        _healthValue = GetNode<Label>("%HealthValue");
        _timeValue = GetNode<Label>("%TimeValue");
        _coinAmount = GetNode<Label>("%CoinAmount");
        _gemAmount = GetNode<Label>("%GemAmount");
        _magicParticleAmount = GetNode<Label>("%MagicParticleAmount");
        _leftStatus = GetNode<Control>("LeftStatus");
        _rightSlots = GetNode<Control>("RightSlots");
        _bowIcon = GetNode<TextureRect>("RightSlots/BowSlot/Icon");
        _bombIcon = GetNode<TextureRect>("RightSlots/GrenadeSlot/Icon");
        _skillIcon = GetNode<TextureRect>("RightSlots/MagicSlot/Icon");
        _bowAmount = GetNode<Label>("RightSlots/BowSlot/Amount");
        _bombAmount = GetNode<Label>("RightSlots/GrenadeSlot/Amount");
        _skillAmount = GetNode<Label>("RightSlots/MagicSlot/Amount");
        _bowProgress = CreateProgressCover("BowSlot");
        _bombProgress = CreateProgressCover("GrenadeSlot");
        _skillProgress = CreateProgressCover("MagicSlot");
        _bowAmount.ZIndex = _bombAmount.ZIndex = _skillAmount.ZIndex = 2;

        _player = GetNode<PlayerController>(PlayerPath);
        _melee = _player.GetNode<MeleeAttackController>("CombatMount/MeleeAttack");
        _player.HealthChanged += OnHealthChanged;
        _player.MoveSpeedChanged += OnMoveSpeedChanged;
        _player.ArrowAmmoChanged += OnArrowAmmoChanged;
        _player.GrenadeAmmoChanged += OnGrenadeAmmoChanged;
        _melee.StatsChanged += OnMeleeStatsChanged;
        OnHealthChanged(_player.CurrentHealth, _player.MaxHealth);
        OnArrowAmmoChanged(_player.ArrowAmmo, _player.MaxArrowAmmo);
        OnGrenadeAmmoChanged(_player.GrenadeAmmo, _player.MaxGrenadeAmmo);
        OnMoveSpeedChanged(_player.MoveSpeed);
        OnMeleeStatsChanged(_melee.Damage, _melee.AttackCooldown);

        _gameManager = GetNode<GameManager>("/root/GameManager");
        _gameManager.RemainingTimeChanged += OnRemainingTimeChanged;
        _gameManager.CoinsChanged += OnCoinsChanged;
        _gameManager.MagicParticlesChanged += OnMagicParticlesChanged;
        _gameManager.GemsChanged += OnGemsChanged;
        _gameManager.StateChanged += OnGameStateChanged;
        UpdateHubVisibility();
        OnRemainingTimeChanged(_gameManager.RemainingTimeSeconds);
        OnCoinsChanged(_gameManager.CurrentCoins);
        OnMagicParticlesChanged(_gameManager.CurrentMagicParticles);
        OnGemsChanged(_gameManager.CurrentGems);
        RefreshInteractionSlots();
    }

    public override void _Process(double delta) => RefreshInteractionSlots();

    public void RefreshInteractionSlots()
    {
        if (_player is null || _gameManager is null) return;
        if (!IsInstanceValid(_tech)) _tech = GetTree().GetFirstNodeInGroup(TechSystem.TechSystemGroup) as TechSystem;
        bool bow = _tech is not null && _tech.RuntimeStats.ArrowCapacity > 0;
        bool bomb = _tech is not null && _tech.RuntimeStats.GrenadeCapacity > 0;
        _bowIcon.Visible = _bowAmount.Visible = bow;
        _bombIcon.Visible = _bombAmount.Visible = bomb;
        _bowAmount.Text = _player.ArrowAmmo.ToString();
        _bombAmount.Text = _player.GrenadeAmmo.ToString();
        UpdateProgressCover(_bowProgress, bow && _player.ArrowAmmo < _player.MaxArrowAmmo, 1 - _player.ArrowRefillProgress);
        UpdateProgressCover(_bombProgress, bomb && _player.GrenadeAmmo < _player.MaxGrenadeAmmo, 1 - _player.GrenadeRefillProgress);
        TechDefinition? selected = _tech?.GetSelectedDefinition("active_skill");
        bool skill = selected is not null && selected.ActiveSkill != ActiveSkillKind.None &&
            selected.ActiveSkill == _player.Combat.SelectedSkill;
        _skillIcon.Visible = _skillAmount.Visible = skill;
        UpdateProgressCover(_skillProgress, skill, _player.Combat.SkillCooldownFraction);
        if (!skill) { _skillIcon.Texture = null; return; }
        var node = _tech!.GetNodeById(_tech.GetSelectedId("active_skill"));
        _skillIcon.Texture = node?.GetNodeOrNull<TextureRect>("Icon")?.Texture ?? selected!.Icon;
        float cost = _player.Combat.EnergyCost(selected!.ActiveSkill);
        _skillAmount.Text = cost > 0 ? Mathf.Max(0, Mathf.FloorToInt((float)_gameManager.RemainingTimeSeconds / cost)).ToString() : "∞";
    }
    private ColorRect CreateProgressCover(string slot)
    {
        var cover = new ColorRect { Name = "CooldownCover", Color = new Color(0.25f, 0.65f, 1f, 0.28f),
            Position = new Vector2(14, 15), Size = new Vector2(82, 100), ZIndex = 1,
            MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        GetNode<Control>("RightSlots/" + slot).AddChild(cover);
        return cover;
    }
    private static void UpdateProgressCover(ColorRect cover, bool enabled, float remaining)
    {
        float height = 100 * Mathf.Clamp(remaining, 0, 1);
        cover.Visible = enabled && height > 0.1f;
        cover.Position = new Vector2(14, 115 - height);
        cover.Size = new Vector2(82, height);
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_gameManager))
        {
            _gameManager.RemainingTimeChanged -= OnRemainingTimeChanged;
            _gameManager.CoinsChanged -= OnCoinsChanged;
            _gameManager.MagicParticlesChanged -= OnMagicParticlesChanged;
            _gameManager.GemsChanged -= OnGemsChanged;
            _gameManager.StateChanged -= OnGameStateChanged;
        }
        if (IsInstanceValid(_player))
        {
            _player.HealthChanged -= OnHealthChanged;
            _player.ArrowAmmoChanged -= OnArrowAmmoChanged;
            _player.GrenadeAmmoChanged -= OnGrenadeAmmoChanged;
            _player.MoveSpeedChanged -= OnMoveSpeedChanged;
        }
        if (IsInstanceValid(_melee)) _melee.StatsChanged -= OnMeleeStatsChanged;
    }

    private void OnHealthChanged(float currentHealth, float maximumHealth)
    {
        _healthLabel.Text = $"HP: {currentHealth:0} / {maximumHealth:0}";
        _healthValue.Text = $"{currentHealth:0} / {maximumHealth:0}";
        SetBarFill(_healthFillMask, currentHealth, maximumHealth);
    }

    private static void SetBarFill(Control mask, float current, float maximum)
    {
        float ratio = maximum > 0f ? Mathf.Clamp(current / maximum, 0f, 1f) : 0f;
        mask.Size = new Vector2(BarWidth * ratio, BarHeight);
    }

    private void OnRemainingTimeChanged(double remainingSeconds)
    {
        int totalSeconds = Mathf.Max(0, Mathf.CeilToInt(remainingSeconds));
        string timeText = $"{totalSeconds / 60:00}:{totalSeconds % 60:00}";
        _remainingTimeLabel.Text = $"能量 / 剩余时间: {timeText}";
        _timeValue.Text = timeText;
        SetBarFill(_timeFillMask, (float)remainingSeconds, (float)_gameManager.RoundDurationSeconds);
    }

    private void OnCoinsChanged(int value)
    {
        _coinLabel.Text = $"金币: {value}";
        _coinAmount.Text = value.ToString();
    }

    private void OnMagicParticlesChanged(int value)
    {
        _magicParticleLabel.Text = $"魔法微粒: {value}";
        _magicParticleAmount.Text = value.ToString();
    }

    private void OnGemsChanged(int value)
    {
        _gemLabel.Text = $"宝石: {value}";
        _gemAmount.Text = value.ToString();
    }
    private void OnGameStateChanged(int previousState, int currentState) => UpdateHubVisibility();

    private void UpdateHubVisibility()
    {
        bool playing = _gameManager.CurrentState == GameState.Playing;
        _leftStatus.Visible = playing;
        _rightSlots.Visible = playing;
    }

    private void OnArrowAmmoChanged(int value, int maximum) => _arrowLabel.Text = $"箭矢: {value} / {maximum}";
    private void OnGrenadeAmmoChanged(int value, int maximum) => _grenadeLabel.Text = $"炸弹: {value} / {maximum}";
    private void OnMoveSpeedChanged(float value) => _moveSpeedLabel.Text = $"移动速度: {value:0.##}";
    private void OnMeleeStatsChanged(float damage, float cooldown)
    {
        _meleeDamageLabel.Text = $"近战伤害: {damage:0.##}";
        _attackCooldownLabel.Text = $"攻击间隔: {cooldown:0.00}s";
    }
}
