using AmplifyShaderEditor;
using NoMoreFishAndChips.Audio;
using NoMoreFishAndChips.Effects;
using NoMoreFishAndChips.Environments;
using NoMoreFishAndChips.Hitboxes;
using NoMoreFishAndChips.States;
using ShinyOwl.Common;
using ShinyOwl.Common.Framework;
using ShinyOwl.Common.Utils;
using TMPro;
using UnityEngine;
using UnityEngine.UIElements;
using static UnityEditor.FilePathAttribute;

namespace NoMoreFishAndChips.Entities
{
    public enum ESharkState
    {
        None,
        Arrive,
        Approach,
        Bite,
        Stun
    }

    public abstract class SharkState : State<ESharkState, ENone>
    {
        protected Shark _shark;
        protected GameplayContext _context;

        public SharkState(StateMachine<ESharkState> parent, Shark shark) : base(parent)
        {
            _shark = shark;
        }

        public void InitialiseContext(GameplayContext context)
        {
            _context = context;
        }
    }

    public class SharkArriveState : SharkState
    {
        private SharkArriveSettings _settings;

        public SharkArriveState(StateMachine<ESharkState> parent, Shark shark) : base(parent, shark)
        {
            _settings = _shark.DefinitionData.ArriveSettings;
        }

        public override void Enter()
        {
            base.Enter();

            _context.Raft.Queries.TryGetRandomLine(out RaftLine line);

            RaftEdge edge = line.GetRandomEdge();

            Vector3 position = _context.Raft.Queries.TileCellToWorldPosition(edge.Node.Tile.Cell);

            position += edge.Direction3d * _settings.DistanceRange.RandomRange();
            position += new Vector3(Random.value - 0.5f, 0f, Random.value - 0.5f);
            position += Vector3.down * _settings.Depth;

            _shark.EntityPhysicsLogic.Rigidbody.position = position;

            Quaternion rotation = Quaternion.LookRotation(-edge.Direction3d, Vector3.up);
            _shark.EntityPhysicsLogic.Rigidbody.rotation = rotation;
        }

        public override void Tick()
        {
            base.Tick();

            if (_stateTimer >= _settings.Duration)
            {
                _parentStateMachine.ChangeState(ESharkState.Approach);
            }
        }
    }

    public class SharkApproachState : SharkState
    {
        public SharkApproachState(StateMachine<ESharkState> parent, Shark shark) : base(parent, shark)
        { }

        public override void Enter()
        {
            base.Enter();

            _shark.CharacterNavigateLogic.StartNavigation(_context.Ocean, _shark.DetermineTargetPosition(),
                onTrySetPath: (bool set) =>
                {
                    if (!set)
                    {
                        _shark.CharacterNavigateLogic.SetTargetPosition(_shark.DetermineTargetPosition());
                    }
                },
                onPathStale: () => _shark.CharacterNavigateLogic.SetTargetPosition(_shark.DetermineTargetPosition()),
                onDestinationReached: () => _parentStateMachine.ChangeState(ESharkState.Bite));
        }

        public override void Exit()
        {
            base.Exit();

            _shark.CharacterNavigateLogic.StopNavigation();
        }
    }

    public class SharkBiteState : SharkState
    {
        private HitboxManager _hitboxManager;
        private AudioManager _audioManager;

        private SharkBiteSettings _settings;

        private NetMarkerHandle _netMarkerHandle;

        private float _biteTimer;
        private float _idleTimer;

        private RaftTile _rotateTile;
        private Collider[] _biteTileOverlapsNonAlloc = new Collider[4];

        public SharkBiteState(StateMachine<ESharkState> parent, Shark shark) : base(parent, shark)
        {
            _hitboxManager = GameManager.Instance.Get<HitboxManager>();
            _audioManager = GameManager.Instance.Get<AudioManager>();

            _settings = _shark.DefinitionData.BiteSettings;
            
            _shark.CrunchAnimatorStateTracker.AddEvent(new StateAnimationEvent(0.6f, () =>
            {
                if (_shark.isOwner)
                {
                    Crunch();
                }

                _audioManager.PlaySound(SoundId.SharkCrunch, _shark.transform.position, 0f);
            }));
        }

