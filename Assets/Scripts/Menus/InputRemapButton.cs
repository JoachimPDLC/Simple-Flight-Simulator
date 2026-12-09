using Godot;
using SFS;

[GlobalClass]
public partial class InputRemapButton : Button
{
    [Export] private string m_action = null;
    // The index of the input for the action in inputEvents
    [Export] private int m_actionEventIdx = 0;
    [Export] private InputRemapper m_inputRemapper = null;
    [Export] private InputEvent m_defaultInput;
    private InputEvent m_currentInput;

    public override void _Ready()
    {
        ToggleMode = true;
        Toggled += OnToggled;

        if (m_action == null)
        {
            SFS.Debug.PrintError("InputRemapButton: " +
                Name + " does not have a set action!");
            return;
        }
        else if (m_actionEventIdx >= InputMap.ActionGetEvents(m_action).Count)
        {
            SFS.Debug.PrintError("InputRemapButton: " +
                Name + " has an actinEventIndex of: " +
                m_actionEventIdx + " while the maximum event index for that " +
                "action is: " + InputMap.ActionGetEvents(m_action).Count);
            return;
        }
        m_defaultInput = InputMap.ActionGetEvents(m_action)[m_actionEventIdx];
        m_currentInput = m_defaultInput;

        var input = InputMap.ActionGetEvents(m_action)[m_actionEventIdx];
        Text = m_inputRemapper.GetTextForInputEvent(input);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (!ButtonPressed)      
            return;        

        if (@event.IsAction("ui_cancel"))
        {
            ButtonPressed = false;
            ReleaseFocus();
            RemoveBinding();
            return;
        }

        if (@event.IsPressed() && (@event is InputEventKey ||
            @event is InputEventMouseButton ))
        {
            var actionEventsLists = InputMap.ActionGetEvents(m_action);
            if (m_actionEventIdx > 0 && m_actionEventIdx < actionEventsLists.Count)
                InputMap.ActionEraseEvent(m_action, actionEventsLists[m_actionEventIdx]);

            InputMap.ActionAddEvent(m_action, @event);
            m_currentInput = @event;
            m_actionEventIdx = InputMap.ActionGetEvents(m_action).Count - 1;
            m_inputRemapper.OnButtonSet(this, m_currentInput);

            var input = InputMap.ActionGetEvents(m_action)[m_actionEventIdx];
            Text = m_inputRemapper.GetTextForInputEvent(input);
            ButtonPressed = false;
            ReleaseFocus();
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseButton)
        {
            if (!@event.IsEcho())
                _UnhandledInput(@event);
        }
    }

    // Handles the visual of the button
    private void OnToggled(bool toggledOn)
    {
        if (m_action == null)        
            return;

        if (toggledOn)
        {
            Text = "Awaiting Input";
            return;
        }
    }

    public void RemoveBinding()
    {
        var actionEventsLists = InputMap.ActionGetEvents(m_action);
        InputMap.ActionEraseEvent(m_action, actionEventsLists[m_actionEventIdx]);
        Text = "";
        m_currentInput = null;
        m_actionEventIdx = -1;
    }

    public void RemoveBindingIfEqual(InputEvent input)
    {
        var inputText = m_inputRemapper.GetTextForInputEvent(input);
        if (Text == inputText)            
            RemoveBinding();
    }

    public void LoadDefault()
    {
        var actionEventsLists = InputMap.ActionGetEvents(m_action);
        InputMap.ActionEraseEvent(m_action, actionEventsLists[m_actionEventIdx]);

        InputMap.ActionAddEvent(m_action, m_defaultInput);
        m_actionEventIdx = InputMap.ActionGetEvents(m_action).Count - 1;
        m_currentInput = m_defaultInput;
        ButtonPressed = false;

        var input = InputMap.ActionGetEvents(m_action)[m_actionEventIdx];
        Text = m_inputRemapper.GetTextForInputEvent(input);
        ReleaseFocus();
    }

    public void Seralize()
    {

    }

    public void Deseralize()
    {

    }
}
