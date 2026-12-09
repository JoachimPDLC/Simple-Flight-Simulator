using Godot;
using Godot.Collections;
using SFS;

[GlobalClass]
public partial class InputRemapper : Node
{
    [Export] public KeybindResource m_kbResource { get; private set; }
    [Export] private Array<InputRemapButton> m_inputRemapButtons = new();

    public void OnButtonSet(InputRemapButton buttonSet, InputEvent input)
    {
        string inputText = GetTextForInputEvent(input);
        foreach (var button in m_inputRemapButtons)
        {
            if (button == buttonSet)
                continue;

            if (button.Text == inputText)
                button.RemoveBinding();
        }
    }

    public void LoadDefaults()
    {
        foreach (var button in m_inputRemapButtons)
        {
            button.LoadDefault();
        }
    }

    public string GetTextForInputEvent(InputEvent input)
    {
        if (input is InputEventKey inputKey)
        {
            var label = DisplayServer.KeyboardGetLabelFromPhysical(inputKey.PhysicalKeycode);
            return OS.GetKeycodeString(label);
        }

        if (input is InputEventMouseButton inputMouseButton)
        {
            MouseButton btn = inputMouseButton.ButtonIndex;
            Debug.Assert(m_kbResource.m_mouseBtnLabels.ContainsKey(btn),
                "InputRemapper does not contain a string for mouse button index: " + btn);
            return m_kbResource.m_mouseBtnLabels[btn];
        }

        Debug.PrintWarning("Getting text for non-handled InputEvent type!");
        return "Unhandled InputEvent type";
    }
}