        public override void Enter()
        {
            base.Enter();

            _biteTimer = 0f;
            _idleTimer = 0f;

            _shark.EntityModel.Animator.SetBool(Shark.IsBitingBoolName, true);
        }

        public override void Tick()
        {
            base.Tick();

            _idleTimer -= Time.deltaTime;
            _idleTimer = Mathf.Max(_idleTimer, 0f);

            if (_idleTimer > 0f)
            {
                return;
            }

            if (_stateTimer > _settings.Grace && !CanBite())
            {
                _parentStateMachine.ChangeState(ESharkState.Approach);
                return;
            }

            RotateTick();
            BiteTick();
        }

        private void GetHitboxTransform(out Vector3 position, out Quaternion rotation, out Vector3 scale)
        {
            Vector3 direction = _shark.transform.forward;
            direction.y = 0f;
            direction.Normalize();

            position = _shark.transform.position + direction * 0.5f;
            rotation = Quaternion.LookRotation(direction, Vector3.up);
            scale = new Vector3(0.5f, 1f, 0.5f);
        }

        private bool CanBite()
        {
            GetHitboxTransform(out Vector3 position, out Quaternion rotation, out Vector3 scale);

            int overlaps = Physics.OverlapBoxNonAlloc(position, scale * 0.5f, _biteTileOverlapsNonAlloc, Quaternion.identity, _settings.TileMask);

            for (int i = 0; i < overlaps; i++)
            {
                if (!Utils.Physics.ColliderTryGetComponent(_biteTileOverlapsNonAlloc[i], out RaftTile tile))
                {
                    continue;
                }

                if (!tile.EntityDefeatLogic.IsDefeated)
                {
                    return true;
                }
            }

            return false;
        }

        private void RotateTick()
        {
            if (_rotateTile == null)
            {
                _context.Raft.Queries.TryGetClosestTile(_shark.transform.position, out _rotateTile);
            }

            Vector3 direction = (_rotateTile.transform.position - _shark.transform.position);
            direction = Utils.Math.GetCardinalDirection(direction);
            Vector3 axis = Vector3.Cross(direction, Vector3.up);
            direction = Quaternion.AngleAxis(_settings.Pitch, axis) * direction;

            _shark.CharacterPhysicsLogic.Rotate(direction, _settings.RotateSpeed);
        }

        private void BiteTick()
        {
            GetHitboxTransform(out Vector3 position, out Quaternion rotation, out Vector3 scale);

            if (_netMarkerHandle == null)
            {
                _netMarkerHandle = _context.EnvironmentMarker.CreateNetMarker(position, rotation, scale, 0f);
                _biteTimer = 0f;
            }
            else
            {
                _biteTimer += Time.deltaTime;

                _netMarkerHandle.SetPosition(position);
                _netMarkerHandle.SetRotation(rotation);
                _netMarkerHandle.SetBlend(Mathf.Min(_biteTimer / _settings.Interval, 1f));
            }

            if (_biteTimer >= _settings.Interval)
            {
                _shark.EntityModel.SetAnimatorTrigger(Shark.CrunchTriggerName);

                _idleTimer = _settings.IdleDuration;
            }
        }

        private void Crunch()
        {
            GetHitboxTransform(out Vector3 position, out Quaternion rotation, out _);

            _hitboxManager.SpawnHitbox(_settings.HitboxData, _shark, new SpawnParams() { Position = position, Rotation = rotation });

            RemoveMarker();
        }

        public override void Exit()
        {
            base.Exit();

            RemoveMarker();

            _shark.EntityModel.Animator.SetBool(Shark.IsBitingBoolName, false);
        }

        private void RemoveMarker()
        {
            _netMarkerHandle?.Remove();
            _netMarkerHandle = null;
        }
    }
}