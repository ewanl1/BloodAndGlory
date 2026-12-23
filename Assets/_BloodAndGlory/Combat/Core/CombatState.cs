using System;
using System.Collections.Generic;

namespace BloodAndGlory.Combat.Core
{
    public sealed class CombatState
    {
        private readonly Dictionary<HitKey, float> _lastHitTimes;

        public CombatState(HealthState health)
            : this(health, new Dictionary<HitKey, float>())
        {
        }

        private CombatState(HealthState health, Dictionary<HitKey, float> lastHitTimes)
        {
            Health = health;
            _lastHitTimes = lastHitTimes;
        }

        public HealthState Health { get; }

        public bool IsDuplicate(HitProposal hit, WeaponProfileData profile)
        {
            var key = HitKey.From(hit);
            return _lastHitTimes.TryGetValue(key, out var lastTime)
                && hit.TimeSeconds - lastTime < profile.DuplicateHitWindowSeconds;
        }

        public CombatState WithHealth(HealthState health)
        {
            return new CombatState(health, new Dictionary<HitKey, float>(_lastHitTimes));
        }

        public CombatState RecordHit(HitProposal hit, WeaponProfileData profile)
        {
            var copy = new Dictionary<HitKey, float>(_lastHitTimes)
            {
                [HitKey.From(hit)] = hit.TimeSeconds
            };
            return new CombatState(Health, copy);
        }

        // A single contact window applies to the defender, not individual hurtbox regions.
        private readonly struct HitKey : IEquatable<HitKey>
        {
            private HitKey(int attackerId, int defenderId, string weaponId)
            {
                AttackerId = attackerId;
                DefenderId = defenderId;
                WeaponId = weaponId;
            }

            private int AttackerId { get; }
            private int DefenderId { get; }
            private string WeaponId { get; }

            public static HitKey From(HitProposal hit)
            {
                return new HitKey(hit.AttackerId, hit.DefenderId, hit.WeaponId);
            }

            public bool Equals(HitKey other)
            {
                return AttackerId == other.AttackerId
                    && DefenderId == other.DefenderId
                    && WeaponId == other.WeaponId;
            }

            public override bool Equals(object obj)
            {
                return obj is HitKey other && Equals(other);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(AttackerId, DefenderId, WeaponId);
            }
        }
    }
}
