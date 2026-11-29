using System.Collections.Generic;
using Godot;
using MinerMouse.Autoload;
using MinerMouse.Core;

namespace MinerMouse.UI;

public partial class SettingsPanelController : Control
{
    private static readonly Dictionary<string, string> ActionLabels = new()
    {
        ["move_up"] = "向上移动",
        ["move_down"] = "向下移动",
        ["move_left"] = "向左移动",
        ["move_right"] = "向右移动",
        ["active_skill"] = "主动技能",
        ["melee_attack"] = "近战攻击",
        ["shoot_arrow"] = "发射箭矢",
        ["throw_grenade"] = "放置 / 投掷炸弹",
        ["toggle_upgrade_panel"] = "金币升级",
        ["pause"] = "暂停"
    };

    [Signal]
    public delegate void ClosedEventHandler();

    private HSlider _masterSlider = null!;
    private HSlider _musicSlider = null!;
    private HSlider _sfxSlider = null!;
    private Label _masterValue = null!;
    private Label _musicValue = null!;
    private Label _sfxValue = null!;
    private CheckBox _fullscreenCheckBox = null!;
    private CheckBox _techTreeZoomInvertCheckBox = null!;
    private Button _applyButton = null!;
    private Button _gameTabButton = null!;
    private Button _audioTabButton = null!;
    private Button _bindingsTabButton = null!;
    private TabContainer _tabs = null!;
    private GridContainer _bindingRows = null!;
    private Label _captureHint = null!;
    private SaveManager _saveManager = null!;
    private readonly Dictionary<(string Action, BindingDeviceKind Device), Button> _bindingButtons = new();
    private Dictionary<string, ActionBindingSaveData> _pendingBindings = new();
    private string? _capturingAction;
    private BindingDeviceKind _capturingDevice;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        _saveManager = GetNode<SaveManager>("/root/SaveManager");
        _masterSlider = GetNode<HSlider>("%MasterSlider");
        _musicSlider = GetNode<HSlider>("%MusicSlider");
        _sfxSlider = GetNode<HSlider>("%SfxSlider");
        _masterValue = GetNode<Label>("%MasterValue");
        _musicValue = GetNode<Label>("%MusicValue");
        _sfxValue = GetNode<Label>("%SfxValue");
        _fullscreenCheckBox = GetNode<CheckBox>("%FullscreenCheckBox");
        _techTreeZoomInvertCheckBox = GetNode<CheckBox>("%TechTreeZoomInvertCheckBox");
        ApplySquareCheckBoxIcons(_fullscreenCheckBox);
        ApplySquareCheckBoxIcons(_techTreeZoomInvertCheckBox);
        _applyButton = GetNode<Button>("%ApplyButton");
        _gameTabButton = GetNode<Button>("%GameTabButton");
        _audioTabButton = GetNode<Button>("%AudioTabButton");
        _bindingsTabButton = GetNode<Button>("%BindingsTabButton");
        _tabs = GetNode<TabContainer>("%Tabs");
        _bindingRows = GetNode<GridContainer>("%BindingRows");
        _captureHint = GetNode<Label>("%CaptureHint");

