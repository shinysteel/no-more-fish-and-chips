using NoMoreFishAndChips.Environments;
using NoMoreFishAndChips.Inventories;
using NoMoreFishAndChips.States;
using PrimeTween;
using ShinyOwl.Common;
using ShinyOwl.Common.Framework;
using ShinyOwl.Common.Utils;
using System.Linq;
using System.Threading;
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
        private CancellationTokenSource _cts;

        public GiantClamWaterState(StateMachine<EGiantClamState> parent, GiantClam clam) : base(parent, clam)
        {
            _settings = _clam.DefinitionData.WaterSettings;
        }

        public override void Enter()
        {
            base.Enter();

            Quaternion startRotation = Quaternion.identity;
            Quaternion lookRotation = Quaternion.identity;
            Quaternion throwRotation = Quaternion.identity;

            _sequence = Sequence.Create()
                .ChainDelay(0.5f)
                .ChainCallback(() =>
                {
                    _context.Raft.Queries.TryGetClosestTile(_clam.transform.position, out RaftTile tile);

                    Vector3 lookDirection = (tile.transform.position - _clam.transform.position);
                    lookDirection.y = 0f;
                    lookDirection.Normalize();

                    startRotation = _clam.EntityPhysicsLogic.Rigidbody.rotation;
                    lookRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
                    throwRotation = lookRotation * Quaternion.AngleAxis(-45f, Vector3.right);
                })
                .Chain(Tween.Custom(startValue: 0f, endValue: 1f, duration: 0.5f, onValueChange: (float value) => _clam.CharacterPhysicsLogic.Rotate(Quaternion.Slerp(startRotation, lookRotation, value))))
                .Chain(Tween.Custom(startValue: 0f, endValue: 1f, duration: 0.5f, onValueChange: (float value) => _clam.CharacterPhysicsLogic.Rotate(Quaternion.Slerp(lookRotation, throwRotation, value))))
                .ChainCallback(() =>
                {
                    _cts = new CancellationTokenSource();
                    _ = ThrowAsync(_cts.Token);
                });
        }

        private async Task ThrowAsync(CancellationToken token)
        {
            _clam.EntityPhysicsLogic.Rigidbody.AddForce(_clam.transform.forward * 150f, ForceMode.Impulse);

            while (!_clam.CharacterPhysicsLogic.IsGrounded)
            {
                await Awaitable.FixedUpdateAsync();

                if (token.IsCancellationRequested)
                {
                    return;
                }

                Quaternion rotation = _clam.EntityPhysicsLogic.Rigidbody.rotation;
                rotation *= Quaternion.AngleAxis(90f * Time.fixedDeltaTime, Vector3.right);
                _clam.CharacterPhysicsLogic.Rotate(rotation);
            }

            Vector3 direction = _clam.transform.forward;
            direction.y = 0f;
            direction.Normalize();
            _clam.CharacterPhysicsLogic.Rotate(Quaternion.LookRotation(direction, Vector3.up));

            _parentStateMachine.ChangeState(EGiantClamState.Await);
        }

        public override void Exit()
        {
            base.Exit();

            _sequence.Stop();

            _cts?.Cancel();
            _cts?.Dispose();
        }
    }

    public class GiantClamAwaitState : GiantClamState
    {
        private GiantClamAwaitSettings _settings;

        public GiantClamAwaitState(StateMachine<EGiantClamState> parent, GiantClam clam) : base(parent, clam)
        {
            _settings = _clam.DefinitionData.AwaitSettings;
        }

        public override void Enter()
        {
            base.Enter();

            _clam.Inventory.OnInventorySlotChanged += HandleInventorySlotChanged;
            
            _clam.SetNetCanOpenInventory(true);
        }

        public override void Exit()
        {
            base.Exit();

            _clam.Inventory.OnInventorySlotChanged -= HandleInventorySlotChanged;

            _clam.SetNetCanOpenInventory(false);
        }

        public override void Tick()
        {
            base.Tick();

            if (_stateTimer >= _settings.Duration)
            {
                _parentStateMachine.ChangeState(EGiantClamState.Rage);
            }
        }

        private void HandleInventorySlotChanged(Vector2Int cell, InventorySlot previous, InventorySlot current)
        {
            bool full = !_clam.Inventory.InventorySlots.Any(slot => slot.Value.InventoryItem == null);

            if (full)
            {
                // From becoming full of items, explode. This both returns the items and defeats the enemy
                _clam.EntityDefeatLogic.SetIsDefeated(true);
            }
        }
    }

    public class GiantClamRageState : GiantClamState
    {
        private GiantClamRageSettings _settings;

        public GiantClamRageState(StateMachine<EGiantClamState> parent, GiantClam clam) : base(parent, clam)
        {
            _settings = _clam.DefinitionData.RageSettings;

            //Sequence.Create()
            //    .Chain(Tween.Custom(startValue: 0f, endValue: 1f, duration: 0.5f, (float value) =>
            //    {
            //        _clam.SetNetRageBlend(value);
            //        _clam.transform.rotation = rotation * Quaternion.AngleAxis(25f * Mathf.Sin(2f * Mathf.PI * value), Vector3.up);
            //    }))
            //    .Chain(Tween.PositionY(_clam.transform, endValue: _clam.transform.position.y + 1f, duration: 0.5f))
            //    .Group(PrimeTweenFix.Rotation(_clam.transform, endValue: _clam.transform.rotation * Quaternion.AngleAxis(-180f, Vector3.right), duration: 0.5f, ease: PrimeTweenConfig.defaultEase))
            //    .Chain(Tween.PositionY(_clam.transform, endValue: 0.125f, duration: 0.25f))
            //    .ChainCallback(() => _clam._hitboxManager.SpawnHitbox(_clam.DefinitionData.EmptyRageSettings.HitboxData, _clam, new SpawnParams() { Position = _clam.transform.position }))
            //    .ChainCallback(() => _clam._entityManager.Despawn(_clam));
        }
    }
}