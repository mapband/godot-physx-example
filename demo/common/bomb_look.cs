using Godot;
using System.Threading.Tasks;

namespace GodotPhysxExample;

[GlobalClass]
public partial class BombLook : RefCounted
{
    private static StandardMaterial3D? _material;

    public static StandardMaterial3D GetMaterial()
    {
        if (_material is null)
        {
            _material = new StandardMaterial3D
            {
                AlbedoColor = new Color(0.95f, 0.3f, 0.1f),
                EmissionEnabled = true,
                Emission = new Color(0.6f, 0.15f, 0.0f)
            };
        }

        return _material;
    }

    public static SphereMesh CreateMesh(float radius)
    {
        return new SphereMesh
        {
            Radius = radius,
            Height = radius * 2.0f,
            Material = GetMaterial()
        };
    }

    // Call during scene startup to compile the bomb material's shader pipeline
    // before the first gameplay shot.
    public static async Task PrewarmAsync(Node node)
    {
        var tree = node.GetTree();
        await node.ToSignal(tree, SceneTree.SignalName.ProcessFrame);

        var camera = node.GetViewport().GetCamera3D();
        if (camera is null)
            return;

        var instance = new MeshInstance3D
        {
            Mesh = CreateMesh(0.005f),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Position = new Vector3(0, 0, -1)
        };

        camera.AddChild(instance);
        await node.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        await node.ToSignal(tree, SceneTree.SignalName.ProcessFrame);
        instance.QueueFree();
    }
}
