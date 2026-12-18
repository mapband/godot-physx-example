using Godot;
using System.Collections.Generic;
using System.Linq;

namespace GodotPhysxExample;

/// <summary>
/// Fly-camera demo for Area3D-to-Area3D overlap detection. The mounted probe
/// reports zones entered/exited, recolors their mesh and updates the HUD.
/// </summary>
public partial class AreaZoneRig : Camera3D
{
    [Export] public float FlySpeed { get; set; } = 8.0f;
    [Export] public NodePath ProbePath { get; set; } = new();
    [Export] public NodePath StatusLabelPath { get; set; } = new();

    private static readonly Color IdleColor = new(0.25f, 0.8f, 1.0f, 0.35f);
    private static readonly Color TriggeredColor = new(1.0f, 0.25f, 0.25f, 0.6f);

    private FlyCamera _fly = null!;
    private Area3D _probe = null!;
    private Label? _label;
    private readonly List<Area3D> _inside = new();

    public override void _Ready()
    {
        _fly = new FlyCamera(this, FlySpeed);
        _probe = GetNode<Area3D>(ProbePath);
        _label = GetNodeOrNull<Label>(StatusLabelPath);
        _probe.AreaEntered += OnZoneEntered;
        _probe.AreaExited += OnZoneExited;
        UpdateLabel();
    }

    public override void _Process(double delta) => _fly.Process(delta);

    public override void _UnhandledInput(InputEvent @event)
    {
        if (_fly.HandleInput(@event))
            return;

        if (@event is InputEventKey key && key.Pressed &&
            key.Keycode == Key.Escape)
        {
            Input.MouseMode = Input.MouseModeEnum.Visible;
        }
    }

    private void OnZoneEntered(Area3D area)
    {
        GD.Print("[area_zone] entered: ", area.Name);
        if (!_inside.Contains(area))
            _inside.Add(area);

        SetZoneColor(area, TriggeredColor);
        UpdateLabel();
    }

    private void OnZoneExited(Area3D area)
    {
        GD.Print("[area_zone] exited: ", area.Name);
        _inside.Remove(area);
        SetZoneColor(area, IdleColor);
        UpdateLabel();
    }

    private void UpdateLabel()
    {
        if (_label is null)
            return;

        _label.Text = _inside.Count == 0
            ? "outside any zone"
            : $"IN ZONE: {string.Join(", ", _inside.Select(area => area.Name))}";
    }

    private static void SetZoneColor(Area3D area, Color color)
    {
        foreach (Node child in area.GetChildren())
        {
            if (child is MeshInstance3D mesh &&
                mesh.MaterialOverride is StandardMaterial3D material)
            {
                material.AlbedoColor = color;
            }
        }
    }
}
