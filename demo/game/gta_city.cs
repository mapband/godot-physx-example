using Godot;
using System;
using System.Collections.Generic;

namespace GodotPhysxExample;

/// <summary>
/// C# port of the compact GTA-style city prototype. Keep behavior aligned with
/// demo/game/gta_city.gd until the C# + PhysX engine build is verified.
/// </summary>
public partial class GtaCity : Node3D
{
    private const float WalkSpeed = 7.0f;
    private const float JumpSpeed = 6.0f;
    private const float Gravity = 22.0f;
    private const float MouseSensitivity = 0.0025f;
    private const float CityOffset = 300.0f;

    private static readonly string[] Factions =
        { "Street Gang", "Police", "FBI", "Army", "Marines", "Navy SEALs" };

    private static readonly Dictionary<string, Color> FactionColors = new()
    {
        ["Street Gang"] = new(0.75f, 0.12f, 0.12f),
        ["Police"] = new(0.12f, 0.3f, 0.9f),
        ["FBI"] = new(0.08f, 0.08f, 0.12f),
        ["Army"] = new(0.32f, 0.42f, 0.22f),
        ["Marines"] = new(0.55f, 0.32f, 0.18f),
        ["Navy SEALs"] = new(0.08f, 0.22f, 0.28f),
        ["Civilian"] = new(0.65f, 0.65f, 0.7f)
    };

    private sealed class NpcData
    {
        public CharacterBody3D Node = null!;
        public string Faction = "Civilian";
        public int City;
        public Vector3 Home;
        public Vector3 Wander;
        public float Cooldown;
    }

    private sealed class RecruiterData
    {
        public string Faction = "";
        public Vector3 Position;
        public MeshInstance3D Marker = null!;
    }

    private CharacterBody3D _player = null!;
    private Camera3D _camera = null!;
    private MeshInstance3D _playerVisual = null!;
    private Label _hud = null!;
    private string _currentFaction = "Civilian";
    private int _currentCity;
    private int _wantedLevel;
    private float _gangHeat;
    private bool _gangBetrayal;
    private bool _missionActive;
    private int _missionProgress;
    private Vector3 _missionTarget;
    private float _gameClock;
    private float _yaw;
    private float _pitch;
    private bool _thirdPerson;
    private readonly List<Node3D> _cityRoots = new();
    private readonly List<NpcData> _npcs = new();
    private readonly List<RecruiterData> _recruiters = new();
    private MeshInstance3D? _missionMarker;

    public override void _Ready()
    {
        Input.MouseMode = Input.MouseModeEnum.Captured;
        BuildEnvironment();
        BuildPlayer();
        BuildCity(0, Vector3.Zero);
        BuildCity(1, new Vector3(CityOffset, 0, 0));
        BuildHud();
        SpawnFactionRecruiters();
        SpawnPopulation();
        SetCameraMode(false);
    }

    private void BuildEnvironment()
    {
        var world = new WorldEnvironment();
        var environment = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Sky,
            AmbientLightSource = Godot.Environment.AmbientSource.Sky,
            AmbientLightEnergy = 0.55f,
            TonemapMode = Godot.Environment.ToneMapper.Aces
        };
        var sky = new Sky { SkyMaterial = new ProceduralSkyMaterial() };
        environment.Sky = sky;
        world.Environment = environment;
        AddChild(world);

