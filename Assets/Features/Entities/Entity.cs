using NoMoreFishAndChips.Cameras;
using NoMoreFishAndChips.Environments;
using NoMoreFishAndChips.Hitboxes;
using NoMoreFishAndChips.Networking;
using NoMoreFishAndChips.States;
using PurrNet;
using ShinyOwl.Common;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace NoMoreFishAndChips.Entities
{
    // Maybe it's not so obvious that Entity is linked to the GameplayState, but for now they aren't used in any other state
    public abstract class Entity : GameplayBehaviour, ISurface, IFloatable
    {
        private EntityManager _entityManager;

        [SerializeField] protected EntityDefinitionData _entityDefinitionData;
        [SerializeField] protected EntityModel _entityModel;
        [SerializeField] protected Rigidbody _rigidbody;
        [SerializeField] protected Collider _collider;

        private SyncVar<int> _netHealth = new SyncVar<int>(ownerAuth: true);
        private SyncVar<bool> _netIsDefeated = new SyncVar<bool>(ownerAuth: true);

        public EntityDefinitionData EntityDefinitionData => _entityDefinitionData;
        public EntityModel EntityModel => _entityModel;

        protected EntityLogicFactory _logicFactory;
        private Dictionary<Type, EntityLogic> _typeLogicMap = new();

        public EntityHealthLogic EntityHealthLogic => GetLogic<EntityHealthLogic>();
        public EntityDefeatLogic EntityDefeatLogic => GetLogic<EntityDefeatLogic>();
        public EntityLifecycleLogic EntityLifecycleLogic => GetLogic<EntityLifecycleLogic>();
        public EntityEffectsLogic EntityEffectsLogic => GetLogic<EntityEffectsLogic>();
        public EntityPhysicsLogic EntityPhysicsLogic => GetLogic<EntityPhysicsLogic>();

        SurfaceType ISurface.SurfaceType => _entityDefinitionData.SurfaceType;
        Rigidbody IFloatable.Rigidbody => _rigidbody;
        float IFloatable.SubmergePercent => EntityPhysicsLogic.SubmergePercent;

        protected override void Awake()
        {
            base.Awake();

            _entityManager = GameManager.Instance.Get<EntityManager>();
        }

        protected override void OnInitializeModules()
        {
            _logicFactory = CreateLogicFactory();

            AddLogic(typeof(EntityHealthLogic), _logicFactory.CreateHealthLogic(this, _netHealth));
            AddLogic(typeof(EntityDefeatLogic), _logicFactory.CreateDefeatLogic(this, _netIsDefeated));
            AddLogic(typeof(EntityLifecycleLogic), _logicFactory.CreateLifecycleLogic(this));
            AddLogic(typeof(EntityEffectsLogic), _logicFactory.CreateEffectsLogic(this));
            AddLogic(typeof(EntityPhysicsLogic), _logicFactory.CreatePhysicsLogic(this, _rigidbody, _collider));
        }

        protected virtual EntityLogicFactory CreateLogicFactory()
        {
            return new EntityLogicFactory();
        }

        protected void AddLogic<T>(Type type, T logic) where T : EntityLogic
        {
            _typeLogicMap.Add(type, logic);
        }

        protected T GetLogic<T>() where T : EntityLogic
        {
            return (T)_typeLogicMap[typeof(T)];
        }

        protected override void OnSpawned()
        {
            base.OnSpawned();

            foreach (EntityLogic logic in _typeLogicMap.Values)
            {
                logic.OnSpawned();
            }

            _entityManager.RaiseEntitySpawned(this);
        }

        public override void InitialiseContext(GameplayContext context)
        {
            base.InitialiseContext(context);

            foreach (EntityLogic logic in _typeLogicMap.Values)
            {
                logic.InitialiseContext(context);
            }
        }

        protected override void OnDespawned()
        {
            base.OnDespawned();

            _entityManager?.RaiseEntityDespawned(this);

            foreach (EntityLogic logic in _typeLogicMap.Values)
            {
                logic.OnDespawned();
            }
        }

        protected virtual void Update()
        {
            if (!isFullySpawned || _context == null)
            {
                return;
            }

            foreach (EntityLogic logic in _typeLogicMap.Values)
            {
                logic.Tick();
            }
        }

        protected virtual void FixedUpdate()
        {
            if (!isFullySpawned || _context == null)
            {
                return;
            }

            foreach (EntityLogic logic in _typeLogicMap.Values)
            {
                logic.FixedTick();
            }
        }

        bool IFloatable.CanFloat()
        {
            return isOwner && isFullySpawned;
        }

        public void SetNetHealth(int health)
        {
            if (isOwner)
            {
                SetNetHealthLocal(health);
            }
            else
            {
                SetNetHealthRpc(owner.Value, health);
            }
        }

        [TargetRpc]
        private void SetNetHealthRpc(PlayerID id, int health)
        {
            SetNetHealthLocal(health);
        }

        private void SetNetHealthLocal(int health)
        {
            _netHealth.value = health;
        }

        public void SetNetIsDefeated(bool defeated)
        {
            if (isOwner)
            {
                SetNetIsDefeatedLocal(defeated);
            }
            else
            {
                SetNetIsDefeatedRpc(owner.Value, defeated);
            }
        }

        [TargetRpc]
        public void SetNetIsDefeatedRpc(PlayerID id, bool defeated)
        {
            SetNetIsDefeatedLocal(defeated);
        }

        private void SetNetIsDefeatedLocal(bool defeated)
        {
            _netIsDefeated.value = defeated;
        }

        public void Hit(Hit hit, Vector3 direction)
        {
            if (isOwner)
            {
                HitLocal(hit, direction);
            }
            else
            {
                HitRpc(owner.Value, hit, direction);
            }
        }

        [TargetRpc]
        private void HitRpc(PlayerID id, Hit hit, Vector3 direction)
        {
            HitLocal(hit, direction);
        }

        protected virtual void HitLocal(Hit hit, Vector3 direction)
        {
            EntityHealthLogic.ChangeHealth(-hit.HealthDamage);

            // Damaging an entity can cause it to despawn, which nulls all modules
            if (isSpawned)
            {
                direction.y = 0f;
                direction.Normalize();

                // Torque is dependent on the horizontal value of forceDirection
                Vector3 torqueDirection = direction;

                // Universal pitching for hitbox force
                direction = Quaternion.AngleAxis(45f, Vector3.Cross(direction, Vector3.up).normalized) * direction;
                Vector3 force = direction * hit.ForceStrength;

                // Using the cross product, torque can make the entity rotate backwards relative to the hitbox
                torqueDirection = -Vector3.Cross(torqueDirection, Vector3.up);
                Vector3 torque = torqueDirection * hit.TorqueStrength;

                _rigidbody.AddForce(force, ForceMode.Impulse);
                _rigidbody.AddTorque(torque, ForceMode.Impulse);
            }
        }
    }
}