using Godot;
using Godot.Collections;
using System;
using System.Collections.Generic;

namespace SFS
{
    [GlobalClass]
    public partial class Plane : RigidBody3D, IDamageable, ITeam
    {
        [Export] public Controller m_controller { get; private set; }

        [ExportGroup("Particles")]
        [Export] private PackedScene m_explosionScene;
        [Export] private float m_explosionParticleScale = 40;
        [Export] private Array<EngineAfterburner> m_afterBurners;

        [ExportGroup("Gameplay")]
        [Export] public bool m_dummy = false;
        [Export] private GameEntityComponent m_gameEntityComponent;
        [Export] public Teams.Team m_team { get; private set; }
        [Export] private float kDeathGravityScale = 1.0f;
        [Export] public string kName { get; private set; } = "default";

        [ExportGroup("Weapons")]
        [Export] private MachineGun m_machineGun;
        [Export] private SelectableWeapon[] m_weapons;
        [Export] private int m_weaponIdx = 0;
        //[Export] private MissileSystem m_missileSystem;
        [Export] public Area3D m_sensorCone;
        private Node3D m_target = null;
        private List<Node3D> m_additionalTargets = new();
        private List<Node3D> m_sortedEnemies = new();
        [Export] private uint m_targetDistanceCull = 15000;
        private List<Node3D> m_bodiesInCone = new();
        private List<Node3D> m_skippedTargets = new();
        private float m_currentSkippedTargetsResetTime = 0;
        [Export] private float m_skippedTargetsResetTime = 0.5f;

        private List<Missile> m_trackingMissiles = [];

        [ExportGroup("Speed limits")]
        [Export] private float m_minSpeed;
        [Export] private float m_maxSpeed;
        [Export] private float m_cruisingSpeed;
        [Export] private float m_brakeSpeed;
        [Export] private float m_linearVelocityLerpWeight = 1.5f;

        private float m_speed;

        [ExportGroup("Throttle")]
        [Export] private float m_throttleSpeed;
        [Export] private float m_minThrottle;
        [Export] private float m_maxThrottle;
        private float m_throttle;
        public float m_throttleInput;
        [Export] private float m_ABThrottleAdjustment = -0.2f;

        [ExportGroup("Flaps")]
        [Export] private float m_flapsRetractSpeed = 0.01f;

        [ExportGroup("Stalling")]
        [Export] private int m_stallSpeed = 50;
        [Export] private float m_stallRotPower = 0.002f;
        [Export] private int m_stallForce = 50;
        [Export] private float m_stalllingInputCut = 0.2f;

        [ExportGroup("Steering")]
        private Godot.Vector3 m_usedTurnSpeed = Godot.Vector3.Zero;
        private Godot.Vector3 m_usedTurnAcceleration = Godot.Vector3.Zero;
        [Export] private Godot.Vector3 m_turnSpeed = new(270, 15, 30);
        [Export] private Godot.Vector3 m_turnAcceleration = new(540, 30, 60);
        [Export] private Godot.Vector3 m_simpleTurnSpeed = new(270, 15, 30);
        [Export] private Godot.Vector3 m_simpleTurnAcceleration = new(540, 30, 60);
        [Export] private Godot.Curve m_steeringCurve;

        [ExportGroup("Audio")]
        [Export] private AudioStreamPlayer3D m_machineGunAudio;
        [Export] private AudioStreamPlayer3D m_lockOnToneAudio;
        [Export] private AudioStreamPlayer3D m_missileAlertBeepAudio;
        [Export] private float m_baseTimeBetweenMissileBeeps;
        [Export] private float m_missileBeepAdjustmentDistance;
        private float m_MissileBeepTimer;
        [Export] private AudioStreamPlayer3D m_alertBeepAudio;
        [Export] private float m_minTimeBetweenAlertBeeps;
        private float m_alertBeepTimer;

        public bool m_airBrakesDeployed { get; private set; } = false;
        private bool m_airFlapsDeployed = false;
        public Godot.Vector3 m_controlInput;
        public bool m_shootingGun = false;
        public bool m_stalling = false;
        public float m_ABValue { get; private set; }

