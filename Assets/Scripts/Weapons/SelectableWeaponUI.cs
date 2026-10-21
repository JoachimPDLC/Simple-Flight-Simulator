using Godot;
using System;

public abstract partial class SelectableWeaponUI : Node
{
    abstract public void OnWeaponSelected();
    abstract public void OnWeaponDeselected();
    abstract public bool Update(float delta);
}
