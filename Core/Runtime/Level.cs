using System;

namespace RoboDefenders.Core
{
    /// <summary>A grid of Width by Height cells, from 0,0, with one lane.</summary>
    public sealed class Level
    {
        public Level(int width, int height, Lane lane)
        {
            Width = width;
            Height = height;
            Lane = lane ?? throw new ArgumentNullException(nameof(lane));
            foreach (var c in lane.Cells)
                if (!Contains(c)) throw new ArgumentException($"the lane leaves the level at {c}");
            PlayerStart = lane.Spawn;
        }

        /// <summary>
        /// A level whose character starts on <paramref name="playerStart"/>. A start outside the level throws
        /// <see cref="ArgumentException"/>. Spec: Specs/move.md.
        /// </summary>
        public Level(int width, int height, Lane lane, Cell playerStart) : this(width, height, lane)
        {
            if (!Contains(playerStart)) throw new ArgumentException($"the character's start {playerStart} is outside the level", nameof(playerStart));
            PlayerStart = playerStart;
        }

        /// <summary>
        /// The cell the character starts on: the one given, or the lane's spawn for a level made without one.
        /// Level.Main: 6,3. Spec: Specs/move.md.
        /// </summary>
        public Cell PlayerStart { get; }

        public int Width { get; }
        public int Height { get; }
        public Lane Lane { get; }

        public bool Contains(Cell c) => c.X >= 0 && c.Y >= 0 && c.X < Width && c.Y < Height;

        /// <summary>The level in Assets/Scenes/MainLevel.unity. After a change, rebuild the scene (Game/Rebuild Main Level).</summary>
        public static Level Main { get; } = new Level(15, 16, new Lane(
            new Cell(3, 2), new Cell(3, 5), new Cell(9, 5), new Cell(9, 9), new Cell(12, 9),
            new Cell(12, 13), new Cell(5, 13), new Cell(5, 10), new Cell(2, 10)), new Cell(6, 3));
    }
}
