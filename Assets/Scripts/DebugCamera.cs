using Godot;
using SFS;

[GlobalClass]
public partial class DebugCamera : Node3D
{
    [Export] private float m_mouseScale = 0.005f;
    [Export] private bool m_disableInput = true;
    [Export] private float kInputCutoff = 0.1f;
    [Export] private float kRotationLerpWeight = 0.1f;
    private float m_movementSpeed;
    [Export] private float kStartingSpeed = 50f;
    [Export] private float kMinSpeed = 1f;
    [Export] private float kMaxSpeed = 100f;
    [Export] private float kSpeedChange = 5f;
    [Export] private Camera3D m_camera3D = null;
    private Camera3D m_playerCamera = null;
    private PlayerController m_playerController;

    private Vector3 m_rotationInput = Vector3.Zero;
    private Vector3 m_directionInput = Vector3.Zero;

    [Export] private float kMaxVerticalAngleDeg = 80f;
    private float kMaxVerticalAngleRad;

    public bool m_isEnabled { get; private set; } = false;

    [Export] private Timer m_mouseInputReset;

    private Node3D m_nodeAttachedTo = null;
    private Vector3 m_attachedPosition = Vector3.Zero;

    public override void _Ready()
    {
        m_playerCamera = GetTree().GetFirstNodeInGroup("Camera") as Camera3D;

        m_playerController = 
            GetTree().GetFirstNodeInGroup("PlayerController") as PlayerController;
        SetProcessInput(false);
        m_movementSpeed = kStartingSpeed;
        m_mouseInputReset.Timeout += OnMouseResetTimeout;
        kMaxVerticalAngleRad = Mathf.DegToRad(kMaxVerticalAngleDeg);
    }

    public void EnterDebugCamera()
    {
        if (m_isEnabled)
            return;

        GlobalPosition = m_playerCamera.GlobalPosition;
        Vector3 rotation = GlobalRotation;
        rotation.Y = m_playerCamera.GlobalRotation.Y;        
        GlobalRotation = rotation;
        m_camera3D.Rotation = Vector3.Zero;
        m_camera3D.MakeCurrent();
        m_disableInput = false;
        m_playerController.m_controlDisabledOverride = true;
        m_playerController.SetProcessInput(false);
        SetProcessInput(true);
        ProcessMode = ProcessModeEnum.Always;
        m_isEnabled = true;
    }

    public void ExitDebugCamera()
    {
        if (!m_isEnabled)
            return;

        m_playerCamera.MakeCurrent();
        m_disableInput = true;
        m_playerController.m_controlDisabledOverride = false;
        m_playerController.SetProcessInput(true);
        SetProcessInput(false);
        ProcessMode = ProcessModeEnum.Disabled;
        m_isEnabled = false;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (m_disableInput ||
            Input.MouseMode != Input.MouseModeEnum.Captured)
        {
            return;
        }

        if (@event is InputEventMouseMotion)
        {
            InputEventMouseMotion mouseEvent = @event as InputEventMouseMotion;
            Vector3 newRotation = Vector3.Zero;

            newRotation.Y = mouseEvent.Relative.X * m_mouseScale;
            newRotation.X = mouseEvent.Relative.Y * m_mouseScale;
            m_rotationInput = newRotation;
            m_mouseInputReset.Start();
        }

        if (@event is InputEventMouseButton)
        {
            InputEventMouseButton mouseButtonEvent = @event as InputEventMouseButton;
            switch (mouseButtonEvent.ButtonIndex)
            {
                case MouseButton.WheelUp:
                    ChangeMovementSpeed(kSpeedChange); break;                    
                case MouseButton.WheelDown:
                    ChangeMovementSpeed(-kSpeedChange); break;
                default:                    
                    break;          
            }
        }

        if (@event is InputEventKey)
        {
            InputEventKey keyEvent = @event as InputEventKey;
            m_directionInput = Vector3.Zero;
            if (Input.IsActionPressed("FreeCamForward")) // w
                m_directionInput += Vector3.Forward;
            if (Input.IsActionPressed("FreeCamBackward")) // s
                m_directionInput += Vector3.Back;
            if (Input.IsActionPressed("FreeCamLeft")) // a
                m_directionInput += Vector3.Left;
            if (Input.IsActionPressed("FreeCamRight")) // d
                m_directionInput += Vector3.Right;
            if (Input.IsActionPressed("FreeCamDown")) // ctrl
                m_directionInput += Vector3.Down;
            if (Input.IsActionPressed("FreeCamUp")) // space
                m_directionInput += Vector3.Up;
        }
    }

    public override void _Process(double delta)
    {
        if (!m_isEnabled)
            return;
        
        m_playerController.m_controlDisabledOverride = true;

        float inputRotationWeight = 1f - Mathf.Exp(-kRotationLerpWeight * (float)delta);

        RotateY(-m_rotationInput.Y * inputRotationWeight);
        m_camera3D.RotateX(-m_rotationInput.X * inputRotationWeight);

        Vector3 rotation = m_camera3D.Rotation;
        rotation.X = Mathf.Clamp(rotation.X, -kMaxVerticalAngleRad, kMaxVerticalAngleRad);
        m_camera3D.Rotation = rotation;

        HandleAttachement();
    }

    public override void _PhysicsProcess(double delta)
    {
        Vector3 directionalInput = Vector3.Zero;
        directionalInput.X = m_directionInput.X;
        directionalInput.Z = m_directionInput.Z;

        if (IsAttached())
        {
            m_attachedPosition += GlobalTransform.Basis.Z *
                directionalInput.Z * m_movementSpeed;
            m_attachedPosition += GlobalTransform.Basis.X *
                directionalInput.X * m_movementSpeed;
        }
        else
            Translate(directionalInput * m_movementSpeed);

        Vector3 verticalDirectionInput = Vector3.Zero;
        verticalDirectionInput.Y = m_directionInput.Y;

        if (IsAttached())
            m_attachedPosition += verticalDirectionInput * m_movementSpeed;
        else
            GlobalTranslate(verticalDirectionInput * m_movementSpeed);
    }

    private void ChangeMovementSpeed(float changeAmount)
    {
        m_movementSpeed += changeAmount;
        m_movementSpeed = Mathf.Clamp(m_movementSpeed, kMinSpeed, kMaxSpeed);
    }

    private void OnMouseResetTimeout()
    {
        m_rotationInput = Vector3.Zero;
    }

    // When attached, the freeCam will act as if it is a child of 
    // the attached node, using the attached node's position
    // as it's base position. All input will affect m_attachedPosition
    // instead of position
    public void AttachTo(Node3D nodeToAttachTo)
    {
        m_nodeAttachedTo = nodeToAttachTo;
        LookAt(nodeToAttachTo.GlobalPosition);
        m_attachedPosition = Vector3.Zero;
        Position = Vector3.Zero;
        GlobalPosition = nodeToAttachTo.GlobalPosition;
    }

    public void Detach()
    {
        if (IsAttached())
            m_nodeAttachedTo = null;
    }

    private void HandleAttachement()
    {
        if (!IsAttached())
            return;

        if (m_nodeAttachedTo == null || !IsInstanceValid(m_nodeAttachedTo))
        {
            Detach();
            return;
        }    

        GlobalPosition = m_nodeAttachedTo.GlobalPosition + m_attachedPosition;
    }

    public bool IsAttached()
    {
        return m_nodeAttachedTo != null;
    }

    public void LookAtAttachedNode()
    {
        if (IsAttached())
        {
            LookAt(m_nodeAttachedTo.GlobalPosition);
            m_camera3D.Rotation = Vector3.Zero;
        }
    }
}
