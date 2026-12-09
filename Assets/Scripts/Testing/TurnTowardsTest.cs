using Godot;
using System;

[GlobalClass] [Tool]
public partial class Test : Node3D
{
    [Export] Node3D first;
    [Export] Node3D second;
    [Export] bool print = false;

    public override void _Process(double delta)
    {
        if (Engine.IsEditorHint() && print)
        {
            TurnTowards();
        }
    }

    public void TurnTowards()
    {
        Vector3 targetRotation = GetRotationTo(first, second.GlobalPosition);

        float inputVal = 1;

        Godot.Vector3 error = targetRotation - first.GlobalRotation;

        Godot.Vector3 input = Vector3.Zero;

        if (Mathf.IsEqualApprox(error.X, 0))
            error.X = 0;
        if (Mathf.IsEqualApprox(error.Y, 0))
            error.Y = 0;
        if (Mathf.IsEqualApprox(error.Z, 0))
            error.Z = 0;

        // error.x < 0 : needs to pitch up : input.x needs to be < 0
        // error.x > 0 : needs to pitch down : input.x needs to be > 0
        // error.y > 0 : needs to yaw left : input.y needs to be > 0
        // error.y < 0 : needs to yaw right : input.y needs to be < 0

        // Different use case
        // error.z > 0 : needs to roll right : input.z needs to be > 0
        // error.z < 0 : needs to roll left : input.z needs to be < 0

        if (IsFacing(first, second.GlobalPosition))
        {
            if (error.X > 0)
                input.X = inputVal * error.X;
            else if (error.X < 0)
                input.X = -inputVal;
            else
                input.X = 0;


            if (error.Y > 0)
                input.Y = inputVal;
            else if (error.Y < 0)
                input.Y = -inputVal;
            else
                input.Y = 0;
        }
        else
        {
            input.X = -inputVal * error.X;
        }
        GD.Print(error);
    }

    public bool IsFacing(Node3D source, Vector3 target)
    {
        Vector3 diff = source.GlobalPosition.DirectionTo(target);
        if (source.GlobalTransform.Basis.Z.Normalized().Dot(diff) > 0)
            return true;
        return false;
    }
    public Vector3 GetRotationTo(Node3D from, Vector3 to)
    {
        // Make sure the node isn't right on top of the "to" position,
        // as this causes problems with the LookingAt() func.
        if (from.GlobalPosition.X == to.X && from.GlobalPosition.Z == to.Z)
            to.X += 5;

        Transform3D newTransform = from.Transform.LookingAt(to, null, true);
        Vector3 targetRotation = newTransform.Basis.GetEuler();
        return targetRotation;
    }
}