        private bool m_frozen = false;

        public class TargetingComparer : IComparer<float>
        {
            public int Compare(float x, float y)
            {
                return y.CompareTo(x);
            }
        }
        public float GetSpeed() { return m_speed; }
        public float GetAltitude() { return Transform.Origin.Y; }
        public float GetNormalizedSpeed() { return Math.Max(m_speed / m_maxSpeed, 0); }
        public int GetCurrentAmmo() { return m_weapons[m_weaponIdx].GetCurrentAmmo(); }

        public int GetMaxCurrentAmmo() { return m_weapons[m_weaponIdx].GetMaxCurrentAmmo(); }

        public int GetTotalAmmo() { return m_weapons[m_weaponIdx].GetTotalAmmo(); }

        public void AddAmmo(int amount) { m_weapons[0].AddAmmo(amount); }
        public bool IsLockedOn() { return m_weapons[m_weaponIdx].IsLockedOn(); }

        public bool IsLockingOn() { return m_weapons[m_weaponIdx].m_countdownLockOnTime; }
        public Node3D GetTarget() { return m_target; }
        public List<Node3D> GetAdditionalTargets() { return m_additionalTargets; }
        public bool IsBeingTracked() { return m_trackingMissiles.Count > 0; }
        public void AddTrackingMissile(Missile missile)
        {
            m_trackingMissiles.Add(missile);
        }

        public bool IsInTargetingCone(Node3D node)
        {
            return m_bodiesInCone.Contains(node);
        }

        public float GetBulletVelocity() { return m_machineGun.GetBulletVelocity(); }

        public bool RemoveTrackingMissile(Missile missile)
        {
            return m_trackingMissiles.Remove(missile);
        }

        public List<Missile> GetTrackingMissiles()
        {
            return m_trackingMissiles;
        }

        public float GetLockOnPercentage()
        {
            if (m_target == null)
                return 0;

            if (!IsInTargetingCone(m_target))
                return 0;

            if (m_weapons[m_weaponIdx].IsLockedOn())
                return 100;
            if (!m_weapons[m_weaponIdx].IsLockedOn() && !
                m_weapons[m_weaponIdx].m_countdownLockOnTime)
                return 0;
            return (-100 / m_weapons[m_weaponIdx].kLockOnTime) *
                m_weapons[m_weaponIdx].m_currentLockOnTime + 100;
        }

        public GameEntityComponent GetGameEntityComponent()
        {
            return m_gameEntityComponent;
        }

        public float GetStallSpeed() { return m_stallSpeed; }

        public void ForceStall() 
        {
            LinearVelocity = LinearVelocity.Clamp(-float.MaxValue, m_stallSpeed - 10);
        }

        public bool IsDead()
        {
            return m_gameEntityComponent.m_dead;
        }

        public List<string> GetWeaponsUINames()
        {
            List<string> names = new();
            foreach (var weapon in m_weapons)            
                names.Add(weapon.kUIName);            
            return names;
        }

        public string GetCurrentWeaponUIName()
        {
            return m_weapons[m_weaponIdx].kUIName;
        }

        public override void _Ready()
        {
            base._Ready();

            BodyEntered += OnBodyEntered;

            Debug.Assert(m_maxSpeed > 0, "Maximum speed cannot be less or equal to 0!");
            
            if (m_sensorCone != null)
            {
                m_sensorCone.BodyEntered += OnSensorConeEntered;
                m_sensorCone.BodyExited += OnSensorConeExited;
            }

            foreach (SelectableWeapon weapon in m_weapons)
                weapon.Init();
            m_weapons[0].OnWeaponSelected();
        }

        private void OnBodyEntered(Node body)
        {
            // Crash!
            if (body is StaticBody3D ||
                body is CsgCombiner3D)
            {
                m_gameEntityComponent.Kill();
            }
        }

        public void OnDamaged(Node damager)
        {
            m_controller.OnDamaged(damager);
        }

