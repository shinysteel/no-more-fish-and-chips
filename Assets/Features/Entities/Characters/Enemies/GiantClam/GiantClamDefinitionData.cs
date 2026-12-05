using NoMoreFishAndChips.Hitboxes;
using ShinyOwl.Common.Structures;
using System;
using UnityEngine;

namespace NoMoreFishAndChips.Entities
{
    [CreateAssetMenu(fileName = "GiantClamDefinitionData", menuName = "Data/Entities/Characters/GiantClamDefinitionData")]
    public class GiantClamDefinitionData : CharacterDefinitionData
    {
        [SerializeField] private IInteractableSettings _iInteractableSettings;
        [SerializeField] private BoolGrid _inventoryLayout;
        [SerializeField] private GiantClamArriveSettings _arriveSettings;
        [SerializeField] private GiantClamWaterSettings _waterSettings;
        [SerializeField] private GiantClamAwaitSettings _awaitSettings;
        [SerializeField] private GiantClamRageSettings _rageSettings;

        public IInteractableSettings IInteractableSettings => _iInteractableSettings;
        public BoolGrid InventoryLayout => _inventoryLayout;
        public GiantClamArriveSettings ArriveSettings => _arriveSettings;
        public GiantClamWaterSettings WaterSettings => _waterSettings;
        public GiantClamAwaitSettings AwaitSettings => _awaitSettings;
        public GiantClamRageSettings RageSettings => _rageSettings;
    }

    [Serializable]
    public class GiantClamArriveSettings
    {
        [SerializeField] private int _distance = 2;
        [SerializeField] private float _depth = 1f;
        [SerializeField] private float _duration = 1f;

        public int Distance => _distance;
        public float Depth => _depth;
        public float Duration => _duration;
    }

    [Serializable]
    public class GiantClamWaterSettings
    {
    }

    [Serializable]
    public class GiantClamAwaitSettings
    {
        [SerializeField] private float _duration = 20f;

        public float Duration => _duration;
    }

    [Serializable]
    public class GiantClamRageSettings
    {
        [SerializeField] private HitboxData _hitboxData;

        public HitboxData HitboxData => _hitboxData;
    }
}