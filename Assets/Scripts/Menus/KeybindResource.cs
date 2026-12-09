using Godot;
using Godot.Collections;

[GlobalClass]
public partial class KeybindResource : Resource
{
    [Export]
    public Dictionary<MouseButton, string> m_mouseBtnLabels { get; private set; }
        = new()
    {
        { MouseButton.Left, "Mouse left" },
        { MouseButton.Middle, "Mouse middle" },
        { MouseButton.Right, "Mouse right" },
        { MouseButton.WheelDown, "Scroll down" },
        { MouseButton.WheelUp, "Scroll up" },
    };
}