        public void OnDeath(Node damager)
        {
            m_ABValue = 0;
            m_shootingGun = false;
            m_controller.OnDeath(damager);
            Explosion newExplosion = m_explosionScene.Instantiate() as Explosion;
            GetTree().Root.AddChild(newExplosion);
            newExplosion.ScaleParticle(m_explosionParticleScale, m_explosionParticleScale);
            newExplosion.GlobalPosition = GlobalPosition;
            GravityScale = kDeathGravityScale;
            if (IsInGroup("Player"))
                newExplosion.Reparent(this);
            else
                QueueFree();
        }

        public Teams.Team GetTeam() { return m_team; }

        private void UpdateThrust(float delta)
        {
            if (m_frozen)
            {
                LinearVelocity = Vector3.Zero;
                return;
            }

            float target = m_throttleInput;                

            if (Mathf.IsEqualApprox(m_throttleInput, 0))
            {                
                if (Mathf.Abs(m_speed - m_cruisingSpeed) <= 3)
                {
                    LinearVelocity *= (m_cruisingSpeed / m_speed);                   
                    ApplyCentralForce(m_cruisingSpeed * GlobalTransform.Basis.Z);
                    LinearVelocity.Lerp(GlobalTransform.Basis.Z * 
                        (m_throttle * m_cruisingSpeed),
                        m_linearVelocityLerpWeight);
                    return;
                }

                if (m_speed < m_cruisingSpeed)
                    target = Mathf.Min((m_cruisingSpeed - m_speed) * 0.1f, 0.5f);
                if (m_speed > m_cruisingSpeed)
                    target = Mathf.Min((m_speed - m_cruisingSpeed) * -0.1f, -0.1f);
            }

            m_throttle = Mathf.Lerp(m_throttle, target, m_throttleSpeed * delta);

            m_throttle = Mathf.Clamp(m_throttle, m_minThrottle, m_maxThrottle);

            float acceleration;
            if (m_throttle < 0)
                acceleration = m_throttle * m_brakeSpeed;
            else
                acceleration = m_throttle * m_maxSpeed;
            ApplyCentralForce(acceleration * GlobalTransform.Basis.Z);
            
            m_airBrakesDeployed = m_throttle <= 0 && m_throttleInput == -1;

            Vector3 targetForwardVelocity = GlobalTransform.Basis.Z * acceleration;
            LinearVelocity.Lerp(targetForwardVelocity, m_linearVelocityLerpWeight);

            if (m_speed < m_minSpeed)
                LinearVelocity *= (m_minSpeed / m_speed);
            if (m_speed > m_maxSpeed)
                LinearVelocity *= (m_maxSpeed / m_speed);
        }

        void UpdateStalling(float delta)
        {
            if (m_frozen)
                return;

            m_stalling = false;
            if (Mathf.Abs(m_speed) <= m_stallSpeed + 2)
            {
                if (!IsInGroup("Player"))
                {
                    GD.Print("Stalling!");
                }

                PlayAlertBeep();
                m_stalling = true;
                // If the plane is stalling, push the nose
                // down.
                float weight = 1f - Mathf.Exp(-m_stallRotPower * delta);
                GlobalRotation = GlobalRotation.Lerp(new(90, 0, 0), weight);
                AngularVelocity = AngularVelocity.Lerp(new(0, 0, 0), weight);
                ApplyCentralForce(Vector3.Down * m_stallForce);
            }                
        }

        void UpdateSteering(float deltatime)
        {            
            float steeringPower = m_steeringCurve.Sample(GetNormalizedSpeed());

            if (m_stalling)
                steeringPower *= m_stalllingInputCut;

            Godot.Vector3 targetAngularVelocity = m_controlInput * (m_usedTurnSpeed * steeringPower);

            Godot.Vector3 localAngularVelocity = Basis * AngularVelocity;

            Godot.Vector3 correction = new(
                CalculateSteering(deltatime, localAngularVelocity.X, targetAngularVelocity.X, m_usedTurnAcceleration.X * steeringPower),
                CalculateSteering(deltatime, localAngularVelocity.Y, targetAngularVelocity.Y, m_usedTurnAcceleration.Y * steeringPower),
                CalculateSteering(deltatime, localAngularVelocity.Z, targetAngularVelocity.Z, m_usedTurnAcceleration.Z * steeringPower)
            );
            correction = GlobalBasis * correction;
            ApplyTorque(correction);
        }

