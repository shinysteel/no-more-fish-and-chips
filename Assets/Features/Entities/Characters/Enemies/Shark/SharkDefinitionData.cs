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
        [SerializeField] private float _grace = 0.5f;
        [SerializeField] private float _pitch = -45f;
        [SerializeField] private float _rotateSpeed = 1f;
        [SerializeField] private float _interval = 2.5f;
        [SerializeField] private LayerMask _tileMask;
        [SerializeField] private HitboxData _hitboxData;
        [SerializeField] private float _idleDuration = 0.5f;

        public float Grace => _grace;
        public float Pitch => _pitch;
        public float RotateSpeed => _rotateSpeed;
        public float Interval => _interval;
        public LayerMask TileMask => _tileMask;
        public HitboxData HitboxData => _hitboxData;
        public float IdleDuration => _idleDuration;
    }
}