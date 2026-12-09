using Godot;
using System.Collections.Generic;
using System.Drawing;

namespace SFS
{
    [GlobalClass]
    public partial class ApproachPlayer : State
    {
        [Export] private int m_slowdownDistance;
        [Export] private int m_brakeDistance;
        [Export] private int m_transitionRange;

        [Export] private string m_dogFightState;
        [Export] private string m_dodgeMissileState;
        [Export] private string m_PullUpState;
        [Export] RayCast3D m_rayCast;
        [Export] private float m_pointArrivalDist;
        [Export] private bool drawPoints = false;
        private NavPointGen m_navPointGen;
        private List<Godot.Vector3> m_path = new();
        private Vector3 m_checkPassedPos;
        private Node3D m_checkIfPassedNode;
        

        public override void _Ready()
        {
            base._Ready();
            m_navPointGen = GetTree().GetFirstNodeInGroup("NavPointGen") as NavPointGen;
            Debug.Assert(m_navPointGen != null, "Approach player state could not find NavPointGen!");
            m_checkIfPassedNode = new Node3D();
            GetTree().Root.AddChild(m_checkIfPassedNode);
        }

        public override string CheckForTransition()
        {
            if (m_plane.GetAltitude() < m_owner.m_owner.m_minimumDangerHeight)
                return m_PullUpState;

            foreach (Missile missile in m_plane.GetTrackingMissiles())
            {
                if (m_plane.GlobalPosition.DistanceTo(missile.GlobalPosition) < m_owner.m_owner.m_missileCareDistance)
                    return m_dodgeMissileState;
            }
                
            if (m_plane.GlobalPosition.DistanceTo(m_playerPlane.GlobalPosition) <= m_transitionRange)
            {
                if (CanSeePlayer())
                    return m_dogFightState;
            }
            return null;
        }

        public override void OnUpdate(double deltaTime)
        {
            Vector3 pos = m_plane.GlobalPosition;
            Vector3 targetPos = m_playerPlane.GlobalPosition;

            if (!CanSeePlayer())
            {
                if (m_path.Count <= 0)
                {
                    m_path = m_navPointGen.GetFlightPath(pos, targetPos);
                    ShortenPath();
                    //DrawDebug.Singleton.Clear();
                    m_checkPassedPos = pos;
                }

                Debug.Assert(m_path.Count > 0, "m_path.Count == 0!");

                // The path is in reverse,
                // so the end of the path is the start.
                if (pos.DistanceTo(m_path[^1]) <
                    m_pointArrivalDist)
                {
                    m_path.RemoveAt(m_path.Count - 1);
                    m_checkPassedPos = pos;          
                }

                if (m_path.Count > 0)
                    targetPos = m_path[^1];                
            }
            else
            {
                m_path.Clear();
            }

            Vector3 targetRotation = Utilities.GetRotationTo(m_plane, targetPos);

            //DrawDebug.Singleton.DrawSphere(pos + (targetRotation.Normalized() * 150), Colors.OrangeRed, 0.05f, 10);

            Utilities.TurnTowards(ref m_plane, targetRotation, targetPos);

            float distance = pos.DistanceTo(targetPos);
            if (distance > m_slowdownDistance)
                m_plane.m_throttleInput = 1;
            else if (distance < m_brakeDistance)
                m_plane.m_throttleInput = -1;
            else
                m_plane.m_throttleInput = 0;
        }

        private void ShortenPath()
        {
            HashSet<Godot.Vector3> removeList = new();

            // The path is in reverse so we start at the node before the end
            // and end before the path's start.
            for (int i = 0; i < m_path.Count - 2; i++)
            {
                if (removeList.Contains(m_path[i]))
                    continue;

                for (int j = i + 2; j < m_path.Count; j++)
                {
                    m_rayCast.GlobalPosition = m_path[i];
                    m_rayCast.TargetPosition = m_rayCast.ToLocal(m_path[j]);
                    m_rayCast.ForceRaycastUpdate();
                    var collider = m_rayCast.GetCollider();
                    if (collider == null)
                    {
                        removeList.Add(m_path[j - 1]);
                    }
                    else
                    {
                        i = j - 2;
                        break;
                    }
                }
            }

            foreach (var point in removeList)
            {
                m_path.Remove(point);
            }
            // The first node of the path isn't useful for 
            // the plane. We are already here, we don't need to 
            // move to here.
            m_path.RemoveAt(m_path.Count - 1);
        }

        private bool CanSeePlayer()
        {
            Vector3 pos = m_plane.GlobalPosition;
            Vector3 targetPos = m_playerPlane.GlobalPosition;
            m_rayCast.GlobalPosition = pos;
            m_rayCast.TargetPosition = m_rayCast.ToLocal(targetPos);
            m_rayCast.ForceRaycastUpdate();
            // The raycast can only hit collision layer 5,
            // which the player is not part of.
            // If it hit nothing, that means there are no
            // obstacles.
            if (m_rayCast.GetCollider() == null)            
                return true;
            return false;
        }

        // private bool IsPastPoint()
        // {
        //     // The m_checkPassedPos will be the plane's
        //     // position when the current target path point was set.
        //     // m_checkIfPassedNode's position is set to the 
        //     // current target path point and turned to look at m_checkPassedPos.
        //     // If it is not facing the plane, then the plane
        //     // has flown past the target path point.
        //     m_checkIfPassedNode.LookAtFromPosition(m_path[^1], m_checkPassedPos);
        //     return !Utilities.IsFacing(m_checkIfPassedNode, m_plane.GlobalPosition);
        // }
    }
}
