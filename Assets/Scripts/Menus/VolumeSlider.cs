using Godot;
using System;

[GlobalClass]
public partial class VolumeSlider : HSlider
{
    [Flags] enum AudioBuses : int
    {
        Master = 0,
        Sounds = 1,
        Music = 2,
    }

    [Export] Label m_audioValueLabel = null;
    [Export] AudioBuses m_audioBus;

    public override void _Ready()
    {
        DragEnded += OnDragEnded;
        MinValue = 0;
        MaxValue = 1;
        Step = 0.001;
    }

    private void OnDragEnded(bool valueChanged)
    {
        if (!valueChanged)
            return;

        AudioServer.SetBusVolumeDb((int)m_audioBus, (float)Mathf.LinearToDb(Value));
    
        if (m_audioValueLabel != null)
        {
            m_audioValueLabel.Text = (Value * 100).ToString();
        }
    }
}
