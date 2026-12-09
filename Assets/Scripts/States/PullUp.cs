using Godot;

namespace SFS
{
    [GlobalClass]
    public partial class PullUp : State
    {
        [Export] private string m_approachPlayerState;
        [Export] private uint m_targetAdditionalHeight = 10000;

        public override void _Ready()
        {
            base._Ready();
        }

        public override string CheckForTransition()
        {
            if (m_plane.GetAltitude() > m_owner.m_owner.m_minimumSafeHeight)            
                return m_approachPlayerState;            
            return null;
        }

        public override void OnUpdate(double deltaTime)
        {
            Vector3 target = m_plane.GlobalPosition + new Vector3(0, m_targetAdditionalHeight, 0);

            Vector3 targetRotation = Utilities.GetRotationTo(m_plane, target);
            Utilities.TurnTowards(ref m_plane, targetRotation, target);

            if (Utilities.IsFacing(m_plane, target, 0.85f))
                m_plane.m_throttleInput = 1.0f;
        }
    }
}
