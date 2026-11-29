using System;
using System.Collections.Generic;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Economy;
using MinerMouse.Upgrades;

namespace MinerMouse.UI;

public partial class UpgradePanelController : Control
{
    [Signal] public delegate void ClosedEventHandler();
    private static readonly StringName ToggleUpgradePanelAction = "toggle_upgrade_panel";
    private readonly List<(Label Value, Func<UpgradeRuntimeStats, string> Format)> _statRows = new();
    private readonly List<(Label Value, CurrencyType Currency)> _currencyRows = new();
    private GameManager _gameManager = null!;
    private UpgradeProgress _upgradeProgress = null!;
    private VBoxContainer _leftRows = null!;
    private VBoxContainer _rightRows = null!;
    private Button _closeButton = null!;
    private GameState _returnState = GameState.Playing;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _gameManager = GetNode<GameManager>("/root/GameManager");
        _upgradeProgress = GetNode<UpgradeProgress>("/root/UpgradeProgress");
        _leftRows = GetNode<VBoxContainer>("%LeftRows");
        _rightRows = GetNode<VBoxContainer>("%RightRows");
        _closeButton = GetNode<Button>("%CloseButton");
        BuildRows();
        _closeButton.Pressed += ClosePanel;
        _upgradeProgress.LevelChanged += OnLevelChanged;
        _gameManager.CurrencyChanged += OnCurrencyChanged;
        Visible = false;
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_closeButton)) _closeButton.Pressed -= ClosePanel;
        if (IsInstanceValid(_upgradeProgress)) _upgradeProgress.LevelChanged -= OnLevelChanged;
        if (IsInstanceValid(_gameManager)) _gameManager.CurrencyChanged -= OnCurrencyChanged;
    }

    public override void _Process(double delta)
    {
        if (!Input.IsActionJustPressed(ToggleUpgradePanelAction)) return;
        if (Visible) ClosePanel();
        else if (_gameManager.CurrentState == GameState.Playing) OpenPanel();
    }

    public void OpenPanel() { _returnState = GameState.Playing; OpenInternal(); }
    public void OpenFromPreparation() { _returnState = GameState.Preparing; OpenInternal(); }

    private void OpenInternal()
    {
        RefreshRows();
        Visible = true;
        _gameManager.SetState(GameState.Paused);
        GetTree().Paused = true;
    }

    public void ClosePanel()
    {
        Visible = false;
        _gameManager.SetState(_returnState);
        GetTree().Paused = _returnState != GameState.Playing;
        EmitSignal(SignalName.Closed);
    }

    private void BuildRows()
    {
        AddStat("最大生命", s => Number(s.MaximumHealth));
        AddStat("回血速率", s => $"{Number(s.HealthRegenerationPerSecond)}/秒");
        AddStat("能量上限", s => $"{Number(s.MaximumStamina)}秒");
        AddStat("伤害减免", s => Percent(s.DamageReduction));
        AddStat("近战伤害", s => Number(s.MeleeDamage));
        AddStat("近战攻速", s => $"{Number(s.MeleeAttacksPerSecond)}次/秒");
        AddStat("击退力", s => Number(s.KnockbackForce));
        AddStat("护甲穿透", s => Percent(s.ArmorPenetration));
        AddStat("近战暴击率", s => Percent(s.MeleeCriticalChance));
        AddStat("暴击伤害", s => Percent(s.CriticalDamageMultiplier));
        AddStat("冲刺的冷却", s => $"{Number(s.DashCooldownSeconds)}秒");
        AddStat("冲刺", s => s.DashUnlocked ? "已解锁" : "未解锁");
        AddStat("无敌冲刺道具", s => s.InvincibleDashUnlocked ? "已解锁，拾取后生效" : "未解锁");
        AddStat("移动速度", s => Number(s.MoveSpeed));
        AddStat("同伴", s => s.CompanionCount.ToString());
        AddStat("弓箭上限", s => s.ArrowCapacity.ToString());
        AddStat("弓箭伤害", s => Number(s.ArrowDamage));
        AddStat("弓箭穿透", s => s.ArrowPierce.ToString());
        AddStat("手雷上限", s => s.GrenadeCapacity.ToString());
        AddStat("手雷伤害", s => Number(s.GrenadeDamage));
        AddCurrency("钱币", CurrencyType.Coin);
        AddCurrency("宝石", CurrencyType.Gem);
        AddCurrency("魔法微粒", CurrencyType.MagicParticle);
        RefreshRows();
    }

    private void AddStat(string name, Func<UpgradeRuntimeStats, string> formatter)
    {
        VBoxContainer target = _statRows.Count < 11 ? _leftRows : _rightRows;
        _statRows.Add((AddRow(target, name), formatter));
    }

    private void AddCurrency(string name, CurrencyType currency) =>
        _currencyRows.Add((AddRow(_rightRows, name), currency));

    private static Label AddRow(VBoxContainer target, string name)
    {
        var row = new HBoxContainer { CustomMinimumSize = new Vector2(0f, 42f) };
        row.AddThemeConstantOverride("separation", 4);
        var iconSpace = new Control { CustomMinimumSize = new Vector2(70f, 0f), MouseFilter = MouseFilterEnum.Ignore };
        var nameLabel = new Label
        {
            Text = name, CustomMinimumSize = new Vector2(130f, 0f),
            VerticalAlignment = VerticalAlignment.Center
        };
        nameLabel.AddThemeFontSizeOverride("font_size", 22);
        nameLabel.AddThemeColorOverride("font_color", new Color("24170f"));
        var valueLabel = new Label
        {
            CustomMinimumSize = new Vector2(80f, 0f), HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        valueLabel.AddThemeFontSizeOverride("font_size", 22);
        valueLabel.AddThemeColorOverride("font_color", new Color("24170f"));
        row.AddChild(iconSpace);
        row.AddChild(nameLabel);
        row.AddChild(valueLabel);
        target.AddChild(row);
        return valueLabel;
    }

    private void RefreshRows()
    {
        UpgradeRuntimeStats stats = GetTree().GetFirstNodeInGroup(TechSystem.TechSystemGroup) is TechSystem tech
            ? tech.RuntimeStats : _upgradeProgress.CalculateStats();
        foreach ((Label value, Func<UpgradeRuntimeStats, string> format) in _statRows) value.Text = format(stats);
        foreach ((Label value, CurrencyType currency) in _currencyRows) value.Text = _gameManager.GetCurrency(currency).ToString();
    }

    private void OnLevelChanged(int upgradeType, int level) => RefreshRows();
    private void OnCurrencyChanged(int currencyType, int amount) => RefreshRows();
    private static string Number(float value) => value.ToString("0.##");
    private static string Percent(float value) => $"{value * 100f:0.##}%";
}
