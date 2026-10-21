using Godot;
using System.Collections.Generic;

namespace SFS
{
    [GlobalClass]
    public abstract partial class SelectableWeapon : Node
    {
        public SelectableWeaponUI m_ui { get; private set; } = null;
        [Export] public string kUIName { get; private set; } = "NONAME";
        [Export] public float kLockOnTime { get; private set; }
        [Export] private CollisionShape3D m_sensorShape;
        public float m_currentLockOnTime { get; private set; } = 0;
        private bool m_lockedOn = false;
        public bool m_countdownLockOnTime { get; private set; } = false;

        protected int m_currentAmmo;
        [Export] protected int m_totalAmmo;
        [Export] protected bool m_infiniteAmmo;

        // Number of additional locks a weapon can make, including the main one.
        // This is used for weapons that can lock onto multiple enemies at the same
        // time, such as multi-lock missiles.
        [Export] public uint m_numAdditionalLocks { get; private set; } = 0;
        abstract public void Fire(Node3D target, List<Node3D> lockedEnemies);

        public int GetCurrentAmmo() { return m_currentAmmo; }

        abstract public int GetMaxCurrentAmmo();

        public int GetTotalAmmo() { return m_totalAmmo; }

        public void AddAmmo(int amount) { m_totalAmmo += amount; }
        public bool IsLockedOn() { return m_lockedOn; }

        public void Init()
        {
            m_sensorShape.Disabled = true;
        }

        public void OnWeaponSelected()
        {
            m_sensorShape.Disabled = false;
            m_currentLockOnTime = 0;
            m_countdownLockOnTime = false;
            m_lockedOn = false;
        }

        public void OnWeaponDeselected()
        {
            m_sensorShape.Disabled = true;
            m_currentLockOnTime = 0;
            m_countdownLockOnTime = false;
            m_lockedOn = false;
        }

        public void Update(float delta, Node3D target)
        {
            if (target == null)
            {
                m_currentLockOnTime = 0;
                m_countdownLockOnTime = false;
                m_lockedOn = false;
                return;
            }

            if (m_currentLockOnTime > 0 && m_countdownLockOnTime)
            {
                m_currentLockOnTime -= (float)delta;
                if (m_currentLockOnTime <= 0 && m_countdownLockOnTime)
                {
                    m_countdownLockOnTime = false;
                    m_lockedOn = true;
                }
            }
        }

        public void UpdateTargeting(Node3D target, List<Node3D> enemiesInCone)
        {
            if (target == null || enemiesInCone.Count == 0)
                return;

            if (enemiesInCone.Contains(target))
            {
                // This means the target just entered the cone.
                if (!m_countdownLockOnTime && !m_lockedOn)
                {
                    m_currentLockOnTime = kLockOnTime;
                    m_countdownLockOnTime = true;
                }
            }
            else
            {
                m_lockedOn = false;
                m_countdownLockOnTime = false;
            }
        }
    }
}