        float CalculateSteering(float delta, float angularVelocity, float targetVelocity, float acceleration)
        {
            float error = targetVelocity - angularVelocity;
            float accel = acceleration * delta;
            return Mathf.Clamp(error, -accel, accel);
        }
        
        void UpdateFlaps()
        {
            if (m_speed > m_flapsRetractSpeed)
                m_airFlapsDeployed = false;    
        }

        public void TryShootMissile()
        {
            if (IsLockedOn())
                m_weapons[m_weaponIdx].Fire(m_target, m_additionalTargets);
            else
                m_weapons[m_weaponIdx].Fire(null, null);
        }

        public void UpdateTargeting()
        {
            if (m_team == Teams.Team.kEnemy)            
                m_target = GetTree().GetFirstNodeInGroup("Player") as Node3D;

            if (IsInGroup("Player"))
            {
                if (GetTree().GetNodeCountInGroup("Enemies") <= 0)
                {
                    m_target = null;
                    m_additionalTargets.Clear();
                    return;
                }
            }

            if (!IsInstanceValid(m_target) ||
                m_target.GlobalPosition.DistanceTo(GlobalPosition) > 
                m_targetDistanceCull || !IsInTargetingCone(m_target))
            {
                m_target = null;
            }

            SortEnemiesOnScreen();


            if (m_target != null)
            {
                UpdateAdditionalTargets();
                m_weapons[m_weaponIdx].UpdateTargeting(m_target, m_bodiesInCone);
                return;
            }

            // Find new target!
            FindNewTarget();
            UpdateAdditionalTargets();
        }

        public void SwitchTarget()
        {
            if (m_target == null)
                return;            
            
            // Only the player calls this function so this is not as bad.
            if (GetTree().GetNodeCountInGroup("Enemies") <= 0)            
                return;

            if (!IsInstanceValid(m_target))            
                return;

            m_skippedTargets.Add(m_target);

            // Find new target!
            FindNewTarget();
        }

        // If SwitchToNextWeapon is true, then the selected weapon index increases,
        // if SwitchToNextWeapon is false, then it decreases.
        public void SwitchWeapon(bool switchToNextWeapon)
        {
            int newIdx = m_weaponIdx;
            if (switchToNextWeapon)
            {
                ++newIdx;
                if (newIdx >= m_weapons.Length)
                    newIdx = 0;
                
            }
            else
            {
                --newIdx;
                if (newIdx < 0)
                    newIdx = m_weapons.Length - 1;
            }

            if (newIdx != m_weaponIdx)
            {
                m_weapons[m_weaponIdx].OnWeaponDeselected();
                m_weapons[newIdx].OnWeaponSelected();
                m_weaponIdx = newIdx;
                m_bodiesInCone.Clear();
            }
        }

        private void SortEnemiesOnScreen()
        {
            if (m_team == Teams.Team.kEnemy)
                return;

            if (GetTree().GetNodeCountInGroup("Enemies") <= 0)
                return;

            Array<Node> enemies = GetTree().GetNodesInGroup("Enemies");

            Camera3D camera = GetTree().GetFirstNodeInGroup("Camera") as Camera3D;

            Debug.Assert(camera != null, "Camera could not be found!");

            List<Node3D> enemiesOnScreen = new();

            foreach (Node node in enemies)
            {
                if (!IsInstanceValid(node))
                    continue;

                Node3D node3D = node as Node3D;

                if (node3D == null)
                    continue;

                if (node3D.GlobalPosition.DistanceTo(GlobalPosition) >
                    m_targetDistanceCull)
                {
                    continue;
                }

                if (!camera.IsPositionBehind(node3D.GlobalPosition))
                    enemiesOnScreen.Add(node3D);
            }

            if (enemiesOnScreen.Count <= 0)
                return;

            SortEnemies(enemiesOnScreen, camera);
        }

