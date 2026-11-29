using Godot;
using MinerMouse.Enemies;

namespace MinerMouse.UI;

public partial class BossHealthBarController : Control
{
    [Export]
    public NodePath BossPath { get; set; } = "../../Boss";

    private BossBase _boss = null!;
    private Label _nameLabel = null!;
    private ProgressBar _healthBar = null!;

    public override void _Ready()
    {
        _boss = GetNode<BossBase>(BossPath);
        _nameLabel = GetNode<Label>("%BossName");
        _healthBar = GetNode<ProgressBar>("%HealthBar");
        _nameLabel.Text = _boss.Config?.DisplayName ?? _boss.Name;
        _healthBar.MaxValue = _boss.MaxHealth;
        _healthBar.Value = _boss.CurrentHealth;
        _boss.FightStarted += OnFightStarted;
        _boss.HealthChanged += OnHealthChanged;
        _boss.Died += OnBossDied;
        Visible = _boss.FightActive;
    }

    public override void _ExitTree()
    {
        if (!IsInstanceValid(_boss))
        {
            return;
        }
        _boss.FightStarted -= OnFightStarted;
        _boss.HealthChanged -= OnHealthChanged;
        _boss.Died -= OnBossDied;
    }

    private void OnFightStarted()
    {
        Visible = true;
    }

    private void OnHealthChanged(float currentHealth, float maximumHealth)
    {
        _healthBar.MaxValue = maximumHealth;
        _healthBar.Value = currentHealth;
    }

    private void OnBossDied()
    {
        Visible = false;
    }
}
