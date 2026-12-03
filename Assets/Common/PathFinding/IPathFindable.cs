using UnityEngine;

namespace ShinyOwl.Common
{
    public interface IPathFindable
    {
        float PathResolution { get; }
        Vector2 PathOffset { get; }
        bool IsTraversable(Vector2Int cell);
    }
}