        BuildBindingRows();
        _masterSlider.ValueChanged += OnMasterChanged;
        _musicSlider.ValueChanged += OnMusicChanged;
        _sfxSlider.ValueChanged += OnSfxChanged;
        _applyButton.Pressed += ApplyAndClose;
        _gameTabButton.Pressed += ShowGamePage;
        _audioTabButton.Pressed += ShowAudioPage;
        _bindingsTabButton.Pressed += ShowBindingsPage;
        Visible = false;
    }

    private static void ApplySquareCheckBoxIcons(CheckBox checkBox)
    {
        checkBox.AddThemeIconOverride("unchecked",
            CreateSquareTexture("res://Art/UI/设置页面/可勾选 不勾.png"));
        checkBox.AddThemeIconOverride("checked",
            CreateSquareTexture("res://Art/UI/设置页面/可勾选 打勾.png"));
    }

    private static Texture2D CreateSquareTexture(string path)
    {
        Texture2D sourceTexture = GD.Load<Texture2D>(path);
        Image image = sourceTexture.GetImage();
        image.Resize(39, 39, Image.Interpolation.Lanczos);
        return ImageTexture.CreateFromImage(image);
    }

    public override void _ExitTree()
    {
        _masterSlider.ValueChanged -= OnMasterChanged;
        _musicSlider.ValueChanged -= OnMusicChanged;
        _sfxSlider.ValueChanged -= OnSfxChanged;
        _applyButton.Pressed -= ApplyAndClose;
        _gameTabButton.Pressed -= ShowGamePage;
        _audioTabButton.Pressed -= ShowAudioPage;
        _bindingsTabButton.Pressed -= ShowBindingsPage;
    }

    public void OpenPanel()
    {
        SettingsSaveData settings = _saveManager.Data.Settings;
        _masterSlider.Value = settings.MasterVolume * 100f;
        _musicSlider.Value = settings.MusicVolume * 100f;
        _sfxSlider.Value = settings.SfxVolume * 100f;
        _fullscreenCheckBox.ButtonPressed = settings.Fullscreen;
        _techTreeZoomInvertCheckBox.ButtonPressed = settings.TechTreeZoomInverted;
        _pendingBindings = InputBindingUtility.CloneBindings(settings.InputBindings);
        foreach (string action in InputBindingUtility.SupportedActions)
        {
            if (_pendingBindings.ContainsKey(action))
            {
                continue;
            }

            _pendingBindings[action] = new ActionBindingSaveData
            {
                KeyboardMouse = InputBindingUtility.ReadCurrentBinding(action, BindingDeviceKind.KeyboardMouse),
                Gamepad = InputBindingUtility.ReadCurrentBinding(action, BindingDeviceKind.Gamepad)
            };
        }
        _capturingAction = null;
        _captureHint.Text = "点击绑定按钮，然后按下新的键、鼠标按钮或手柄输入。";
        RefreshValueLabels();
        RefreshBindingButtons();
        ShowGamePage();
        Visible = true;
    }

    public void ApplyAndClose()
    {
        _saveManager.SaveSettings(new SettingsSaveData
        {
            MasterVolume = (float)_masterSlider.Value / 100f,
            MusicVolume = (float)_musicSlider.Value / 100f,
            SfxVolume = (float)_sfxSlider.Value / 100f,
            Fullscreen = _fullscreenCheckBox.ButtonPressed,
            TechTreeZoomInverted = _techTreeZoomInvertCheckBox.ButtonPressed,
            InputBindings = InputBindingUtility.CloneBindings(_pendingBindings)
        });
        _capturingAction = null;
        Visible = false;
        EmitSignal(SignalName.Closed);
    }

    public override void _Input(InputEvent inputEvent)
    {
        if (!Visible || _capturingAction is null ||
            !InputBindingUtility.TryCreateBinding(inputEvent, _capturingDevice, out InputBindingSaveData? binding))
        {
            return;
        }

        ActionBindingSaveData actionBindings = _pendingBindings[_capturingAction];
        if (_capturingDevice == BindingDeviceKind.KeyboardMouse)
        {
            actionBindings.KeyboardMouse = binding;
        }
        else
        {
            actionBindings.Gamepad = binding;
        }

        _capturingAction = null;
        _captureHint.Text = "绑定已更新，点击“应用并关闭”后保存。";
        RefreshBindingButtons();
        GetViewport().SetInputAsHandled();
    }

    public void BeginRebind(string action, BindingDeviceKind deviceKind)
    {
        if (!_pendingBindings.ContainsKey(action))
        {
            return;
        }

        _capturingAction = action;
        _capturingDevice = deviceKind;
        string deviceText = deviceKind == BindingDeviceKind.KeyboardMouse ? "键盘或鼠标" : "手柄按钮或摇杆方向";
        _captureHint.Text = $"正在绑定【{ActionLabels[action]}】：请按下{deviceText}…";
        RefreshBindingButtons();
    }

    public Button? GetBindingButton(string action, BindingDeviceKind deviceKind)
    {
        return _bindingButtons.GetValueOrDefault((action, deviceKind));
    }

    private void OnMasterChanged(double value) => RefreshValueLabels();
    private void OnMusicChanged(double value) => RefreshValueLabels();
    private void OnSfxChanged(double value) => RefreshValueLabels();

    private void ShowGamePage() => SelectPage(1);
    private void ShowAudioPage() => SelectPage(0);
    private void ShowBindingsPage() => SelectPage(2);

    private void SelectPage(int index)
    {
        _tabs.CurrentTab = index;
        SetTabStyle(_gameTabButton, index == 1);
        SetTabStyle(_audioTabButton, index == 0);
        SetTabStyle(_bindingsTabButton, index == 2);
    }

    private static void SetTabStyle(Button button, bool selected)
    {
        string texturePath = selected
            ? "res://Art/UI/设置页面/侧栏 选中.png"
            : "res://Art/UI/设置页面/侧栏 未选中.png";
        StyleBoxTexture style = new() { Texture = GD.Load<Texture2D>(texturePath) };
        style.TextureMarginLeft = 18;
        style.TextureMarginTop = 14;
        style.TextureMarginRight = 18;
        style.TextureMarginBottom = 14;
        button.AddThemeStyleboxOverride("normal", style);
    }

    private void RefreshValueLabels()
    {
        _masterValue.Text = $"{Mathf.RoundToInt(_masterSlider.Value)}%";
        _musicValue.Text = $"{Mathf.RoundToInt(_musicSlider.Value)}%";
        _sfxValue.Text = $"{Mathf.RoundToInt(_sfxSlider.Value)}%";
    }

    private void BuildBindingRows()
    {
        foreach (string action in InputBindingUtility.SupportedActions)
        {
            var label = new Label
            {
                Text = ActionLabels[action],
                CustomMinimumSize = new Vector2(130f, 38f),
                VerticalAlignment = VerticalAlignment.Center
            };
            var keyboardMouseButton = new Button { CustomMinimumSize = new Vector2(190f, 38f) };
            var gamepadButton = new Button { CustomMinimumSize = new Vector2(190f, 38f) };
            ApplyBindingButtonTextColors(keyboardMouseButton);
            ApplyBindingButtonTextColors(gamepadButton);
            string capturedAction = action;
            keyboardMouseButton.Pressed += () => BeginRebind(capturedAction, BindingDeviceKind.KeyboardMouse);
            gamepadButton.Pressed += () => BeginRebind(capturedAction, BindingDeviceKind.Gamepad);
            _bindingRows.AddChild(label);
            _bindingRows.AddChild(keyboardMouseButton);
            _bindingRows.AddChild(gamepadButton);
            _bindingButtons[(action, BindingDeviceKind.KeyboardMouse)] = keyboardMouseButton;
            _bindingButtons[(action, BindingDeviceKind.Gamepad)] = gamepadButton;
        }
    }

    private static void ApplyBindingButtonTextColors(Button button)
    {
        Color white = Colors.White;
        button.AddThemeColorOverride("font_color", white);
        button.AddThemeColorOverride("font_hover_color", white);
        button.AddThemeColorOverride("font_pressed_color", white);
        button.AddThemeColorOverride("font_focus_color", white);
        button.AddThemeColorOverride("font_hover_pressed_color", white);
        button.AddThemeColorOverride("font_disabled_color", white);
    }

    private void RefreshBindingButtons()
    {
        foreach (string action in InputBindingUtility.SupportedActions)
        {
            ActionBindingSaveData binding = _pendingBindings[action];
            foreach (BindingDeviceKind deviceKind in System.Enum.GetValues<BindingDeviceKind>())
            {
                Button button = _bindingButtons[(action, deviceKind)];
                bool capturing = _capturingAction == action && _capturingDevice == deviceKind;
                InputBindingSaveData? value = deviceKind == BindingDeviceKind.KeyboardMouse
                    ? binding.KeyboardMouse
                    : binding.Gamepad;
                button.Text = capturing ? "等待输入…" : InputBindingUtility.FormatBinding(value);
            }
        }
    }
}
