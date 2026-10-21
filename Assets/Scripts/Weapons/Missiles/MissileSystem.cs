using Godot;
using Godot.Collections;
using System.Collections.Generic;

namespace SFS
{
    [GlobalClass]
    public partial class MissileSystem : SelectableWeapon
    {
        [Export] private Array<Node3D> m_hardpoints = [];
        [Export] private Plane m_owner;
        [Export] private float m_missileReloadTime;
        [Export] private float m_currentMissileReloadTime = 0;

        [Export] private PackedScene m_missileScene;
        [Export] private uint m_damage;
        [Export] private float m_thrust;
        [Export] private float m_turnSpeed;
        [Export] private float m_triggerRange;
        [Export] private float m_flightTime;
        [Export] private int m_detectionAngle;

        [Export] private AudioStreamPlayer3D m_launchAudio;

        public override void _Ready()
        {
            if (m_owner == null)
            {
                GD.PrintErr("Missile system is missing owner!");
                return;
            }
            if (m_hardpoints.Count == 0)
            {
                GD.Print("Missile system spawned without hardpoints!");
            }
            m_currentAmmo = m_hardpoints.Count;
        }

        public override void _Process(double delta)
        {
            if (m_currentMissileReloadTime > 0 &&
                m_currentAmmo < m_hardpoints.Count &&
                m_totalAmmo > 0)
            {
                m_currentMissileReloadTime -= (float)delta;
                if (m_currentMissileReloadTime <= 0 &&
                    m_currentAmmo < m_hardpoints.Count &&
                    m_totalAmmo > 0)
                {
                    ++m_currentAmmo;
                    if (!m_infiniteAmmo)
                        --m_totalAmmo;
                    m_currentMissileReloadTime = m_missileReloadTime;
                }
            }
        }

        public void FireMissile(Node3D target)
        {
            if (!m_infiniteAmmo && m_totalAmmo <= 0)
                return;

            if (m_currentAmmo <= 0)
                return;
            --m_currentAmmo;

            m_launchAudio.Play();
            Missile newMissile = m_missileScene.Instantiate() as Missile;
            Utilities.GetFirstNode3D(this).AddChild(newMissile);
            newMissile.Init(new(m_damage, m_thrust, m_turnSpeed,
                    m_triggerRange, m_flightTime,
                    m_detectionAngle), target, m_owner, m_owner.GetTeam());            
            newMissile.GlobalPosition = m_hardpoints[m_currentAmmo].GlobalPosition;
            newMissile.GlobalRotation = m_owner.GlobalRotation;
            GD.Print(newMissile.GlobalRotation);
            newMissile.LinearVelocity = m_owner.LinearVelocity + (newMissile.GlobalTransform.Basis.Z * m_thrust);
            m_currentMissileReloadTime = m_missileReloadTime;
        }

        public override void Fire(Node3D target, List<Node3D> lockedEnemies)
        {
            FireMissile(target);

            if (lockedEnemies != null)
            {
                foreach (var enemy in lockedEnemies)
                {
                    if (m_owner.IsInTargetingCone(enemy))
                        FireMissile(enemy);
                }
            }
        }

        public override int GetMaxCurrentAmmo()
        {
            return m_hardpoints.Count;
        }
    }
}