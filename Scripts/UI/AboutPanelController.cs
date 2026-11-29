using Godot;

namespace MinerMouse.UI;

public partial class AboutPanelController : Control
{
    private Button _backButton = null!;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _backButton = GetNode<Button>("%BackButton");
        _backButton.Pressed += ClosePanel;
        Visible = false;
    }

    public override void _ExitTree() => _backButton.Pressed -= ClosePanel;

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (Visible && inputEvent.IsActionPressed("pause"))
        {
            ClosePanel();
            GetViewport().SetInputAsHandled();
        }
    }

    public void OpenPanel() => Visible = true;
    public void ClosePanel() => Visible = false;
}
