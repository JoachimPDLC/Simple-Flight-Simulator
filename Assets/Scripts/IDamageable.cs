using Godot;

namespace SFS
{
    public interface IDamageable
    {
        //Determines which weapons can target this IDamageable
        //All is Air + Ground.
        public enum TargetClass: ushort
        {
            kAll,
            kAir,
            kGround
        }

        void OnDamaged(Node _damager);
        void OnDeath(Node _damager);
    }
}
