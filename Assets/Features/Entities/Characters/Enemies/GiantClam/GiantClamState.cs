using NoMoreFishAndChips.Environments;
using NoMoreFishAndChips.Inventories;
using NoMoreFishAndChips.States;
using PrimeTween;
using ShinyOwl.Common;
using ShinyOwl.Common.Framework;
using ShinyOwl.Common.Utils;
using System.Threading.Tasks;
using UnityEngine;

namespace NoMoreFishAndChips.Entities
{
    public enum EGiantClamState
    {
        None,
        Arrive,
        Water,
        Await,
        Rage,
        Stun
    }

    public abstract class GiantClamState : State<EGiantClamState, ENone>
    {
        protected GiantClam _clam;
        protected GameplayContext _context;

        public GiantClamState(StateMachine<EGiantClamState> parent, GiantClam clam) : base(parent)
        {
            _clam = clam;
        }

        public void InitialiseContext(GameplayContext context)
        {
            _context = context;
        }
    }

    public class GiantClamArriveState : GiantClamState
    {
        private GiantClamArriveSettings _settings;

        public GiantClamArriveState(StateMachine<EGiantClamState> parent, GiantClam clam) : base(parent, clam)
        {
            _settings = _clam.DefinitionData.ArriveSettings;
        }

        public override void Enter()
        {
            base.Enter();

            _context.Raft.Queries.TryGetRandomLine(out RaftLine line);

            RaftEdge edge = line.GetRandomEdge();

            Vector2Int cell = edge.Node.Tile.Cell + edge.Direction2d * _settings.Distance;

            Vector3 position = _context.Raft.Queries.TileCellToWorldPosition(cell);
            position += new Vector3(Random.value - 0.5f, 0f, Random.value - 0.5f);
            position += Vector3.down * _settings.Depth;

            _clam.EntityPhysicsLogic.Rigidbody.position = position;

            Quaternion rotation = Quaternion.LookRotation(-edge.Direction3d, Vector3.up);

            _clam.EntityPhysicsLogic.Rigidbody.rotation = rotation;
        }

        public override void Tick()
        {
            base.Tick();

            if (_stateTimer >= _settings.Duration)
            {
                _parentStateMachine.ChangeState(EGiantClamState.Water);
            }
        }
    }

    public class GiantClamWaterState : GiantClamState
    {
        private GiantClamWaterSettings _settings;

        private Sequence _sequence;

        public GiantClamWaterState(StateMachine<EGiantClamState> parent, GiantClam clam) : base(parent, clam)
        {
            _settings = _clam.DefinitionData.WaterSettings;
        }

        public override void Enter()
        {
            base.Enter();

            Vector3 lookDirection = Vector3.zero;
            Vector3 throwDirection = Vector3.zero;

            _sequence = Sequence.Create()
                .ChainDelay(0.5f)
                .ChainCallback(() =>
                {
                    _context.Raft.Queries.TryGetClosestTile(_clam.transform.position, out RaftTile tile);
                    lookDirection = (tile.transform.position - _clam.transform.position);
                    lookDirection.y = 0f;
                    lookDirection.Normalize();

                    Vector3 axis = Vector3.Cross(lookDirection, Vector3.up);
                    throwDirection = Quaternion.AngleAxis(45f, axis) * lookDirection;
                })
                .Chain(Tween.Custom(startValue: 0f, endValue: 1f, duration: 0.5f, onValueChange: (float value) => _clam.CharacterPhysicsLogic.Rotate(lookDirection, 1f)))
                .Chain(Tween.Custom(startValue: 0f, endValue: 1f, duration: 0.5f, onValueChange: (float value) => _clam.CharacterPhysicsLogic.Rotate(throwDirection, 2.5f)))
                .ChainCallback(() => _ = ThrowAsync());
        }

        private async Task ThrowAsync()
        {
            _clam.EntityPhysicsLogic.Rigidbody.AddForce(_clam.transform.forward * 150f, ForceMode.Impulse);

            while (!_clam.CharacterPhysicsLogic.IsGrounded)
            {
                await Awaitable.FixedUpdateAsync();

                Quaternion rotation = _clam.EntityPhysicsLogic.Rigidbody.rotation;
                rotation *= Quaternion.AngleAxis(180f * Time.fixedDeltaTime, Vector3.right);
                _clam.EntityPhysicsLogic.Rigidbody.MoveRotation(rotation);
            }

            _parentStateMachine.ChangeState(EGiantClamState.Await);
        }

        public override void Exit()
        {
            base.Exit();

            // if in water, exit this state. cancel sequence and task
        }
    }

    public class GiantClamAwaitState : GiantClamState
    {
        private GiantClamAwaitSettings _settings;

        public GiantClamAwaitState(StateMachine<EGiantClamState> parent, GiantClam clam) : base(parent, clam)
        {
            _settings = _clam.DefinitionData.AwaitSettings;
        }

        // wait some time for items to fill
        // if items arent full, go to rage state
        // if items are full, set defeated to true
    }

    public class GiantClamRageState : GiantClamState
    {
        private GiantClamRageSettings _settings;

        public GiantClamRageState(StateMachine<EGiantClamState> parent, GiantClam clam) : base(parent, clam)
        {
            _settings = _clam.DefinitionData.RageSettings;
        }

