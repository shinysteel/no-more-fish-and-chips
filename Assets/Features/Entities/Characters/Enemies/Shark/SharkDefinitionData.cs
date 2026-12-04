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
        [SerializeField] private float _depth = 0.5f;
        [SerializeField] private float _duration = 0.5f;

        public FloatRange DistanceRange => _distanceRange;
        public float Depth => _depth;
        public float Duration => _duration;
    }

    [Serializable]
    public class SharkBiteSettings
    {
        [SerializeField] private float _range = 1.5f;
        [SerializeField] private float _pitch = -45f;
        [SerializeField] private float _rotateSpeed = 1f;
        [SerializeField] private HitboxData _hitboxData;

        public float Range => _range;
        public float Pitch => _pitch;
        public float RotateSpeed => _rotateSpeed;
        public HitboxData HitboxData => _hitboxData;
    }
}