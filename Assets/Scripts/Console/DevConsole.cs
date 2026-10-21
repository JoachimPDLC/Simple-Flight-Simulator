using Godot;
using SFS;
using System;
using System.Collections.Generic;
using System.Reflection;

// Unfortunately this class isn't completely divorced from
// the game since it needs to be able to stop player input.
// This is also due to my input handling being not very good.
// (I use the Input global outside of the _UnhandledInput() function
// which requries me to have a boolean to block input, instead
// of being able to rely on the base godot input blocking.)
[GlobalClass]
public partial class DevConsole : CanvasLayer
{
    [Export] private MarginContainer m_container;
    [Export] private RichTextLabel m_label;
    [Export] private LineEdit m_lineEdit;
    [Export] private DevConsoleCommands m_commands;

    private List<string> m_history = new();
    private int m_historyIndex = kStartingHistoryIndex;
    private const int kStartingHistoryIndex = -1;

    private Expression m_expression = new();
    Input.MouseModeEnum m_preConsoleMouseModeEnum;

    private PlayerController m_playerController;

    // Autocomplete
    private List<string> m_autocompleteMethods = new();
    private int m_autocompleteIndex = 0;
    private bool m_wasLastInputAutocomplete = false;
    private List<string> m_prevAutocompleteMatches = new();
    [Export] private int kMatchDistanceCutoff = 10;

    public override void _Ready()
    {
        Debug.Assert(m_label != null, "RichTextLabel for dev console is null!");
        Debug.Assert(m_lineEdit != null, "LineEdit for dev console is null!");
        Debug.Assert(m_container != null, "MarginContainer for dev console is null!");
        m_lineEdit.TextSubmitted += OnSubmission;
        m_lineEdit.FocusExited += OnFocusExited;
        ProcessMode = ProcessModeEnum.Always;
        m_playerController = GetTree().GetFirstNodeInGroup("PlayerController") as PlayerController;
        Debug.Assert(m_playerController != null, "DevConsole could not find player controller!");
        m_container.Hide();

        m_lineEdit.TextChanged += OnTextChanged;

        // Get all methods in the devConsoleCommands class.
        Type t = typeof(DevConsoleCommands);
        var methodList = t.GetMethods(
                             BindingFlags.NonPublic |
                             BindingFlags.Instance |
                             BindingFlags.DeclaredOnly);

        foreach (var method in methodList)
        {
            m_autocompleteMethods.Add(method.Name);
        }
    }

    // I'm unsure if I want the game to handle turning off and on the
    // dev-console or for the dev-console itself
    // to handle input separate from the game.
    public override void _Input(InputEvent @event)
    {
        if (!(@event is InputEventKey))
            return;

        if (@event.IsActionPressed("DevConsole"))
        {
            if (m_container.Visible)
                OnConsoleExited();
            else
                OnConsoleEntered();
        }

        else if(m_container.Visible && m_lineEdit.HasFocus())
        {
            if (@event.IsActionPressed("Autocomplete"))
            {
                AutoComplete(m_lineEdit.Text);
                m_wasLastInputAutocomplete = true;
            }

            if (m_history.Count > 0)
            {
                if (@event.IsActionPressed("ui_up"))
                {
                    if (m_historyIndex < m_history.Count)
                    {
                        ++m_historyIndex;
                        HistoryUpdated();
                    }
                }
                else if (@event.IsActionPressed("ui_down"))
                {
                    if (m_historyIndex > -1)
                    {
                        --m_historyIndex;
                        HistoryUpdated();
                    }
                }
            }
        }
    }

    private void HistoryUpdated()
    {
        if (m_historyIndex <= -1)
        {
            m_historyIndex = -1;
            m_lineEdit.Text = "";
            m_lineEdit.GrabFocus();
            return;
        }

        if (m_historyIndex >= m_history.Count)        
            m_historyIndex = m_history.Count - 1;        

        m_lineEdit.Text = m_history[m_historyIndex];
        m_lineEdit.GrabFocus();        
        m_lineEdit.CaretColumn = m_lineEdit.Text.Length;
    }

