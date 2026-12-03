using NoMoreFishAndChips.Hitboxes;
using ShinyOwl.Common.Structures;
using System;
using UnityEngine;

namespace NoMoreFishAndChips.Entities
{
    [CreateAssetMenu(fileName = "SharkDefinitionData", menuName = "Data/Entities/Characters/SharkDefinitionData")]
    public class SharkDefinitionData : CharacterDefinitionData
    {
        [SerializeField] private SharkArriveSettings _arriveSettings;
        [SerializeField] private SharkBiteSettings _biteSettings;

        public SharkArriveSettings ArriveSettings => _arriveSettings;
        public SharkBiteSettings BiteSettings => _biteSettings;
    }

    [Serializable]
    public class SharkArriveSettings
    {
        [SerializeField] private FloatRange _distanceRange = new FloatRange(2f, 3f);

        public FloatRange DistanceRange => _distanceRange;
    }

    public class SharkBiteSettings
    {
        [SerializeField] private HitboxData _hitboxData;

        public HitboxData HitboxData => _hitboxData;
    }
}