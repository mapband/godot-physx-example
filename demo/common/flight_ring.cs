using Godot;

namespace GodotPhysxExample;

[GlobalClass]
public partial class FlightRing : Area3D
{
    [Signal]
    public delegate void PassedEventHandler();

    [Export]
    public Color IdleColor { get; set; } = new(1.0f, 0.75f, 0.15f);

    [Export]
    public Color PassedColor { get; set; } = new(0.25f, 0.95f, 0.35f);

    public bool IsPassed { get; private set; }

    private StandardMaterial3D? _material;

    public override void _Ready()
    {
        var mesh = GetNode<MeshInstance3D>("Mesh");
        if (mesh.GetActiveMaterial(0) is StandardMaterial3D source)
        {
            _material = source.Duplicate() as StandardMaterial3D;
            mesh.MaterialOverride = _material;
        }

        BodyEntered += OnBodyEntered;
        Paint();
    }

    private void OnBodyEntered(Node3D body)
    {
        if (IsPassed || !body.IsInGroup("aircraft"))
            return;

        IsPassed = true;
        Paint();
        EmitSignal(SignalName.Passed);
    }

    public void Reset()
    {
        IsPassed = false;
        Paint();
    }

    private void Paint()
    {
        if (_material is null)
            return;

        var color = IsPassed ? PassedColor : IdleColor;
        _material.AlbedoColor = color;
        _material.Emission = color;
    }
}
