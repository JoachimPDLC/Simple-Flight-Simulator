using Godot;
using System.Collections.Generic;

[Tool, GlobalClass]
public partial class DrawDebug : Node
{
    private Stack<MeshInstance3D> m_spheres = new();

    public static DrawDebug Singleton => 
        ((SceneTree)Engine.GetMainLoop()).Root.GetNode("/root/DrawDebug") as DrawDebug;

    // A lifetime of 0 or less will create a sphere that will never dissapear.
    public async void DrawSphere(Vector3 position,
        Godot.Color color, float lifetime = 0, float radius = 1.0f)
    {
        if (radius <= 0)
        {
            SFS.Debug.PrintWarning("DrawDebug::DrawSphere: radius <= 0!");
            return;
        }

        MeshInstance3D instance = new MeshInstance3D();
        m_spheres.Push(instance);
        AddChild(instance);

        SphereMesh newSphere = new SphereMesh();
        newSphere.Radius = radius;
        newSphere.Height = radius * 2;
        instance.Mesh = newSphere;
        instance.GlobalPosition = position;

        StandardMaterial3D newMaterial = new StandardMaterial3D();
        newMaterial.ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded;
        newMaterial.AlbedoColor = color;
        newMaterial.BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled;
        newMaterial.DisableAmbientLight = true;
        newMaterial.DisableFog = true;

        instance.MaterialOverride = newMaterial;

        if (lifetime > 0)
        {
            await ToSignal(GetTree().CreateTimer(lifetime), SceneTreeTimer.SignalName.Timeout);
            instance.QueueFree();
        }
    }

    public async void DrawLine(Vector3 start, Vector3 end, Godot.Color color, float lifetime = 0)
    {
        ImmediateMesh mesh = new();
        mesh.SurfaceBegin(Mesh.PrimitiveType.LineStrip);
        mesh.SurfaceAddVertex(start);
        mesh.SurfaceAddVertex(end);
        mesh.SurfaceSetColor(color);
        mesh.SurfaceEnd();

        if (lifetime > 0)
        {
            await ToSignal(GetTree().CreateTimer(lifetime), SceneTreeTimer.SignalName.Timeout);
            mesh.ClearSurfaces();
        }
    }

    public void Clear()
    {
        while (m_spheres.Count > 0)
        {
            var meshInstance = m_spheres.Pop();
            if (IsInstanceValid(meshInstance))
                meshInstance.QueueFree();
        }
    }

    public override void _ExitTree()
    {
        while (m_spheres.Count > 0)
        {
            m_spheres.Pop().Free();
        }
    }
}