        private void SortEnemies(List<Node3D> enemiesOnScreen, Camera3D camera)
        {
            List<float> distances = new(); 

            Godot.Vector2 screenCenter = GetViewport().GetVisibleRect().Size / 2;
            foreach (var enemy in enemiesOnScreen)
            {
                distances.Add(screenCenter.DistanceSquaredTo(
                    camera.UnprojectPosition(enemy.GlobalPosition)));
            }
                        
            // bubble sort
            // very slow, but the number of enemies on screen is always 
            // smaller than 10
            bool swapped = false;
            for (int i = 0; i < enemiesOnScreen.Count; i++)
            {
                swapped = false;
                for (int j = 0; j < enemiesOnScreen.Count - i - 1; j++)
                {
                    // if distance is greater, push it back
                    if (distances[j] > distances[j + 1])
                    {
                        Node3D temp = enemiesOnScreen[j];
                        enemiesOnScreen[j] = enemiesOnScreen[j + 1];
                        enemiesOnScreen[j + 1] = temp;
                        swapped = true;
                    }
                }
                if (!swapped)
                    break;
            }

            m_sortedEnemies = enemiesOnScreen;
        }

        private void FindNewTarget()
        {
            // Only the player calls this function so this is not as bad.
            if (GetTree().GetNodeCountInGroup("Enemies") <= 0 ||
                m_sortedEnemies == null ||
                m_sortedEnemies.Count <= 0)
            {
                m_target = null;
                return;
            }

            foreach (Node3D enemy in m_sortedEnemies)
            {
                if (!m_skippedTargets.Contains(enemy))
                {
                    m_target = enemy;
                    m_currentSkippedTargetsResetTime = m_skippedTargetsResetTime;
                    // We need to re-find the additional targets
                    // since the main target was changed, so clear
                    // the additionalTargets list.
                    m_additionalTargets.Clear();
                    break;
                }
            }

            // If no target is found, that means the skippedTargets list
            // contains all possible targets, so reset it.
            // This happens in cases where the player mashes the skip target
            // button.
            if (m_target == null)
            {
                m_skippedTargets.Clear();
                FindNewTarget();
            }
        }

        private void UpdateAdditionalTargets()
        {
            uint numAdditionalLocks = m_weapons[m_weaponIdx].m_numAdditionalLocks;

            if (numAdditionalLocks <= 0 ||
                m_sortedEnemies.Count <= 0 ||
                m_additionalTargets == null)
            {
                m_additionalTargets?.Clear();
                return;
            }

            if (m_additionalTargets.Count == numAdditionalLocks)
            {
                return;
            }

            if (m_additionalTargets.Count > numAdditionalLocks)
            {
                // If we have more additional targets than needed,
                // which can happen when we switch weapons,
                // I think it's better to clear the whole
                // additional targets list are re-create it.
                m_additionalTargets.Clear();
            }

            foreach (Node3D enemy in m_sortedEnemies)
            {
                if (m_target == enemy)
                    continue;

                if (!IsInstanceValid(enemy))
                    continue;

                if (!IsInTargetingCone(enemy))
                    continue;

                if (m_additionalTargets.Contains(enemy))
                    continue;

                if (m_additionalTargets.Count == numAdditionalLocks)
                    break; // The additionalTargets list is full, so leave the function.

                m_additionalTargets.Add(enemy);
            }
        }

        public override void _Process(double delta)
        {
            if (m_dummy || m_gameEntityComponent.m_dead)
                return;

            m_ABValue = Math.Max(
                m_throttle + m_ABThrottleAdjustment, 0);

            UpdateStalling((float)delta);

            m_weapons[m_weaponIdx].Update((float)delta, m_target);

            if (m_currentSkippedTargetsResetTime > 0)
            {
                m_currentSkippedTargetsResetTime -= (float)delta;
                if (m_currentSkippedTargetsResetTime <= 0)
                    m_skippedTargets.Clear();
            }
            UpdateTargeting();
            UpdateAudio();
            if (m_MissileBeepTimer > 0)
                m_MissileBeepTimer -= (float)delta;
            if (m_alertBeepTimer > 0)
                m_alertBeepTimer -= (float)delta;
        }

