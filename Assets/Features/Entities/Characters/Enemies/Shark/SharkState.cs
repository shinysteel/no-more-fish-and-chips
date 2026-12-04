using NoMoreFishAndChips.Environments;
using NoMoreFishAndChips.States;
using ShinyOwl.Common;
using ShinyOwl.Common.Framework;
using ShinyOwl.Common.Utils;
using TMPro;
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
    }

    public class SharkBiteState : SharkState
    {
        private SharkBiteSettings _settings;

        private RaftTile _tile;

        public SharkBiteState(StateMachine<ESharkState> parent, Shark shark) : base(parent, shark)
        {
            _settings = _shark.DefinitionData.BiteSettings;
        }

        public override void Enter()
        {
            base.Enter();

            _context.Raft.Queries.TryGetClosestTile(_shark.transform.position, out _tile);

            _shark.EntityModel.Animator.SetBool(Shark.IsBitingBoolName, true);
        }

        public override void Tick()
        {
            base.Tick();

            if (_tile != null && Vector3.Distance(_shark.transform.position, _tile.transform.position) <= _settings.Range)
            {
                Vector3 direction = (_tile.transform.position - _shark.transform.position);
                direction = Utils.Math.GetCardinalDirection(direction);
                Vector3 axis = Vector3.Cross(direction, Vector3.up);
                direction = Quaternion.AngleAxis(_settings.Pitch, axis) * direction;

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