using Godot;
using System.Collections.Generic;

namespace GodotPhysxExample;

/// <summary>Keyboard gearbox controls for a driven PhysX vehicle.</summary>
public partial class GearboxKeys : RefCounted
{
    private readonly Dictionary<Key, bool> _held = new();

    public void Update(Node3D vehicle)
    {
        vehicle.Set("clutch", Input.IsKeyPressed(Key.Shift) ? 1.0f : 0.0f);

        bool automatic = vehicle.Get("automatic_transmission").AsBool();
        bool clutchAssist = vehicle.Get("clutch_assist").AsBool();

        if (Pressed(Key.M))
        {
            if (automatic)
                TakeOver(vehicle);
            else if (clutchAssist)
                vehicle.Set("clutch_assist", false);
            else
                vehicle.Set("automatic_transmission", true);
        }

        bool up = Pressed(Key.E);
        bool down = Pressed(Key.Q);
        float clutch = vehicle.Get("clutch").AsSingle();
        automatic = vehicle.Get("automatic_transmission").AsBool();
        clutchAssist = vehicle.Get("clutch_assist").AsBool();

        if ((up || down) && (clutchAssist || clutch >= 0.5f))
        {
            if (automatic)
                TakeOver(vehicle);
            int gear = vehicle.Get("gear").AsInt();
            int gearCount = vehicle.Get("gear_ratios").AsGodotArray().Count;
            vehicle.Set("gear", Mathf.Clamp(gear + (up ? 1 : -1), 0, gearCount));
        }
    }

    private bool Pressed(Key key)
    {
        bool down = Input.IsKeyPressed(key);
        bool pressed = down && (!_held.TryGetValue(key, out bool wasHeld) || !wasHeld);
        _held[key] = down;
        return pressed;
    }

    private static void TakeOver(Node3D vehicle)
    {
        vehicle.Set("automatic_transmission", false);
        vehicle.Set("clutch_assist", true);
        int targetGear = vehicle.Call("get_target_gear").AsInt();
        vehicle.Set("gear", Mathf.Max(targetGear, 1));
    }
}
