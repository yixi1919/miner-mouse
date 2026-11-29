using Godot;
using MinerMouse.Autoload;
using MinerMouse.Combat;
using MinerMouse.Upgrades;
using MinerMouse.Weapons;

namespace MinerMouse.Player;

public partial class PlayerDropEffects : Node2D
{
    [Export] public float EffectDurationSeconds {get;set;}=10f;
    [Export] public float EnergyRestored {get;set;}=10f;
    [Export] public float HealthRestoredRatio {get;set;}=0.2f;
    [Export] public float ShieldAmount {get;set;}=30f;
    [Export] public float LifeStealRatio {get;set;}=0.1f;
    [Export] public float FireRadius {get;set;}=90f;
    [Export] public float FireDamage {get;set;}=10f;
    private PlayerController _player=null!;
    private float _stimulant,_attackSpeed,_shieldTime,_invincibleDash,_lifeSteal,_fire,_fireTick;
    public float ShieldRemaining {get;private set;}
    public float MoveSpeedMultiplier=>_stimulant>0f?1.5f:1f;
    public float AttackSpeedMultiplier=>Mathf.Max(_stimulant>0f?1.5f:1f,_attackSpeed>0f?1.5f:1f);
    public bool InvincibleDashActive=>_invincibleDash>0f;
    public bool LifeStealActive=>_lifeSteal>0f;
    public override void _Ready()=>_player=GetParent<PlayerController>();
    public void ResetEffects()
    {
        _stimulant=_attackSpeed=_shieldTime=_invincibleDash=_lifeSteal=_fire=_fireTick=0f; ShieldRemaining=0f;
        QueueRedraw();
    }
    public void ApplyItem(UpgradeType type)
    {
        switch(type)
        {
            case UpgradeType.EnergyPotion: GetNode<GameManager>("/root/GameManager").RestoreEnergy(EnergyRestored);break;
            case UpgradeType.HealthPack:_player.Heal(_player.MaxHealth*HealthRestoredRatio);break;
            case UpgradeType.Shield:ShieldRemaining=ShieldAmount;_shieldTime=EffectDurationSeconds;break;
            case UpgradeType.AttackSpeedBuff:_attackSpeed=EffectDurationSeconds;break;
            case UpgradeType.Stimulant:_player.LoseHealthFraction(0.2f);_stimulant=EffectDurationSeconds;break;
            case UpgradeType.InvincibleDashUnlock:_invincibleDash=EffectDurationSeconds;break;
            case UpgradeType.LifeSteal:_lifeSteal=EffectDurationSeconds;break;
            case UpgradeType.SpinningFire:_fire=EffectDurationSeconds;_fireTick=0f;break;
            case UpgradeType.ArrowTower:_player.Combat.SpawnTower();break;
        }
        QueueRedraw();
    }
    public float AbsorbDamage(float amount)
    {
        float absorbed=Mathf.Min(ShieldRemaining,amount);ShieldRemaining-=absorbed;return amount-absorbed;
    }
    public void OnAttackDamage(float dealt) {if (LifeStealActive && dealt>0f)_player.Heal(dealt*LifeStealRatio);}
    public override void _PhysicsProcess(double delta)
    {
        float dt=(float)delta;
        _stimulant=Mathf.Max(0f,_stimulant-dt);_attackSpeed=Mathf.Max(0f,_attackSpeed-dt);
        _shieldTime=Mathf.Max(0f,_shieldTime-dt);_invincibleDash=Mathf.Max(0f,_invincibleDash-dt);
        _lifeSteal=Mathf.Max(0f,_lifeSteal-dt);_fire=Mathf.Max(0f,_fire-dt);
        if (_shieldTime<=0f)ShieldRemaining=0f;
        if (_fire>0f && _player.IsAlive)
        {
            _fireTick-=dt;
            if (_fireTick<=0f)
            {
                _fireTick+=0.5f;
                AttackDamageRules.Area(this,new CircleShape2D {Radius=FireRadius},GlobalTransform,FireDamage,AttackKind.Fire,_player,true);
            }
        }
        QueueRedraw();
    }
    public override void _Draw()
    {
        if (ShieldRemaining>0f)DrawCircle(new Vector2(0,-35),30,new Color(0.4f,0.7f,1f,0.4f),false,3f);
        if (_fire>0f)
        {
            float angle=(float)Time.GetTicksMsec()/200f;
            DrawCircle(Vector2.FromAngle(angle)*FireRadius,12,Colors.OrangeRed);
            DrawCircle(Vector2.FromAngle(angle+Mathf.Pi)*FireRadius,12,Colors.OrangeRed);
        }
    }
}
