using NoMoreFishAndChips.Pools;
using NoMoreFishAndChips.UI;
using PurrNet;
using ShinyOwl.Common;
using System;
using UnityEngine;
using NoMoreFishAndChips.Audio;

namespace NoMoreFishAndChips.Entities
{
    public class EntityHealthLogic : EntityLogic
    {
        private UIManager _uiManager;
        private AudioManager _audioManager;

        protected SyncVar<int> _netHealth;

        private EntityHealthSettings _settings;

        protected int _maxHealth;
        public int MaxHealth => _maxHealth;

        public int CurrentHealth => _netHealth.value;

        public event Action<int, int> OnChanged;

        public EntityHealthLogic(Entity entity, SyncVar<int> netHealth) : base(entity)
        {
            _uiManager = GameManager.Instance.Get<UIManager>();
            _audioManager = GameManager.Instance.Get<AudioManager>();

            _netHealth = netHealth;

            _settings = _entity.EntityDefinitionData.EntityHealthSettings;

            _netHealth.onChangedWithOld += HandleNetHealthChanged;
            
            _maxHealth = _settings.Health;
        }

        public override void OnSpawned()
        {
            if (_entity.isOwner && _netHealth.value == 0)
            {
                SetHealth(_maxHealth);
            }
        }

        public override void OnDespawned()
        {
            _netHealth.onChangedWithOld -= HandleNetHealthChanged;
        }

        public void PlayHitSound()
        {
            if (_settings.HitSoundId != SoundId.None)
            {
                _audioManager.PlaySound(_settings.HitSoundId, _entity.transform.position, 0f);
            }
        }

        protected virtual void HandleNetHealthChanged(int previous, int current)
        {
            if (current < previous)
            {
                FloatingTextUI ui = _uiManager.CreateWorldUI(_uiManager.Config.FloatingTextUIPrefab, _entity.transform.position + Vector3.up * 0.5f);
                int difference = Mathf.Abs(current - previous);
                ui.Setup(difference.ToString());

                PlayHitSound();
            }

            OnChanged?.Invoke(previous, current);
        }
        
        public void SetHealth(int health)
        {
            if (!_settings.IsDamageable)
            {
                return;
            }
            
            health = Mathf.Clamp(health, 0, _maxHealth);

            if (_netHealth.value == health)
            {
                return;
            }

            _entity.SetNetHealth(health);
        }

        public void ChangeHealth(int change)
        {
            SetHealth(_netHealth.value + change);
        }
    }
}