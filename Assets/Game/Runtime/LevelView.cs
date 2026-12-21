using RoboDefenders.Core;
using UnityEngine;

namespace RoboDefenders.Game
{
    /// <summary>The level in the scene. Its tiles are children, laid by LevelBuilder from the same Core level.</summary>
    public sealed class LevelView : MonoBehaviour
    {
        /// <summary>Height of the surface of a ground tile.</summary>
        public const float GroundHeight = 0.2f;

        public Level Level => Level.Main;

        /// <summary>The centre of a cell, at the foot of its tile. One cell is one unit; Core's Y is the world's Z.</summary>
        public static Vector3 ToWorld(Cell c) => new Vector3(c.X, 0f, c.Y);
    }
}
