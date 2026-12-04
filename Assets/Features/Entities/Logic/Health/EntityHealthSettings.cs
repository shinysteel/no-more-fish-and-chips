using UnityEngine;
using System;
using NoMoreFishAndChips.Audio;

namespace NoMoreFishAndChips.Entities
{
    [Serializable]
    public class EntityHealthSettings
    {
        [SerializeField] private int _health = 1;
        [SerializeField] private bool _isDamageable = true;
        [SerializeField] private SoundId _hitSoundId;
        
        public int Health => _health;
        public bool IsDamageable => _isDamageable;
        public SoundId HitSoundId => _hitSoundId;
    }
}