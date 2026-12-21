using System;
using System.Linq;
using RoboDefenders.Core;
using RoboDefenders.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RoboDefenders.Editor
{
    /// <summary>
    /// Lays the tiles of Level.Main in MainLevel.unity: one Kenney tile per cell, below the Level
    /// object. Everything else in the scene (camera, light, volume, input) is left alone.
    /// </summary>
    public static class LevelBuilder
    {
        public const string ScenePath = "Assets/Scenes/MainLevel.unity";
        private const string Prefabs = "Assets/Prefabs/";
        private const string Models = "Assets/Third party/kenney_tower-defense-kit/Models/FBX format/";

        [MenuItem("Game/Rebuild Main Level")]
        public static void RebuildMainLevel()
        {
            var active = EditorSceneManager.GetActiveScene();
            if (active.isDirty) throw new InvalidOperationException($"The scene '{active.name}' has unsaved changes. Save or discard them first.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var view = scene.GetRootGameObjects().Select(o => o.GetComponent<LevelView>()).FirstOrDefault(v => v != null);
            if (view == null) view = new GameObject("Level").AddComponent<LevelView>();
            Lay(view);
            if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException($"Couldn't save {ScenePath}.");
        }

        private static void Lay(LevelView view)
        {
            for (var i = view.transform.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(view.transform.GetChild(i).gameObject);
            var level = view.Level;
            var ground = Child(view.transform, "Ground");
            var lane = Child(view.transform, "Lane");
            for (var y = 0; y < level.Height; y++)
                for (var x = 0; x < level.Width; x++)
                    if (!level.Lane.Contains(new Cell(x, y))) Place(Prefabs + "tile.prefab", $"Ground {x},{y}", ground, new Cell(x, y), Direction.Up, "Ground");
            var cells = level.Lane.Cells;
            for (var i = 0; i < cells.Count; i++)
            {
                var (path, turn) = Piece(cells[i], i > 0 ? cells[i - 1] : (Cell?)null, i < cells.Count - 1 ? cells[i + 1] : (Cell?)null);
                var name = i == 0 ? "Spawn" : i == cells.Count - 1 ? "Goal" : $"Lane {cells[i]}";
                var tile = Place(path, name, lane, cells[i], turn, "Track");
                if (i == 0 || i == cells.Count - 1) tile.tag = name;
            }
        }

        /// <summary>
        /// The tile for a lane cell and its turn. Unturned, the straight runs up and down, the
        /// corner joins left and up, and both ends open upwards.
        /// </summary>
        public static (string path, Direction turn) Piece(Cell at, Cell? before, Cell? after)
        {
            if (before == null) return (Models + "tile-spawn-end.fbx", Lane.Towards(at, after.Value));
            if (after == null) return (Models + "tile-spawn-end-round.fbx", Lane.Towards(at, before.Value));
            var a = Lane.Towards(at, before.Value);
            var b = Lane.Towards(at, after.Value);
            if (((int)a - (int)b) % 2 == 0) return (Prefabs + "tile-straight.prefab", a == Direction.Up || a == Direction.Down ? Direction.Up : Direction.Right);
            // Of a corner's two arms, the one with the other a quarter turn to its left.
            return (Prefabs + "tile-corner-round.prefab", ((int)a + 3) % 4 == (int)b ? a : b);
        }

        private static GameObject Place(string path, string name, Transform parent, Cell at, Direction turn, string layer)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null) throw new InvalidOperationException($"No tile at '{path}'.");
            var tile = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            tile.name = name;
            tile.layer = LayerMask.NameToLayer(layer);
            tile.transform.SetPositionAndRotation(LevelView.ToWorld(at), Quaternion.Euler(0f, 90f * (int)turn, 0f));
            tile.transform.localScale = Vector3.one; // tile.prefab is saved stretched to a whole field
            return tile;
        }

        private static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }
    }
}
