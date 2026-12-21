using System;
using NordicPlatformer.Data;
using UnityEngine;

namespace NordicPlatformer.Combat
{
    public sealed class Health : MonoBehaviour
    {
        [SerializeField] private PlayerConfig config;
        public int Current { get; private set; }
        public int LastDamageAmount { get; private set; }
        public int Maximum => config != null ? config.maxHealth : 3;
        public event Action Changed;
        public event Action Damaged;
        public event Action ShieldGranted;
        public event Action ShieldBlocked;
        public event Action Restored;
        public event Action Died;
        public float DamageImmunityRemaining => Mathf.Max(0, nextDamageAt - Time.time);
        private float nextDamageAt;
        public bool Shielded { get; private set; }
        public void GiveShield()
        {
            Shielded = true;
            ShieldGranted?.Invoke();
            Changed?.Invoke();
        }
        public void Heal(int amount) { if (Current <= 0 || amount <= 0) return; Current = Mathf.Min(Maximum, Current + amount); Changed?.Invoke(); }
        private void Awake() { Current = Maximum; nextDamageAt = 0; }
        public bool Damage(int amount)
        {
            if (amount <= 0 || Current <= 0 || Time.timeScale == 0 || Time.time < nextDamageAt) return false;
            if (Shielded)
            {
                Shielded = false;
                LastDamageAmount = 0;
                nextDamageAt = Time.time + 1f;
                ShieldBlocked?.Invoke();
                Changed?.Invoke();
                return true;
            }
            LastDamageAmount = Mathf.Min(Current, amount);
            Current -= LastDamageAmount;
            nextDamageAt = Time.time + (config != null ? config.damageImmunityDuration : 1f);
            Changed?.Invoke();
            Damaged?.Invoke();
            if (Current == 0) Died?.Invoke();
            return true;
        }
        public void Restore()
        {
            Current = Maximum;
            Shielded = false;
            nextDamageAt = Time.time + (config != null ? config.damageImmunityDuration : 1f);
            Changed?.Invoke();
            Restored?.Invoke();
        }
    }
}
