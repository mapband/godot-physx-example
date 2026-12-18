using Godot;

namespace GodotPhysxExample;

/// <summary>
/// Headless physics smoke test. Run with:
/// godot --headless --path . res://test/cpu/physics_smoke_test.tscn
/// The selected physics backend is read from project.godot at startup.
/// </summary>
public partial class PhysicsSmokeTest : Node
{
    private const int MaxTicks = 600;
    private const float SettleEpsilon = 0.01f;
    private const float FloorTopY = 0.0f;
    private const float BoxHalf = 0.5f;
    private const float StartY = 5.0f;

    private RigidBody3D _box = null!;
    private int _ticks;
    private float _previousY = StartY;
    private float _minimumY = StartY;
    private int _settledAt = -1;
    private bool _done;

    public override void _Ready()
    {
        foreach (string arg in OS.GetCmdlineUserArgs())
        {
            if (arg.StartsWith("--engine="))
                GD.Print($"[smoke] requested engine override: {arg[9..]} (physics backend is locked at startup; set it in project.godot)");
        }

        GD.Print($"[smoke] physics/3d/physics_engine = {ProjectSettings.GetSetting("physics/3d/physics_engine", "?")}");
        var root = new Node3D { Name = "SmokeRoot" };

        var floorBody = new StaticBody3D
        {
            Position = new Vector3(0, FloorTopY - 0.5f, 0)
        };
        var floorShape = new BoxShape3D { Size = new Vector3(10, 1, 10) };
        floorBody.AddChild(new CollisionShape3D { Shape = floorShape });
        root.AddChild(floorBody);

        _box = new RigidBody3D { Position = new Vector3(0, StartY, 0) };
        var boxShape = new BoxShape3D { Size = Vector3.One * (BoxHalf * 2.0f) };
        _box.AddChild(new CollisionShape3D { Shape = boxShape });
        root.AddChild(_box);
        AddChild(root);

        _previousY = StartY;
        _minimumY = StartY;
        GD.Print($"[smoke] box y after spawn = {_box.GlobalPosition.Y:F3}");
    }

    public override void _PhysicsProcess(double delta)
    {
        if (_done)
            return;

        float y = _box.GlobalPosition.Y;
        _minimumY = Mathf.Min(_minimumY, y);
        _ticks++;

        if (_ticks <= 5 || _ticks % 60 == 0)
            GD.Print($"[smoke] tick {_ticks}  y={y:F3}");

        if (_ticks > 2 && Mathf.Abs(y - _previousY) < SettleEpsilon && y < StartY - 0.5f)
        {
            _settledAt = _ticks;
            Finish();
            return;
        }

        if (_ticks >= MaxTicks)
        {
            Finish();
            return;
        }

        _previousY = y;
    }

    private void Finish()
    {
        _done = true;
        float endY = _box.GlobalPosition.Y;
        float expectedRest = FloorTopY + BoxHalf;
        GD.Print($"[smoke] y: start={StartY:F3} min={_minimumY:F3} end={endY:F3} settled_tick={_settledAt} expected_rest~{expectedRest:F3} ticks={_ticks}");

        bool passed = true;
        if (!(endY < StartY - 1.0f))
        {
            GD.PushError("[smoke] FAIL: box did not fall");
            passed = false;
        }
        if (_settledAt < 0)
        {
            GD.PushError($"[smoke] FAIL: box never settled within {MaxTicks} ticks");
            passed = false;
        }
        else if (Mathf.Abs(endY - expectedRest) > 0.2f)
        {
            GD.PushError($"[smoke] FAIL: rest height off (got {endY:F3}, want ~{expectedRest:F3})");
            passed = false;
        }

        GD.Print($"[smoke] {(passed ? "PASS" : "FAIL")}");
        GetTree().Quit(passed ? 0 : 1);
    }
}
