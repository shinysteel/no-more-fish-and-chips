using NoMoreFishAndChips.Audio;
using NoMoreFishAndChips.Environments;
using NoMoreFishAndChips.Inventories;
using NoMoreFishAndChips.Networking;
using NoMoreFishAndChips.States;
using NoMoreFishAndChips.UI;
using PrimeTween;
using PurrNet;
using ShinyOwl.Common;
using ShinyOwl.Common.Framework;
using ShinyOwl.Common.Utils;
using System.Linq;
using UnityEngine;
using NoMoreFishAndChips.Items;
using System.Threading.Tasks;
using NoMoreFishAndChips.Hitboxes;

using NetworkManager = NoMoreFishAndChips.Networking.NetworkManager;
using System.Collections.Generic;

namespace NoMoreFishAndChips.Entities
{
    public class GiantClamLogicFactory : CharacterLogicFactory
    {
        public override EntityDefeatLogic CreateDefeatLogic(Entity entity, SyncVar<bool> netIsDefeated)
        {
            return new GiantClamDefeatLogic((GiantClam)entity, netIsDefeated);
        }
    }

    public class GiantClam : Character<GiantClamDefinitionData>, IInteractable, IHasInventory, INetworkManagerListener
    {
        [SerializeField] private Inventory _inventory;
        public Inventory Inventory => _inventory;

        private AudioManager _audioManager;
        private NetworkManager _networkManager;
        private UIManager _uiManager;
        private ItemManager _itemManager;

        private StateMachine<EGiantClamState> _stateMachine;

        private ItemModel _pearlItemModel;

        private int _openCount;

        private PanelInstance<GiantClamsMouthPanel> _giantClamsMouthPanelInstance;
        public PanelInstance<GiantClamsMouthPanel> GiantClamsMouthPanelInstance => _giantClamsMouthPanelInstance;

        private SyncVar<bool> _netCanOpenInventory = new SyncVar<bool>(ownerAuth: true);
        private SyncVar<float> _netRageBlend = new SyncVar<float>(ownerAuth: true);
        private SyncVar<float> _netExplodeBlend = new SyncVar<float>(ownerAuth: true);

        public bool CanOpenInventory => _netCanOpenInventory.value;

        private AnimatorStateTracker _closedAnimatorStateTracker;
        private AnimatorStateTracker _openedAnimatorStateTracker;

        Vector3 IInteractable.Position => transform.position;
        IInteractableSettings IInteractable.IInteractableSettings => DefinitionData.IInteractableSettings;
        private List<Interaction> _interactions = new();
        List<Interaction> IInteractable.Interactions => _interactions;

        private const string RageBlendName = "_RageBlend";
        private const string ExplodeBlendName = "_ExplodeBlend";
        
        private const string BaseLayerName = "Base Layer";

        private const string ClosedStateName = BaseLayerName + ".Closed";
        private const string OpenedStateName = BaseLayerName + ".Opened";

        private const string IsOpenBoolName = "IsOpen";

        protected override void Awake()
        {
            base.Awake();

            _audioManager = GameManager.Instance.Get<AudioManager>();
            _networkManager = GameManager.Instance.Get<NetworkManager>();
            _uiManager = GameManager.Instance.Get<UIManager>();
            _itemManager = GameManager.Instance.Get<ItemManager>();

            _closedAnimatorStateTracker = new AnimatorStateTracker(ClosedStateName, false);
            _closedAnimatorStateTracker.AddEvent(new StateAnimationEvent(0f, () => _audioManager.PlaySound(SoundId.GiantClamClose, Vector3.zero, 0f)));

            _openedAnimatorStateTracker = new AnimatorStateTracker(OpenedStateName, false);
            _openedAnimatorStateTracker.AddEvent(new StateAnimationEvent(0f, () => _audioManager.PlaySound(SoundId.GiantClamOpen, Vector3.zero, 0f)));

            _closedAnimatorStateTracker.Skip();

            _inventory.SetLayouts(DefinitionData.InventoryLayout, DefinitionData.InventoryLayout);

            _stateMachine = new();

            _stateMachine.AddState(EGiantClamState.Arrive, new GiantClamArriveState(_stateMachine, this));
            _stateMachine.AddState(EGiantClamState.Water, new GiantClamWaterState(_stateMachine, this));
            _stateMachine.AddState(EGiantClamState.Await, new GiantClamAwaitState(_stateMachine, this));
            _stateMachine.AddState(EGiantClamState.Rage, new GiantClamRageState(_stateMachine, this));
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            _stateMachine.Dispose();
        }

        protected override EntityLogicFactory CreateLogicFactory()
        {
            return new GiantClamLogicFactory();
        }

        protected override void OnSpawned()
        {
            base.OnSpawned();

            _networkManager.AddListener(this);

            _giantClamsMouthPanelInstance = new PanelInstance<GiantClamsMouthPanel>(_uiManager.Config.GiantClamsMouthPanelPrefab);

            if (!isOwner)
            {
                RefreshPearl();
            }

            _inventory.OnInventoryItemChanged += HandleInventoryItemChanged;

            if (isOwner)
            {
                if (Random.value < 0.25f)
                {
                    _ = AddPearlAsync();
                }
                
                _stateMachine.ChangeState(EGiantClamState.Arrive);
            }

            EntityDefeatLogic.OnIsDefeatedChanged += HandleIsDefeatedChanged;

            _netCanOpenInventory.onChanged += HandleNetCanOpenInventoryChanged;

            HandleNetRageBlendChanged(_netRageBlend.value);
            _netRageBlend.onChanged += HandleNetRageBlendChanged;

            HandleNetExplodeBlendChanged(_netExplodeBlend.value);
            _netExplodeBlend.onChanged += HandleNetExplodeBlendChanged;
        }

