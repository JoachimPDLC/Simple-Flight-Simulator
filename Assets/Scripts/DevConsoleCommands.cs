using Godot;
using SFS;

// Class that hold all commands used in the dev console.
// While the DevConsole should be mostly game-independent,
// this class is heavily tied to the game itself.
// It inherits from Node since it will probably want access
// to the node tree.
[GlobalClass]
public partial class DevConsoleCommands : Node
{
    private DebugCamera m_debugCamera;
    private SFS.Plane m_player;
    private bool m_playerIsFrozen = false;
    private float m_playerMinSpeed = 0;
    private float m_playerMaxSpeed = 0;
    private float m_playerStallSpeed = 0;

    public override void _Ready()
    {
        base._Ready();
        m_debugCamera = GetTree().GetFirstNodeInGroup("DebugCamera") as DebugCamera;
        if (m_debugCamera == null)
            Debug.PrintError("DevConsoleCommands could not find debug camera!");
        m_player = GetTree().GetFirstNodeInGroup("Player") as SFS.Plane;
        if (m_player == null)
            Debug.PrintError("DevConsoleCommands could not find player plane!");
    }

    private void Reload()
    {        
        GetTree().ReloadCurrentScene();
    }

    private void Quit()
    {
        GetTree().Quit();
    }

    private string Hello()
    {
        GD.Print("Hello!");
        return "Hello!";
    }

    private void Pause()
    {
        GetTree().Paused = !GetTree().Paused;
    }

    private void Pause(bool value)
    {
        GetTree().Paused = value;
    }

    private void PlayerInput(bool enabled)
    {
        m_player.m_controller.m_controlDisabledOverride = enabled;
    }

    private void FreeCam()
    {
        if (m_debugCamera.m_isEnabled)
            m_debugCamera.ExitDebugCamera();
        else
            m_debugCamera.EnterDebugCamera();
    }

    private string PrintSpecIDs()
    {
        Godot.Collections.Array<Node> nodes = GetTree().GetNodesInGroup("Spectateable");
        string text = "";
        foreach (Node node in nodes)
        {
            text += node.Name + " | " + 
                node.SceneFilePath + " | " + node.ToString() + '\n';
        }
        return text;
    }

    private string AttachFreeCamToFirstNode()
    {
        Godot.Collections.Array<Node> nodes = GetTree().GetNodesInGroup("Spectateable");
        foreach (Node node in nodes)
        {
            if (node != m_player)
                return AttachFreeCam(node.GetInstanceId().ToString());
        }
        return "";
    }

    private string AttachFreeCam(string nodeId)
    {
        if (!ulong.TryParse(nodeId, out ulong ID))
            return "Id string not parsable to a ulong!.\n";

        GodotObject foundObject = InstanceFromId(ID);
        if (foundObject == null)
            return "Found no GodotObject with Id: " + nodeId + '\n';

        Node3D foundNode = foundObject as Node3D;
        if (foundNode == null)
            return "Found GodotObject with Id: " + nodeId +
                " was not a Node3D1\n";

        m_debugCamera.AttachTo(foundNode);
        return "Successfully attached free cam to: " 
            + foundNode.Name + " | " + foundNode.SceneFilePath +
            " | " + foundNode.ToString() + '\n';
    }

    private void DetachFreeCam()
    {
        m_debugCamera.Detach();
    }

    private void FreeCamLookAtAttachedNode()
    {
        m_debugCamera.LookAtAttachedNode();
    }

    private void SetTimeScale(float timescale)
    {
        Engine.TimeScale = timescale;
    }

    private void FreezePlayer()
    {
        m_player.ToggleFreeze();
    }

    private void T()
    {
        FreezePlayer();
        FreeCam();
        AttachFreeCamToFirstNode();
        FreeCamLookAtAttachedNode();
    }
}
