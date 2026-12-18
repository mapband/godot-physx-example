using Godot;

namespace GodotPhysxExample;

/// <summary>
/// Physics-synchronized platform that rotates and/or travels back and forth.
/// </summary>
public partial class MovingPlatform : AnimatableBody3D
{
    [Export] public Vector3 Spin { get; set; } = Vector3.Zero;
    [Export] public Vector3 Travel { get; set; } = Vector3.Zero;
    [Export(PropertyHint.Range, "0.5,120.0,0.1,suffix:s")]
    public float Period { get; set; } = 6.0f;

    private Transform3D _start;
    private float _time;

    public override void _Ready() => _start = Transform;

    public override void _PhysicsProcess(double delta)
    {
        float step = (float)delta;
        _time += step;
        Transform3D transform = Transform;

        if (Spin != Vector3.Zero)
        {
            Vector3 turn = Spin * step * (Mathf.Pi / 180.0f);
            transform = new Transform3D(
                transform.Basis * Basis.FromEuler(turn), transform.Origin);
        }

        if (Travel != Vector3.Zero)
        {
            float k = 0.5f - 0.5f * Mathf.Cos(Mathf.Tau * _time / Period);
            transform = new Transform3D(
                transform.Basis, _start.Origin + _start.Basis * (Travel * k));
        }

        Transform = transform;
    }
}