        public override void _PhysicsProcess(double delta)
        {
            if (m_dummy || m_gameEntityComponent.m_dead)
                return;
            UpdateControls((float)delta);

            if (m_shootingGun)
            {
                if (!m_machineGunAudio.Playing)
                    m_machineGunAudio.Play();
                m_machineGun.Shoot();
            }
            else
                m_machineGunAudio.Stop();
        }

        // My early iterations of the plane where base off of this 
        // tutorial: https://vazgriz.com/346/flight-simulator-in-unity3d-part-1/
        // However, a lot of the code has changed since then, with only
        // UpdateSteering() being basically still the same code.
        public void UpdateControls(float delta)
        {
            m_speed = LinearVelocity.Length();

            UpdateFlaps();                     

            UpdateThrust(delta);  
            
            UpdateSteering(delta);

            UpdateAfterburners();
        }

        public void OnSensorConeEntered(Node3D body)
        {
            if (!body.CanProcess())
                return;

            ITeam bodyAsITeam = body as ITeam;

            if (bodyAsITeam == null)            
                return;            

            if (bodyAsITeam.GetTeam() == m_team)
                return;

            m_bodiesInCone.Add(body);
        }

        public void OnSensorConeExited(Node3D body)
        {
            if (!body.CanProcess())
                return;

            ITeam bodyAsITeam = body as ITeam;

            if (bodyAsITeam == null)
                return;

            if (bodyAsITeam.GetTeam() == m_team)
                return;

            m_bodiesInCone.Remove(body);
            m_skippedTargets.Remove(body);
            m_additionalTargets.Remove(body);
        }

        public void SetSimpleControls(bool value)
        {
            if (value)
            {
                m_usedTurnSpeed = m_simpleTurnSpeed;
                m_usedTurnAcceleration = m_simpleTurnAcceleration;
            }
            else
            {
                m_usedTurnSpeed = m_turnSpeed;
                m_usedTurnAcceleration = m_turnAcceleration;
            }
        }

        public void UpdateAudio()
        {
            if (!IsInGroup("Player"))
                return;

            if (m_weapons[m_weaponIdx].IsLockedOn())
            {
                if (!m_lockOnToneAudio.Playing)
                    m_lockOnToneAudio.Play();
            }
            else
                m_lockOnToneAudio.Stop();

            if (m_trackingMissiles.Count <= 0)
            {
                m_MissileBeepTimer = 0;
                return;
            }

            // Find closestMissile.
            Missile closestMissile = m_trackingMissiles[0];
            foreach(Missile missile in m_trackingMissiles)
            {
                if (closestMissile.GlobalPosition.DistanceSquaredTo(GlobalPosition) >
                    missile.GlobalPosition.DistanceSquaredTo(GlobalPosition))                
                    closestMissile = missile;
            }

            float distance = closestMissile.GlobalPosition.DistanceTo(GlobalPosition);

            if (m_MissileBeepTimer <= 0)
            {
                m_missileAlertBeepAudio.Play();
                m_MissileBeepTimer =
                    (distance * m_baseTimeBetweenMissileBeeps) / m_missileBeepAdjustmentDistance;
            }
        }

        public void PlayAlertBeep()
        {
            if (!IsInGroup("Player"))
                return;

            if (m_alertBeepTimer <= 0)
            {
                m_alertBeepAudio.Play();
                m_alertBeepTimer = m_minTimeBetweenAlertBeeps;
            }
        }

        private void UpdateAfterburners()
        {
            foreach (EngineAfterburner afterBurner in m_afterBurners)
                afterBurner.SetPower(m_ABValue);
        }

        public void ToggleFreeze()
        {
            m_frozen = !m_frozen;
        }
    }
}