        public override void InitialiseContext(GameplayContext context)
        {
            base.InitialiseContext(context);

            foreach (GiantClamState state in _stateMachine)
            {
                state.InitialiseContext(_context);
            }

            _interactions.Add(new FeedGiantClamInteraction(this, _context));

            foreach (RaftPlayer player in _context.Players)
            {
                ((INetworkManagerListener)this).OnNetBehaviourSpawned(player);
            }
        }
        
        protected override void OnDespawned()
        {
            EntityDefeatLogic.OnIsDefeatedChanged -= HandleIsDefeatedChanged;

            _netCanOpenInventory.onChanged -= HandleNetCanOpenInventoryChanged;
            _netRageBlend.onChanged -= HandleNetRageBlendChanged;
            _netExplodeBlend.onChanged -= HandleNetExplodeBlendChanged;

            if (_pearlItemModel != null)
            {
                _itemManager.ReturnModel(_pearlItemModel);
                _pearlItemModel = null;
            }

            _inventory.OnInventoryItemChanged -= HandleInventoryItemChanged;

            _networkManager.RemoveListener(this);

            base.OnDespawned();
        }

        private async Task AddPearlAsync()
        {
            while (!_inventory.IsReady)
            {
                await Awaitable.NextFrameAsync();
            }

            _inventory.TryAddItem(new InventoryChangeParams() { ItemId = ItemId.Pearl, Count = 1 }, false, out _, out _, out _);
        }

        private void HandleInventoryItemChanged(string instanceId, InventoryItem previous, InventoryItem current)
        {
            if (previous?.ItemInstance.Data.ItemId == ItemId.Pearl || current?.ItemInstance.Data.ItemId == ItemId.Pearl)
            {
                RefreshPearl();
            }
        }

        private void RefreshPearl()
        {
            bool pearl = _inventory.CanRemoveItem(new InventoryChangeParams() { ItemId = ItemId.Pearl, Count = 1 }, out _, out _);

            if (pearl)
            {
                if (_pearlItemModel == null)
                {
                    _pearlItemModel = _itemManager.GetModel(ItemId.Pearl, new SpawnParams() { Position = Vector3.up * 0.125f, Parent = transform });
                }
            }
            else
            {
                if (_pearlItemModel != null)
                {
                    _itemManager.ReturnModel(_pearlItemModel);
                    _pearlItemModel = null;
                }
            }
        }

        public void SetNetCanOpenInventory(bool open)
        {
            _netCanOpenInventory.value = open;
        }

        private void HandleNetCanOpenInventoryChanged(bool open)
        {
            if (!open)
            {
                _giantClamsMouthPanelInstance.Hide();
            }
        }

        public void SetNetRageBlend(float blend)
        {
            _netRageBlend.value = blend;
        }

        private void HandleNetRageBlendChanged(float blend)
        {
            _entityModel.SetMaterialFloat(RageBlendName, blend);
        }

        public void SetNetExplodeBlend(float blend)
        {
            _netExplodeBlend.value = blend;
        }

        private void HandleNetExplodeBlendChanged(float blend)
        {
            _entityModel.SetMaterialFloat(ExplodeBlendName, blend);
        }

        protected override void Update()
        {
            base.Update();

            AnimatorStateInfo info = _entityModel.Animator.GetCurrentAnimatorStateInfo(0);
            _closedAnimatorStateTracker.Tick(info);
            _openedAnimatorStateTracker.Tick(info);

            if (isOwner)
            {
                _stateMachine.Tick();
            }
        }

        private void HandleIsDefeatedChanged(bool defeated)
        {
            if (isOwner && defeated)
            {
                if (_stateMachine.CurrentStateEnum != EGiantClamState.None)
                {
                    _stateMachine.ChangeState(EGiantClamState.None);
                }
            }
        }

        void INetworkManagerListener.OnNetBehaviourSpawned(NetBehaviour behaviour)
        {
            if (behaviour is not RaftPlayer player)
            {
                return;
            }

            player.OpenNetBehaviourLogic.OnChanged += HandleOpenNetBehaviourChanged;
        }

        void INetworkManagerListener.OnNetBehaviourDespawned(NetBehaviour behaviour)
        {
            if (behaviour is not RaftPlayer player)
            {
                return;
            }

            player.OpenNetBehaviourLogic.OnChanged -= HandleOpenNetBehaviourChanged;
        }

        private void HandleOpenNetBehaviourChanged(NetBehaviour previous, NetBehaviour current)
        {
            if (!isOwner)
            {
                return;
            }

            if (previous == this)
            {
                _openCount--;
            }

            if (current == this)
            {
                _openCount++;
            }

            _entityModel.Animator.SetBool(IsOpenBoolName, _openCount > 0);
        }
    }
}