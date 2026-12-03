using UnityEngine;
using System;
using NoMoreFishAndChips.Environments;

namespace NoMoreFishAndChips.Entities
{
    [Serializable]
    public class EntityPhysicsSettings
    {
        [SerializeField] private float _submergePercent = Ocean.DefaultSubmergePercent;

        public float SubmergePercent => _submergePercent;
    }
}