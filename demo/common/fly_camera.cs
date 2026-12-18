using Godot;

namespace GodotPhysxExample;

/// <summary>
/// Shared free-fly camera behavior for demos. Compose this helper with a
/// Camera3D and delegate Process and HandleInput from the owning scene.
/// WASD flies, Space/Ctrl moves vertically, Shift speeds up, and holding
/// the right mouse button enables mouse look.
/// </summary>
public partial class FlyCamera : RefCounted
{
    public Camera3D Camera { get; }
    public float Yaw { get; private set; }
    public float Pitch { get; private set; }
    public float Speed { get; set; } = 8.0f;
    public float FastMultiplier { get; set; } = 3.0f;
    public float MouseSensitivity { get; set; } = 0.0025f;

    public FlyCamera(Camera3D camera, float speed = 8.0f)
    {
        Camera = camera;
        Speed = speed;
        Yaw = camera.Rotation.Y;
        Pitch = camera.Rotation.X;
    }

    public void Process(double delta)
    {
        Vector3 movement = Vector3.Zero;

        if (Input.IsKeyPressed(Key.W)) movement.Z -= 1.0f;
        if (Input.IsKeyPressed(Key.S)) movement.Z += 1.0f;
        if (Input.IsKeyPressed(Key.A)) movement.X -= 1.0f;
        if (Input.IsKeyPressed(Key.D)) movement.X += 1.0f;
        if (Input.IsKeyPressed(Key.Space)) movement.Y += 1.0f;
        if (Input.IsKeyPressed(Key.Ctrl)) movement.Y -= 1.0f;

        float currentSpeed = Speed *
            (Input.IsKeyPressed(Key.Shift) ? FastMultiplier : 1.0f);

        Camera.Rotation = new Vector3(Pitch, Yaw, 0.0f);
        if (movement != Vector3.Zero)
        {
            Vector3 direction = (Camera.Transform.Basis * movement).Normalized();
            Camera.Position += direction * currentSpeed * (float)delta;
        }
    }

    /// <summary>
    /// Returns true when the event belongs to the RMB-look mechanic, allowing
    /// the owning scene to keep handling its own unrelated input.
    /// </summary>
    public bool HandleInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton mouseButton &&
            mouseButton.ButtonIndex == MouseButton.Right)
        {
            Input.MouseMode = mouseButton.Pressed
                ? Input.MouseModeEnum.Captured
                : Input.MouseModeEnum.Visible;
            return true;
        }

        if (@event is InputEventMouseMotion motion &&
            Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            Yaw -= motion.Relative.X * MouseSensitivity;
            Pitch = Mathf.Clamp(
                Pitch - motion.Relative.Y * MouseSensitivity,
                -1.5f,
                1.5f);
            return true;
        }

        return false;
    }
}