        var sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-48, -30, 0),
            ShadowEnabled = true,
            LightEnergy = 1.1f
        };
        AddChild(sun);
    }

    private void BuildPlayer()
    {
        _player = new CharacterBody3D
        {
            Name = "Player",
            Position = new Vector3(0, 1.1f, 12)
        };
        var capsule = new CapsuleShape3D { Radius = 0.38f, Height = 1.8f };
        _player.AddChild(new CollisionShape3D { Shape = capsule });

        var mesh = new CapsuleMesh { Radius = 0.38f, Height = 1.8f };
        _playerVisual = new MeshInstance3D { Mesh = mesh };
        _player.AddChild(_playerVisual);

        _camera = new Camera3D
        {
            Position = new Vector3(0, 0.65f, 0),
            Current = true
        };
        _player.AddChild(_camera);
        AddChild(_player);
    }

    private void BuildCity(int cityId, Vector3 origin)
    {
        var root = new Node3D
        {
            Name = cityId == 0 ? "HarborCity" : "DesertCounty",
            Position = origin
        };
        AddChild(root);
        _cityRoots.Add(root);

        _ = Box(root, new Vector3(0, -0.5f, 0), new Vector3(180, 1, 180),
            new Color(0.22f, 0.28f, 0.22f), true).Name = "Ground";
        Box(root, new Vector3(0, 0.015f, 0), new Vector3(180, 0.03f, 15),
            new Color(0.09f, 0.1f, 0.11f), false);
        Box(root, new Vector3(0, 0.02f, 0), new Vector3(15, 0.04f, 180),
            new Color(0.09f, 0.1f, 0.11f), false);

        float[] coordinates = { -65, -35, 35, 65 };
        foreach (float x in coordinates)
        foreach (float z in coordinates)
        {
            float height = GD.RandfRange(8.0f, 24.0f);
            Color color = Color.FromHsv(GD.RandfRange(0.05f, 0.12f), 0.15f,
                GD.RandfRange(0.35f, 0.65f));
            Box(root, new Vector3(x, height * 0.5f, z),
                new Vector3(GD.RandfRange(12, 18), height, GD.RandfRange(12, 18)),
                color, true);
        }

        Box(root, new Vector3(-58, 2, 0), new Vector3(18, 4, 18),
            new Color(0.16f, 0.25f, 0.42f), true);
        Box(root, new Vector3(58, 2, 0), new Vector3(22, 4, 22),
            new Color(0.28f, 0.34f, 0.2f), true);
        Box(root, new Vector3(0, 1.5f, -58), new Vector3(18, 3, 18),
            new Color(0.28f, 0.28f, 0.32f), true);

        for (int i = 0; i < 12; i++)
        {
            float px = GD.RandfRange(-78, 78);
            float pz = GD.RandfRange(-78, 78);
            if (Mathf.Abs(px) < 12 || Mathf.Abs(pz) < 12)
                continue;
            Box(root, new Vector3(px, 0.8f, pz), new Vector3(1.4f, 1.6f, 1.4f),
                new Color(0.15f, 0.35f, 0.18f), false);
        }
    }

    private MeshInstance3D Box(Node3D parent, Vector3 position, Vector3 size,
        Color color, bool solid)
    {
        var box = new BoxMesh { Size = size };
        var material = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.88f };
        box.Material = material;
        var visual = new MeshInstance3D { Mesh = box, Position = position };
        parent.AddChild(visual);

        if (solid)
        {
            var body = new StaticBody3D { Position = position };
            var shape = new BoxShape3D { Size = size };
            body.AddChild(new CollisionShape3D { Shape = shape });
            parent.AddChild(body);
        }
        return visual;
    }

    private void BuildHud()
    {
        var layer = new CanvasLayer();
        AddChild(layer);

        _hud = new Label
        {
            Position = new Vector2(18, 14)
        };
        _hud.AddThemeFontSizeOverride("font_size", 17);
        _hud.AddThemeColorOverride("font_color", Colors.White);
        _hud.AddThemeColorOverride("font_outline_color", Colors.Black);
        _hud.AddThemeConstantOverride("outline_size", 5);
        layer.AddChild(_hud);

        var help = new Label
        {
            Text = "WASD move  SPACE jump  V camera  E interact  M change city  ESC mouse",
            Position = new Vector2(18, 1000)
        };
        help.AddThemeFontSizeOverride("font_size", 16);
        help.AddThemeColorOverride("font_color", Colors.White);
        help.AddThemeColorOverride("font_outline_color", Colors.Black);
        help.AddThemeConstantOverride("outline_size", 4);
        layer.AddChild(help);
    }

    private void SpawnFactionRecruiters()
    {
        (string Faction, Vector3 Position)[] locations =
        {
            ("Street Gang", new Vector3(-18, 0, 25)),
            ("Police", new Vector3(-58, 0, 0)),
            ("FBI", new Vector3(0, 0, -58)),
            ("Army", new Vector3(58, 0, 0)),
            ("Marines", new Vector3(58, 0, 12)),
            ("Navy SEALs", new Vector3(68, 0, 12))
        };

        foreach (var entry in locations)
        {
            var marker = Box(_cityRoots[0], entry.Position + new Vector3(0, 1.1f, 0),
                new Vector3(2.2f, 2.2f, 2.2f), FactionColors[entry.Faction], false);
            marker.Name = entry.Faction.Replace(" ", "") + "Recruiter";
            _recruiters.Add(new RecruiterData
            {
                Faction = entry.Faction,
                Position = entry.Position,
                Marker = marker
            });
        }
    }

    private void SpawnPopulation()
    {
        for (int cityId = 0; cityId < 2; cityId++)
        {
            for (int i = 0; i < 16; i++)
            {
                string faction = i < 4 ? "Street Gang" : i < 6 ? "Police" : "Civilian";
                var position = new Vector3(GD.RandfRange(-72, 72), 1.0f,
                    GD.RandfRange(-72, 72));
                SpawnNpc(faction, position, cityId);
            }
        }
    }

    private void SpawnNpc(string faction, Vector3 position, int cityId)
    {
        var npc = new CharacterBody3D { Name = faction.Replace(" ", "") + "NPC" };
        var capsule = new CapsuleShape3D { Radius = 0.35f, Height = 1.7f };
        npc.AddChild(new CollisionShape3D { Shape = capsule });

        var mesh = new CapsuleMesh { Radius = 0.35f, Height = 1.7f };
        var material = new StandardMaterial3D { AlbedoColor = FactionColors[faction] };
        npc.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = material });
        npc.Position = position;
        _cityRoots[cityId].AddChild(npc);

        Vector3 home = npc.GlobalPosition;
        _npcs.Add(new NpcData
        {
            Node = npc, Faction = faction, City = cityId,
            Home = home, Wander = home, Cooldown = GD.RandfRange(1, 5)
        });
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (inputEvent is InputEventMouseMotion motion &&
            Input.MouseMode == Input.MouseModeEnum.Captured)
        {
            _yaw -= motion.Relative.X * MouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - motion.Relative.Y * MouseSensitivity, -1.45f, 1.45f);
        }
        else if (inputEvent is InputEventKey key && key.Pressed && !key.Echo)
        {
            switch (key.Keycode)
            {
                case Key.V: SetCameraMode(!_thirdPerson); break;
                case Key.E: Interact(); break;
                case Key.M: ChangeCity(); break;
                case Key.Escape:
                    Input.MouseMode = Input.MouseMode == Input.MouseModeEnum.Captured
                        ? Input.MouseModeEnum.Visible : Input.MouseModeEnum.Captured;
                    break;
            }
        }
    }

    public override void _PhysicsProcess(double deltaValue)
    {
        float delta = (float)deltaValue;
        _gameClock += delta;
        _player.Rotation = new Vector3(_player.Rotation.X, _yaw, _player.Rotation.Z);
        _camera.Rotation = new Vector3(_pitch, _camera.Rotation.Y, _camera.Rotation.Z);

        float moveX = (Input.IsKeyPressed(Key.D) ? 1 : 0) -
                      (Input.IsKeyPressed(Key.A) ? 1 : 0);
        float moveZ = (Input.IsKeyPressed(Key.S) ? 1 : 0) -
                      (Input.IsKeyPressed(Key.W) ? 1 : 0);
        Vector3 inputDirection = new Vector3(moveX, 0, moveZ).Normalized();
        Vector3 direction = _player.GlobalTransform.Basis * inputDirection;
        _player.Velocity = new Vector3(direction.X * WalkSpeed,
            _player.Velocity.Y, direction.Z * WalkSpeed);

        if (_player.IsOnFloor())
            _player.Velocity = new Vector3(_player.Velocity.X,
                Input.IsKeyPressed(Key.Space) ? JumpSpeed : -0.2f, _player.Velocity.Z);
        else
            _player.Velocity += Vector3.Down * Gravity * delta;

        _player.MoveAndSlide();
        UpdateNpcs(delta);
        UpdateGangHeat(delta);

        if (_missionActive && _player.GlobalPosition.DistanceTo(_missionTarget) < 4.0f)
        {
            _missionProgress++;
            _missionActive = false;
            _wantedLevel = Math.Max(0, _wantedLevel - 1);
        }
        UpdateHud();
    }

    private void UpdateNpcs(float delta)
    {
        foreach (NpcData data in _npcs)
        {
            CharacterBody3D npc = data.Node;
            if (!GodotObject.IsInstanceValid(npc) || data.City != _currentCity)
                continue;

            bool hostile = false;
            Vector3 target = Vector3.Zero;
            if (data.Faction == "Street Gang" && _gangBetrayal && _gangHeat > 0.05f)
            {
                float distance = npc.GlobalPosition.DistanceTo(_player.GlobalPosition);
                if (_currentCity == 0 || distance < 18.0f)
                {
                    target = _player.GlobalPosition;
                    hostile = true;
                }
            }
            else if (data.Faction == "Police" && _wantedLevel > 0)
            {
                target = _player.GlobalPosition;
                hostile = true;
            }

            float pursuitRange = data.Faction == "Police" || _currentCity == 0 ? 65.0f : 18.0f;
            if (hostile && npc.GlobalPosition.DistanceTo(target) < pursuitRange)
            {
                Vector3 toward = (target - npc.GlobalPosition).Normalized();
                float speed = data.Faction == "Police" ? 5.0f : _currentCity == 0 ? 4.0f : 2.8f;
                npc.Velocity = new Vector3(toward.X * speed, npc.Velocity.Y, toward.Z * speed);
            }
            else
            {
                data.Cooldown -= delta;
                if (data.Cooldown <= 0)
                {
                    data.Wander = data.Home + new Vector3(GD.RandfRange(-12, 12), 0,
                        GD.RandfRange(-12, 12));
                    data.Cooldown = GD.RandfRange(3, 8);
                }

                Vector3 toward = data.Wander - npc.GlobalPosition;
                if (toward.Length() > 1.0f)
                {
                    Vector3 walk = toward.Normalized() * 1.5f;
                    npc.Velocity = new Vector3(walk.X, npc.Velocity.Y, walk.Z);
                }
                else
                {
                    npc.Velocity = new Vector3(
                        Mathf.MoveToward(npc.Velocity.X, 0, 3.0f * delta),
                        npc.Velocity.Y,
                        Mathf.MoveToward(npc.Velocity.Z, 0, 3.0f * delta));
                }
            }

            npc.Velocity += Vector3.Down * Gravity * delta;
            npc.MoveAndSlide();
        }
    }

    private void UpdateGangHeat(float delta)
    {
        if (_gangBetrayal && _currentCity == 0)
            _gangHeat = Mathf.Max(0, _gangHeat - delta / 240.0f);
        else if (_gangBetrayal && _currentCity == 1)
            _gangHeat = Mathf.Max(0, _gangHeat - delta / 90.0f);
    }

    private void Interact()
    {
        string nearest = "";
        float nearestDistance = 8.0f;
        foreach (RecruiterData entry in _recruiters)
        {
            float distance = _player.GlobalPosition.DistanceTo(entry.Position);
            if (distance < nearestDistance)
            {
                nearestDistance = distance;
                nearest = entry.Faction;
            }
        }

        if (nearest.Length > 0)
        {
            if (_currentFaction == nearest)
                LeaveFaction();
            else if (_currentFaction == "Civilian")
            {
                _currentFaction = nearest;
                _playerVisual.MaterialOverride = Material(FactionColors[_currentFaction]);
            }
            else
                Notify("You must leave your current faction before joining another.");
            return;
        }

        if (!_missionActive)
        {
            _missionActive = true;
            float baseX = CityOffset * _currentCity;
            _missionTarget = new Vector3(baseX + 35, 0, 35);
            _missionMarker = Box(_cityRoots[_currentCity], new Vector3(35, 1.5f, 35),
                new Vector3(2, 3, 2), Colors.Gold, false);
            Notify("Mission started: reach the gold marker.");
        }
        else
            Notify("Mission already active. Reach the gold marker.");
    }

    private void LeaveFaction()
    {
        if (_currentFaction == "Street Gang")
        {
            _gangBetrayal = true;
            _gangHeat = 1.0f;
        }
        _currentFaction = "Civilian";
        _playerVisual.MaterialOverride = Material(FactionColors["Civilian"]);
        Notify("You left the faction. Your former gang remembers the betrayal.");
    }

    private void ChangeCity()
    {
        _currentCity = 1 - _currentCity;
        _player.GlobalPosition = new Vector3(CityOffset * _currentCity, 1.2f, 12);
        _player.Velocity = Vector3.Zero;
        _yaw = 0;
        Notify(_currentCity == 1
            ? "You moved to Desert County. Gang threat reduced, but drive-bys remain possible."
            : "You moved to Harbor City. Old gang territory is dangerous again.");
    }

    private void SetCameraMode(bool thirdPerson)
    {
        _thirdPerson = thirdPerson;
        _camera.Position = thirdPerson ? new Vector3(0, 1.4f, 4.5f) : new Vector3(0, 0.65f, 0);
        _camera.Fov = thirdPerson ? 75.0f : 85.0f;
        _playerVisual.Visible = thirdPerson;
    }

    private static StandardMaterial3D Material(Color color) =>
        new() { AlbedoColor = color };

    private void Notify(string message)
    {
        if (_hud != null)
            _hud.Text = message + "\n" + _hud.Text;
    }

    private void UpdateHud()
    {
        string cityName = _currentCity == 0 ? "Harbor City" : "Desert County";
        string cameraName = _thirdPerson ? "THIRD PERSON" : "FIRST PERSON";
        string heatText = _gangBetrayal
            ? $"Gang threat: {Mathf.RoundToInt(_gangHeat * 100.0f)}%"
            : "Gang threat: none";
        string missionText = _missionActive
            ? "Mission: active — reach gold marker"
            : "Mission: none (E near a base to start)";
        _hud.Text = $"{cityName} | {cameraName} | {Time.GetTimeStringFromSystem()}\n" +
            $"Faction: {_currentFaction} | Wanted: {_wantedLevel} | {heatText}\n" +
            $"{missionText}\nWASD move • SPACE jump • V camera • E interact • M change city";
    }
}
