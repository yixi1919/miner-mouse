using Godot;
using System;
using System.Linq;
using System.Threading.Tasks;
using MinerMouse.Rendering;
using MinerMouse.Player;
using MinerMouse.World;
using MinerMouse.Combat;
using MinerMouse.UI;
using MinerMouse.Upgrades;
namespace MinerMouse.Tests;
public partial class CombatUiFeedbackTest : Node2D
{
    private int _checks;
    private void Check(bool ok,string message){if(!ok)throw new Exception(message);_checks++;}
    private async Task Wait(float seconds)=>await ToSignal(GetTree().CreateTimer(seconds),SceneTreeTimer.SignalName.Timeout);
    private T Spawn<T>(string path,Vector2 position)where T:Node2D
    {var n=GD.Load<PackedScene>(path).Instantiate<T>();n.Position=position;AddChild(n);return n;}
    public override async void _Ready()
    {
        await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        try
        {
            var player=Spawn<PlayerController>("res://Scenes/Gameplay/Player.tscn",new Vector2(-1000,0));
            player.SetPhysicsProcess(false);player.Combat.SetPhysicsProcess(false);
            player.ApplyUpgradeStats(new UpgradeRuntimeStats { MaximumHealth=100, MaximumStamina=30 });
            var wall=Spawn<FlowRock>("res://Scenes/Gameplay/Stone/Scene1/LargeStoneWall.tscn",new Vector2(300,300));
            var gold=Spawn<FlowRock>("res://Scenes/Gameplay/Stone/Scene1/LargeGoldBoulder.tscn",new Vector2(700,300));
            Check(wall.HitSquash==0.08f && gold.HitSquash==0.08f,"Large resource hit squash too strong.");
            Check(wall.GetNode<Sprite2D>("Sprite2D").Scale.IsEqualApprox(Vector2.One*1.26f),"Wall art not reduced to 80%.");
            Check(((RectangleShape2D)wall.GetNode<CollisionShape2D>("CollisionShape2D").Shape).Size.IsEqualApprox(new Vector2(182.4f,124.8f)),"Wall collision not reduced to 80%.");
            AttackDamageRules.Hit(wall,10,AttackKind.Pickaxe,player);
            var normal=GetChildren().OfType<DamagePopup>().Last();
            Check(normal.Amount==10 && normal.TextColor==Colors.White,"Normal popup missing or wrong.");
            AttackDamageRules.Hit(gold,15,AttackKind.Pickaxe,player,true);
            var critical=GetChildren().OfType<DamagePopup>().Last();
            Check(critical.Amount==15 && critical.TextColor.G>0.8f && critical.TextColor.B<0.2f,"Critical popup not yellow.");
            var smallCritical=DamagePopup.Spawn(wall,0.4f,new Color(1,0.83f,0.15f),true);
            Check(smallCritical.Amount==0 && smallCritical.TextColor==Colors.White && smallCritical.GetChildren().OfType<Label>().Single().Text=="0",
                "Sub-half damage must show a white zero even on a critical hit.");
            var rounded=DamagePopup.Spawn(wall,1.5f,Colors.White);
            Check(rounded.Amount==2 && rounded.GetChildren().OfType<Label>().Single().Text=="2","Damage popup must round half upward to an integer.");
            var grass=Spawn<GrassClump>("res://Scenes/Gameplay/Grass/Scene1/GrassA.tscn",new Vector2(1000,300));
            AttackDamageRules.Hit(grass,1000,AttackKind.Pickaxe,player);
            Check(GetChildren().OfType<DamagePopup>().Last().Amount==12,"Popup should show actual lost HP, not overkill.");
            player.TakeDamage(new DamageInfo(5,player.Position,Vector2.Zero,null));
            var red=GetChildren().OfType<DamagePopup>().Last();
            Check(red.TextColor.R==1 && red.TextColor.G<0.3f,"Player popup not red.");
            var vignette=player.GetNode<PlayerDamageVignette>("DamageVignette");
            Check(vignette.IsActive,"Player damage vignette missing.");
            var cell=GD.Load<PackedScene>("res://Scenes/UI/TechNode.tscn").Instantiate<TechNodeController>();
            cell.Position=new Vector2(1200,700);cell.Scale=Vector2.One*0.5f;AddChild(cell);
            Vector2 rest=cell.Scale;
            cell.EmitSignal(Control.SignalName.MouseEntered);await Wait(0.18f);
            Check(cell.Scale.IsEqualApprox(rest*1.07f),"Hover scale missing.");
            cell.EmitSignal(Control.SignalName.MouseExited);await Wait(0.18f);
            Check(cell.Scale.IsEqualApprox(rest) && Mathf.IsZeroApprox(cell.Rotation),"Hover exit did not restore transform.");
            cell._GuiInput(new InputEventMouseButton {Pressed=true,ButtonIndex=MouseButton.Left});
            var flash=(ShaderMaterial)cell.GetNode<TextureRect>("Icon").Material;
            Check(Mathf.IsZeroApprox(flash.GetShaderParameter("flash").AsSingle()),"Failed upgrade must not flash white.");
            await Wait(0.04f);Check(cell.Scale.X<rest.X,"Click compression missing.");
            await Wait(0.34f);Check(cell.Scale.IsEqualApprox(rest),"Click scale accumulated.");
            Check(Mathf.IsZeroApprox(flash.GetShaderParameter("flash").AsSingle()),"Click white flash did not clear.");
            cell.EmitSignal(Control.SignalName.MouseEntered);await Wait(0.18f);cell.Hide();
            Check(cell.Scale.IsEqualApprox(rest) && Mathf.IsZeroApprox(cell.Rotation),"Hidden cell retained interaction transform.");
            await Wait(0.8f);
            Check(!GetChildren().OfType<DamagePopup>().Any() && !vignette.IsActive,"Transient feedback did not clear.");
            GD.Print($"COMBAT_UI_FEEDBACK_TEST_PASSED ({_checks} checks)");GetTree().Quit();
        }
        catch(Exception error){GD.PushError(error.ToString());GetTree().Quit(1);}
    }
}

