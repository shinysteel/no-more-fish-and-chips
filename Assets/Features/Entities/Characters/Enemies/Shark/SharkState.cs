using NoMoreFishAndChips.Environments;
using NoMoreFishAndChips.States;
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
        public SharkArriveState(StateMachine<ESharkState> parent, Shark shark) : base(parent, shark)
        { }

        public override void Enter()
        {
            base.Enter();

            _context.Raft.Queries.TryGetRandomLine(out RaftLine line);

            RaftEdge edge = line.GetRandomEdge();

            Vector3 position = _context.Raft.Queries.TileCellToWorldPosition(edge.Node.Tile.Cell);
            position += edge.Direction3d * _shark.DefinitionData.ArriveSettings.DistanceRange.RandomRange();
            _shark.EntityPhysicsLogic.Rigidbody.position = position;

            Quaternion rotation = Quaternion.LookRotation(-edge.Direction3d, Vector3.up);
            _shark.EntityPhysicsLogic.Rigidbody.rotation = rotation;
        }
        
        // choose a random edge
        // face it
        // offset randomly perpendicular
    }

    public class SharkApproachState : SharkState
    {
        public SharkApproachState(StateMachine<ESharkState> parent, Shark shark) : base(parent, shark)
        { }

        // as long as theres tiles forward, keep moving forward
        // if close enough, go to bite state
        // if theres no tiles forward, path find to align with the nearest raft edge
    }

    public class SharkBiteState : SharkState
    {
        public SharkBiteState(StateMachine<ESharkState> parent, Shark shark) : base(parent, shark)
        { }

        // idle with the bite animation for x seconds
        // if enough time elapses, spawn hitbox and repeat
    }
}