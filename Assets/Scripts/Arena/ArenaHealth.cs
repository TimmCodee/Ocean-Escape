using UnityEngine;

namespace OceanEscape
{
    public sealed class ArenaHealth : MonoBehaviour
    {
        [SerializeField, Min(0)] private float invulnerabilitySeconds = 0.70f;
        private float invulnerableUntil;
        private float shieldUntil;
        private int shieldRemaining;

        public int Current { get; private set; }
        public int Maximum { get; private set; }
        public bool Alive => Current > 0;
        public int ShieldRemaining => ShieldSeconds > 0 ? shieldRemaining : 0;
        public float ShieldSeconds => Mathf.Max(0, shieldUntil - Time.time);

        public void Initialize(int maximum)
        {
            Maximum = Mathf.Max(1, maximum);
            Current = Maximum;
        }

        public void Heal(int amount) => Current = Mathf.Min(Maximum, Current + Mathf.Max(0, amount));

        public void Revive()
        {
            Current = Maximum;
            invulnerableUntil = Time.time + invulnerabilitySeconds;
        }

        public bool ActivateShield(int capacity, float duration)
        {
            if (!Alive || ShieldRemaining > 0 || capacity <= 0 || duration <= 0)
                return false;
            shieldRemaining = capacity;
            shieldUntil = Time.time + duration;
            return true;
        }

        public bool TryDamage(int amount, int armor, out int damage, out int absorbed)
        {
            damage = absorbed = 0;
            if (!Alive || amount <= 0 || Time.time < invulnerableUntil)
                return false;
            invulnerableUntil = Time.time + invulnerabilitySeconds;
            int afterArmor = Mathf.Max(0, amount - armor);
            absorbed = Mathf.Min(ShieldRemaining, afterArmor);
            shieldRemaining -= absorbed;
            damage = Mathf.Min(Current, afterArmor - absorbed);
            Current -= damage;
            return true;
        }
    }
}
