using UnityEngine;

namespace NoMoreFishAndChips.Environments
{
    public interface IFloatable
    {
        Rigidbody Rigidbody { get; }
        float SubmergePercent { get; }
        bool CanFloat();
    }
}