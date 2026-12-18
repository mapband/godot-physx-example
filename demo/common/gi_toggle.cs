using Godot;

namespace GodotPhysxExample;

/// <summary>Toggle a scene's PXTGI node with G and display its state.</summary>
public partial class GiToggle : Node
{
    [Export] public NodePath GiPath { get; set; } = new("../GI");

    private Node3D? _gi;
    private Label _label = null!;

    public override void _Ready()
    {
        _gi = GetNodeOrNull<Node3D>(GiPath);
        var hud = new CanvasLayer { Layer = 10 };
        _label = new Label();
        _label.SetAnchorsAndOffsetsPreset(
            Control.LayoutPreset.TopRight,
            Control.LayoutPresetMode.KeepSize,
            16);
        _label.GrowHorizontal = Control.GrowDirection.Begin;
        _label.AddThemeColorOverride("font_outline_color", Colors.Black);
        _label.AddThemeConstantOverride("outline_size", 6);
        hud.AddChild(_label);
        AddChild(hud);
        UpdateLabel();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_gi is null || @event is not InputEventKey key ||
            !key.Pressed || key.Echo || key.Keycode != Key.G)
            return;

        _gi.Visible = !_gi.Visible;
        UpdateLabel();
        GetViewport().SetInputAsHandled();
    }

    private void UpdateLabel() =>
        _label.Text = $"GI: {(_gi is not null && _gi.Visible ? "PXTGI" : "off")} [G]";
}
