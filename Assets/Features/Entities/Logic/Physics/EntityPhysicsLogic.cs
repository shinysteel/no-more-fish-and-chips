using NoMoreFishAndChips.Audio;
using NoMoreFishAndChips.Cameras;
using NoMoreFishAndChips.Environments;
using PurrNet;
using ShinyOwl.Common;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace NoMoreFishAndChips.Entities
{
    public class EntityPhysicsLogic : EntityLogic
    {
        protected Rigidbody _rigidbody;
        protected Collider _collider;

        private EntityPhysicsSharedSettings _sharedSettings;
        private EntityPhysicsSettings _settings;

        public Rigidbody Rigidbody => _rigidbody;
        public Collider Collider => _collider;
        public float SubmergePercent => _settings.SubmergePercent;

        public EntityPhysicsLogic(Entity entity, Rigidbody rigidbody, Collider collider) : base(entity)
        {
            _rigidbody = rigidbody;
            _collider = collider;

            _sharedSettings = _entity.EntityDefinitionData.EntityPhysicsSharedSettings;
            _settings = entity.EntityDefinitionData.EntityPhysicsSettings;
        }

        public override void OnSpawned()
        {
            if (!_entity.isOwner)
            {
                _rigidbody.isKinematic = true;
                _rigidbody.constraints = RigidbodyConstraints.None;
            }
        }
    }
}