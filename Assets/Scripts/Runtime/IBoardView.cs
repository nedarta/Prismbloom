using System;
using Prismbloom.Core;
using UnityEngine;

namespace Prismbloom
{
    /// <summary>
    /// The presentation boundary used by GameApp. Core gameplay never sees this;
    /// a 2D or 3D implementation can be swapped without touching the rules.
    /// </summary>
    public interface IBoardView
    {
        bool InputEnabled { get; set; }
        bool IsSolved { get; }

        event Action<GridPos> TileTapped;
        event Action Solved;

        void Build(LevelData level, ArtLibrary art, Camera camera);
        void Recompute();
        void Celebrate();
    }
}