    private async void OnConsoleEntered()
    {
        m_preConsoleMouseModeEnum = Input.MouseMode;
        Input.MouseMode = Input.MouseModeEnum.Visible;
        m_container.Show();
        m_lineEdit.Text = "";
        m_playerController.m_controlDisabledOverride = true;

        // Need to grab focus next frame, or else
        // the input to open the console will be entered
        // to the lineEdit.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        m_lineEdit.GrabFocus();
    }

    private void OnConsoleExited()
    {
        m_historyIndex = kStartingHistoryIndex;
        m_lineEdit.Text = "";
        m_lineEdit.ReleaseFocus();
        m_container.Hide();
        Input.MouseMode = m_preConsoleMouseModeEnum;
        m_playerController.m_controlDisabledOverride = false;
    }

    private void OnSubmission(string submission)
    {
        m_history.Insert(0, submission);
        m_historyIndex = kStartingHistoryIndex;

        m_lineEdit.Text = "";
        Error error = m_expression.Parse(submission);
        if (error != Error.Ok)
        {
            m_label.AppendText("[color=red] " + m_expression.GetErrorText() + "[/color]\n");
            return;
        }
        // The expression is executed with the devCommands node 
        // as the base instance, since this devConsole class
        // is not tightly tied to the game while the 
        // devCommands class is. I also don't want to give
        // access to this class since users can easily break the 
        // devConsole.
        Variant result = m_expression.Execute([], m_commands);
        if (m_expression.HasExecuteFailed())
        {
            m_label.AppendText("[color=red]" + m_expression.GetErrorText() + "[/color]\n");
            return;
        }
        // No errors, so print submission
        m_label.AddText(submission + '\n' + result.ToString() + '\n');        
        m_lineEdit.GrabFocus();
        GlobalSettings.sUsedCheats = true;
    }

    private void OnFocusExited()
    {
        m_historyIndex = kStartingHistoryIndex;
    }

    public void Print(string textToPrint)
    {
        m_label.AddText(textToPrint + '\n');
    }

    private void AutoComplete(string textToMatch)
    {
        List<string> matches = new();
        Dictionary<string, int> matchDistance = new();

        if (m_wasLastInputAutocomplete)
            matches = m_prevAutocompleteMatches;
        else if (textToMatch.Length == 0)
            matches = m_autocompleteMethods;
        else
        {
            // We need to search for matches!

            foreach (string method in m_autocompleteMethods)
            {              
                if (method.StartsWith(textToMatch, StringComparison.OrdinalIgnoreCase))
                {
                    matches.Add(method);
                    matchDistance[method] = 0;
                    continue;
                }

                matchDistance[method] = Utilities.Levenshtein(textToMatch, method);

                if (matchDistance[method] <= kMatchDistanceCutoff)                
                    matches.Add(method);                
            }

            // Sort the matches so that the smallest distance is first.
            matches.Sort((first, second) => 
            {
                if (matchDistance[first] > matchDistance[second])
                    return 1;
                if (matchDistance[first] < matchDistance[second])
                    return -1;
                else 
                    return 0;
            });
        }

        m_prevAutocompleteMatches = matches;

        if (matches.Count == 0)        
            return;

        if (m_wasLastInputAutocomplete)
        {
            ++m_autocompleteIndex;
            if (m_autocompleteIndex == matches.Count)
                m_autocompleteIndex = 0;
        }
        else
            m_autocompleteIndex = 0;

        m_lineEdit.Text = matches[m_autocompleteIndex] + "()";
        m_lineEdit.CaretColumn = m_lineEdit.Text.Length;
    }

    private void OnTextChanged(string newText)
    {
        m_wasLastInputAutocomplete = false;
    }
}