        // turn left and right while getting red
        // go up into the air, flip upside down
        // slam into the tile dealing damage
    }

    //}

    //// Choose a perimeter tile to target, and spawn in the water next to it. Then, launch out of the water onto it
    //private class SpawnLaunchState : State
    //{
    //    public SpawnLaunchState(StateMachine<EState> parent) : base(parent)
    //    { }

    //    public override void Enter()
    //    {
    //        base.Enter();

    //        if (!_clam._context.Raft.Queries.TryGetRandomLine(out RaftLine line))
    //        {
    //            _clam.OnDespawned();
    //            _clam._entityManager.Despawn(_clam);
    //            return;
    //        }

    //        RaftEdge edge = Random.value <= 0.5f ? line.MinEdge : line.MaxEdge;

    //        // _clam.transform.rotation = Quaternion.LookRotation(Utils.Math.DirectionToVector3(Utils.Math.FlipDirection(edge.Direction)), Vector3.up);

    //        Vector2Int edgeDirection = Vector2Int.zero; // Utils.Math.DirectionToVector2Int(edge.Direction);
    //        Vector3 startPosition = _clam._context.Raft.Queries.TileCellToWorldPosition(edge.Node.Tile.Cell + edgeDirection);
    //        Vector3 endPosition = _clam._context.Raft.Queries.TileCellToWorldPosition(edge.Node.Tile.Cell);

    //        Sequence.Create()
    //            .Chain(Tween.PositionY(_clam.transform, startValue: -1f, endValue: 1f, duration: 0.5f))
    //            .Group(Tween.Custom(startValue: 0f, endValue: 1f, duration: 0.5f, ease: Ease.OutSine, onValueChange: (float value) =>
    //            {
    //                Vector3 position = Vector3.Lerp(startPosition, endPosition, value);
    //                position.y = _clam.transform.position.y;
    //                _clam.transform.position = position;
    //            }))
    //            .ChainCallback(() => _clam._rigidbody.isKinematic = false);
    //    }

    //    public override void Tick()
    //    {
    //        base.Tick();

    //        if (_clam._rigidbody.isKinematic)
    //        {
    //            return;
    //        }

    //        if (_clam.CharacterPhysicsLogic.IsGrounded)
    //        {
    //            _parentStateMachine.ChangeState(EState.AwaitItems);
    //        }
    //    }
    //}

    //// Await items to be filled into the clam's inventory. Eventually respond depending on whether this was done or not
    //private class AwaitItemsState : State
    //{
    //    public AwaitItemsState(StateMachine<EState> parent) : base(parent)
    //    { }

    //    public override void Enter()
    //    {
    //        base.Enter();

    //        _clam._inventory.OnInventorySlotChanged += HandleInventorySlotChanged;

    //        _clam._netCanOpenInventory.value = true;
    //    }

    //    public override void Exit()
    //    {
    //        base.Exit();

    //        _clam._inventory.OnInventorySlotChanged -= HandleInventorySlotChanged;

    //        _clam._netCanOpenInventory.value = false;
    //    }

    //    private void HandleInventorySlotChanged(Vector2Int cell, InventorySlot previous, InventorySlot current)
    //    {
    //        CheckIfFull();
    //    }

    //    private void CheckIfFull()
    //    {
    //        bool full = !_clam._inventory.InventorySlots.Any(slot => slot.Value.InventoryItem == null);

    //        if (full)
    //        {
    //            // From becoming full of items, explode. This both returns the items and defeats the enemy
    //            _clam.EntityDefeatLogic.SetIsDefeated(true);
    //        }
    //    }

    //    public override void Tick()
    //    {
    //        base.Tick();

    //        if (_stateTimer < _clam.DefinitionData.AwaitItemsSettings.Duration)
    //        {
    //            return;
    //        }

    //        _parentStateMachine.ChangeState(EState.EmptyRage);
    //    }
    //}

    //// From not receiving enough items in time, briefly go into a rage state before slamming down
    //private class EmptyRageState : State
    //{
    //    public EmptyRageState(StateMachine<EState> parent) : base(parent)
    //    { }

    //    public override void Enter()
    //    {
    //        Quaternion rotation = _clam.transform.rotation;

    //        Sequence.Create()
    //            .Chain(Tween.Custom(startValue: 0f, endValue: 1f, duration: 0.5f, (float value) =>
    //            {
    //                _clam.SetNetRageBlend(value);
    //                _clam.transform.rotation = rotation * Quaternion.AngleAxis(25f * Mathf.Sin(2f * Mathf.PI * value), Vector3.up);
    //            }))
    //            .Chain(Tween.PositionY(_clam.transform, endValue: _clam.transform.position.y + 1f, duration: 0.5f))
    //            .Group(PrimeTweenFix.Rotation(_clam.transform, endValue: _clam.transform.rotation * Quaternion.AngleAxis(-180f, Vector3.right), duration: 0.5f, ease: PrimeTweenConfig.defaultEase))
    //            .Chain(Tween.PositionY(_clam.transform, endValue: 0.125f, duration: 0.25f))
    //            .ChainCallback(() => _clam._hitboxManager.SpawnHitbox(_clam.DefinitionData.EmptyRageSettings.HitboxData, _clam, new SpawnParams() { Position = _clam.transform.position }))
    //            .ChainCallback(() => _clam._entityManager.Despawn(_clam));
    //    }
    //}
}