using NoMoreFishAndChips.Environments;
using PrimeTween;
using ShinyOwl.Common;
using ShinyOwl.Common.Framework;
using ShinyOwl.Common.Utils;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using NoMoreFishAndChips.Hitboxes;
using NoMoreFishAndChips.States;

namespace NoMoreFishAndChips.Entities
{
    public class Shark : Character<SharkDefinitionData>
    {
        private StateMachine<ESharkState> _stateMachine;

        private const string IsBitingBoolName = "IsBiting";

        protected override void Awake()
        {
            base.Awake();

            _stateMachine = new();

            _stateMachine.AddState(ESharkState.Arrive, new SharkArriveState(_stateMachine, this));
            _stateMachine.AddState(ESharkState.Approach, new SharkApproachState(_stateMachine, this));
            _stateMachine.AddState(ESharkState.Bite, new SharkBiteState(_stateMachine, this));
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            _stateMachine.Dispose();
        }

        protected override void OnSpawned()
        {
            base.OnSpawned();

            EntityDefeatLogic.OnIsDefeatedChanged += HandleIsDefeatedChanged;
        }

        public override void InitialiseContext(GameplayContext context)
        {
            base.InitialiseContext(context);

            foreach (SharkState state in _stateMachine)
            {
                state.InitialiseContext(_context);
            }

            if (isOwner)
            {
                _stateMachine.ChangeState(ESharkState.Arrive);
            }
        }

        protected override void OnDespawned()
        {
            base.OnDespawned();

            EntityDefeatLogic.OnIsDefeatedChanged -= HandleIsDefeatedChanged;

            if (isOwner)
            {
                Cleanup();
            }
        }

        protected override void Update()
        {
            base.Update();

            if (isOwner)
            {
                _stateMachine.Tick();
            }
        }

        private void HandleIsDefeatedChanged(bool defeated)
        {
            if (isOwner && defeated)
            {
                Cleanup();
            }
        }

        private void Cleanup()
        {
            if (_stateMachine.CurrentStateEnum != ESharkState.None)
            {
                _stateMachine.ChangeState(ESharkState.None);
            }
        }
    }
}