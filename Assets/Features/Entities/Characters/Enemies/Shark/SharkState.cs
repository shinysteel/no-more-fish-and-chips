using NoMoreFishAndChips.Environments;
using NoMoreFishAndChips.States;
using ShinyOwl.Common;
using ShinyOwl.Common.Framework;
using UnityEngine;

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
            position += Vector3.Cross(edge.Direction3d, Vector3.up) * (Random.value - 0.5f);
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

            _shark.CharacterNavigateLogic.StartNavigation(_context.Ocean, DetermineTargetPosition(),
                onTrySetPath: (bool set) =>
                {
                    if (!set)
                    {
                        _shark.CharacterNavigateLogic.SetTargetPosition(DetermineTargetPosition());
                    }
                },
                onPathStale: () => _shark.CharacterNavigateLogic.SetTargetPosition(DetermineTargetPosition()),
                onDestinationReached: () => _parentStateMachine.ChangeState(ESharkState.Bite));
        }

        private Vector2 DetermineTargetPosition()
        {
            _context.Raft.Queries.TryGetClosestEdge(_shark.transform.position, out RaftEdge edge);
            return _context.Raft.Queries.TileCellToStructurePosition(edge.Node.Tile.Cell + edge.Direction2d);
        }
    }

    public class SharkBiteState : SharkState
    {
        private SharkBiteSettings _settings;

        private RaftEdge _edge;

        public SharkBiteState(StateMachine<ESharkState> parent, Shark shark) : base(parent, shark)
        {
            _settings = _shark.DefinitionData.BiteSettings;
        }

        public override void Enter()
        {
            base.Enter();

            _context.Raft.Queries.TryGetClosestEdge(_shark.transform.position, out _edge);

            _shark.EntityModel.Animator.SetBool(Shark.IsBitingBoolName, true);
        }

        public override void Tick()
        {
            base.Tick();

            if (_edge.Node.Tile != null && Vector3.Distance(_shark.transform.position, _edge.Node.Tile.transform.position) <= _settings.Range)
            {
                Vector3 direction = (_edge.Node.Tile.transform.position - _shark.transform.position).normalized;

                direction.y = 0f;
                direction.Normalize();
                direction = Quaternion.AngleAxis(_settings.Pitch, _shark.transform.right) * direction;

                _shark.CharacterPhysicsLogic.Rotate(direction, _settings.RotateSpeed);   
            }
            else
            {
                _parentStateMachine.ChangeState(ESharkState.Approach);
            }
        }

        public override void Exit()
        {
            base.Exit();

            _shark.EntityModel.Animator.SetBool(Shark.IsBitingBoolName, false);
        }
    }
}